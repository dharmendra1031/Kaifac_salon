namespace Salon.Domain.Entities;

public sealed class CountryProfile : MasterEntity
{
    public required string CountryCode { get; set; }
    public required string CountryName { get; set; }
    public required string DefaultCurrencyCode { get; set; }
    public required string DefaultCurrencySymbol { get; set; }
    public int DefaultCurrencyDecimalDigits { get; set; }
    public required string DefaultTimeZoneId { get; set; }
    public required string DefaultLanguageCode { get; set; }
    public required string PhoneCountryCode { get; set; }
    public int? PhoneMinLength { get; set; }
    public int? PhoneMaxLength { get; set; }
    public required string DateFormat { get; set; }
    public required string TimeFormat { get; set; }
    public int WeekStartDay { get; set; }
    public int FiscalYearStartMonth { get; set; } = 1;
    public int FiscalYearStartDay { get; set; } = 1;
    public string? DefaultTaxSystemCode { get; set; }
    public ICollection<Salon> Salons { get; set; } = new List<Salon>();
}

public sealed class Language : MasterEntity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public required string NativeName { get; set; }
    public bool IsRightToLeft { get; set; }
    public ICollection<SalonLanguage> Salons { get; set; } = new List<SalonLanguage>();
}

public sealed class Salon : MasterEntity
{
    public long CountryProfileId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? LogoUrl { get; set; }
    public string? BusinessPhone { get; set; }
    public string? BusinessEmail { get; set; }
    public CountryProfile CountryProfile { get; set; } = null!;
    public SalonSettings Settings { get; set; } = null!;
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<SalonLanguage> Languages { get; set; } = new List<SalonLanguage>();
}

public sealed class SalonSettings : AuditableEntity
{
    public long SalonId { get; set; }
    public required string CountryCode { get; set; }
    public required string CurrencyCode { get; set; }
    public required string CurrencySymbol { get; set; }
    public int CurrencyDecimalDigits { get; set; }
    public required string TimeZoneId { get; set; }
    public required string DefaultLanguageCode { get; set; }
    public required string DateFormat { get; set; }
    public required string TimeFormat { get; set; }
    public int WeekStartDay { get; set; }
    public int FiscalYearStartMonth { get; set; } = 1;
    public int FiscalYearStartDay { get; set; } = 1;
    public required string InvoiceRoundingMode { get; set; }
    public int InvoiceRoundingDecimalDigits { get; set; }
    public bool IsTaxEnabled { get; set; }
    public bool PricesIncludeTax { get; set; }
    public Salon Salon { get; set; } = null!;
}

public sealed class Branch : MasterEntity
{
    public long SalonId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public int PosNo { get; set; } = 1;
    // Independent monthly KWD revenue goal. Null means no branch target configured.
    public decimal? MonthlySalesTarget { get; set; }
    public string? CoverImageUrl { get; set; }
    public string? GalleryImageUrlsJson { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Locality { get; set; }
    public string? AdministrativeArea { get; set; }
    public string? PostalCode { get; set; }
    public string? CountryCode { get; set; }
    public required string TimeZoneId { get; set; }
    public Salon Salon { get; set; } = null!;
    public BranchSettings Settings { get; set; } = null!;
}

public sealed class BranchSettings : AuditableEntity
{
    public long BranchId { get; set; }
    public string? CurrencyCode { get; set; }
    public string? CurrencySymbol { get; set; }
    public int? CurrencyDecimalDigits { get; set; }
    public string? TimeZoneId { get; set; }
    public string? DateFormat { get; set; }
    public string? TimeFormat { get; set; }
    public string? InvoiceRoundingMode { get; set; }
    public int? InvoiceRoundingDecimalDigits { get; set; }
    public bool? IsTaxEnabled { get; set; }
    public bool? PricesIncludeTax { get; set; }
    public Branch Branch { get; set; } = null!;
}

public sealed class SalonLanguage
{
    public long SalonId { get; set; }
    public long LanguageId { get; set; }
    public bool IsDefault { get; set; }
    public bool IsRequired { get; set; }
    public bool IsEnabled { get; set; } = true;
    public Salon Salon { get; set; } = null!;
    public Language Language { get; set; } = null!;
}
