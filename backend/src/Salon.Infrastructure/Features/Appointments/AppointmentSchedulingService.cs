using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Appointments;

public sealed class AppointmentSchedulingService(
    SalonDbContext dbContext,
    AppointmentRuntimeResolver runtimeResolver
)
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<IReadOnlyCollection<AppointmentServiceOptionResult>> GetServiceOptionsAsync(
        long salonId,
        AppointmentBranchRuntime runtime,
        CancellationToken cancellationToken
    )
    {
        var services = await _dbContext
            .Services.AsNoTracking()
            .Where(item =>
                item.SalonId == salonId
                && item.IsActive
                && item.DeletedAtUtc == null
                && item.Category.IsActive
                && item.Category.DeletedAtUtc == null
                && item.BranchAvailability.Any(availability =>
                    availability.BranchId == runtime.BranchId
                    && availability.IsActive
                    && availability.DeletedAtUtc == null)
            )
            .OrderBy(item => item.NameEnglish)
            .Select(item => new ServiceProjection(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.DurationMinutes,
                item.Category.Id,
                item.Category.NameEnglish,
                item.Category.NameArabic,
                item.Price,
                item.BranchPriceOverrides.Where(overrideItem =>
                        overrideItem.BranchId == runtime.BranchId
                        && overrideItem.IsActive
                        && overrideItem.DeletedAtUtc == null
                        && overrideItem.EffectiveFrom <= runtime.TodayLocalDate
                        && (
                            !overrideItem.EffectiveTo.HasValue
                            || overrideItem.EffectiveTo.Value >= runtime.TodayLocalDate
                        )
                    )
                    .OrderByDescending(overrideItem => overrideItem.EffectiveFrom)
                    .ThenByDescending(overrideItem => overrideItem.CreatedAtUtc)
                    .Select(overrideItem => (decimal?)overrideItem.Price)
                    .FirstOrDefault()
            ))
            .ToListAsync(cancellationToken);

        return services
            .Select(item => new AppointmentServiceOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.DurationMinutes,
                item.OverridePrice ?? item.BasePrice,
                item.CategoryId,
                item.CategoryNameEnglish,
                item.CategoryNameArabic
            ))
            .ToArray();
    }

    public async Task<IReadOnlyCollection<AppointmentEmployeeOptionResult>> GetEmployeeOptionsAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken
    )
    {
        var employees = await _dbContext
            .Employees.AsNoTracking()
            .Where(item =>
                item.SalonId == salonId
                && item.IsActive
                && item.IsBookable
                && item.DeletedAtUtc == null
                && item.BranchAssignments.Any(assignment =>
                    assignment.BranchId == branchId
                    && assignment.IsActive
                    && assignment.DeletedAtUtc == null
                )
            )
            .OrderBy(item => item.NameEnglish)
            .Select(item => new AppointmentEmployeeOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.NameArabic,
                item.Skills.Where(skill =>
                        skill.IsActive
                        && skill.IsBookable
                        && skill.DeletedAtUtc == null
                        && skill.Service.IsActive
                        && skill.Service.DeletedAtUtc == null
                        && skill.Service.Category.IsActive
                        && skill.Service.Category.DeletedAtUtc == null
                        && skill.Service.BranchAvailability.Any(availability =>
                            availability.BranchId == branchId
                            && availability.IsActive
                            && availability.DeletedAtUtc == null)
                    )
                    .Select(skill => skill.ServiceId)
                    .ToArray()
            ))
            .ToListAsync(cancellationToken);

        return employees;
    }

    public async Task<AppointmentBuildPlan> BuildPlanAsync(
        AppointmentScope scope,
        AppointmentBranchRuntime runtime,
        long? customerId,
        string source,
        string? guestName,
        string? guestMobile,
        DateOnly localDate,
        TimeOnly localStartTime,
        IReadOnlyCollection<AppointmentServiceInput> requestedServices,
        long? excludedAppointmentId,
        CancellationToken cancellationToken
    )
    {
        var normalizedSource = source.Trim().ToUpperInvariant();
        if (normalizedSource == AppointmentSources.WalkIn && !runtime.AllowWalkIn)
        {
            throw new AppointmentConflictException(
                "Walk-in appointments are disabled for this branch."
            );
        }
        if (
            localStartTime.Second != 0
            || localStartTime.Millisecond != 0
            || (localStartTime.Hour * 60 + localStartTime.Minute) % runtime.SlotIntervalMinutes != 0
        )
        {
            throw Validation(
                "localStartTime",
                $"Appointment start time must align to the {runtime.SlotIntervalMinutes}-minute slot interval."
            );
        }

        var customer = customerId is long requestedCustomerId
            ? await _dbContext
                .Customers.AsNoTracking()
                .SingleOrDefaultAsync(
                    item =>
                        item.Id == requestedCustomerId
                        && item.SalonId == scope.SalonId
                        && item.IsActive
                        && item.DeletedAtUtc == null,
                    cancellationToken
                )
                ?? throw Validation(
                    "customerId",
                    "Select an active customer from the current salon."
                )
            : null;

        var normalizedGuestName = NormalizeOptional(guestName);
        var normalizedGuestMobile = AppointmentRuntimeResolver.NormalizeGuestPhone(
            runtime,
            guestMobile
        );

        var serviceIds = requestedServices.Select(item => item.ServiceId).Distinct().ToArray();
        var services = await _dbContext
            .Services.AsNoTracking()
            .Include(item => item.Category)
            .Include(item => item.BranchPriceOverrides)
            .Where(item =>
                serviceIds.Contains(item.Id)
                && item.SalonId == scope.SalonId
                && item.IsActive
                && item.DeletedAtUtc == null
                && item.Category.IsActive
                && item.Category.DeletedAtUtc == null
                && item.BranchAvailability.Any(availability =>
                    availability.BranchId == runtime.BranchId
                    && availability.IsActive
                    && availability.DeletedAtUtc == null)
            )
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (services.Count != serviceIds.Length)
        {
            throw Validation("services", "Select active services from the current salon.");
        }

        var employeeIds = requestedServices
            .SelectMany(item => item.Employees)
            .Select(item => item.EmployeeId)
            .Distinct()
            .ToArray();
        var employees = await _dbContext
            .Employees.AsNoTracking()
            .Include(item => item.BranchAssignments)
            .Include(item => item.Skills)
            .Where(item =>
                employeeIds.Contains(item.Id)
                && item.SalonId == scope.SalonId
                && item.DeletedAtUtc == null
            )
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (employees.Count != employeeIds.Length)
        {
            throw Validation("services", "One or more selected employees were not found.");
        }

        var activeShifts = await _dbContext
            .EmployeeShifts.AsNoTracking()
            .Where(item =>
                runtime.EmployeeShiftsEnabled &&
                employeeIds.Contains(item.EmployeeId)
                && item.SalonId == scope.SalonId
                && item.ShiftDate == localDate
                && item.IsActive
                && item.DeletedAtUtc == null
            )
            .ToListAsync(cancellationToken);
        var dayOfWeek = (int)localDate.DayOfWeek;
        var activeRules = await _dbContext
            .EmployeeAvailabilityRules.AsNoTracking()
            .Where(item =>
                runtime.EmployeeAvailabilityEnabled &&
                employeeIds.Contains(item.EmployeeId)
                && item.SalonId == scope.SalonId
                && item.DayOfWeek == dayOfWeek
                && item.EffectiveFrom <= localDate
                && (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= localDate)
                && item.IsActive
                && item.DeletedAtUtc == null
                && (!item.BranchId.HasValue || item.BranchId == runtime.BranchId)
            )
            .ToListAsync(cancellationToken);
        var approvedTimeOff = await AppointmentTimeOffPolicy.LoadApprovedAsync(
            _dbContext,
            scope.SalonId,
            employeeIds,
            runtime.BranchId,
            localDate,
            localDate,
            cancellationToken);

        var plannedLines = new List<AppointmentPlannedService>(requestedServices.Count);
        var localCursor = localDate.ToDateTime(localStartTime);
        var serviceIndex = 0;
        foreach (var requestedService in requestedServices)
        {
            var fieldPrefix = $"services[{serviceIndex}]";
            var service = services[requestedService.ServiceId];
            if (requestedService.Employees.Count > runtime.MaximumEmployeesPerService)
            {
                throw Validation(
                    $"{fieldPrefix}.employees",
                    $"This branch allows at most {runtime.MaximumEmployeesPerService} employees per service."
                );
            }

            var plannedEmployees = new List<AppointmentPlannedEmployee>(
                requestedService.Employees.Count
            );
            foreach (var requestedEmployee in requestedService.Employees)
            {
                var employee = employees[requestedEmployee.EmployeeId];
                var branchAssigned = employee.BranchAssignments.Any(item =>
                    item.BranchId == runtime.BranchId && item.IsActive && item.DeletedAtUtc == null
                );
                var skill = employee.Skills.SingleOrDefault(item =>
                    item.ServiceId == service.Id
                    && item.IsActive
                    && item.IsBookable
                    && item.DeletedAtUtc == null
                );
                if (!employee.IsActive || !employee.IsBookable || !branchAssigned || skill is null)
                {
                    throw Validation(
                        $"{fieldPrefix}.employees",
                        $"Employee '{employee.Code}' must be active, bookable, assigned to the branch and skilled for service '{service.Code}'."
                    );
                }

                plannedEmployees.Add(
                    new AppointmentPlannedEmployee(
                        employee,
                        requestedEmployee.IsPrimary,
                        NormalizeOptional(requestedEmployee.RoleCode),
                        requestedEmployee.ContributionMethod.Trim().ToUpperInvariant(),
                        requestedEmployee.ContributionValue,
                        skill
                    )
                );
            }

            var duration =
                plannedEmployees.Count == 1
                    ? plannedEmployees[0].Skill.CustomDurationMinutes ?? service.DurationMinutes
                    : service.DurationMinutes;
            var localLineStart = DateTime.SpecifyKind(localCursor, DateTimeKind.Unspecified);
            var localLineEnd = localLineStart.AddMinutes(duration);
            if (DateOnly.FromDateTime(localLineEnd) != localDate)
            {
                throw Validation(
                    "services",
                    "Phase 3 appointments cannot cross the branch-local calendar date."
                );
            }

            var lineStartTime = TimeOnly.FromDateTime(localLineStart);
            var lineEndTime = TimeOnly.FromDateTime(localLineEnd);
            foreach (var plannedEmployee in plannedEmployees)
            {
                EnsureWorkingWindow(
                    plannedEmployee.Employee,
                    runtime.EmployeeAvailabilityEnabled,
                    runtime.BranchId,
                    localDate,
                    lineStartTime,
                    lineEndTime,
                    activeShifts,
                    activeRules,
                    approvedTimeOff,
                    fieldPrefix
                );
            }

            var lineStartUtc = _runtimeResolver.ConvertLocalToUtc(
                runtime,
                localDate,
                lineStartTime,
                "localStartTime"
            );
            var lineEndUtc = _runtimeResolver.ConvertLocalToUtc(
                runtime,
                localDate,
                lineEndTime,
                "services"
            );
            var overridePrice = service
                .BranchPriceOverrides.Where(item =>
                    item.BranchId == runtime.BranchId
                    && item.IsActive
                    && item.DeletedAtUtc == null
                    && item.EffectiveFrom <= localDate
                    && (!item.EffectiveTo.HasValue || item.EffectiveTo.Value >= localDate)
                )
                .OrderByDescending(item => item.EffectiveFrom)
                .ThenByDescending(item => item.CreatedAtUtc)
                .Select(item => (decimal?)item.Price)
                .FirstOrDefault();
            var effectivePrice = overridePrice ?? service.Price;
            AppointmentRuntimeResolver.EnsureCurrencyPrecision(
                effectivePrice,
                runtime.CurrencyDecimalDigits,
                $"{fieldPrefix}.price"
            );

            plannedLines.Add(
                new AppointmentPlannedService(
                    service,
                    duration,
                    effectivePrice,
                    lineStartUtc,
                    lineEndUtc,
                    serviceIndex,
                    NormalizeOptional(requestedService.Notes),
                    plannedEmployees
                )
            );
            localCursor = localLineEnd;
            serviceIndex++;
        }

        await EnsureNoEmployeeConflictsAsync(
            scope.SalonId,
            plannedLines,
            excludedAppointmentId,
            cancellationToken
        );

        return new AppointmentBuildPlan(
            customer,
            normalizedGuestName,
            normalizedGuestMobile,
            normalizedSource,
            localDate,
            localStartTime,
            TimeOnly.FromDateTime(localCursor),
            plannedLines[0].LineStartAtUtc,
            plannedLines[^1].LineEndAtUtc,
            plannedLines
        );
    }

    private static void EnsureWorkingWindow(
        EmployeeProfile employee,
        bool availabilityEnabled,
        long branchId,
        DateOnly localDate,
        TimeOnly startTime,
        TimeOnly endTime,
        IReadOnlyCollection<EmployeeShift> shifts,
        IReadOnlyCollection<EmployeeAvailabilityRule> rules,
        IReadOnlyCollection<EmployeeTimeOff> approvedTimeOff,
        string fieldPrefix
    )
    {
        if (AppointmentTimeOffPolicy.Blocks(
                employee.Id,
                branchId,
                localDate,
                startTime,
                endTime,
                approvedTimeOff))
        {
            throw Validation(
                $"{fieldPrefix}.employees",
                $"Employee '{employee.Code}' has approved time off during this service time."
            );
        }

        var employeeShifts = shifts.Where(item => item.EmployeeId == employee.Id).ToArray();
        if (employeeShifts.Length > 0)
        {
            var covered = employeeShifts.Any(item =>
                item.BranchId == branchId && item.StartTime <= startTime && item.EndTime >= endTime
            );
            if (!covered)
            {
                throw Validation(
                    $"{fieldPrefix}.employees",
                    $"Employee '{employee.Code}' does not have a dated shift covering this service time at the selected branch."
                );
            }
            return;
        }

        if (!availabilityEnabled) return;

        var employeeRules = rules.Where(item => item.EmployeeId == employee.Id).ToArray();
        var available = employeeRules.Any(item =>
            item.IsAvailable && item.StartTime <= startTime && item.EndTime >= endTime
        );
        var blocked = employeeRules.Any(item =>
            !item.IsAvailable && item.StartTime < endTime && item.EndTime > startTime
        );
        if (!available || blocked)
        {
            throw Validation(
                $"{fieldPrefix}.employees",
                $"Employee '{employee.Code}' is not available for the complete service time."
            );
        }
    }

    private async Task EnsureNoEmployeeConflictsAsync(
        long salonId,
        IReadOnlyCollection<AppointmentPlannedService> lines,
        long? excludedAppointmentId,
        CancellationToken cancellationToken
    )
    {
        var employeeIds = lines
            .SelectMany(line => line.Employees)
            .Select(item => item.Employee.Id)
            .Distinct()
            .ToArray();
        var rangeStart = lines.Min(item => item.LineStartAtUtc);
        var rangeEnd = lines.Max(item => item.LineEndAtUtc);
        var reservations = await _dbContext
            .AppointmentServiceEmployees.AsNoTracking()
            .Where(item =>
                item.SalonId == salonId
                && employeeIds.Contains(item.EmployeeId)
                && item.DeletedAtUtc == null
                && item.AppointmentService.DeletedAtUtc == null
                && item.AppointmentService.Appointment.DeletedAtUtc == null
                && item.AppointmentService.Appointment.Status != AppointmentStatuses.Cancelled
                && item.AppointmentService.Appointment.Status != AppointmentStatuses.NoShow
                && (
                    !excludedAppointmentId.HasValue
                    || item.AppointmentService.AppointmentId != excludedAppointmentId.Value
                )
                && item.AssignedStartAtUtc < rangeEnd
                && item.AssignedEndAtUtc > rangeStart
            )
            .Select(item => new ExistingReservation(
                item.EmployeeId,
                item.AssignedStartAtUtc,
                item.AssignedEndAtUtc,
                item.AppointmentService.Appointment.AppointmentNumber
            ))
            .ToListAsync(cancellationToken);

        foreach (var line in lines)
        {
            foreach (var employee in line.Employees)
            {
                var conflict = reservations.FirstOrDefault(item =>
                    item.EmployeeId == employee.Employee.Id
                    && line.LineStartAtUtc < item.EndAtUtc
                    && line.LineEndAtUtc > item.StartAtUtc
                );
                if (conflict is not null)
                {
                    throw new AppointmentConflictException(
                        $"Employee '{employee.Employee.Code}' is already assigned to appointment '{conflict.AppointmentNumber}' during this time."
                    );
                }
            }
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static AppointmentValidationException Validation(string field, string message) =>
        new(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [field] = [message],
            }
        );

    private sealed record ServiceProjection(
        long Id,
        string Code,
        string NameEnglish,
        string NameArabic,
        int DurationMinutes,
        long CategoryId,
        string CategoryNameEnglish,
        string CategoryNameArabic,
        decimal BasePrice,
        decimal? OverridePrice
    );

    private sealed record ExistingReservation(
        long EmployeeId,
        DateTime StartAtUtc,
        DateTime EndAtUtc,
        string AppointmentNumber
    );
}

public sealed record AppointmentBuildPlan(
    Customer? Customer,
    string? GuestName,
    string? GuestMobileNormalized,
    string Source,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    IReadOnlyCollection<AppointmentPlannedService> Services
);

public sealed record AppointmentPlannedService(
    SalonService Service,
    int DurationMinutes,
    decimal UnitPrice,
    DateTime LineStartAtUtc,
    DateTime LineEndAtUtc,
    int DisplayOrder,
    string? Notes,
    IReadOnlyCollection<AppointmentPlannedEmployee> Employees
);

public sealed record AppointmentPlannedEmployee(
    EmployeeProfile Employee,
    bool IsPrimary,
    string? RoleCode,
    string ContributionMethod,
    decimal? ContributionValue,
    EmployeeSkill Skill
);
