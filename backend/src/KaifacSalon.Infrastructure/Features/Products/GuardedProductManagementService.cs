using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Products;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Products;

/// <summary>
/// Adds product read-model integrity guards around the transactional product service.
/// </summary>
public sealed class GuardedProductManagementService(
    ProductManagementService inner,
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IProductManagementService
{
    private readonly ProductManagementService _inner = inner;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public Task<ProductOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default) =>
        _inner.GetOptionsAsync(cancellationToken);

    public async Task<IReadOnlyCollection<ProductSummaryResult>> GetProductsAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var products = await _inner.GetProductsAsync(
            branchId,
            includeInactive,
            search,
            cancellationToken);

        if (products.Count == 0)
        {
            return products;
        }

        var salonId = GetSalonId();
        var productIds = products.Select(item => item.Id).ToArray();
        var primaryRows = await _dbContext.ProductBarcodes
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                productIds.Contains(item.ProductId) &&
                item.DeletedAtUtc == null &&
                item.IsActive &&
                item.IsPrimary)
            .OrderBy(item => item.Barcode)
            .Select(item => new
            {
                item.ProductId,
                item.Barcode
            })
            .ToListAsync(cancellationToken);

        var primaryByProduct = primaryRows
            .GroupBy(item => item.ProductId)
            .ToDictionary(
                group => group.Key,
                group => group.First().Barcode);

        return products
            .Select(item => item with
            {
                PrimaryBarcode = primaryByProduct.GetValueOrDefault(item.Id)
            })
            .ToArray();
    }

    public Task<ProductDetailsResult> GetProductAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetProductAsync(id, cancellationToken);

    public Task<ProductDetailsResult> CreateProductAsync(
        CreateProductCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateProductAsync(command, cancellationToken);

    public Task<ProductDetailsResult> UpdateProductAsync(
        UpdateProductCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdateProductAsync(command, cancellationToken);

    public Task<ProductDetailsResult> ChangeProductStatusAsync(
        ChangeProductStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ChangeProductStatusAsync(command, cancellationToken);

    public Task<ProductBarcodeResult> CreateBarcodeAsync(
        CreateProductBarcodeCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateBarcodeAsync(command, cancellationToken);

    public Task<ProductBarcodeResult> UpdateBarcodeAsync(
        UpdateProductBarcodeCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdateBarcodeAsync(command, cancellationToken);

    public Task<ProductBarcodeResult> ChangeBarcodeStatusAsync(
        ChangeProductBarcodeStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ChangeBarcodeStatusAsync(command, cancellationToken);

    public Task<BranchProductSettingResult> SaveBranchSettingAsync(
        SaveBranchProductSettingCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.SaveBranchSettingAsync(command, cancellationToken);

    private Guid GetSalonId()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new ProductManagementAuthenticationException();
        }

        return salonId;
    }
}
