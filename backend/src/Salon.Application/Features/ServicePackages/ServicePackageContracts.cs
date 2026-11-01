namespace Salon.Application.Features.ServicePackages;

public sealed record PackageServiceOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal DefaultPrice,
    bool IsActive,
    bool IsCategoryActive)
{
    public IReadOnlyCollection<long> BranchIds { get; init; } = [];
}

public sealed record PackageBranchOptionResult(
    long Id,
    string Code,
    string Name,
    bool IsActive)
{
    public bool CanManage { get; init; }
}

public sealed record ServicePackageOptionsResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<PackageServiceOptionResult> Services,
    IReadOnlyCollection<PackageBranchOptionResult> Branches)
{
    public bool CanManagePackageMaster { get; init; }
}

public sealed record ServicePackageItemInput(
    long ServiceId,
    int AllowedQuantity,
    int? ValidityDaysOverride,
    int DisplayOrder);

public sealed record ServicePackageBranchInput(
    long BranchId,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive);

public sealed record ServicePackageItemResult(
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
    long VersionNumber);

public sealed record ServicePackageBranchResult(
    long Id,
    long BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive,
    bool IsBranchActive,
    long VersionNumber);

public sealed record ServicePackageResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? BannerImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    int DisplayOrder,
    bool IsActive,
    bool IsOperational,
    string? OperationalBlockReason,
    long VersionNumber,
    IReadOnlyCollection<ServicePackageItemResult> Items,
    IReadOnlyCollection<ServicePackageBranchResult> Branches);

public sealed record ServicePackageListResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ServicePackageResult> Items);

public sealed record CreateServicePackageCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? BannerImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    decimal Price,
    int ValidityDays,
    int DisplayOrder,
    IReadOnlyCollection<ServicePackageItemInput> Items,
    IReadOnlyCollection<ServicePackageBranchInput> Branches);

public sealed record UpdateServicePackageCommand(
    long Id,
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
    IReadOnlyCollection<ServicePackageItemInput> Items,
    IReadOnlyCollection<ServicePackageBranchInput> Branches);

public sealed record ChangeServicePackageStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public sealed record BranchServicePriceOverrideResult(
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
    long VersionNumber);

public sealed record BranchServicePriceOverrideListResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<BranchServicePriceOverrideResult> Items);

public sealed record CreateBranchServicePriceOverrideCommand(
    long BranchId,
    long ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record UpdateBranchServicePriceOverrideCommand(
    long Id,
    long BranchId,
    long ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    long VersionNumber);

public sealed record ChangeBranchServicePriceOverrideStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public interface IServicePackageManagementService
{
    Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<ServicePackageListResult> GetPackagesAsync(
        long? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<ServicePackageResult> GetPackageAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<ServicePackageResult> CreatePackageAsync(
        CreateServicePackageCommand command,
        CancellationToken cancellationToken = default);

    Task<ServicePackageResult> UpdatePackageAsync(
        UpdateServicePackageCommand command,
        CancellationToken cancellationToken = default);

    Task<ServicePackageResult> ChangePackageStatusAsync(
        ChangeServicePackageStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<BranchServicePriceOverrideListResult> GetBranchPriceOverridesAsync(
        long? branchId,
        long? serviceId,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<BranchServicePriceOverrideResult> CreateBranchPriceOverrideAsync(
        CreateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default);

    Task<BranchServicePriceOverrideResult> UpdateBranchPriceOverrideAsync(
        UpdateBranchServicePriceOverrideCommand command,
        CancellationToken cancellationToken = default);

    Task<BranchServicePriceOverrideResult> ChangeBranchPriceOverrideStatusAsync(
        ChangeBranchServicePriceOverrideStatusCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class ServicePackageValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Service package request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class ServicePackageNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class ServicePackageConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class ServicePackageConcurrencyException()
    : InvalidOperationException("This record was changed by another user. Refresh the page and try again.")
{
}

public sealed class ServicePackageAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
