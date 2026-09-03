using System.Text.Json;
using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Appointments;

public sealed partial class AppointmentManagementService
{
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
            if (idempotency.Record is not null)
            {
                _dbContext.IdempotencyRecords.Add(idempotency.Record);
            }

            // Appointment aur uske child rows ko pehle save karna zaroori hai so that
            // SQL Server real BIGINT identity generate kare. Audit/outbox JSON EF key
            // fix-up ka hissa nahi hote, isliye save se pehle appointment.Id use karne
            // par persisted EntityId/AppointmentId 0 ho jata tha.
            await SaveWithWriteHandlingAsync(
                "An appointment number, idempotency key or appointment relation already exists.",
                token);

            var result = await ReloadDetailsAsync(scope.SalonId, appointment.Id, token);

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
                idempotency.Record.ResponseStatusCode = StatusCodes.Status201Created;
                idempotency.Record.ResponseBodyJson = JsonSerializer.Serialize(result, JsonOptions);
            }

            await SaveWithConcurrencyHandlingAsync(token);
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
}
