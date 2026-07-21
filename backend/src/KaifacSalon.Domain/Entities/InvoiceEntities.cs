namespace KaifacSalon.Domain.Entities;

public sealed class SalonInvoice : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? CustomerId { get; set; }
    public string? InvoiceNumber { get; set; }
    public required string Source { get; set; }
    public string? CompletionIdempotencyKey { get; set; }
    public string? CompletionRequestHash { get; set; }
    public required string CountryCodeSnapshot { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public string? CustomerCodeSnapshot { get; set; }
    public string? CustomerNameSnapshot { get; set; }
    public string? CustomerMobileSnapshot { get; set; }
    public string? GuestName { get; set; }
    public string? GuestMobileNormalized { get; set; }
    public DateOnly LocalBusinessDate { get; set; }
    public required string Status { get; set; }
    public required string SettlementStatus { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal LineAdjustmentAmount { get; set; }
    public decimal InvoiceAdjustmentAmount { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal RoundingAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal BalanceDueAmount { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }
    public string? Notes { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public SalonAppointment? Appointment { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public ICollection<InvoiceAdjustment> Adjustments { get; set; } = new List<InvoiceAdjustment>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    public ICollection<InvoiceStatusHistory> StatusHistory { get; set; } = new List<InvoiceStatusHistory>();
    public ICollection<SalesReturn> SalesReturns { get; set; } = new List<SalesReturn>();
}

public sealed class InvoiceLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public required string LineType { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? MembershipPlanId { get; set; }
    public Guid? ServicePackageId { get; set; }
    public Guid? AppointmentServiceId { get; set; }
    public required string ItemCodeSnapshot { get; set; }
    public required string ItemNameEnglishSnapshot { get; set; }
    public required string ItemNameArabicSnapshot { get; set; }
    public required string UnitOfMeasureSnapshot { get; set; }
    public decimal Quantity { get; set; }
    public decimal CatalogUnitPriceSnapshot { get; set; }
    public decimal ChargedUnitPriceSnapshot { get; set; }
    public string? PriceOverrideReason { get; set; }
    public decimal? ProductUnitCostSnapshot { get; set; }
    public decimal? ProductTotalCostSnapshot { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal LineAdjustmentAmount { get; set; }
    public decimal AllocatedInvoiceAdjustmentAmount { get; set; }
    public decimal DiscountedAmount { get; set; }
    public decimal TaxableBaseAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal LineTotalAmount { get; set; }
    public bool PricesIncludeTaxSnapshot { get; set; }
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public SalonService? Service { get; set; }
    public Product? Product { get; set; }
    public MembershipPlan? MembershipPlan { get; set; }
    public ServicePackage? ServicePackage { get; set; }
    public AppointmentService? AppointmentService { get; set; }
    public ICollection<InvoiceAdjustment> LineAdjustments { get; set; } = new List<InvoiceAdjustment>();
    public ICollection<InvoiceAdjustmentAllocation> AdjustmentAllocations { get; set; } = new List<InvoiceAdjustmentAllocation>();
    public ICollection<InvoiceLineEmployee> Employees { get; set; } = new List<InvoiceLineEmployee>();
    public ICollection<InvoiceLineTaxComponent> TaxComponents { get; set; } = new List<InvoiceLineTaxComponent>();
    public ICollection<SalesReturnLine> ReturnLines { get; set; } = new List<SalesReturnLine>();
}

public sealed class InvoiceAdjustment : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid? InvoiceLineId { get; set; }
    public required string Scope { get; set; }
    public required string AdjustmentType { get; set; }
    public required string CalculationMethod { get; set; }
    public decimal RequestedValue { get; set; }
    public decimal CalculatedAmount { get; set; }
    public string? Reason { get; set; }
    public Guid? MembershipSubscriptionId { get; set; }
    public Guid? LoyaltyTransactionId { get; set; }
    public Guid? CustomerPackageId { get; set; }
    public long? LoyaltyPointsSnapshot { get; set; }
    public decimal? LoyaltyConversionRateSnapshot { get; set; }
    public decimal? PackageCoveredQuantitySnapshot { get; set; }
    public int DisplayOrder { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public InvoiceLine? InvoiceLine { get; set; }
    public MembershipSubscription? MembershipSubscription { get; set; }
    public LoyaltyTransaction? LoyaltyTransaction { get; set; }
    public CustomerPackage? CustomerPackage { get; set; }
    public ICollection<InvoiceAdjustmentAllocation> Allocations { get; set; } = new List<InvoiceAdjustmentAllocation>();
}

public sealed class InvoiceAdjustmentAllocation : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceAdjustmentId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public decimal AllocatedAmount { get; set; }
    public int DisplayOrder { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public InvoiceAdjustment InvoiceAdjustment { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;
}

public sealed class InvoiceLineEmployee : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid EmployeeId { get; set; }
    public required string EmployeeCodeSnapshot { get; set; }
    public required string EmployeeNameEnglishSnapshot { get; set; }
    public required string EmployeeNameArabicSnapshot { get; set; }
    public bool IsPrimary { get; set; }
    public required string ContributionMethod { get; set; }
    public decimal? ContributionValue { get; set; }
    public int DisplayOrder { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
    public EmployeeProfile Employee { get; set; } = null!;
}

public sealed class InvoiceLineTaxComponent : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid? TaxSchemeId { get; set; }
    public Guid? TaxComponentId { get; set; }
    public required string TaxCodeSnapshot { get; set; }
    public required string TaxNameEnglishSnapshot { get; set; }
    public required string TaxNameArabicSnapshot { get; set; }
    public bool PricesIncludeTaxSnapshot { get; set; }
    public decimal RatePercentageSnapshot { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public int CalculationOrder { get; set; }
    public int DisplayOrder { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
    public TaxScheme? TaxScheme { get; set; }
    public TaxComponent? TaxComponent { get; set; }
}

public sealed class InvoicePayment : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid? SalesReturnId { get; set; }
    public Guid? ParentPaymentId { get; set; }
    public required string PaymentNumber { get; set; }
    public Guid SalonPaymentMethodId { get; set; }
    public Guid PaymentMethodId { get; set; }
    public required string MethodCodeSnapshot { get; set; }
    public required string MethodNameSnapshot { get; set; }
    public string? ProviderCodeSnapshot { get; set; }
    public required string Direction { get; set; }
    public required string Status { get; set; }
    public decimal Amount { get; set; }
    public decimal? CashTenderedAmount { get; set; }
    public decimal? CashChangeReturnedAmount { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public string? ExternalReference { get; set; }
    public string? ProviderTransactionId { get; set; }
    public string? MaskedDisplayData { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime AttemptedAtUtc { get; set; }
    public DateTime? ProcessedAtUtc { get; set; }
    public string? Reason { get; set; }
    public string? FailureReason { get; set; }
    public string? MetadataJson { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public SalesReturn? SalesReturn { get; set; }
    public InvoicePayment? ParentPayment { get; set; }
    public ICollection<InvoicePayment> Refunds { get; set; } = new List<InvoicePayment>();
    public SalonPaymentMethod SalonPaymentMethod { get; set; } = null!;
    public PaymentMethodCatalog PaymentMethod { get; set; } = null!;
    public ICollection<InvoicePaymentStatusHistory> StatusHistory { get; set; } = new List<InvoicePaymentStatusHistory>();
}

public sealed class InvoicePaymentStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoicePaymentId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public string? ProviderReference { get; set; }
    public string? MetadataJson { get; set; }

    public InvoicePayment InvoicePayment { get; set; } = null!;
}

public sealed class InvoiceStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public required string EventType { get; set; }
    public string? PreviousCommercialStatus { get; set; }
    public string? NewCommercialStatus { get; set; }
    public string? PreviousSettlementStatus { get; set; }
    public string? NewSettlementStatus { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public string? MetadataJson { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
}
