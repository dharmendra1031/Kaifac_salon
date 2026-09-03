using Salon.Application.Features.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<GoodsReceiptPageResult> GetGoodsReceiptsAsync(
        GoodsReceiptListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue)
            InventoryAccessService.EnsurePurchaseReadable(access, query.BranchId.Value);

        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var receipts = _dbContext.GoodsReceipts
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Supplier)
            .Include(item => item.PurchaseOrder)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.PurchaseReadableBranchIds.Contains(item.BranchId) &&
                item.LocalReceiptDate >= query.From &&
                item.LocalReceiptDate <= query.To);
        if (query.BranchId.HasValue)
            receipts = receipts.Where(item => item.BranchId == query.BranchId.Value);
        if (query.PurchaseOrderId.HasValue)
            receipts = receipts.Where(item => item.PurchaseOrderId == query.PurchaseOrderId.Value);
        if (query.SupplierId.HasValue)
            receipts = receipts.Where(item => item.SupplierId == query.SupplierId.Value);
        if (status is not null)
            receipts = receipts.Where(item => item.Status == status);
        if (search is not null)
        {
            receipts = receipts.Where(item =>
                (item.ReceiptNumber != null && item.ReceiptNumber.Contains(search)) ||
                (item.PurchaseOrder.PurchaseOrderNumber != null &&
                 item.PurchaseOrder.PurchaseOrderNumber.Contains(search)) ||
                (item.SupplierInvoiceNumber != null && item.SupplierInvoiceNumber.Contains(search)) ||
                item.PurchaseOrder.SupplierNameEnglishSnapshot.Contains(search));
        }

        var totalCount = await receipts.CountAsync(cancellationToken);
        var entities = await receipts
            .OrderByDescending(item => item.LocalReceiptDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new GoodsReceiptPageResult(
            entities.Select(MapGoodsReceiptSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<GoodsReceiptDetailsResult> GetGoodsReceiptAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var receipt = await GetGoodsReceiptEntityAsync(
            scope.SalonId,
            id,
            tracking: false,
            cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, receipt.BranchId);
        return MapGoodsReceiptDetails(receipt);
    }
}
