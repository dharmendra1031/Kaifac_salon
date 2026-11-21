using Salon.Application.Features.Services;

namespace Salon.Api.Endpoints.Services;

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
    public UpdateServiceCategoryCommand ToCommand(long id) =>
        new(id, Code, NameEnglish, NameArabic, DisplayOrder, VersionNumber);
}

public sealed record ChangeServiceStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record UpdateCurrentBranchServicePriceRequest(
    decimal? Price,
    long VersionNumber);

public sealed record CreateSalonServiceRequest(
    long CategoryId,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder,
    IReadOnlyCollection<long> BranchIds,
    IReadOnlyCollection<ServiceBranchPrice>? BranchPrices = null)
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
            DisplayOrder,
            BranchIds,
            BranchPrices);
}

public sealed record UpdateSalonServiceRequest(
    long CategoryId,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder,
    IReadOnlyCollection<long> BranchIds,
    long VersionNumber,
    IReadOnlyCollection<ServiceBranchPrice>? BranchPrices = null)
{
    public UpdateSalonServiceCommand ToCommand(long id) =>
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
            BranchIds,
            VersionNumber,
            BranchPrices);
}

public sealed record ServiceCategoryResponse(
    long Id,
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

public sealed record ServiceBranchOptionResponse(
    long Id,
    string Code,
    string Name,
    bool CanManage)
{
    public static ServiceBranchOptionResponse FromResult(ServiceBranchOptionResult result) =>
        new(result.Id, result.Code, result.Name, result.CanManage);
}

public sealed record SalonServiceResponse(
    long Id,
    long CategoryId,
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
    IReadOnlyCollection<long> BranchIds,
    bool IsActive,
    long VersionNumber,
    IReadOnlyCollection<ServiceBranchPrice> BranchPrices,
    IReadOnlyCollection<long> ScheduledPriceBranchIds)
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
            result.BranchIds,
            result.IsActive,
            result.VersionNumber,
            result.BranchPrices,
            result.ScheduledPriceBranchIds);
}

public sealed record ServiceListResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ServiceBranchOptionResponse> Branches,
     bool CanViewAllBranches,
    bool CanManageServiceMaster,
    IReadOnlyCollection<SalonServiceResponse> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static ServiceListResponse FromResult(ServiceListResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.Branches.Select(ServiceBranchOptionResponse.FromResult).ToArray(),
              result.CanViewAllBranches,
            result.CanManageServiceMaster,
            result.Items.Select(SalonServiceResponse.FromResult).ToArray(),
            result.Page,
            result.PageSize,
            result.TotalCount);
}
