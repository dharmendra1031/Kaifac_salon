namespace KaifacSalon.Application.Features.Services;

public static class ServicePermissionCodes
{
    public const string View = "services.view";
    public const string Manage = "services.manage";
}

public sealed record ServiceCategoryResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    bool IsActive,
    long VersionNumber);

public sealed record SalonServiceResult(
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
    long VersionNumber);

public sealed record ServiceListResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<SalonServiceResult> Items);

public sealed record CreateServiceCategoryCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder);

public sealed record UpdateServiceCategoryCommand(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    int DisplayOrder,
    long VersionNumber);

public sealed record ChangeServiceCategoryStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateSalonServiceCommand(
    Guid CategoryId,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ImageUrl,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    int DurationMinutes,
    decimal Price,
    int DisplayOrder);

public sealed record UpdateSalonServiceCommand(
    Guid Id,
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
    long VersionNumber);

public sealed record ChangeSalonServiceStatusCommand(
    Guid Id,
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
        Guid? categoryId,
        bool includeInactive,
        string? search,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> GetServiceAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> CreateServiceAsync(
        CreateSalonServiceCommand command,
        CancellationToken cancellationToken = default);

    Task<SalonServiceResult> UpdateServiceAsync(
        UpdateSalonServiceCommand command,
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
