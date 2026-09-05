using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    private static List<GoodsReceiptLine> BuildGoodsReceiptLines(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        PurchaseOrder order,
        IReadOnlyCollection<GoodsReceiptLineInput> inputs)
    {
        var orderLines = order.Lines.ToDictionary(item => item.Id);
        var result = new List<GoodsReceiptLine>(inputs.Count);
        var displayOrder = 0;
        foreach (var input in inputs)
        {
            if (!orderLines.TryGetValue(input.PurchaseOrderLineId, out var orderLine))
            {
                throw Validation(
                    $"lines[{displayOrder}].purchaseOrderLineId",
                    "Purchase-order line was not found.");
            }

            var remaining = orderLine.OrderedQuantity - orderLine.ReceivedQuantity;
            if (input.AcceptedQuantity > remaining)
            {
                throw Validation(
                    $"lines[{displayOrder}].acceptedQuantity",
                    "Accepted quantity exceeds the remaining ordered quantity.");
            }

            InventoryRuntimeResolver.EnsureMoneyPrecision(
                input.UnitCost,
                runtime,
                $"lines[{displayOrder}].unitCost");
            InventoryRuntimeResolver.EnsureMoneyPrecision(
                input.TaxAmount,
                runtime,
                $"lines[{displayOrder}].taxAmount");
            var total = InventoryRuntimeResolver.RoundMoney(
                input.AcceptedQuantity * input.UnitCost + input.TaxAmount,
                runtime);
            result.Add(new GoodsReceiptLine
            {
                SalonId = scope.SalonId,
                PurchaseOrderId = order.Id,
                PurchaseOrderLineId = orderLine.Id,
                ProductId = orderLine.ProductId,
                ProductCodeSnapshot = orderLine.ProductCodeSnapshot,
                ProductNameEnglishSnapshot = orderLine.ProductNameEnglishSnapshot,
                ProductNameArabicSnapshot = orderLine.ProductNameArabicSnapshot,
                UnitOfMeasureSnapshot = orderLine.UnitOfMeasureSnapshot,
                AcceptedQuantity = input.AcceptedQuantity,
                RejectedQuantity = input.RejectedQuantity,
                UnitCostSnapshot = input.UnitCost,
                TaxAmount = input.TaxAmount,
                TotalAmount = total,
                DisplayOrder = displayOrder,
                RejectionReason = NormalizeOptional(input.RejectionReason),
                Notes = NormalizeOptional(input.Notes),
                CreatedByUserId = scope.UserId
            });
            displayOrder++;
        }
        return result;
    }

    private IQueryable<GoodsReceipt> GoodsReceiptQuery(bool tracking)
    {
        IQueryable<GoodsReceipt> query = _dbContext.GoodsReceipts
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Branch)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
                .ThenInclude(item => item.Lines)
            .Include(item => item.Lines)
                .ThenInclude(item => item.Product)
            .Include(item => item.StatusHistory);
        return tracking ? query : query.AsNoTracking();
    }

    private async Task<GoodsReceipt> GetGoodsReceiptEntityAsync(
        long salonId,
        long id,
        bool tracking,
        CancellationToken token) =>
        await GoodsReceiptQuery(tracking).SingleOrDefaultAsync(
            item => item.Id == id && item.SalonId == salonId,
            token)
        ?? throw new InventoryPurchaseNotFoundException("Goods receipt was not found.");

    private async Task<GoodsReceiptDetailsResult> ReloadGoodsReceiptAsync(
        long salonId,
        long id,
        CancellationToken token) =>
        MapGoodsReceiptDetails(await GetGoodsReceiptEntityAsync(
            salonId,
            id,
            tracking: false,
            token));

    private static string ResolvePurchaseReceiptStatus(PurchaseOrder order)
    {
        if (order.Lines.All(item => item.ReceivedQuantity >= item.OrderedQuantity))
            return PurchaseOrderStatuses.Received;
        if (order.Lines.Any(item => item.ReceivedQuantity > 0))
            return PurchaseOrderStatuses.PartiallyReceived;
        return PurchaseOrderStatuses.Approved;
    }

    private static GoodsReceiptSummaryResult MapGoodsReceiptSummary(GoodsReceipt item) =>
        new(
            item.Id,
            item.ReceiptNumber,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.PurchaseOrderId,
            item.PurchaseOrder.PurchaseOrderNumber,
            item.SupplierId,
            item.PurchaseOrder.SupplierNameEnglishSnapshot,
            item.Status,
            item.LocalReceiptDate,
            item.CurrencyCodeSnapshot,
            item.TotalAmount,
            item.VersionNumber);

    private static GoodsReceiptDetailsResult MapGoodsReceiptDetails(GoodsReceipt item) =>
        new(
            item.Id,
            item.ReceiptNumber,
            item.BranchId,
            item.Branch.Code,
            item.Branch.Name,
            item.PurchaseOrderId,
            item.PurchaseOrder.PurchaseOrderNumber,
            item.SupplierId,
            item.PurchaseOrder.SupplierNameEnglishSnapshot,
            item.Status,
            item.LocalReceiptDate,
            item.SupplierInvoiceNumber,
            item.SupplierInvoiceDate,
            item.CurrencyCodeSnapshot,
            item.CurrencyDecimalDigitsSnapshot,
            item.TimeZoneIdSnapshot,
            item.SubtotalAmount,
            item.TaxAmount,
            item.TotalAmount,
            item.Notes,
            item.VoidReason,
            item.PostedAtUtc,
            item.VoidedAtUtc,
            item.PostedStockTransactionId,
            item.ReversalStockTransactionId,
            item.Lines
                .OrderBy(line => line.DisplayOrder)
                .Select(line => new GoodsReceiptLineResult(
                    line.Id,
                    line.PurchaseOrderLineId,
                    line.ProductId,
                    line.ProductCodeSnapshot,
                    line.ProductNameEnglishSnapshot,
                    line.ProductNameArabicSnapshot,
                    line.UnitOfMeasureSnapshot,
                    line.AcceptedQuantity,
                    line.RejectedQuantity,
                    line.UnitCostSnapshot,
                    line.TaxAmount,
                    line.TotalAmount,
                    line.DisplayOrder,
                    line.RejectionReason,
                    line.Notes,
                    line.VersionNumber))
                .ToArray(),
            item.VersionNumber);

    private static GoodsReceiptStatusHistory NewReceiptHistory(
        GoodsReceipt receipt,
        string? from,
        string to,
        string? reason,
        long userId) =>
        new()
        {
            SalonId = receipt.SalonId,
            GoodsReceiptId = receipt.Id,
            FromStatus = from,
            ToStatus = to,
            Reason = reason,
            ChangedAtUtc = DateTime.UtcNow,
            ChangedByUserId = userId,
            BranchIdSnapshot = receipt.BranchId
        };
}
