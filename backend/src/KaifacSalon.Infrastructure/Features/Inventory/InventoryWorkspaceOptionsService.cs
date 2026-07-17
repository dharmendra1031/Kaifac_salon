using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class InventoryWorkspaceOptionsService(
    KaifacSalonDbContext dbContext,
    InventoryAccessService accessService,
    InventoryRuntimeResolver runtimeResolver)
    : IInventoryWorkspaceOptionsService
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;
    private readonly InventoryRuntimeResolver _runtimeResolver = runtimeResolver;

    public async Task<InventoryPurchaseOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureWorkspaceReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            branchId,
            cancellationToken);

        var workspaceBranches = access.ProductsReadableBranchIds
            .Concat(access.InventoryReadableBranchIds)
            .Concat(access.PurchaseReadableBranchIds)
            .ToHashSet();

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                workspaceBranches.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new InventoryBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits,
                item.Settings.TimeZoneId ?? item.TimeZoneId,
                access.InventoryReadableBranchIds.Contains(item.Id),
                access.AdjustableBranchIds.Contains(item.Id),
                access.TransferableBranchIds.Contains(item.Id),
                access.PurchaseManageableBranchIds.Contains(item.Id),
                access.PurchaseApprovableBranchIds.Contains(item.Id),
                access.PurchaseReceivableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);

        var canReadProducts = access.ProductsReadableBranchIds.Contains(branchId) ||
                              access.InventoryReadableBranchIds.Contains(branchId) ||
                              access.PurchaseReadableBranchIds.Contains(branchId);
        var productOptions = canReadProducts
            ? await LoadProductsAsync(scope.SalonId, branchId, cancellationToken)
            : [];

        var supplierOptions = access.PurchaseReadableBranchIds.Contains(branchId)
            ? await _dbContext.Suppliers
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.DeletedAtUtc == null &&
                    item.IsActive)
                .OrderBy(item => item.NameEnglish)
                .Select(item => new SupplierOptionResult(
                    item.Id,
                    item.Code,
                    item.NameEnglish,
                    item.NameArabic,
                    item.MobileNormalized,
                    item.IsActive))
                .ToListAsync(cancellationToken)
            : [];

        return new InventoryPurchaseOptionsResult(
            runtime.TodayLocalDate,
            branches,
            productOptions,
            supplierOptions);
    }

    private async Task<IReadOnlyCollection<InventoryProductOptionResult>> LoadProductsAsync(
        Guid salonId,
        Guid branchId,
        CancellationToken cancellationToken)
    {
        var products = await _dbContext.Products
            .AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Include(item => item.StockBalances)
            .Where(item =>
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);

        return products.Select(product =>
        {
            var setting = product.BranchSettings.SingleOrDefault(item =>
                item.BranchId == branchId &&
                item.DeletedAtUtc == null &&
                item.IsActive);
            var balance = product.StockBalances.SingleOrDefault(item => item.BranchId == branchId);
            var barcode = product.Barcodes
                .Where(item => item.DeletedAtUtc == null && item.IsActive)
                .OrderByDescending(item => item.IsPrimary)
                .ThenBy(item => item.Barcode)
                .Select(item => item.Barcode)
                .FirstOrDefault();
            var onHand = balance?.QuantityOnHand ?? 0;
            var reserved = balance?.QuantityReserved ?? 0;

            return new InventoryProductOptionResult(
                product.Id,
                product.Code,
                product.NameEnglish,
                product.NameArabic,
                product.UnitOfMeasure,
                barcode,
                product.RetailPrice,
                setting?.OverridePrice,
                setting?.ReorderLevel ?? 0,
                onHand,
                reserved,
                onHand - reserved,
                balance?.AverageUnitCost ?? product.CostPrice,
                setting?.IsAvailableForSale ?? false,
                product.TrackStock);
        }).ToArray();
    }
}
