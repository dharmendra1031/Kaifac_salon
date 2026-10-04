using Salon.Application.Features.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    public async Task<InventoryBalancePageResult> GetBalancesAsync(
        InventoryBalanceQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureInventoryReadable(access, query.BranchId);
        var search = NormalizeOptional(query.Search);
        var products = _dbContext.Products
            .AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Include(item => item.StockBalances)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null);
        if (query.ActiveOnly)
            products = products.Where(item => item.IsActive);
        if (search is not null)
        {
            products = products.Where(item =>
                item.Code.Contains(search) ||
                item.NameEnglish.Contains(search) ||
                item.NameArabic.Contains(search) ||
                item.Barcodes.Any(barcode =>
                    barcode.DeletedAtUtc == null && barcode.Barcode.Contains(search)));
        }

        var entities = await products
            .OrderBy(item => item.DisplayOrder)
            .ThenBy(item => item.NameEnglish)
            .ToListAsync(cancellationToken);
        var projected = entities.Select(product =>
        {
            var setting = product.BranchSettings.SingleOrDefault(item =>
                item.BranchId == query.BranchId &&
                item.DeletedAtUtc == null &&
                item.IsActive);
            var balance = product.StockBalances.SingleOrDefault(item => item.BranchId == query.BranchId);
            var onHand = balance?.QuantityOnHand ?? 0;
            var reserved = balance?.QuantityReserved ?? 0;
            var available = onHand - reserved;
            var reorder = setting?.ReorderLevel ?? 0;
            return new InventoryBalanceResult(
                query.BranchId,
                product.Id,
                product.Code,
                product.NameEnglish,
                product.NameArabic,
                product.UnitOfMeasure,
                product.Barcodes
                    .Where(item => item.DeletedAtUtc == null && item.IsActive)
                    .OrderByDescending(item => item.IsPrimary)
                    .ThenBy(item => item.Barcode)
                    .Select(item => item.Barcode)
                    .FirstOrDefault(),
                onHand,
                reserved,
                available,
                reorder,
                balance?.AverageUnitCost ?? product.CostPrice,
                onHand * (balance?.AverageUnitCost ?? product.CostPrice),
                product.TrackStock && reorder > 0 && available <= reorder,
                balance?.LastMovementAtUtc,
                balance?.VersionNumber ?? 0);
        });
        if (query.LowStockOnly)
            projected = projected.Where(item => item.IsLowStock);

        var rows = projected.ToArray();
        var totalCount = rows.Length;
        var items = rows
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToArray();
        return new InventoryBalancePageResult(
            items,
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize),
            rows.Count(item => item.IsLowStock),
            rows.Sum(item => item.StockValue));
    }

    public async Task<StockMovementPageResult> GetMovementsAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId.HasValue)
            InventoryAccessService.EnsureInventoryReadable(access, query.BranchId.Value);

        var type = NormalizeCodeOptional(query.TransactionType);
        var search = NormalizeOptional(query.Search);
        var movements = _dbContext.StockMovements
            .AsNoTracking()
            .Include(item => item.StockTransaction)
            .Include(item => item.Branch)
            .Include(item => item.Product)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                access.InventoryReadableBranchIds.Contains(item.BranchId) &&
                item.StockTransaction.LocalBusinessDate >= query.From &&
                item.StockTransaction.LocalBusinessDate <= query.To);
        if (query.BranchId.HasValue)
            movements = movements.Where(item => item.BranchId == query.BranchId.Value);
        if (query.ProductId.HasValue)
            movements = movements.Where(item => item.ProductId == query.ProductId.Value);
        if (type is not null)
            movements = movements.Where(item => item.StockTransaction.TransactionType == type);
        if (search is not null)
        {
            movements = movements.Where(item =>
                item.StockTransaction.TransactionNumber.Contains(search) ||
                item.Product.Code.Contains(search) ||
                item.Product.NameEnglish.Contains(search) ||
                (item.StockTransaction.SourceReferenceNumber != null &&
                 item.StockTransaction.SourceReferenceNumber.Contains(search)));
        }

        var totalCount = await movements.CountAsync(cancellationToken);
        var entities = await movements
            .OrderByDescending(item => item.OccurredAtUtc)
            .ThenBy(item => item.Product.Code)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new StockMovementPageResult(
            entities.Select(MapMovement).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            Pages(totalCount, query.PageSize));
    }

    public async Task<IReadOnlyCollection<BarcodeLabelResult>> GetBarcodeLabelsAsync(
        BarcodeLabelQuery query,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureProductsReadable(access, query.BranchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            query.BranchId,
            cancellationToken);
        var products = await _dbContext.Products.AsNoTracking()
            .Include(item => item.Barcodes)
            .Include(item => item.BranchSettings)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                query.ProductIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToListAsync(cancellationToken);
        if (products.Count != query.ProductIds.Count)
            throw new InventoryPurchaseNotFoundException("One or more selected products were not found.");

        var results = new List<BarcodeLabelResult>();
        foreach (var product in products.OrderBy(item => item.Code))
        {
            var barcodes = product.Barcodes.Where(item => item.IsActive && item.DeletedAtUtc == null);
            var barcode = query.UsePrimaryBarcode
                ? barcodes.FirstOrDefault(item => item.IsPrimary)
                : barcodes
                    .OrderByDescending(item => item.IsPrimary)
                    .ThenBy(item => item.Barcode)
                    .FirstOrDefault();
            if (barcode is null)
            {
                throw new InventoryPurchaseConflictException(
                    $"Product '{product.Code}' has no printable active barcode.");
            }

            var setting = product.BranchSettings.SingleOrDefault(item =>
                item.BranchId == query.BranchId &&
                item.IsActive &&
                item.DeletedAtUtc == null);
            results.Add(new BarcodeLabelResult(
                product.Id,
                product.Code,
                product.NameEnglish,
                product.NameArabic,
                barcode.Barcode,
                barcode.BarcodeType,
                setting?.OverridePrice ?? product.RetailPrice,
                runtime.CurrencyCode,
                runtime.BranchName,
                query.CopiesPerProduct));
        }
        return results;
    }
}
