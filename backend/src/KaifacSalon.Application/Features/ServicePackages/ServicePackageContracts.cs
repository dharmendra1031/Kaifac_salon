namespace KaifacSalon.Application.Features.ServicePackages;

public sealed record PackageServiceOptionResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal DefaultPrice,
    bool IsActive,
    bool IsCategoryActive);

public sealed record PackageBranchOptionResult(
    Guid Id,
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
    Guid ServiceId,
    int AllowedQuantity,
    int? ValidityDaysOverride,
    int DisplayOrder);

public sealed record ServicePackageBranchInput(
    Guid BranchId,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive);

public sealed record ServicePackageItemResult(
    Guid Id,
    Guid ServiceId,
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
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    decimal? OverridePrice,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo,
    bool IsActive,
    bool IsBranchActive,
    long VersionNumber);

public sealed record ServicePackageResult(
    Guid Id,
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
    Guid Id,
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
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record BranchServicePriceOverrideResult(
    Guid Id,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    Guid ServiceId,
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
    Guid BranchId,
    Guid ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record UpdateBranchServicePriceOverrideCommand(
    Guid Id,
    Guid BranchId,
    Guid ServiceId,
    decimal Price,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    long VersionNumber);

public sealed record ChangeBranchServicePriceOverrideStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public interface IServicePackageManagementService
{
    Task<ServicePackageOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<ServicePackageListResult> GetPackagesAsync(
        Guid? branchId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<ServicePackageResult> GetPackageAsync(
        Guid id,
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
        Guid? branchId,
        Guid? serviceId,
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
