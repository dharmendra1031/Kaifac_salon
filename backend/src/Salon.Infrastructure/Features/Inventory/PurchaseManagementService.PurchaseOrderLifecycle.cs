using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Submitted,
            PurchasePermission.Manage,
            requireReason: false,
            cancellationToken);

    public Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Approved,
            PurchasePermission.Approve,
            requireReason: false,
            cancellationToken);

    public Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Rejected,
            PurchasePermission.Approve,
            requireReason: true,
            cancellationToken);

    public async Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default)
    {
        await EnsurePurchaseOrderCanBeCancelledAsync(command.Id, cancellationToken);
        return await ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Cancelled,
            PurchasePermission.Manage,
            requireReason: true,
            cancellationToken);
    }

    public Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangePurchaseOrderStatusAsync(
            command,
            PurchaseOrderStatuses.Closed,
            PurchasePermission.Manage,
            requireReason: false,
            cancellationToken);

    private Task<PurchaseOrderDetailsResult> ChangePurchaseOrderStatusAsync(
        PurchaseOrderLifecycleCommand command,
        string targetStatus,
        PurchasePermission permission,
        bool requireReason,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var order = await GetPurchaseOrderEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            if (permission == PurchasePermission.Approve)
                InventoryAccessService.EnsurePurchaseApprovable(access, order.BranchId);
            else
                InventoryAccessService.EnsurePurchaseManageable(access, order.BranchId);

            EnsureVersion(order.VersionNumber, command.VersionNumber);
            if (!PurchaseOrderLifecycle.CanTransition(order.Status, targetStatus))
            {
                throw new InventoryPurchaseConflictException(
                    $"Purchase order cannot transition from {order.Status} to {targetStatus}.");
            }

            var reason = NormalizeOptional(command.Reason);
            if (requireReason && reason is null)
                throw Validation("reason", "A reason is required for this lifecycle action.");
            if (targetStatus == PurchaseOrderStatuses.Closed &&
                order.Lines.Any(line => line.ReceivedQuantity < line.OrderedQuantity))
            {
                throw new InventoryPurchaseConflictException(
                    "Purchase order cannot be closed until all lines are fully received.");
            }

            var previous = order.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(order, command.VersionNumber);
            order.Status = targetStatus;
            order.UpdatedByUserId = scope.UserId;
            switch (targetStatus)
            {
                case PurchaseOrderStatuses.Submitted:
                    var runtime = await _runtimeResolver.ResolveBranchAsync(
                        scope.SalonId,
                        order.BranchId,
                        token);
                    order.PurchaseOrderNumber ??= await _stockLedger.AllocateNumberAsync(
                        scope,
                        runtime,
                        PurchaseOrderDocumentType,
                        "PO",
                        token);
                    order.SubmittedAtUtc = now;
                    break;
                case PurchaseOrderStatuses.Approved:
                    order.ApprovedAtUtc = now;
                    break;
                case PurchaseOrderStatuses.Rejected:
                    order.RejectedAtUtc = now;
                    order.RejectionReason = reason;
                    break;
                case PurchaseOrderStatuses.Cancelled:
                    order.CancelledAtUtc = now;
                    order.CancellationReason = reason;
                    break;
                case PurchaseOrderStatuses.Closed:
                    order.ClosedAtUtc = now;
                    order.CloseReason = reason;
                    break;
            }

            _dbContext.PurchaseOrderStatusHistory.Add(
                NewPurchaseHistory(order, previous, targetStatus, reason, scope.UserId));
            AddAudit(
                scope,
                order.BranchId,
                $"PURCHASE_ORDER_{targetStatus}",
                nameof(PurchaseOrder),
                order.Id,
                new
                {
                    order.PurchaseOrderNumber,
                    PreviousStatus = previous,
                    NewStatus = targetStatus,
                    Reason = reason
                });
            AddOutbox("PurchaseOrderStatusChanged", new
            {
                PurchaseOrderId = order.Id,
                order.PurchaseOrderNumber,
                order.SalonId,
                order.BranchId,
                order.SupplierId,
                PreviousStatus = previous,
                NewStatus = targetStatus
            });
            await SaveWithConcurrencyHandlingAsync(token);
            return await ReloadPurchaseOrderAsync(scope.SalonId, order.Id, token);
        }, cancellationToken);
}
