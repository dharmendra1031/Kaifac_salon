using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Appointments;

public sealed partial class AppointmentManagementService
{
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
        long branchId,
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

    private enum AppointmentLifecyclePermission
    {
        Manage,
        Complete,
        Cancel
    }
}
