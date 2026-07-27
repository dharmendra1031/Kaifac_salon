using KaifacSalon.Application.Features.Services;

namespace KaifacSalon.Api.Endpoints.Services;

public sealed record CreateServiceCategoryRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder)
{
    public CreateServiceCategoryCommand ToCommand() =>
        new(Code, NameEnglish, NameArabic, DisplayOrder);
}

public sealed record UpdateServiceCategoryRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    long VersionNumber)
{
    public UpdateServiceCategoryCommand ToCommand(Guid id) =>
        new(id, Code, NameEnglish, NameArabic, DisplayOrder, VersionNumber);
}

public sealed record ChangeServiceStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record CreateSalonServiceRequest(
    Guid CategoryId,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder)
{
    public CreateSalonServiceCommand ToCommand() =>
        new(
            CategoryId,
            Code,
            NameEnglish,
            NameArabic,
            ImageUrl,
            DescriptionEnglish,
            DescriptionArabic,
            DurationMinutes,
            Price,
            DisplayOrder);
}

public sealed record UpdateSalonServiceRequest(
    Guid CategoryId,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder,
    long VersionNumber)
{
    public UpdateSalonServiceCommand ToCommand(Guid id) =>
        new(
            id,
            CategoryId,
            Code,
            NameEnglish,
            NameArabic,
            ImageUrl,
            DescriptionEnglish,
            DescriptionArabic,
            DurationMinutes,
            Price,
            DisplayOrder,
            VersionNumber);
}

public sealed record ServiceCategoryResponse(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    bool IsActive,
    long VersionNumber)
{
    public static ServiceCategoryResponse FromResult(ServiceCategoryResult result) =>
        new(
            result.Id,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.DisplayOrder,
            result.IsActive,
            result.VersionNumber);
}

public sealed record SalonServiceResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryNameEnglish,
    string CategoryNameArabic,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder,
    bool IsActive,
    long VersionNumber)
{
    public static SalonServiceResponse FromResult(SalonServiceResult result) =>
        new(
            result.Id,
            result.CategoryId,
            result.CategoryNameEnglish,
            result.CategoryNameArabic,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.ImageUrl,
            result.DescriptionEnglish,
            result.DescriptionArabic,
            result.DurationMinutes,
            result.Price,
            result.DisplayOrder,
            result.IsActive,
            result.VersionNumber);
}

public sealed record ServiceListResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<SalonServiceResponse> Items)
{
    public static ServiceListResponse FromResult(ServiceListResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.Items.Select(SalonServiceResponse.FromResult).ToArray());
}
