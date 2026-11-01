using Salon.Application.Features.ServicePackages;

namespace Salon.Api.Endpoints.ServicePackages;

public sealed record ServicePackageItemRequest(
    long ServiceId,
    int AllowedQuantity,
    int? ValidityDaysOverride,
    int DisplayOrder)
{
    public ServicePackageItemInput ToInput() =>
        new(ServiceId, AllowedQuantity, ValidityDaysOverride, DisplayOrder);
}

public sealed record ServicePackageBranchRequest(
    long BranchId,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive)
{
    public ServicePackageBranchInput ToInput() =>
        new(BranchId, OverridePrice, AvailableFrom, AvailableTo, IsActive);
}

public sealed record CreateServicePackageRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? BannerImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    int DisplayOrder,
    IReadOnlyCollection<ServicePackageItemRequest> Items,
    IReadOnlyCollection<ServicePackageBranchRequest> Branches)
{
    public CreateServicePackageCommand ToCommand() =>
        new(
            Code,
            NameEnglish,
            NameArabic,
            BannerImageUrl,
            DescriptionEnglish,
            DescriptionArabic,
            Price,
            ValidityDays,
            DisplayOrder,
            (Items ?? []).Select(item => item.ToInput()).ToArray(),
            (Branches ?? []).Select(item => item.ToInput()).ToArray());
}

public sealed record UpdateServicePackageRequest(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? BannerImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    int DisplayOrder,
    long VersionNumber,
    IReadOnlyCollection<ServicePackageItemRequest> Items,
    IReadOnlyCollection<ServicePackageBranchRequest> Branches)
{
    public UpdateServicePackageCommand ToCommand(long id) =>
        new(
            id,
            Code,
            NameEnglish,
            NameArabic,
            BannerImageUrl,
            DescriptionEnglish,
            DescriptionArabic,
            Price,
            ValidityDays,
            DisplayOrder,
            VersionNumber,
            (Items ?? []).Select(item => item.ToInput()).ToArray(),
            (Branches ?? []).Select(item => item.ToInput()).ToArray());
}

public sealed record ChangeServicePackageStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record CreateBranchServicePriceRequest(
    long BranchId,
    long ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo)
{
    public CreateBranchServicePriceOverrideCommand ToCommand() =>
        new(BranchId, ServiceId, Price, EffectiveFrom, EffectiveTo);
}

public sealed record UpdateBranchServicePriceRequest(
    long BranchId,
    long ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    long VersionNumber)
{
    public UpdateBranchServicePriceOverrideCommand ToCommand(long id) =>
        new(id, BranchId, ServiceId, Price, EffectiveFrom, EffectiveTo, VersionNumber);
}

public sealed record ChangeBranchServicePriceStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record PackageServiceOptionResponse(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal DefaultPrice,
    bool IsActive,
    bool IsCategoryActive)
{
    public IReadOnlyCollection<long> BranchIds { get; init; } = [];

    public static PackageServiceOptionResponse FromResult(PackageServiceOptionResult result) =>
        new(
            result.Id,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.DefaultPrice,
            result.IsActive,
            result.IsCategoryActive)
        {
            BranchIds = result.BranchIds
        };
}

public sealed record PackageBranchOptionResponse(
    long Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanManage)
{
    public static PackageBranchOptionResponse FromResult(PackageBranchOptionResult result) =>
        new(result.Id, result.Code, result.Name, result.IsActive, result.CanManage);
}

public sealed record ServicePackageOptionsResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    bool CanManagePackageMaster,
    IReadOnlyCollection<PackageServiceOptionResponse> Services,
    IReadOnlyCollection<PackageBranchOptionResponse> Branches)
{
    public static ServicePackageOptionsResponse FromResult(ServicePackageOptionsResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.TodayLocalDate,
            result.CanManagePackageMaster,
            result.Services.Select(PackageServiceOptionResponse.FromResult).ToArray(),
            result.Branches.Select(PackageBranchOptionResponse.FromResult).ToArray());
}

public sealed record ServicePackageItemResponse(
    long Id,
    long ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    decimal ServiceDefaultPrice,
    int AllowedQuantity,
    int? ValidityDaysOverride,
    int DisplayOrder,
    bool IsActive,
    bool IsServiceActive,
    long VersionNumber)
{
    public static ServicePackageItemResponse FromResult(ServicePackageItemResult result) =>
        new(
            result.Id,
            result.ServiceId,
            result.ServiceCode,
            result.ServiceNameEnglish,
            result.ServiceNameArabic,
            result.ServiceDefaultPrice,
            result.AllowedQuantity,
            result.ValidityDaysOverride,
            result.DisplayOrder,
            result.IsActive,
            result.IsServiceActive,
            result.VersionNumber);
}

public sealed record ServicePackageBranchResponse(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive,
    bool IsBranchActive,
    long VersionNumber)
{
    public static ServicePackageBranchResponse FromResult(ServicePackageBranchResult result) =>
        new(
            result.Id,
            result.BranchId,
            result.BranchCode,
            result.BranchName,
            result.OverridePrice,
            result.AvailableFrom,
            result.AvailableTo,
            result.IsActive,
            result.IsBranchActive,
            result.VersionNumber);
}

public sealed record ServicePackageResponse(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    int DisplayOrder,
    bool IsActive,
    bool IsOperational,
    string? OperationalBlockReason,
    long VersionNumber,
    IReadOnlyCollection<ServicePackageItemResponse> Items,
    IReadOnlyCollection<ServicePackageBranchResponse> Branches)
{
    public static ServicePackageResponse FromResult(ServicePackageResult result) =>
        new(
            result.Id,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.DescriptionEnglish,
            result.DescriptionArabic,
            result.Price,
            result.ValidityDays,
            result.DisplayOrder,
            result.IsActive,
            result.IsOperational,
            result.OperationalBlockReason,
            result.VersionNumber,
            result.Items.Select(ServicePackageItemResponse.FromResult).ToArray(),
            result.Branches.Select(ServicePackageBranchResponse.FromResult).ToArray());
}

public sealed record ServicePackageListResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ServicePackageResponse> Items)
{
    public static ServicePackageListResponse FromResult(ServicePackageListResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.Items.Select(ServicePackageResponse.FromResult).ToArray());
}

public sealed record BranchServicePriceResponse(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    long ServiceId,
    string ServiceCode,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    decimal DefaultPrice,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive,
    long VersionNumber)
{
    public static BranchServicePriceResponse FromResult(BranchServicePriceOverrideResult result) =>
        new(
            result.Id,
            result.BranchId,
            result.BranchCode,
            result.BranchName,
            result.ServiceId,
            result.ServiceCode,
            result.ServiceNameEnglish,
            result.ServiceNameArabic,
            result.DefaultPrice,
            result.Price,
            result.EffectiveFrom,
            result.EffectiveTo,
            result.IsActive,
            result.VersionNumber);
}

public sealed record BranchServicePriceListResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<BranchServicePriceResponse> Items)
{
    public static BranchServicePriceListResponse FromResult(
        BranchServicePriceOverrideListResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.Items.Select(BranchServicePriceResponse.FromResult).ToArray());
}
