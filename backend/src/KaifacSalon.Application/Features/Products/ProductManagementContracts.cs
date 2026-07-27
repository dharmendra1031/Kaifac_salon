namespace KaifacSalon.Application.Features.Products;

public static class ProductPermissionCodes
{
    public const string View = "products.view";
    public const string Manage = "products.manage";
}

public sealed record ProductBranchOptionResult(Guid Id, string Code, string Name, bool CanManage);
public sealed record ProductOptionsResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ProductBranchOptionResult> Branches,
    bool CanManageMaster);

public sealed record ProductBarcodeResult(
    Guid Id,
    string Barcode,
    string BarcodeType,
    bool IsPrimary,
    bool IsActive,
    long VersionNumber);

public sealed record BranchProductSettingResult(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    decimal EffectivePrice,
    decimal ReorderLevel,
    bool IsAvailableForSale,
    bool IsActive,
    long VersionNumber);

public sealed record BranchStockBalanceResult(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal AvailableQuantity,
    long VersionNumber);

public sealed record ProductSummaryResult(
    Guid Id,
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
    Guid Id,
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
    Guid Id,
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

public sealed record ChangeProductStatusCommand(Guid Id, bool IsActive, long VersionNumber);

public sealed record CreateProductBarcodeCommand(Guid ProductId, string Barcode, string BarcodeType, bool IsPrimary);
public sealed record UpdateProductBarcodeCommand(
    Guid Id,
    Guid ProductId,
    string Barcode,
    string BarcodeType,
    bool IsPrimary,
    long VersionNumber);
public sealed record ChangeProductBarcodeStatusCommand(Guid Id, Guid ProductId, bool IsActive, long VersionNumber);

public sealed record SaveBranchProductSettingCommand(
    Guid ProductId,
    Guid BranchId,
    decimal? OverridePrice,
    decimal ReorderLevel,
    bool IsAvailableForSale,
    bool IsActive,
    long? VersionNumber);

public interface IProductManagementService
{
    Task<ProductOptionsResult> GetOptionsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ProductSummaryResult>> GetProductsAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);
    Task<ProductDetailsResult> GetProductAsync(Guid id, CancellationToken cancellationToken = default);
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
