using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    private async Task<bool> HasStoredCreateRequestAsync(
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return false;

        var scope = _accessService.GetScope();
        var requestScope = $"{PurchaseOrderCreateScope}:{scope.SalonId}";
        var key = idempotencyKey.Trim();
        return await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(item =>
                item.Scope == requestScope &&
                item.IdempotencyKey == key,
                cancellationToken);
    }

    private async Task EnsureStockTrackedProductsAsync(
        IEnumerable<long> productIds,
        CancellationToken cancellationToken)
    {
        var scope = _accessService.GetScope();
        var ids = productIds.Distinct().ToArray();
        var validCount = await _dbContext.Products
            .AsNoTracking()
            .CountAsync(item =>
                item.SalonId == scope.SalonId &&
                ids.Contains(item.Id) &&
                item.IsActive &&
                item.TrackStock &&
                item.DeletedAtUtc == null,
                cancellationToken);
        if (validCount != ids.Length)
        {
            throw new InventoryPurchaseConflictException(
                "Purchase orders can contain only active stock-tracked products from the current salon.");
        }
    }

    private async Task EnsurePurchaseOrderCanBeCancelledAsync(
        long purchaseOrderId,
        CancellationToken cancellationToken)
    {
        var order = await GetPurchaseOrderAsync(purchaseOrderId, cancellationToken);
        var hasPostedReceipt = await _dbContext.GoodsReceipts
            .AsNoTracking()
            .AnyAsync(item =>
                item.PurchaseOrderId == order.Id &&
                item.Status == GoodsReceiptStatuses.Posted,
                cancellationToken);
        if (hasPostedReceipt)
        {
            throw new InventoryPurchaseConflictException(
                "A purchase order with posted goods receipts cannot be cancelled. Void every posted receipt first.");
        }
    }

    private async Task<GoodsReceiptDetailsResult?> ReplayGoodsReceiptIfPresentAsync(
        InventoryScope scope,
        CreateGoodsReceiptCommand command,
        CancellationToken cancellationToken)
    {
        var key = NormalizeOptional(command.IdempotencyKey);
        if (key is null)
            return null;

        var existing = await _dbContext.GoodsReceipts
            .AsNoTracking()
            .Include(item => item.Lines)
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.IdempotencyKey == key,
                cancellationToken);
        if (existing is null)
            return null;

        if (!MatchesCreateReceipt(existing, command))
        {
            throw new InventoryPurchaseConflictException(
                "The idempotency key was already used with a different goods-receipt request.");
        }

        return await GetGoodsReceiptAsync(existing.Id, cancellationToken);
    }

    private async Task EnsureReceiptQuantitiesAsync(
        long salonId,
        long purchaseOrderId,
        IReadOnlyCollection<GoodsReceiptLineInput> inputs,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Lines)
            .SingleOrDefaultAsync(item =>
                item.SalonId == salonId &&
                item.Id == purchaseOrderId,
                cancellationToken)
            ?? throw new InventoryPurchaseNotFoundException("Purchase order was not found.");

        var linesById = order.Lines.ToDictionary(item => item.Id);
        var index = 0;
        foreach (var input in inputs)
        {
            if (!linesById.TryGetValue(input.PurchaseOrderLineId, out var line))
            {
                throw Validation(
                    $"lines[{index}].purchaseOrderLineId",
                    "Purchase-order line was not found.");
            }

            var remaining = line.OrderedQuantity - line.ReceivedQuantity;
            if (input.AcceptedQuantity + input.RejectedQuantity > remaining)
            {
                throw Validation(
                    $"lines[{index}]",
                    "Accepted plus rejected quantity cannot exceed the remaining ordered quantity.");
            }

            if (input.RejectedQuantity > 0 &&
                string.IsNullOrWhiteSpace(input.RejectionReason))
            {
                throw Validation(
                    $"lines[{index}].rejectionReason",
                    "A rejection reason is required when rejected quantity is greater than zero.");
            }

            index++;
        }
    }

    private async Task EnsureGoodsReceiptCanBeVoidedAsync(
        long receiptId,
        CancellationToken cancellationToken)
    {
        var receipt = await GetGoodsReceiptAsync(receiptId, cancellationToken);
        var purchaseOrderStatus = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Where(item => item.Id == receipt.PurchaseOrderId)
            .Select(item => item.Status)
            .SingleAsync(cancellationToken);
        if (purchaseOrderStatus == PurchaseOrderStatuses.Closed)
        {
            throw new InventoryPurchaseConflictException(
                "A goods receipt cannot be voided after its purchase order is closed.");
        }
    }

    private static bool MatchesCreateReceipt(
        GoodsReceipt existing,
        CreateGoodsReceiptCommand command)
    {
        if (existing.PurchaseOrderId != command.PurchaseOrderId ||
            existing.LocalReceiptDate != command.LocalReceiptDate ||
            existing.SupplierInvoiceNumber != NormalizeOptional(command.SupplierInvoiceNumber) ||
            existing.SupplierInvoiceDate != command.SupplierInvoiceDate ||
            existing.Notes != NormalizeOptional(command.Notes) ||
            existing.Lines.Count != command.Lines.Count)
        {
            return false;
        }

        var existingByOrderLine = existing.Lines.ToDictionary(item => item.PurchaseOrderLineId);
        return command.Lines.All(input =>
            existingByOrderLine.TryGetValue(input.PurchaseOrderLineId, out var line) &&
            line.AcceptedQuantity == input.AcceptedQuantity &&
            line.RejectedQuantity == input.RejectedQuantity &&
            line.UnitCostSnapshot == input.UnitCost &&
            line.TaxAmount == input.TaxAmount &&
            line.RejectionReason == NormalizeOptional(input.RejectionReason) &&
            line.Notes == NormalizeOptional(input.Notes));
    }
}
