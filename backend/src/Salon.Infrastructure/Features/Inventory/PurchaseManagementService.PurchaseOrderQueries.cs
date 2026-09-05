using Salon.Application.Features.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class PurchaseManagementService
{
    public async Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(
        PurchaseOrderListQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue)
            InventoryAccessService.EnsurePurchaseReadable(access, query.BranchId.Value);

        var status = NormalizeCodeOptional(query.Status);
        var search = NormalizeOptional(query.Search);
        var orders = PurchaseOrderQuery(tracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.PurchaseReadableBranchIds.Contains(item.BranchId) &&
                item.LocalOrderDate >= query.From &&
                item.LocalOrderDate <= query.To);
        if (query.BranchId.HasValue)
            orders = orders.Where(item => item.BranchId == query.BranchId.Value);
        if (query.SupplierId.HasValue)
            orders = orders.Where(item => item.SupplierId == query.SupplierId.Value);
        if (status is not null)
            orders = orders.Where(item => item.Status == status);
        if (search is not null)
        {
            orders = orders.Where(item =>
                (item.PurchaseOrderNumber != null && item.PurchaseOrderNumber.Contains(search)) ||
                item.SupplierCodeSnapshot.Contains(search) ||
                item.SupplierNameEnglishSnapshot.Contains(search) ||
                item.SupplierNameArabicSnapshot.Contains(search));
        }

        var totalCount = await orders.CountAsync(cancellationToken);
        var entities = await orders
            .OrderByDescending(item => item.LocalOrderDate)
            .ThenByDescending(item => item.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new PurchaseOrderPageResult(
            entities.Select(MapPurchaseOrderSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var order = await GetPurchaseOrderEntityAsync(
            scope.SalonId,
            id,
            tracking: false,
            cancellationToken);
        InventoryAccessService.EnsurePurchaseReadable(access, order.BranchId);
        return MapPurchaseOrderDetails(order);
    }
}
