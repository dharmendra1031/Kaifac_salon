namespace Salon.Application.Features.Services;

public static class ServicePermissionCodes
{
    public const string View = "services.view";
    public const string Manage = "services.manage";
}

public sealed record ServiceCategoryResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    bool IsActive,
    long VersionNumber);

public sealed record ServiceBranchOptionResult(
    long Id,
    string Code,
    string Name,
    bool CanManage);

public sealed record SalonServiceResult(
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
    IReadOnlyCollection<long> ScheduledPriceBranchIds);

public sealed record ServiceBranchPrice(long BranchId, decimal Price);

public sealed record UpdateCurrentBranchServicePriceCommand(
    long ServiceId,
    decimal? Price,
    long VersionNumber);

public sealed record ServiceListResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<ServiceBranchOptionResult> Branches,
     bool CanViewAllBranches,
    bool CanManageServiceMaster,
    IReadOnlyCollection<SalonServiceResult> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CreateServiceCategoryCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder);

public sealed record UpdateServiceCategoryCommand(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    long VersionNumber);

public sealed record ChangeServiceCategoryStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateSalonServiceCommand(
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
    IReadOnlyCollection<ServiceBranchPrice>? BranchPrices = null);

public sealed record UpdateSalonServiceCommand(
    long Id,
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
    IReadOnlyCollection<ServiceBranchPrice>? BranchPrices = null);

public sealed record ChangeSalonServiceStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public interface IServiceManagementService
{
    Task<IReadOnlyCollection<ServiceCategoryResult>> GetCategoriesAsync(
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<ServiceCategoryResult> CreateCategoryAsync(
        CreateServiceCategoryCommand command,
        CancellationToken cancellationToken = default);

    Task<ServiceCategoryResult> UpdateCategoryAsync(
        UpdateServiceCategoryCommand command,
        CancellationToken cancellationToken = default);

    Task<ServiceCategoryResult> ChangeCategoryStatusAsync(
        ChangeServiceCategoryStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<ServiceListResult> GetServicesAsync(
         long? branchId,
        long? categoryId,
        bool includeInactive,
        string? search,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> GetServiceAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> CreateServiceAsync(
        CreateSalonServiceCommand command,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> UpdateServiceAsync(
        UpdateSalonServiceCommand command,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> UpdateCurrentBranchPriceAsync(
        UpdateCurrentBranchServicePriceCommand command,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> ChangeServiceStatusAsync(
        ChangeSalonServiceStatusCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class ServiceManagementValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Service management request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class ServiceManagementNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class ServiceManagementConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class ServiceManagementConcurrencyException()
    : InvalidOperationException("This record was changed by another user. Refresh the page and try again.")
{
}

public sealed class ServiceManagementAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
