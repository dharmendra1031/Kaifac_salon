namespace KaifacSalon.Domain.Entities;

public sealed class MembershipSubscription : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid MembershipPlanId { get; set; }
    public Guid PurchaseBranchId { get; set; }
    public Guid? RenewedFromSubscriptionId { get; set; }
    public Guid? PurchaseInvoiceId { get; set; }
    public Guid? PurchaseInvoiceLineId { get; set; }
    public string? PurchaseInvoiceLineType { get; set; }

    public required string PlanCodeSnapshot { get; set; }
    public required string PlanNameEnglishSnapshot { get; set; }
    public required string PlanNameArabicSnapshot { get; set; }
    public decimal PlanPriceSnapshot { get; set; }
    public decimal PurchasedPrice { get; set; }
    public decimal PaidAmount { get; set; }
    public int ValidityDaysSnapshot { get; set; }
    public decimal DiscountPercentageSnapshot { get; set; }

    public DateOnly PurchaseDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public Customer Customer { get; set; } = null!;
    public MembershipPlan MembershipPlan { get; set; } = null!;
    public Branch PurchaseBranch { get; set; } = null!;
    public MembershipSubscription? RenewedFromSubscription { get; set; }
    public ICollection<MembershipSubscription> Renewals { get; set; } = new List<MembershipSubscription>();
    public SalonInvoice? PurchaseInvoice { get; set; }
    public InvoiceLine? PurchaseInvoiceLine { get; set; }
}
