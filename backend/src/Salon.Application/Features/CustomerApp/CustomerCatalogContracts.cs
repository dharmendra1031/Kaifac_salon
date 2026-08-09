namespace Salon.Application.Features.CustomerApp;

public sealed record CustomerCatalogBranchResult(
    Guid Id,
    string Code,
    string Name,
    string? CoverImageUrl);

public sealed record CustomerCatalogServiceResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? DescriptionEnglish,
    string? DescriptionArabic,
    string? ImageUrl,
    int DurationMinutes,
    decimal Price,
    decimal? AverageRating = null,
    int ReviewCount = 0,
    bool IsBookable = false);

public sealed record CustomerCatalogCategoryResult(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    IReadOnlyCollection<CustomerCatalogServiceResult> Services);

public sealed record CustomerCatalogResult(
    Guid SalonId,
    string SalonName,
    string? LogoUrl,
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    string DateFormat,
    string TimeFormat,
    int WeekStartDay,
    bool IsTaxEnabled,
    bool PricesIncludeTax,
    Guid SelectedBranchId,
    IReadOnlyCollection<CustomerCatalogBranchResult> Branches,
    IReadOnlyCollection<CustomerCatalogCategoryResult> Categories);

public interface ICustomerCatalogService
{
    Task<CustomerCatalogResult> GetAsync(
        Guid? branchId,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerCatalogNotFoundException(string message) : Exception(message);
