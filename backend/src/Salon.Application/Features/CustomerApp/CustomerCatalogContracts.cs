namespace Salon.Application.Features.CustomerApp;

public sealed record CustomerCatalogBranchResult(
    long Id,
    string Code,
    string Name,
    string? CoverImageUrl);

public sealed record CustomerCatalogServiceResult(
    long Id,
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
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    IReadOnlyCollection<CustomerCatalogServiceResult> Services);

public sealed record CustomerCatalogResult(
    long SalonId,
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
    long SelectedBranchId,
    IReadOnlyCollection<CustomerCatalogBranchResult> Branches,
    IReadOnlyCollection<CustomerCatalogCategoryResult> Categories);

public interface ICustomerCatalogService
{
    Task<CustomerCatalogResult> GetAsync(
        long? branchId,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerCatalogNotFoundException(string message) : Exception(message);
