using KaifacSalon.Application.Features.Products;

namespace KaifacSalon.Api.Endpoints.Products;

public sealed record CreateProductRequest(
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
    bool TrackStock)
{
    public CreateProductCommand ToCommand() => new(
        Code, NameEnglish, NameArabic, PrimaryImageUrl, GalleryImageUrlsJson, DescriptionEnglish, DescriptionArabic, Brand, UnitOfMeasure,
        CostPrice, RetailPrice, DisplayOrder, TrackStock);
}

public sealed record UpdateProductRequest(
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
    long VersionNumber)
{
    public UpdateProductCommand ToCommand(Guid id) => new(
        id, Code, NameEnglish, NameArabic, PrimaryImageUrl, GalleryImageUrlsJson, DescriptionEnglish, DescriptionArabic, Brand, UnitOfMeasure,
        CostPrice, RetailPrice, DisplayOrder, TrackStock, VersionNumber);
}

public sealed record ChangeProductStatusRequest(bool IsActive, long VersionNumber);

public sealed record SaveProductBarcodeRequest(
    string Barcode,
    string BarcodeType,
    bool IsPrimary,
    long? VersionNumber)
{
    public CreateProductBarcodeCommand ToCreateCommand(Guid productId) =>
        new(productId, Barcode, BarcodeType, IsPrimary);

    public UpdateProductBarcodeCommand ToUpdateCommand(Guid productId, Guid id) =>
        new(id, productId, Barcode, BarcodeType, IsPrimary, VersionNumber ?? 0);
}

public sealed record ChangeProductBarcodeStatusRequest(bool IsActive, long VersionNumber);

public sealed record SaveBranchProductSettingRequest(
    decimal? OverridePrice,
    decimal ReorderLevel,
    bool IsAvailableForSale,
    bool IsActive,
    long? VersionNumber)
{
    public SaveBranchProductSettingCommand ToCommand(Guid productId, Guid branchId) =>
        new(productId, branchId, OverridePrice, ReorderLevel, IsAvailableForSale, IsActive, VersionNumber);
}

public static class ProductApiResponses
{
    public static object Options(ProductOptionsResult result) => result;
    public static object Summary(ProductSummaryResult result) => result;
    public static object Details(ProductDetailsResult result) => result;
    public static object Barcode(ProductBarcodeResult result) => result;
    public static object BranchSetting(BranchProductSettingResult result) => result;
}
