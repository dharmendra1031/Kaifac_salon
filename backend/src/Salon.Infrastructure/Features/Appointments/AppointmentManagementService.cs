using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Appointments;

public sealed class AppointmentManagementService(
    SalonDbContext dbContext,
    AppointmentAccessService accessService,
    AppointmentRuntimeResolver runtimeResolver,
    AppointmentSchedulingService schedulingService)
    : IAppointmentManagementService
{
    private const string AppointmentDocumentType = "APPOINTMENT";
    private const string IdempotencyScopePrefix = "APPOINTMENT_CREATE";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly AppointmentAccessService _accessService = accessService;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly AppointmentSchedulingService _schedulingService = schedulingService;

    public async Task<AppointmentOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        AppointmentAccessService.EnsureReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            branchId,
            cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new AppointmentBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                access.ManageableBranchIds.Contains(item.Id) &&
                access.AssignableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        var services = await _schedulingService.GetServiceOptionsAsync(
            scope.SalonId,
            runtime,
            cancellationToken);
        var employees = await _schedulingService.GetEmployeeOptionsAsync(
            scope.SalonId,
            branchId,
            cancellationToken);

        return new AppointmentOptionsResult(
            runtime.TodayLocalDate,
            runtime.TimeZoneId,
            runtime.SlotIntervalMinutes,
            runtime.AllowWalkIn,
            runtime.MaximumEmployeesPerService,
            runtime.DefaultContributionMethod,
            branches,
            services,
            employees);
    }

    public async Task<AppointmentPageResult> GetAppointmentsAsync(
        AppointmentListQuery query,
        CancellationToken cancellationToken = default)
    {
        AppointmentManagementValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId is Guid branchId)
        {
            AppointmentAccessService.EnsureReadable(access, branchId);
        }

        var normalizedStatus = NormalizeCode(query.Status);
        var normalizedSource = NormalizeCode(query.Source);
        var normalizedSearch = NormalizeOptional(query.Search);
        var appointments = AppointmentQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.BranchId) &&
                item.LocalAppointmentDate >= query.From &&
                item.LocalAppointmentDate <= query.To);

        if (query.BranchId is Guid requestedBranchId)
        {
            appointments = appointments.Where(item => item.BranchId == requestedBranchId);
        }
        if (normalizedStatus is not null)
        {
            appointments = appointments.Where(item => item.Status == normalizedStatus);
        }
        if (query.EmployeeId is Guid employeeId)
        {
            appointments = appointments.Where(item => item.Services.Any(service =>
                service.DeletedAtUtc == null &&
                service.Employees.Any(employee =>
                    employee.EmployeeId == employeeId &&
                    employee.DeletedAtUtc == null)));
        }
        if (query.CustomerId is Guid customerId)
        {
            appointments = appointments.Where(item => item.CustomerId == customerId);
        }
        if (normalizedSource is not null)
        {
            appointments = appointments.Where(item => item.Source == normalizedSource);
        }
        if (normalizedSearch is not null)
        {
            appointments = appointments.Where(item =>
                item.AppointmentNumber.Contains(normalizedSearch) ||
                (item.GuestName != null && item.GuestName.Contains(normalizedSearch)) ||
                (item.GuestMobileNormalized != null && item.GuestMobileNormalized.Contains(normalizedSearch)) ||
                (item.Customer != null &&
                 (item.Customer.Code.Contains(normalizedSearch) ||
                  item.Customer.FullName.Contains(normalizedSearch) ||
                  item.Customer.MobileNormalized.Contains(normalizedSearch))));
        }

        var totalCount = await appointments.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        var items = await appointments
            .OrderBy(item => item.LocalAppointmentDate)
            .ThenBy(item => item.LocalStartTimeSnapshot)
            .ThenBy(item => item.AppointmentNumber)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new AppointmentPageResult(
            items.Select(MapSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<AppointmentDetailsResult> GetAppointmentAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var appointment = await GetAppointmentEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        AppointmentAccessService.EnsureReadable(access, appointment.BranchId);
        return MapDetails(appointment);
    }

    public Task<AppointmentDetailsResult> CreateAppointmentAsync(
        CreateAppointmentCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            AppointmentManagementValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            AppointmentAccessService.EnsureManageable(
                access,
                command.BranchId,
                employeeAssignmentsChange: true);
            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);

            var idempotencyKey = NormalizeIdempotencyKey(command.IdempotencyKey);
            var requestHash = ComputeRequestHash(command);
            var idempotency = await ResolveIdempotencyAsync(
                scope.SalonId,
                idempotencyKey,
                requestHash,
                token);
            if (idempotency.ReplayedResult is not null)
            {
                return idempotency.ReplayedResult;
            }

            var plan = await _schedulingService.BuildPlanAsync(
                scope,
                runtime,
                command.CustomerId,
                command.Source,
                command.GuestName,
                command.GuestMobile,
                command.LocalAppointmentDate,
                command.LocalStartTime,
                command.Services,
                excludedAppointmentId: null,
                token);
            var initialStatus = plan.Source == AppointmentSources.WalkIn
                ? AppointmentStatuses.CheckedIn
                : plan.Source == AppointmentSources.CustomerApp &&
                  runtime.CustomerBookingPolicy.ConfirmationMode == "AUTOMATIC"
                    ? AppointmentStatuses.Confirmed
                    : AppointmentStatuses.Booked;
            var now = DateTime.UtcNow;
            var appointment = new SalonAppointment
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                AppointmentNumber = await AllocateAppointmentNumberAsync(
                    scope,
                    runtime,
                    token),
                CustomerId = plan.Customer?.Id,
                GuestName = plan.GuestName,
                GuestMobileNormalized = plan.GuestMobileNormalized,
                Source = plan.Source,
                Status = initialStatus,
                LocalAppointmentDate = plan.LocalDate,
                StartAtUtc = plan.StartAtUtc,
                EndAtUtc = plan.EndAtUtc,
                TimeZoneIdSnapshot = runtime.TimeZoneId,
                LocalStartTimeSnapshot = plan.LocalStartTime,
                LocalEndTimeSnapshot = plan.LocalEndTime,
                Notes = NormalizeOptional(command.Notes),
                CustomerNotesSnapshot = NormalizeOptional(command.CustomerNotes),
                CheckedInAtUtc = initialStatus == AppointmentStatuses.CheckedIn ? now : null,
                CreatedByUserId = scope.UserId
            };
            AddPlannedServices(appointment, plan, scope.UserId);
            appointment.StatusHistory.Add(new AppointmentStatusHistory
            {
                SalonId = scope.SalonId,
                AppointmentId = appointment.Id,
                FromStatus = null,
                ToStatus = initialStatus,
                ChangedAtUtc = now,
                ChangedByUserId = scope.UserId,
                BranchIdSnapshot = runtime.BranchId
            });

            _dbContext.Appointments.Add(appointment);
            AddAudit(
                scope,
                runtime.BranchId,
                "APPOINTMENT_CREATED",
                appointment,
                new
                {
                    appointment.AppointmentNumber,
                    appointment.Source,
                    appointment.Status,
                    appointment.CustomerId,
                    appointment.LocalAppointmentDate,
                    appointment.LocalStartTimeSnapshot,
                    ServiceIds = plan.Services.Select(item => item.Service.Id),
                    EmployeeIds = plan.Services
                        .SelectMany(item => item.Employees)
                        .Select(item => item.Employee.Id)
                        .Distinct()
                });
            AddOutbox("AppointmentCreated", appointment);

            if (idempotency.Record is not null)
            {
                _dbContext.IdempotencyRecords.Add(idempotency.Record);
            }

            await SaveWithWriteHandlingAsync(
                "An appointment number, idempotency key or appointment relation already exists.",
                token);
            var result = await ReloadDetailsAsync(scope.SalonId, appointment.Id, token);

            if (idempotency.Record is not null)
            {
                idempotency.Record.ResponseStatusCode = StatusCodes.Status201Created;
                idempotency.Record.ResponseBodyJson = JsonSerializer.Serialize(result, JsonOptions);
                await SaveWithConcurrencyHandlingAsync(token);
            }

            return result;
        }, cancellationToken);

    public Task<AppointmentDetailsResult> UpdateAppointmentAsync(
        UpdateAppointmentCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
        {
            AppointmentManagementValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var appointment = await GetAppointmentEntityAsync(
                scope.SalonId,
                command.Id,
                asTracking: true,
                token);
            AppointmentAccessService.EnsureManageable(
                access,
                appointment.BranchId,
                employeeAssignmentsChange: true);
            AppointmentAccessService.EnsureManageable(
                access,
                command.BranchId,
                employeeAssignmentsChange: true);
            EnsureVersion(appointment.VersionNumber, command.VersionNumber);
            EnsureSchedulingMutable(appointment);

            var normalizedSource = command.Source.Trim().ToUpperInvariant();
            if (!string.Equals(appointment.Source, normalizedSource, StringComparison.Ordinal))
            {
                throw new AppointmentConflictException(
                    "Appointment source cannot be changed after creation.");
            }
            if (appointment.Status is AppointmentStatuses.CheckedIn or AppointmentStatuses.InService &&
                appointment.BranchId != command.BranchId)
            {
                throw new AppointmentConflictException(
                    "Appointment branch cannot be changed after check-in.");
            }

            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
            var plan = await _schedulingService.BuildPlanAsync(
                scope,
                runtime,
                command.CustomerId,
                command.Source,
                command.GuestName,
                command.GuestMobile,
                command.LocalAppointmentDate,
                command.LocalStartTime,
                command.Services,
                appointment.Id,
                token);
            var wasRescheduled = appointment.BranchId != command.BranchId ||
                                 appointment.StartAtUtc != plan.StartAtUtc ||
                                 appointment.EndAtUtc != plan.EndAtUtc;

            SetOriginalVersion(appointment, command.VersionNumber);
            SoftDeleteCurrentServices(appointment, scope.UserId);
            appointment.BranchId = runtime.BranchId;
            appointment.CustomerId = plan.Customer?.Id;
            appointment.GuestName = plan.GuestName;
            appointment.GuestMobileNormalized = plan.GuestMobileNormalized;
            appointment.LocalAppointmentDate = plan.LocalDate;
            appointment.StartAtUtc = plan.StartAtUtc;
            appointment.EndAtUtc = plan.EndAtUtc;
            appointment.TimeZoneIdSnapshot = runtime.TimeZoneId;
            appointment.LocalStartTimeSnapshot = plan.LocalStartTime;
            appointment.LocalEndTimeSnapshot = plan.LocalEndTime;
            appointment.Notes = NormalizeOptional(command.Notes);
            appointment.CustomerNotesSnapshot = NormalizeOptional(command.CustomerNotes);
            appointment.UpdatedByUserId = scope.UserId;
            AddPlannedServices(appointment, plan, scope.UserId);

            AddAudit(
                scope,
                runtime.BranchId,
                wasRescheduled ? "APPOINTMENT_RESCHEDULED" : "APPOINTMENT_UPDATED",
                appointment,
                new
                {
                    appointment.AppointmentNumber,
                    appointment.LocalAppointmentDate,
                    appointment.LocalStartTimeSnapshot,
                    appointment.LocalEndTimeSnapshot,
                    ServiceIds = plan.Services.Select(item => item.Service.Id),
                    EmployeeIds = plan.Services
                        .SelectMany(item => item.Employees)
                        .Select(item => item.Employee.Id)
                        .Distinct()
                });
            if (wasRescheduled)
            {
                AddOutbox("AppointmentRescheduled", appointment);
            }

            await SaveWithWriteHandlingAsync(
                "The updated appointment conflicts with another appointment relation.",
                token);
            return await ReloadDetailsAsync(scope.SalonId, appointment.Id, token);
        }, cancellationToken);

    public Task<AppointmentDetailsResult> ConfirmAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.Confirmed,
            AppointmentLifecyclePermission.Manage,
            requireReason: false,
            cancellationToken);

    public Task<AppointmentDetailsResult> CheckInAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.CheckedIn,
            AppointmentLifecyclePermission.Manage,
            requireReason: false,
            cancellationToken);

    public Task<AppointmentDetailsResult> StartAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.InService,
            AppointmentLifecyclePermission.Manage,
            requireReason: false,
            cancellationToken);

    public Task<AppointmentDetailsResult> CompleteAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.Completed,
            AppointmentLifecyclePermission.Complete,
            requireReason: false,
            cancellationToken);

    public Task<AppointmentDetailsResult> CancelAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.Cancelled,
            AppointmentLifecyclePermission.Cancel,
            requireReason: true,
            cancellationToken);

    public Task<AppointmentDetailsResult> MarkNoShowAsync(
        AppointmentLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(
            command,
            AppointmentStatuses.NoShow,
            AppointmentLifecyclePermission.Cancel,
            requireReason: false,
            cancellationToken);

    private Task<AppointmentDetailsResult> ChangeStatusAsync(
        AppointmentLifecycleCommand command,
        string targetStatus,
        AppointmentLifecyclePermission requiredPermission,
        bool requireReason,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            AppointmentManagementValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var appointment = await GetAppointmentEntityAsync(
                scope.SalonId,
                command.Id,
                asTracking: true,
                token);
            EnsureLifecycleAccess(access, appointment.BranchId, requiredPermission);
            EnsureVersion(appointment.VersionNumber, command.VersionNumber);
            if (!AppointmentLifecycle.CanTransition(appointment.Status, targetStatus))
            {
                throw new AppointmentConflictException(
                    $"Appointment cannot transition from {appointment.Status} to {targetStatus}.");
            }

            var reason = NormalizeOptional(command.Reason);
            if (requireReason && reason is null)
            {
                throw new AppointmentValidationException(
                    new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["reason"] = ["A cancellation reason is required."]
                    });
            }

            var previousStatus = appointment.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(appointment, command.VersionNumber);
            appointment.Status = targetStatus;
            appointment.UpdatedByUserId = scope.UserId;
            ApplyLifecycleState(appointment, targetStatus, reason, now);
            var statusHistory = new AppointmentStatusHistory
            {
                SalonId = scope.SalonId,
                AppointmentId = appointment.Id,
                FromStatus = previousStatus,
                ToStatus = targetStatus,
                Reason = reason,
                ChangedAtUtc = now,
                ChangedByUserId = scope.UserId,
                BranchIdSnapshot = appointment.BranchId
            };
            appointment.StatusHistory.Add(statusHistory);
            _dbContext.AppointmentStatusHistory.Add(statusHistory);

            var auditAction = targetStatus switch
            {
                AppointmentStatuses.Confirmed => "APPOINTMENT_CONFIRMED",
                AppointmentStatuses.CheckedIn => "APPOINTMENT_CHECKED_IN",
                AppointmentStatuses.InService => "APPOINTMENT_STARTED",
                AppointmentStatuses.Completed => "APPOINTMENT_COMPLETED",
                AppointmentStatuses.Cancelled => "APPOINTMENT_CANCELLED",
                AppointmentStatuses.NoShow => "APPOINTMENT_NO_SHOW",
                _ => "APPOINTMENT_STATUS_CHANGED"
            };
            AddAudit(
                scope,
                appointment.BranchId,
                auditAction,
                appointment,
                new
                {
                    appointment.AppointmentNumber,
                    PreviousStatus = previousStatus,
                    NewStatus = targetStatus,
                    Reason = reason
                });

            var outboxType = targetStatus switch
            {
                AppointmentStatuses.Confirmed => "AppointmentConfirmed",
                AppointmentStatuses.Completed => "AppointmentCompleted",
                AppointmentStatuses.Cancelled => "AppointmentCancelled",
                _ => null
            };
            if (outboxType is not null)
            {
                AddOutbox(outboxType, appointment);
            }

            await SaveWithConcurrencyHandlingAsync(token);
            return await ReloadDetailsAsync(scope.SalonId, appointment.Id, token);
        }, cancellationToken);

    private static void EnsureLifecycleAccess(
        AppointmentAccessSnapshot access,
        Guid branchId,
        AppointmentLifecyclePermission permission)
    {
        switch (permission)
        {
            case AppointmentLifecyclePermission.Manage:
                AppointmentAccessService.EnsureManageable(
                    access,
                    branchId,
                    employeeAssignmentsChange: false);
                break;
            case AppointmentLifecyclePermission.Complete:
                AppointmentAccessService.EnsureCompletable(access, branchId);
                break;
            case AppointmentLifecyclePermission.Cancel:
                AppointmentAccessService.EnsureCancellable(access, branchId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(permission));
        }
    }

    private static void ApplyLifecycleState(
        SalonAppointment appointment,
        string targetStatus,
        string? reason,
        DateTime now)
    {
        var activeServices = appointment.Services
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ToArray();

        switch (targetStatus)
        {
            case AppointmentStatuses.CheckedIn:
                appointment.CheckedInAtUtc ??= now;
                break;
            case AppointmentStatuses.InService:
                appointment.StartedAtUtc ??= now;
                var firstPending = activeServices.FirstOrDefault(item =>
                    item.Status == AppointmentServiceStatuses.Pending);
                if (firstPending is not null)
                {
                    firstPending.Status = AppointmentServiceStatuses.InService;
                    firstPending.UpdatedByUserId = appointment.UpdatedByUserId;
                }
                break;
            case AppointmentStatuses.Completed:
                appointment.CompletedAtUtc = now;
                foreach (var service in activeServices.Where(item =>
                             item.Status != AppointmentServiceStatuses.Cancelled))
                {
                    service.Status = AppointmentServiceStatuses.Completed;
                    service.UpdatedByUserId = appointment.UpdatedByUserId;
                }
                break;
            case AppointmentStatuses.Cancelled:
                appointment.CancelledAtUtc = now;
                appointment.CancellationReason = reason;
                foreach (var service in activeServices.Where(item =>
                             item.Status != AppointmentServiceStatuses.Completed))
                {
                    service.Status = AppointmentServiceStatuses.Cancelled;
                    service.UpdatedByUserId = appointment.UpdatedByUserId;
                }
                break;
            case AppointmentStatuses.NoShow:
                appointment.NoShowReason = reason;
                foreach (var service in activeServices.Where(item =>
                             item.Status != AppointmentServiceStatuses.Completed))
                {
                    service.Status = AppointmentServiceStatuses.Cancelled;
                    service.UpdatedByUserId = appointment.UpdatedByUserId;
                }
                break;
        }
    }

    private async Task<IdempotencyResolution> ResolveIdempotencyAsync(
        Guid salonId,
        string? key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        if (key is null)
        {
            return new IdempotencyResolution(null, null);
        }

        var scope = $"{IdempotencyScopePrefix}:{salonId:N}";
        var existing = await _dbContext.IdempotencyRecords
            .SingleOrDefaultAsync(item =>
                item.Scope == scope &&
                item.IdempotencyKey == key,
                cancellationToken);
        if (existing is not null)
        {
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                throw new AppointmentConflictException(
                    "The idempotency key was already used with a different appointment request.");
            }
            if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
            {
                throw new AppointmentConflictException(
                    "The appointment request with this idempotency key is still being processed.");
            }

            try
            {
                var result = JsonSerializer.Deserialize<AppointmentDetailsResult>(
                    existing.ResponseBodyJson,
                    JsonOptions)
                    ?? throw new JsonException("Stored response was empty.");
                return new IdempotencyResolution(null, result);
            }
            catch (JsonException exception)
            {
                throw new AppointmentConflictException(
                    $"The stored appointment idempotency response is invalid: {exception.Message}");
            }
        }

        return new IdempotencyResolution(
            new IdempotencyRecord
            {
                Scope = scope,
                IdempotencyKey = key,
                RequestHash = requestHash,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            },
            null);
    }

    private async Task<string> AllocateAppointmentNumberAsync(
        AppointmentScope scope,
        AppointmentBranchRuntime runtime,
        CancellationToken cancellationToken)
    {
        var sequence = await _dbContext.DocumentSequences
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                item.ScopeType == "BRANCH" &&
                item.ScopeId == runtime.BranchId &&
                item.DocumentType == AppointmentDocumentType,
                cancellationToken)
            ?? throw new AppointmentConflictException(
                "Appointment document sequence is missing for this branch.");
        if (sequence.CurrentValue == long.MaxValue)
        {
            throw new AppointmentConflictException(
                "Appointment document sequence has reached its maximum value.");
        }

        sequence.CurrentValue += 1;
        sequence.UpdatedByUserId = scope.UserId;
        var prefix = sequence.Prefix.Trim().ToUpperInvariant();
        if (prefix.Length > 20)
        {
            prefix = prefix[..20];
        }
        var branchCode = runtime.BranchCode.Trim().ToUpperInvariant();
        if (branchCode.Length > 8)
        {
            branchCode = branchCode[..8];
        }
        return $"{prefix}-{branchCode}-{sequence.CurrentValue:D8}";
    }

    private static void AddPlannedServices(
        SalonAppointment appointment,
        AppointmentBuildPlan plan,
        Guid userId)
    {
        foreach (var plannedService in plan.Services)
        {
            var service = new AppointmentService
            {
                SalonId = appointment.SalonId,
                AppointmentId = appointment.Id,
                ServiceId = plannedService.Service.Id,
                ServiceCodeSnapshot = plannedService.Service.Code,
                ServiceNameEnglishSnapshot = plannedService.Service.NameEnglish,
                ServiceNameArabicSnapshot = plannedService.Service.NameArabic,
                DurationMinutesSnapshot = plannedService.DurationMinutes,
                UnitPriceSnapshot = plannedService.UnitPrice,
                Quantity = 1,
                LineStartAtUtc = plannedService.LineStartAtUtc,
                LineEndAtUtc = plannedService.LineEndAtUtc,
                Status = AppointmentServiceStatuses.Pending,
                DisplayOrder = plannedService.DisplayOrder,
                Notes = plannedService.Notes,
                CreatedByUserId = userId
            };
            foreach (var plannedEmployee in plannedService.Employees)
            {
                service.Employees.Add(new AppointmentServiceEmployee
                {
                    SalonId = appointment.SalonId,
                    AppointmentServiceId = service.Id,
                    EmployeeId = plannedEmployee.Employee.Id,
                    IsPrimary = plannedEmployee.IsPrimary,
                    RoleCode = plannedEmployee.RoleCode,
                    ContributionMethod = plannedEmployee.ContributionMethod,
                    ContributionValue = plannedEmployee.ContributionValue,
                    AssignedStartAtUtc = plannedService.LineStartAtUtc,
                    AssignedEndAtUtc = plannedService.LineEndAtUtc,
                    CreatedByUserId = userId
                });
            }
            appointment.Services.Add(service);
        }
    }

    private static void SoftDeleteCurrentServices(
        SalonAppointment appointment,
        Guid userId)
    {
        var now = DateTime.UtcNow;
        foreach (var service in appointment.Services.Where(item => item.DeletedAtUtc == null))
        {
            foreach (var employee in service.Employees.Where(item => item.DeletedAtUtc == null))
            {
                employee.DeletedAtUtc = now;
                employee.UpdatedByUserId = userId;
            }
            service.DeletedAtUtc = now;
            service.UpdatedByUserId = userId;
        }
    }

    private static void EnsureSchedulingMutable(SalonAppointment appointment)
    {
        if (AppointmentStatuses.IsTerminal(appointment.Status))
        {
            throw new AppointmentConflictException(
                "Completed, cancelled and no-show appointments cannot be edited or rescheduled.");
        }
        if (appointment.Status == AppointmentStatuses.InService)
        {
            throw new AppointmentConflictException(
                "An appointment already in service cannot be edited or rescheduled.");
        }
    }

    private IQueryable<SalonAppointment> AppointmentQuery(bool asTracking)
    {
        IQueryable<SalonAppointment> query = _dbContext.Appointments
            .Include(item => item.Branch)
            .Include(item => item.Customer)
            .Include(item => item.Services)
                .ThenInclude(item => item.Service)
            .Include(item => item.Services)
                .ThenInclude(item => item.Employees)
                    .ThenInclude(item => item.Employee)
            .Include(item => item.StatusHistory);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<SalonAppointment> GetAppointmentEntityAsync(
        Guid salonId,
        Guid appointmentId,
        bool asTracking,
        CancellationToken cancellationToken) =>
        await AppointmentQuery(asTracking)
            .SingleOrDefaultAsync(item =>
                item.Id == appointmentId &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new AppointmentNotFoundException("Appointment was not found.");

    private async Task<AppointmentDetailsResult> ReloadDetailsAsync(
        Guid salonId,
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var appointment = await GetAppointmentEntityAsync(
            salonId,
            appointmentId,
            asTracking: false,
            cancellationToken);
        return MapDetails(appointment);
    }

    private static AppointmentSummaryResult MapSummary(SalonAppointment appointment)
    {
        var services = appointment.Services
            .Where(item => item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ToArray();
        return new AppointmentSummaryResult(
            appointment.Id,
            appointment.AppointmentNumber,
            appointment.BranchId,
            appointment.Branch.Code,
            appointment.Branch.Name,
            appointment.CustomerId,
            CustomerDisplayName(appointment),
            appointment.Customer?.MobileNormalized ?? appointment.GuestMobileNormalized,
            appointment.Source,
            appointment.Status,
            appointment.LocalAppointmentDate,
            appointment.LocalStartTimeSnapshot,
            appointment.LocalEndTimeSnapshot,
            appointment.StartAtUtc,
            appointment.EndAtUtc,
            services.Length,
            services
                .SelectMany(item => item.Employees)
                .Where(item => item.DeletedAtUtc == null)
                .Select(item => item.Employee.NameEnglish)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item)
                .ToArray(),
            appointment.VersionNumber);
    }

    private static AppointmentDetailsResult MapDetails(SalonAppointment appointment) =>
        new(
            appointment.Id,
            appointment.AppointmentNumber,
            appointment.BranchId,
            appointment.Branch.Code,
            appointment.Branch.Name,
            appointment.CustomerId,
            appointment.Customer?.Code,
            CustomerDisplayName(appointment),
            appointment.Customer?.MobileNormalized ?? appointment.GuestMobileNormalized,
            appointment.GuestName,
            appointment.GuestMobileNormalized,
            appointment.Source,
            appointment.Status,
            appointment.LocalAppointmentDate,
            appointment.LocalStartTimeSnapshot,
            appointment.LocalEndTimeSnapshot,
            appointment.TimeZoneIdSnapshot,
            appointment.StartAtUtc,
            appointment.EndAtUtc,
            appointment.Notes,
            appointment.CustomerNotesSnapshot,
            appointment.CancellationReason,
            appointment.NoShowReason,
            appointment.CheckedInAtUtc,
            appointment.StartedAtUtc,
            appointment.CompletedAtUtc,
            appointment.CancelledAtUtc,
            appointment.Services
                .Where(item => item.DeletedAtUtc == null)
                .OrderBy(item => item.DisplayOrder)
                .Select(MapService)
                .ToArray(),
            appointment.StatusHistory
                .OrderBy(item => item.ChangedAtUtc)
                .ThenBy(item => item.CreatedAtUtc)
                .Select(item => new AppointmentStatusHistoryResult(
                    item.Id,
                    item.FromStatus,
                    item.ToStatus,
                    item.Reason,
                    item.ChangedAtUtc,
                    item.ChangedByUserId,
                    item.BranchIdSnapshot,
                    item.MetadataJson))
                .ToArray(),
            appointment.VersionNumber);

    private static AppointmentServiceResult MapService(AppointmentService item) =>
        new(
            item.Id,
            item.ServiceId,
            item.ServiceCodeSnapshot,
            item.ServiceNameEnglishSnapshot,
            item.ServiceNameArabicSnapshot,
            item.DurationMinutesSnapshot,
            item.UnitPriceSnapshot,
            item.Quantity,
            item.LineStartAtUtc,
            item.LineEndAtUtc,
            item.Status,
            item.DisplayOrder,
            item.Notes,
            item.Employees
                .Where(employee => employee.DeletedAtUtc == null)
                .OrderByDescending(employee => employee.IsPrimary)
                .ThenBy(employee => employee.Employee.NameEnglish)
                .Select(employee => new AppointmentServiceEmployeeResult(
                    employee.Id,
                    employee.EmployeeId,
                    employee.Employee.Code,
                    employee.Employee.NameEnglish,
                    employee.Employee.NameArabic,
                    employee.IsPrimary,
                    employee.RoleCode,
                    employee.ContributionMethod,
                    employee.ContributionValue,
                    employee.AssignedStartAtUtc,
                    employee.AssignedEndAtUtc,
                    employee.VersionNumber))
                .ToArray(),
            item.VersionNumber);

    private static string CustomerDisplayName(SalonAppointment appointment) =>
        appointment.Customer?.FullName ?? appointment.GuestName ?? "Walk-in guest";

    private static string ComputeRequestHash(CreateAppointmentCommand command)
    {
        var payload = JsonSerializer.Serialize(new
        {
            command.BranchId,
            command.CustomerId,
            GuestName = NormalizeOptional(command.GuestName),
            GuestMobile = NormalizeOptional(command.GuestMobile),
            Source = command.Source.Trim().ToUpperInvariant(),
            command.LocalAppointmentDate,
            command.LocalStartTime,
            Notes = NormalizeOptional(command.Notes),
            CustomerNotes = NormalizeOptional(command.CustomerNotes),
            Services = command.Services.Select(service => new
            {
                service.ServiceId,
                Notes = NormalizeOptional(service.Notes),
                Employees = service.Employees.Select(employee => new
                {
                    employee.EmployeeId,
                    employee.IsPrimary,
                    RoleCode = NormalizeOptional(employee.RoleCode),
                    ContributionMethod = employee.ContributionMethod.Trim().ToUpperInvariant(),
                    employee.ContributionValue
                })
            })
        }, JsonOptions);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static string? NormalizeIdempotencyKey(string? value)
    {
        var normalized = NormalizeOptional(value);
        if (normalized?.Length > 160)
        {
            throw new AppointmentValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["idempotencyKey"] = ["Idempotency key cannot exceed 160 characters."]
                });
        }
        return normalized;
    }

    private static string? NormalizeCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new AppointmentConcurrencyException();
        }
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Preserve the original failure.
                }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppointmentConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppointmentConcurrencyException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new AppointmentConflictException(duplicateMessage);
        }
    }

    private void AddAudit(
        AppointmentScope scope,
        Guid branchId,
        string action,
        SalonAppointment appointment,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(SalonAppointment),
            EntityId = appointment.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        });

    private void AddOutbox(string messageType, SalonAppointment appointment) =>
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = messageType,
            PayloadJson = JsonSerializer.Serialize(new
            {
                AppointmentId = appointment.Id,
                appointment.AppointmentNumber,
                appointment.SalonId,
                appointment.BranchId,
                appointment.CustomerId,
                appointment.Source,
                appointment.Status,
                appointment.LocalAppointmentDate,
                appointment.LocalStartTimeSnapshot,
                appointment.StartAtUtc,
                appointment.EndAtUtc
            }, JsonOptions),
            OccurredAtUtc = DateTime.UtcNow,
            AvailableAtUtc = DateTime.UtcNow
        });

    private sealed record IdempotencyResolution(
        IdempotencyRecord? Record,
        AppointmentDetailsResult? ReplayedResult);

    private enum AppointmentLifecyclePermission
    {
        Manage,
        Complete,
        Cancel
    }
}
