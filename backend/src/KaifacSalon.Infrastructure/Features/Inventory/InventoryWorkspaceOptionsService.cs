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

    public async Task<InventoryWorkspaceOptionsResult> GetOptionsAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var workspaceBranches = access.ProductsReadableBranchIds
            .Concat(access.InventoryReadableBranchIds)
            .Concat(access.PurchaseReadableBranchIds)
            .ToHashSet();
        if (workspaceBranches.Count == 0)
        {
            throw new InventoryPurchaseNotFoundException(
                "No accessible inventory, purchase or product branch is available.");
        }

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                workspaceBranches.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new InventoryWorkspaceBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                item.Settings.CurrencyCode ?? item.Salon.Settings.CurrencyCode,
                item.Settings.CurrencyDecimalDigits ?? item.Salon.Settings.CurrencyDecimalDigits,
                item.Settings.TimeZoneId ?? item.TimeZoneId,
                access.ProductsReadableBranchIds.Contains(item.Id),
                access.InventoryReadableBranchIds.Contains(item.Id),
                access.PurchaseReadableBranchIds.Contains(item.Id),
                access.AdjustableBranchIds.Contains(item.Id),
                access.TransferableBranchIds.Contains(item.Id),
                access.PurchaseManageableBranchIds.Contains(item.Id),
                access.PurchaseApprovableBranchIds.Contains(item.Id),
                access.PurchaseReceivableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        if (branches.Count == 0)
        {
            throw new InventoryPurchaseNotFoundException(
                "No active branch is available for the inventory workspace.");
        }

        var resolvedBranchId = branchId is Guid requestedBranchId &&
                               requestedBranchId != Guid.Empty &&
                               workspaceBranches.Contains(requestedBranchId)
            ? requestedBranchId
            : scope.CurrentBranchId is Guid currentBranchId &&
              workspaceBranches.Contains(currentBranchId)
                ? currentBranchId
                : branches[0].Id;
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            resolvedBranchId,
            cancellationToken);

        var canReadProducts = access.ProductsReadableBranchIds.Contains(resolvedBranchId) ||
                              access.InventoryReadableBranchIds.Contains(resolvedBranchId) ||
                              access.PurchaseReadableBranchIds.Contains(resolvedBranchId);
        var productOptions = canReadProducts
            ? await LoadProductsAsync(scope.SalonId, resolvedBranchId, cancellationToken)
            : [];

        var supplierOptions = access.PurchaseReadableBranchIds.Contains(resolvedBranchId)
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

        return new InventoryWorkspaceOptionsResult(
            runtime.TodayLocalDate,
            branches,
            productOptions,
            supplierOptions,
            access.CanManageSupplierMaster);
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
