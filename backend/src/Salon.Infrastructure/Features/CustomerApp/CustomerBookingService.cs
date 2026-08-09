using Salon.Application.Abstractions;
using Salon.Application.Features.Appointments;
using Salon.Application.Features.CustomerApp;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Appointments;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerBookingService(
    SalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver,
    IAppointmentManagementService appointmentService,
    IAppointmentAvailabilityService availabilityService,
    AppointmentRuntimeResolver runtimeResolver)
    : ICustomerBookingService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICustomerIdentityResolver _identityResolver = identityResolver;
    private readonly IAppointmentManagementService _appointmentService = appointmentService;
    private readonly IAppointmentAvailabilityService _availabilityService = availabilityService;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<CustomerBookingOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var identity = await GetIdentityAsync(cancellationToken);
        if (branchId == Guid.Empty)
            throw Validation("branchId", "Branch is required.");

        var options = await ExecuteAsync(
            () => _appointmentService.GetOptionsAsync(branchId, cancellationToken));
        var branch = options.Branches.SingleOrDefault(item => item.Id == branchId)
            ?? throw new CustomerBookingNotFoundException("Booking branch was not found.");
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            identity.SalonId, branchId, cancellationToken);
        var policy = runtime.CustomerBookingPolicy;
        return new CustomerBookingOptionsResult(
            branch.Id,
            branch.Code,
            branch.Name,
            options.TodayLocalDate,
            options.TimeZoneId,
            options.SlotIntervalMinutes,
            MapPolicy(policy),
            options.Services,
            options.Employees);
    }

    public async Task<AppointmentSlotSearchResult> SearchAvailableSlotsAsync(
        CustomerBookingSlotSearchCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerBookingValidators.ValidateAndThrow(command);
        var identity = await GetIdentityAsync(cancellationToken);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            identity.SalonId, command.BranchId, cancellationToken);
        EnsureBookingAllowed(runtime, command.From);
        var maximumDate = runtime.TodayLocalDate.AddDays(
            runtime.CustomerBookingPolicy.MaximumAdvanceDays);
        if (command.To > maximumDate)
            throw Validation(
                "to",
                $"Slot searches can extend up to {runtime.CustomerBookingPolicy.MaximumAdvanceDays} days in advance.");
        EnsureStaffPolicy(runtime.CustomerBookingPolicy, command.Services);
        var result = await ExecuteAsync(() => _availabilityService.SearchAsync(
            new AppointmentSlotSearchCommand(
                command.BranchId,
                command.From,
                command.To,
                command.Services.Select(item => new AppointmentSlotServiceInput(
                    item.ServiceId,
                    item.PreferredEmployeeId)).ToArray()),
            cancellationToken));
        var earliestUtc = DateTime.UtcNow.AddMinutes(
            runtime.CustomerBookingPolicy.MinimumNoticeMinutes);
        return result with
        {
            Slots = result.Slots
                .Select(slot => slot with
                {
                    Combinations = slot.Combinations
                        .Where(combination => combination.Assignments.Count > 0 &&
                            combination.Assignments.Min(item => item.StartAtUtc) >= earliestUtc)
                        .ToArray()
                })
                .Where(slot => slot.Combinations.Count > 0)
                .ToArray()
        };
    }

    public async Task<CustomerBookingPageResult> GetBookingsAsync(
        CustomerBookingListQuery query,
        CancellationToken cancellationToken = default)
    {
        CustomerBookingValidators.ValidateAndThrow(query);
        var identity = await GetIdentityAsync(cancellationToken);
        var upcoming = string.Equals(
            query.Scope,
            CustomerBookingScopes.Upcoming,
            StringComparison.OrdinalIgnoreCase);
        var now = DateTime.UtcNow;
        var terminalStatuses = new[]
        {
            AppointmentStatuses.Completed,
            AppointmentStatuses.Cancelled,
            AppointmentStatuses.NoShow
        };
        var appointments = _dbContext.Appointments.AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Services.Where(service => service.DeletedAtUtc == null))
                .ThenInclude(service => service.Employees.Where(employee => employee.DeletedAtUtc == null))
                    .ThenInclude(employee => employee.Employee)
            .Where(item =>
                item.SalonId == identity.SalonId &&
                item.CustomerId == identity.CustomerId &&
                item.DeletedAtUtc == null);
        appointments = upcoming
            ? appointments.Where(item =>
                !terminalStatuses.Contains(item.Status) && item.EndAtUtc >= now)
            : appointments.Where(item =>
                terminalStatuses.Contains(item.Status) || item.EndAtUtc < now);

        var totalCount = await appointments.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        var ordered = upcoming
            ? appointments.OrderBy(item => item.StartAtUtc)
            : appointments.OrderByDescending(item => item.StartAtUtc);
        var items = await ordered
            .ThenBy(item => item.AppointmentNumber)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var itemIds = items.Select(item => item.Id).ToArray();
        var reviewedAppointmentIds = (await _dbContext.CustomerAppointmentReviews
            .AsNoTracking()
            .Where(review => itemIds.Contains(review.AppointmentId))
            .Select(review => review.AppointmentId)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        return new CustomerBookingPageResult(
            items.Select(item => MapSummary(
                item,
                reviewedAppointmentIds.Contains(item.Id))).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<CustomerBookingDetailsResult> GetBookingAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        if (appointmentId == Guid.Empty)
            throw Validation("appointmentId", "Appointment id is required.");
        var identity = await GetIdentityAsync(cancellationToken);
        var result = await ExecuteAsync(
            () => _appointmentService.GetAppointmentAsync(appointmentId, cancellationToken));
        EnsureOwned(result, identity.CustomerId);
        return MapDetails(result);
    }

    public async Task<CustomerBookingDetailsResult> CreateBookingAsync(
        CreateCustomerBookingCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerBookingValidators.ValidateAndThrow(command);
        var identity = await GetIdentityAsync(cancellationToken);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            identity.SalonId, command.BranchId, cancellationToken);
        EnsureBookingAllowed(
            runtime, command.LocalAppointmentDate, command.LocalStartTime);
        EnsureEmployeesSelected(command.Services);
        var options = await ExecuteAsync(
            () => _appointmentService.GetOptionsAsync(command.BranchId, cancellationToken));
        var result = await ExecuteAsync(() => _appointmentService.CreateAppointmentAsync(
            new CreateAppointmentCommand(
                command.BranchId,
                identity.CustomerId,
                GuestName: null,
                GuestMobile: null,
                AppointmentSources.CustomerApp,
                command.LocalAppointmentDate,
                command.LocalStartTime,
                Notes: null,
                command.CustomerNotes,
                MapServices(command.Services, options.DefaultContributionMethod),
                command.IdempotencyKey.Trim()),
            cancellationToken));
        EnsureOwned(result, identity.CustomerId);
        return MapDetails(result);
    }

    public async Task<CustomerBookingDetailsResult> RescheduleBookingAsync(
        RescheduleCustomerBookingCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerBookingValidators.ValidateAndThrow(command);
        EnsureEmployeesSelected(command.Services);
        var identity = await GetIdentityAsync(cancellationToken);
        var current = await ExecuteAsync(
            () => _appointmentService.GetAppointmentAsync(command.AppointmentId, cancellationToken));
        EnsureOwned(current, identity.CustomerId);
        EnsureCustomerMutable(current);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            identity.SalonId, current.BranchId, cancellationToken);
        EnsureModificationNotice(
            runtime,
            current.LocalAppointmentDate,
            current.LocalStartTime,
            runtime.CustomerBookingPolicy.RescheduleNoticeMinutes,
            "rescheduled");
        EnsureBookingAllowed(
            runtime, command.LocalAppointmentDate, command.LocalStartTime);
        EnsureStaffPolicy(runtime.CustomerBookingPolicy, command.Services);
        var options = await ExecuteAsync(
            () => _appointmentService.GetOptionsAsync(current.BranchId, cancellationToken));
        var result = await ExecuteAsync(() => _appointmentService.UpdateAppointmentAsync(
            new UpdateAppointmentCommand(
                current.Id,
                current.BranchId,
                identity.CustomerId,
                GuestName: null,
                GuestMobile: null,
                AppointmentSources.CustomerApp,
                command.LocalAppointmentDate,
                command.LocalStartTime,
                Notes: null,
                command.CustomerNotes,
                MapServices(command.Services, options.DefaultContributionMethod),
                command.VersionNumber),
            cancellationToken));
        EnsureOwned(result, identity.CustomerId);
        return MapDetails(result);
    }

    public async Task<CustomerBookingDetailsResult> CancelBookingAsync(
        CancelCustomerBookingCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerBookingValidators.ValidateAndThrow(command);
        var identity = await GetIdentityAsync(cancellationToken);
        var current = await ExecuteAsync(
            () => _appointmentService.GetAppointmentAsync(command.AppointmentId, cancellationToken));
        EnsureOwned(current, identity.CustomerId);
        EnsureCustomerMutable(current);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            identity.SalonId, current.BranchId, cancellationToken);
        EnsureModificationNotice(
            runtime,
            current.LocalAppointmentDate,
            current.LocalStartTime,
            runtime.CustomerBookingPolicy.CancellationNoticeMinutes,
            "cancelled");
        var result = await ExecuteAsync(() => _appointmentService.CancelAsync(
            new AppointmentLifecycleCommand(
                command.AppointmentId,
                command.VersionNumber,
                command.Reason.Trim()),
            cancellationToken));
        EnsureOwned(result, identity.CustomerId);
        return MapDetails(result);
    }

    private Task<CustomerAppIdentity> GetIdentityAsync(CancellationToken cancellationToken) =>
        _identityResolver.ResolveAsync(cancellationToken);

    private static IReadOnlyCollection<AppointmentServiceInput> MapServices(
        IReadOnlyCollection<CustomerBookingServiceSelection> services,
        string contributionMethod) =>
        services.Select(item => new AppointmentServiceInput(
            item.ServiceId,
            Notes: null,
            [new AppointmentServiceEmployeeInput(
                item.PreferredEmployeeId!.Value,
                IsPrimary: true,
                RoleCode: null,
                contributionMethod,
                ContributionValue:
                    CustomerBookingContributionResolver.ResolveSingleEmployeeValue(
                        contributionMethod))])).ToArray();

    private static CustomerBookingPolicyResult MapPolicy(CustomerBookingPolicyRuntime policy) =>
        new(
            policy.OnlineBookingEnabled,
            policy.StaffSelectionMode,
            policy.AllowAnyEmployee,
            policy.PaymentMode,
            policy.DepositType,
            policy.DepositValue,
            policy.ConfirmationMode,
            policy.MinimumNoticeMinutes,
            policy.MaximumAdvanceDays,
            policy.CancellationNoticeMinutes,
            policy.RescheduleNoticeMinutes,
            policy.CouponsEnabled,
            policy.LoyaltyEnabled);

    private static void EnsureBookingAllowed(
        AppointmentBranchRuntime runtime,
        DateOnly appointmentDate,
        TimeOnly? appointmentTime = null)
    {
        var policy = runtime.CustomerBookingPolicy;
        if (!policy.OnlineBookingEnabled)
            throw new CustomerBookingUnavailableException(
                "Online booking is disabled for this branch.");
        var maximumDate = runtime.TodayLocalDate.AddDays(policy.MaximumAdvanceDays);
        if (appointmentDate > maximumDate)
            throw Validation(
                "localAppointmentDate",
                $"Bookings can be made up to {policy.MaximumAdvanceDays} days in advance.");
        if (appointmentTime is not null)
        {
            var appointmentUtc = TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(
                    appointmentDate.ToDateTime(appointmentTime.Value),
                    DateTimeKind.Unspecified),
                runtime.TimeZone);
            if (appointmentUtc < DateTime.UtcNow.AddMinutes(policy.MinimumNoticeMinutes))
                throw Validation(
                    "localStartTime",
                    $"Bookings require at least {policy.MinimumNoticeMinutes} minutes notice.");
        }
    }

    private static void EnsureModificationNotice(
        AppointmentBranchRuntime runtime,
        DateOnly appointmentDate,
        TimeOnly appointmentTime,
        int noticeMinutes,
        string action)
    {
        var appointmentUtc = TimeZoneInfo.ConvertTimeToUtc(
            DateTime.SpecifyKind(
                appointmentDate.ToDateTime(appointmentTime),
                DateTimeKind.Unspecified),
            runtime.TimeZone);
        if (appointmentUtc < DateTime.UtcNow.AddMinutes(noticeMinutes))
            throw new CustomerBookingConflictException(
                $"This appointment cannot be {action} within {noticeMinutes} minutes of its start time.");
    }

    private static void EnsureStaffPolicy(
        CustomerBookingPolicyRuntime policy,
        IReadOnlyCollection<CustomerBookingServiceSelection> services)
    {
        if ((policy.StaffSelectionMode == "REQUIRED" || !policy.AllowAnyEmployee) &&
            services.Any(item => item.PreferredEmployeeId is null))
            throw Validation("services", "Select a specific employee for this booking.");
    }

    private static void EnsureEmployeesSelected(
        IReadOnlyCollection<CustomerBookingServiceSelection> services)
    {
        if (services.Any(item => item.PreferredEmployeeId is null))
            throw Validation(
                "services",
                "Select one of the server-provided slot combinations before booking.");
    }

    private static void EnsureOwned(AppointmentDetailsResult result, Guid customerId)
    {
        if (result.CustomerId != customerId)
            throw new CustomerBookingNotFoundException("Booking was not found.");
    }

    private static void EnsureCustomerMutable(AppointmentDetailsResult result)
    {
        if (result.Status is not (AppointmentStatuses.Booked or AppointmentStatuses.Confirmed))
            throw new CustomerBookingConflictException(
                "Only booked or confirmed appointments can be changed by the customer.");
    }

    private static CustomerBookingSummaryResult MapSummary(
        SalonAppointment item,
        bool hasReview) =>
        new(
            item.Id,
            item.AppointmentNumber,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.Status,
            item.LocalAppointmentDate,
            item.LocalStartTimeSnapshot,
            item.LocalEndTimeSnapshot,
            item.Services.Count(service => service.DeletedAtUtc == null),
            item.Services
                .Where(service => service.DeletedAtUtc == null)
                .Select(service => service.ServiceNameEnglishSnapshot)
                .ToArray(),
            item.Services
                .Where(service => service.DeletedAtUtc == null)
                .Sum(service => service.UnitPriceSnapshot * service.Quantity),
            item.Services
                .Where(service => service.DeletedAtUtc == null)
                .SelectMany(service => service.Employees)
                .Where(employee => employee.DeletedAtUtc == null)
                .Select(employee => employee.Employee.NameEnglish)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name)
                .ToArray(),
            item.VersionNumber,
            hasReview);

    private static CustomerBookingDetailsResult MapDetails(AppointmentDetailsResult item) => new(
        item.Id,
        item.AppointmentNumber,
        item.BranchId,
        item.BranchCode,
        item.BranchName,
        item.Status,
        item.LocalAppointmentDate,
        item.LocalStartTime,
        item.LocalEndTime,
        item.TimeZoneId,
        item.CustomerNotes,
        item.CancellationReason,
        item.Services.Select(service =>
        {
            var employee = service.Employees
                .OrderByDescending(value => value.IsPrimary)
                .First();
            return new CustomerBookingServiceResult(
                service.ServiceId,
                service.ServiceCode,
                service.ServiceNameEnglish,
                service.ServiceNameArabic,
                service.DurationMinutes,
                service.UnitPrice,
                employee.EmployeeId,
                employee.EmployeeNameEnglish,
                employee.EmployeeNameArabic);
        }).ToArray(),
        item.VersionNumber);

    private static CustomerBookingValidationException Validation(
        string field,
        string message) => new(new Dictionary<string, string[]>(
            StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private static async Task<T> ExecuteAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (AppointmentValidationException exception)
        {
            throw new CustomerBookingValidationException(exception.Errors);
        }
        catch (AppointmentNotFoundException exception)
        {
            throw new CustomerBookingNotFoundException(exception.Message);
        }
        catch (AppointmentConcurrencyException)
        {
            throw new CustomerBookingConcurrencyException();
        }
        catch (AppointmentConflictException exception)
        {
            throw new CustomerBookingConflictException(exception.Message);
        }
    }

}
