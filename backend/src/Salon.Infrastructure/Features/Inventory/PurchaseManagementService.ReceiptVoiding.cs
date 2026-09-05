using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<GoodsReceiptDetailsResult> VoidGoodsReceiptAsync(
        VoidGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        await EnsureGoodsReceiptCanBeVoidedAsync(command.Id, cancellationToken);
        return await ExecuteSerializableAsync(async token =>
        {
            InventoryPurchaseValidators.ValidateAndThrow(command);
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            var receipt = await GetGoodsReceiptEntityAsync(
                scope.SalonId,
                command.Id,
                tracking: true,
                token);
            InventoryAccessService.EnsurePurchaseReceivable(access, receipt.BranchId);
            if (receipt.Status == GoodsReceiptStatuses.Voided)
                return MapGoodsReceiptDetails(receipt);
            if (receipt.Status != GoodsReceiptStatuses.Posted || receipt.PostedStockTransactionId is null)
                throw new InventoryPurchaseConflictException("Only a posted goods receipt can be voided.");

            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                receipt.BranchId,
                token);
            var original = await _dbContext.StockTransactions
                .Include(item => item.Movements)
                .SingleOrDefaultAsync(item =>
                    item.Id == receipt.PostedStockTransactionId.Value &&
                    item.SalonId == scope.SalonId,
                    token)
                ?? throw new InventoryPurchaseConflictException("Posted stock transaction was not found.");
            var reversalKey = NormalizeOptional(command.IdempotencyKey)
                ?? $"goods-receipt-void:{receipt.Id}";
            var reversal = await _stockLedger.ReverseAsync(
                scope,
                runtime,
                original,
                StockTransactionTypes.PurchaseReceiptReversal,
                command.Reason.Trim(),
                reversalKey,
                token);

            // ReversalStockTransactionId ek FK hai. Naya reversal transaction SQL Server
            // identity use karta hai, isliye pehle usko persist karke real Id lo.
            await SaveWithWriteHandlingAsync(
                "Goods receipt reversal stock transaction conflict occurred.",
                token);

            var order = receipt.PurchaseOrder;
            var previousOrderStatus = order.Status;
            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                orderLine.ReceivedQuantity -= line.AcceptedQuantity;
                if (orderLine.ReceivedQuantity < 0)
                {
                    throw new InventoryPurchaseConflictException(
                        "Purchase-order received quantity would become negative.");
                }
                orderLine.UpdatedByUserId = scope.UserId;
            }
            order.Status = ResolvePurchaseReceiptStatus(order);
            order.UpdatedByUserId = scope.UserId;
            if (order.Status != previousOrderStatus)
            {
                _dbContext.PurchaseOrderStatusHistory.Add(
                    NewPurchaseHistory(
                        order,
                        previousOrderStatus,
                        order.Status,
                        "Goods receipt voided",
                        scope.UserId));
            }

            var previous = receipt.Status;
            receipt.Status = GoodsReceiptStatuses.Voided;
            receipt.VoidedAtUtc = DateTime.UtcNow;
            receipt.VoidReason = command.Reason.Trim();
            receipt.ReversalStockTransactionId = reversal.Id;
            receipt.UpdatedByUserId = scope.UserId;
            _dbContext.GoodsReceiptStatusHistory.Add(
                NewReceiptHistory(
                    receipt,
                    previous,
                    receipt.Status,
                    receipt.VoidReason,
                    scope.UserId));
            AddAudit(
                scope,
                receipt.BranchId,
                "GOODS_RECEIPT_VOIDED",
                nameof(GoodsReceipt),
                receipt.Id,
                new
                {
                    receipt.ReceiptNumber,
                    OriginalStockTransactionId = original.Id,
                    ReversalStockTransactionId = reversal.Id,
                    receipt.VoidReason
                });
            AddOutbox("GoodsReceiptVoided", new
            {
                GoodsReceiptId = receipt.Id,
                receipt.ReceiptNumber,
                receipt.PurchaseOrderId,
                receipt.SalonId,
                receipt.BranchId,
                ReversalStockTransactionId = reversal.Id
            });
            await SaveWithWriteHandlingAsync(
                "Goods receipt reversal link conflict occurred.",
                token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);
    }
}
