using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public Task<GoodsReceiptDetailsResult> PostGoodsReceiptAsync(
        PostGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        ExecuteSerializableAsync(async token =>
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
            if (receipt.Status == GoodsReceiptStatuses.Posted)
                return MapGoodsReceiptDetails(receipt);
            if (receipt.Status != GoodsReceiptStatuses.Draft)
                throw new InventoryPurchaseConflictException("Only a draft goods receipt can be posted.");

            EnsureVersion(receipt.VersionNumber, command.VersionNumber);
            var order = receipt.PurchaseOrder;
            if (!PurchaseOrderLifecycle.CanReceive(order.Status))
                throw new InventoryPurchaseConflictException("The purchase order is no longer open for receiving.");

            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                receipt.BranchId,
                token);
            var acceptedLines = receipt.Lines
                .Where(item => item.AcceptedQuantity > 0)
                .ToArray();
            if (acceptedLines.Length == 0)
            {
                throw new InventoryPurchaseConflictException(
                    "At least one accepted quantity is required before posting a goods receipt.");
            }

            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                var remaining = orderLine.OrderedQuantity - orderLine.ReceivedQuantity;
                if (line.AcceptedQuantity > remaining)
                {
                    throw new InventoryPurchaseConflictException(
                        $"Receipt quantity for product '{orderLine.ProductCodeSnapshot}' exceeds the remaining ordered quantity.");
                }
            }

            var stockKey = NormalizeOptional(command.IdempotencyKey)
                ?? $"goods-receipt-post:{receipt.Id}";
            var transaction = await _stockLedger.PostAsync(
                scope,
                runtime,
                StockTransactionTypes.PurchaseReceipt,
                receipt.LocalReceiptDate,
                StockReferenceTypes.GoodsReceipt,
                receipt.Id,
                receipt.ReceiptNumber,
                "Goods receipt posting",
                stockKey,
                null,
                acceptedLines.Select(item => new StockPostingLine(
                    item.ProductId,
                    item.AcceptedQuantity,
                    item.UnitCostSnapshot,
                    item.Id)).ToArray(),
                token);

            receipt.ReceiptNumber ??= await _stockLedger.AllocateNumberAsync(
                scope,
                runtime,
                "GOODS_RECEIPT",
                "GRN",
                token);
            transaction.SourceReferenceNumber = receipt.ReceiptNumber;

            // Stock transaction ka BIGINT identity SaveChanges ke baad milta hai.
            // GoodsReceipt.PostedStockTransactionId ek real FK hai, isliye transaction.Id
            // ko save se pehle copy karna RolePermission wali same failure class create karta tha.
            await SaveWithWriteHandlingAsync(
                "Goods receipt number or stock transaction conflict occurred.",
                token);

            var previousOrderStatus = order.Status;
            foreach (var line in receipt.Lines)
            {
                var orderLine = order.Lines.Single(item => item.Id == line.PurchaseOrderLineId);
                orderLine.ReceivedQuantity += line.AcceptedQuantity;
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
                        null,
                        scope.UserId));
            }

            var previous = receipt.Status;
            var now = DateTime.UtcNow;
            receipt.Status = GoodsReceiptStatuses.Posted;
            receipt.PostedAtUtc = now;
            receipt.PostedStockTransactionId = transaction.Id;
            receipt.UpdatedByUserId = scope.UserId;
            _dbContext.GoodsReceiptStatusHistory.Add(
                NewReceiptHistory(receipt, previous, receipt.Status, null, scope.UserId));
            AddAudit(
                scope,
                receipt.BranchId,
                "GOODS_RECEIPT_POSTED",
                nameof(GoodsReceipt),
                receipt.Id,
                new
                {
                    receipt.ReceiptNumber,
                    receipt.PurchaseOrderId,
                    StockTransactionId = transaction.Id,
                    receipt.TotalAmount
                });
            AddOutbox("GoodsReceiptPosted", new
            {
                GoodsReceiptId = receipt.Id,
                receipt.ReceiptNumber,
                receipt.PurchaseOrderId,
                receipt.SalonId,
                receipt.BranchId,
                receipt.SupplierId,
                StockTransactionId = transaction.Id
            });
            await SaveWithWriteHandlingAsync(
                "Goods receipt stock link or received quantity conflict occurred.",
                token);
            return await ReloadGoodsReceiptAsync(scope.SalonId, receipt.Id, token);
        }, cancellationToken);
}
