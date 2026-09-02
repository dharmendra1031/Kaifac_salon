namespace Salon.Application.Features.Products;

public static class ProductPermissionCodes
{
    public const string View = "products.view";
    public const string Manage = "products.manage";
}

public sealed record ProductBranchOptionResult(long Id, string Code, string Name, bool CanManage);
public sealed record ProductOptionsResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ProductBranchOptionResult> Branches,
    bool CanManageMaster);

public sealed record ProductBarcodeResult(
    long Id,
    string Barcode,
    string BarcodeType,
    bool IsPrimary,
    bool IsActive,
    long VersionNumber);

public sealed record BranchProductSettingResult(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    decimal EffectivePrice,
    decimal ReorderLevel,
    bool IsAvailableForSale,
    bool IsActive,
    long VersionNumber);

public sealed record BranchStockBalanceResult(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal AvailableQuantity,
    long VersionNumber);

public sealed record ProductSummaryResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PrimaryImageUrl,
    string? Brand,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal RetailPrice,
    int DisplayOrder,
    bool TrackStock,
    string? PrimaryBarcode,
    int ActiveBranchCount,
    decimal TotalQuantityOnHand,
    bool IsActive,
    long VersionNumber);

public sealed record ProductDetailsResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PrimaryImageUrl,
    string? GalleryImageUrlsJson,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    string? Brand,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal RetailPrice,
    int DisplayOrder,
    bool TrackStock,
    bool IsActive,
    IReadOnlyCollection<ProductBarcodeResult> Barcodes,
    IReadOnlyCollection<BranchProductSettingResult> BranchSettings,
    IReadOnlyCollection<BranchStockBalanceResult> StockBalances,
    long VersionNumber);

public sealed record CreateProductCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PrimaryImageUrl,
    string? GalleryImageUrlsJson,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    string? Brand,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal RetailPrice,
    int DisplayOrder,
    bool TrackStock);

public sealed record UpdateProductCommand(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? PrimaryImageUrl,
    string? GalleryImageUrlsJson,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    string? Brand,
    string UnitOfMeasure,
    decimal CostPrice,
    decimal RetailPrice,
    int DisplayOrder,
    bool TrackStock,
    long VersionNumber);

public sealed record ChangeProductStatusCommand(long Id, bool IsActive, long VersionNumber);

public sealed record CreateProductBarcodeCommand(long ProductId, string Barcode, string BarcodeType, bool IsPrimary);
public sealed record UpdateProductBarcodeCommand(
    long Id,
    long ProductId,
    string Barcode,
    string BarcodeType,
    bool IsPrimary,
    long VersionNumber);
public sealed record ChangeProductBarcodeStatusCommand(long Id, long ProductId, bool IsActive, long VersionNumber);

public sealed record SaveBranchProductSettingCommand(
    long ProductId,
    long BranchId,
    decimal? OverridePrice,
    decimal ReorderLevel,
    bool IsAvailableForSale,
    bool IsActive,
    long? VersionNumber);

public interface IProductManagementService
{
    Task<ProductOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ProductSummaryResult>> GetProductsAsync(
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);
    Task<ProductDetailsResult> GetProductAsync(long id, CancellationToken cancellationToken = default);
    Task<ProductDetailsResult> CreateProductAsync(CreateProductCommand command, CancellationToken cancellationToken = default);
    Task<ProductDetailsResult> UpdateProductAsync(UpdateProductCommand command, CancellationToken cancellationToken = default);
    Task<ProductDetailsResult> ChangeProductStatusAsync(ChangeProductStatusCommand command, CancellationToken cancellationToken = default);
    Task<ProductBarcodeResult> CreateBarcodeAsync(CreateProductBarcodeCommand command, CancellationToken cancellationToken = default);
    Task<ProductBarcodeResult> UpdateBarcodeAsync(UpdateProductBarcodeCommand command, CancellationToken cancellationToken = default);
    Task<ProductBarcodeResult> ChangeBarcodeStatusAsync(ChangeProductBarcodeStatusCommand command, CancellationToken cancellationToken = default);
    Task<BranchProductSettingResult> SaveBranchSettingAsync(SaveBranchProductSettingCommand command, CancellationToken cancellationToken = default);
}

public sealed class ProductManagementValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Product management request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class ProductManagementNotFoundException(string message) : KeyNotFoundException(message);
public sealed class ProductManagementConflictException(string message) : InvalidOperationException(message);
public sealed class ProductManagementConcurrencyException()
    : InvalidOperationException("This record was changed by another user. Refresh the page and try again.");
public sealed class ProductManagementAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
