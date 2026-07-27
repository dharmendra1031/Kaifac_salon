namespace KaifacSalon.Domain.Entities;

public sealed class MembershipPlan : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? ArtworkUrl { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public decimal Price { get; set; }
    public int ValidityDays { get; set; }
    public decimal DiscountPercentage { get; set; }
    public int DisplayOrder { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<BranchMembershipPlan> BranchAvailability { get; set; } =
        new List<BranchMembershipPlan>();
}

public sealed class BranchMembershipPlan : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid MembershipPlanId { get; set; }
    public decimal? OverridePrice { get; set; }
    public Branch Branch { get; set; } = null!;
    public MembershipPlan MembershipPlan { get; set; } = null!;
}
