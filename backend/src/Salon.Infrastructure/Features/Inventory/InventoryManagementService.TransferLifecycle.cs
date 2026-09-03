using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    public Task<InventoryTransferDetailsResult> ApproveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Approved, cancellationToken);

    public Task<InventoryTransferDetailsResult> ShipTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.InTransit, cancellationToken);

    public Task<InventoryTransferDetailsResult> ReceiveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Received, cancellationToken);

    public Task<InventoryTransferDetailsResult> CancelTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        ChangeTransferStatusAsync(command, InventoryTransferStatuses.Cancelled, cancellationToken);

    private Task<InventoryTransferDetailsResult> ChangeTransferStatusAsync(
        InventoryTransferLifecycleCommand command,
        string targetStatus,
        CancellationToken cancellationToken) =>
        ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var transfer = await GetTransferEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsureTransferable(
                access,
                transfer.SourceBranchId,
                transfer.DestinationBranchId);
            if (transfer.Status == targetStatus)
                return MapTransferDetails(transfer);

            EnsureVersion(transfer.VersionNumber, command.VersionNumber);
            if (!InventoryTransferLifecycle.CanTransition(transfer.Status, targetStatus))
            {
                throw new InventoryPurchaseConflictException(
                    $"Inventory transfer cannot transition from {transfer.Status} to {targetStatus}.");
            }

            var reason = NormalizeOptional(command.Reason);
            if (targetStatus == InventoryTransferStatuses.Cancelled && reason is null)
                throw Validation("reason", "Cancellation reason is required.");

            var previous = transfer.Status;
            var now = DateTime.UtcNow;
            SetOriginalVersion(transfer, command.VersionNumber);
            var sourceRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                transfer.SourceBranchId,
                token);
            var destinationRuntime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                transfer.DestinationBranchId,
                token);

            StockTransaction? lifecycleStockTransaction = null;

            if (targetStatus == InventoryTransferStatuses.Approved)
            {
                transfer.TransferNumber ??= await _stockLedger.AllocateNumberAsync(
                    scope,
                    sourceRuntime,
                    "INVENTORY_TRANSFER",
                    "TRF",
                    token);
                transfer.ApprovedAtUtc = now;
            }
            else if (targetStatus == InventoryTransferStatuses.InTransit)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-out:{transfer.Id}";
                lifecycleStockTransaction = await _stockLedger.PostAsync(
                    scope,
                    sourceRuntime,
                    StockTransactionTypes.TransferOut,
                    transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer,
                    transfer.Id,
                    transfer.TransferNumber,
                    "Inventory transfer shipment",
                    key,
                    null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId,
                        -line.RequestedQuantity,
                        null,
                        line.Id)).ToArray(),
                    token);
            }
            else if (targetStatus == InventoryTransferStatuses.Received)
            {
                var key = NormalizeOptional(command.IdempotencyKey) ?? $"transfer-in:{transfer.Id}";
                lifecycleStockTransaction = await _stockLedger.PostAsync(
                    scope,
                    destinationRuntime,
                    StockTransactionTypes.TransferIn,
                    transfer.LocalTransferDate,
                    StockReferenceTypes.InventoryTransfer,
                    transfer.Id,
                    transfer.TransferNumber,
                    "Inventory transfer receipt",
                    key,
                    null,
                    transfer.Lines.Select(line => new StockPostingLine(
                        line.ProductId,
                        line.ShippedQuantity,
                        line.UnitCostSnapshot,
                        line.Id)).ToArray(),
                    token);
            }
            else if (targetStatus == InventoryTransferStatuses.Cancelled)
            {
                transfer.CancelledAtUtc = now;
                transfer.CancellationReason = reason;
            }

            if (lifecycleStockTransaction is not null)
            {
                // Outbound/InboundStockTransactionId real FKs hain. Naye stock transaction
                // ki SQL identity pehle materialize honi chahiye, warna 0/unknown key assign hoti hai.
                await SaveWithWriteHandlingAsync(
                    "Inventory transfer stock transaction conflict occurred.",
                    token);

                if (targetStatus == InventoryTransferStatuses.InTransit)
                {
                    foreach (var line in transfer.Lines)
                    {
                        var movement = lifecycleStockTransaction.Movements
                            .Single(item => item.ProductId == line.ProductId);
                        line.ShippedQuantity = line.RequestedQuantity;
                        line.UnitCostSnapshot = movement.UnitCostSnapshot;
                        line.UpdatedByUserId = scope.UserId;
                    }
                    transfer.OutboundStockTransactionId = lifecycleStockTransaction.Id;
                    transfer.ShippedAtUtc = now;
                }
                else
                {
                    foreach (var line in transfer.Lines)
                    {
                        line.ReceivedQuantity = line.ShippedQuantity;
                        line.UpdatedByUserId = scope.UserId;
                    }
                    transfer.InboundStockTransactionId = lifecycleStockTransaction.Id;
                    transfer.ReceivedAtUtc = now;
                }
            }

            transfer.Status = targetStatus;
            transfer.UpdatedByUserId = scope.UserId;
            _dbContext.InventoryTransferStatusHistory.Add(
                NewTransferHistory(transfer, previous, targetStatus, reason, scope.UserId));
            AddAudit(
                scope,
                transfer.SourceBranchId,
                $"INVENTORY_TRANSFER_{targetStatus}",
                nameof(InventoryTransfer),
                transfer.Id,
                new
                {
                    transfer.TransferNumber,
                    PreviousStatus = previous,
                    NewStatus = targetStatus,
                    Reason = reason,
                    transfer.OutboundStockTransactionId,
                    transfer.InboundStockTransactionId
                });
            AddOutbox("InventoryTransferStatusChanged", new
            {
                InventoryTransferId = transfer.Id,
                transfer.TransferNumber,
                transfer.SalonId,
                transfer.SourceBranchId,
                transfer.DestinationBranchId,
                PreviousStatus = previous,
                NewStatus = targetStatus
            });
            await SaveWithWriteHandlingAsync(
                "Inventory transfer number, stock link or lifecycle conflict occurred.",
                token);
            return await ReloadTransferAsync(scope.SalonId, transfer.Id, token);
        }, cancellationToken);
}
