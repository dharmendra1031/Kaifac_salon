namespace Salon.Domain.Entities;

public sealed class ServiceCategory : MasterEntity
{
    public long SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<SalonService> Services { get; set; } = new List<SalonService>();
}

public sealed class SalonService : MasterEntity
{
    public long SalonId { get; set; }
    public long ServiceCategoryId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? ImageUrl { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ServiceCategory Category { get; set; } = null!;
    public ICollection<BranchServiceAvailability> BranchAvailability { get; set; } = new List<BranchServiceAvailability>();
    public ICollection<ServicePackageItem> PackageItems { get; set; } = new List<ServicePackageItem>();
    public ICollection<BranchServicePriceOverride> BranchPriceOverrides { get; set; } = new List<BranchServicePriceOverride>();
}

public sealed class BranchServiceAvailability : MasterEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long ServiceId { get; set; }
    public Branch Branch { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
}

public sealed class ServicePackage : MasterEntity
{
    public long SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? BannerImageUrl { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public decimal Price { get; set; }
    public int ValidityDays { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<ServicePackageItem> Items { get; set; } = new List<ServicePackageItem>();
    public ICollection<BranchServicePackage> BranchAvailability { get; set; } = new List<BranchServicePackage>();
}

public sealed class ServicePackageItem : MasterEntity
{
    public long SalonId { get; set; }
    public long ServicePackageId { get; set; }
    public long ServiceId { get; set; }
    public int AllowedQuantity { get; set; }
    public int? ValidityDaysOverride { get; set; }
    public int DisplayOrder { get; set; }
    public ServicePackage Package { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
}

public sealed class BranchServicePackage : MasterEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long ServicePackageId { get; set; }
    public decimal? OverridePrice { get; set; }
    public DateOnly? AvailableFrom { get; set; }
    public DateOnly? AvailableTo { get; set; }
    public Branch Branch { get; set; } = null!;
    public ServicePackage Package { get; set; } = null!;
}

public sealed class BranchServicePriceOverride : MasterEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long ServiceId { get; set; }
    public decimal Price { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public Branch Branch { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
}
