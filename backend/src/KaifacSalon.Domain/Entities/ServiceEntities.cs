namespace KaifacSalon.Domain.Entities;

public sealed class ServiceCategory : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<SalonService> Services { get; set; } = new List<SalonService>();
}

public sealed class SalonService : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid ServiceCategoryId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ServiceCategory Category { get; set; } = null!;
}
