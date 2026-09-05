using System.ComponentModel.DataAnnotations.Schema;

namespace Salon.Domain.Entities;

public sealed class SalonInvoice : AuditableEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public int PosNo { get; set; } = 1;
    public long? AppointmentId { get; set; }
    public long? CustomerId { get; set; }
    public string? InvoiceNumber { get; set; }
    public required string Source { get; set; }
    public string? CompletionIdempotencyKey { get; set; }
    public string? CompletionRequestHash { get; set; }
    public required string CountryCodeSnapshot { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public string? CashierNameSnapshot { get; set; }
    public string? SalonNameSnapshot { get; set; }
    public string? BranchCodeSnapshot { get; set; }
    public string? BranchNameSnapshot { get; set; }
    public string? BranchPhoneSnapshot { get; set; }
    public string? BranchEmailSnapshot { get; set; }
    public string? BranchAddressLine1Snapshot { get; set; }
    public string? BranchAddressLine2Snapshot { get; set; }
    public string? BranchLocalitySnapshot { get; set; }
    public string? BranchAdministrativeAreaSnapshot { get; set; }
    public string? BranchPostalCodeSnapshot { get; set; }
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
    public string? Notes { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public SalonAppointment? Appointment { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public ICollection<InvoiceAdjustment> Adjustments { get; set; } = new List<InvoiceAdjustment>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    public ICollection<InvoiceStatusHistory> StatusHistory { get; set; } = new List<InvoiceStatusHistory>();
    public ICollection<SalesReturn> Returns { get; set; } = new List<SalesReturn>();

    [NotMapped]
    public string CommercialStatus
    {
        get => Status;
        set => Status = value;
    }

    [NotMapped]
    public ICollection<SalesReturn> SalesReturns => Returns;
}

public sealed class InvoiceLine : AuditableEntity
{
    private long _itemReferenceId;

    public long SalonId { get; set; }
    public long InvoiceId { get; set; }
    public required string LineType { get; set; }
    public long? ServiceId { get; set; }
    public long? ProductId { get; set; }
    public long? MembershipPlanId { get; set; }
    public long? ServicePackageId { get; set; }
    public long? AppointmentServiceId { get; set; }
    public required string ItemCodeSnapshot { get; set; }
    public required string ItemNameEnglishSnapshot { get; set; }
    public required string ItemNameArabicSnapshot { get; set; }
    public string? UnitOfMeasureSnapshot { get; set; }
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

    [NotMapped]
    public long ItemReferenceId
    {
        get => ServiceId ?? ProductId ?? MembershipPlanId ?? ServicePackageId ?? _itemReferenceId;
        set => _itemReferenceId = value;
    }

    [NotMapped]
    public long? AppointmentId { get; set; }

    [NotMapped]
    public string? Notes { get; set; }

    [NotMapped]
    public ICollection<SalesReturnLine> SalesReturnLines => ReturnLines;
}

public sealed class InvoiceAdjustment : AuditableEntity
{
    public long SalonId { get; set; }
    public long InvoiceId { get; set; }
    public long? InvoiceLineId { get; set; }
    public required string Scope { get; set; }
    public required string AdjustmentType { get; set; }
    public required string CalculationMethod { get; set; }
    public decimal RequestedValue { get; set; }
    public decimal CalculatedAmount { get; set; }
    public string? Reason { get; set; }

    [Column("source_membership_subscription_id")]
    public long? MembershipSubscriptionId { get; set; }

    [Column("source_loyalty_transaction_id")]
    public long? LoyaltyTransactionId { get; set; }

    [Column("source_customer_package_id")]
    public long? CustomerPackageId { get; set; }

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

    [NotMapped]
    public long? SourceMembershipSubscriptionId
    {
        get => MembershipSubscriptionId;
        set => MembershipSubscriptionId = value;
    }

    [NotMapped]
    public long? SourceLoyaltyTransactionId
    {
        get => LoyaltyTransactionId;
        set => LoyaltyTransactionId = value;
    }

    [NotMapped]
    public long? SourceCustomerPackageId
    {
        get => CustomerPackageId;
        set => CustomerPackageId = value;
    }

    [NotMapped]
    public MembershipSubscription? SourceMembershipSubscription
    {
        get => MembershipSubscription;
        set => MembershipSubscription = value;
    }

    [NotMapped]
    public LoyaltyTransaction? SourceLoyaltyTransaction
    {
        get => LoyaltyTransaction;
        set => LoyaltyTransaction = value;
    }

    [NotMapped]
    public CustomerPackage? SourceCustomerPackage
    {
        get => CustomerPackage;
        set => CustomerPackage = value;
    }
}

public sealed class InvoiceAdjustmentAllocation : AuditableEntity
{
    public long SalonId { get; set; }
    public long InvoiceId { get; set; }
    public long InvoiceAdjustmentId { get; set; }
    public long InvoiceLineId { get; set; }
    public decimal AllocatedAmount { get; set; }
    public int DisplayOrder { get; set; }

    public InvoiceAdjustment Adjustment { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;

    [NotMapped]
    public string? AdjustmentScope { get; set; }

    [NotMapped]
    public InvoiceAdjustment InvoiceAdjustment
    {
        get => Adjustment;
        set => Adjustment = value;
    }
}

public sealed class InvoiceLineEmployee : AuditableEntity
{
    public long SalonId { get; set; }
    public long InvoiceId { get; set; }
    public long InvoiceLineId { get; set; }
    public long EmployeeId { get; set; }
    public required string EmployeeCodeSnapshot { get; set; }
    public string EmployeeNameEnglishSnapshot { get; set; } = string.Empty;
    public string EmployeeNameArabicSnapshot { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }
    public required string ContributionMethod { get; set; }
    public decimal? ContributionValue { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
    public EmployeeProfile Employee { get; set; } = null!;

    [NotMapped]
    public string? InvoiceLineType { get; set; }

    [NotMapped]
    public required string EmployeeNameSnapshot
    {
        get => EmployeeNameEnglishSnapshot;
        set
        {
            EmployeeNameEnglishSnapshot = value;
            EmployeeNameArabicSnapshot = value;
        }
    }
}

public sealed class InvoiceLineTaxComponent : AuditableEntity
{
    public long SalonId { get; set; }
    public long InvoiceId { get; set; }
    public long InvoiceLineId { get; set; }
    public long? SourceTaxSchemeId { get; set; }
    public long? SourceTaxComponentId { get; set; }
    public required string ComponentCodeSnapshot { get; set; }
    public required string ComponentNameEnglishSnapshot { get; set; }
    public required string ComponentNameArabicSnapshot { get; set; }
    public bool PricesIncludeTaxSnapshot { get; set; }
    public decimal TaxRatePercentage { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public int CalculationOrder { get; set; }
    public int DisplayOrder { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
    public TaxScheme? SourceTaxScheme { get; set; }
    public TaxComponent? SourceTaxComponent { get; set; }

    [NotMapped]
    public long? TaxSchemeId
    {
        get => SourceTaxSchemeId;
        set => SourceTaxSchemeId = value;
    }

    [NotMapped]
    public long? TaxComponentId
    {
        get => SourceTaxComponentId;
        set => SourceTaxComponentId = value;
    }

    [NotMapped]
    public decimal RatePercentageSnapshot
    {
        get => TaxRatePercentage;
        set => TaxRatePercentage = value;
    }

    [NotMapped]
    public TaxScheme? TaxScheme
    {
        get => SourceTaxScheme;
        set => SourceTaxScheme = value;
    }

    [NotMapped]
    public TaxComponent? TaxComponent
    {
        get => SourceTaxComponent;
        set => SourceTaxComponent = value;
    }
}

public sealed class InvoicePayment : AuditableEntity
{
    private string _currencyCodeSnapshot = string.Empty;

    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long InvoiceId { get; set; }
    public long? SalesReturnId { get; set; }
    public long? ParentPaymentId { get; set; }
    public required string PaymentNumber { get; set; }
    public long SalonPaymentMethodId { get; set; }
    public long PaymentMethodId { get; set; }
    public required string MethodCodeSnapshot { get; set; }
    public required string MethodNameSnapshot { get; set; }
    public string? ProviderCodeSnapshot { get; set; }
    public required string Direction { get; set; }
    public required string Status { get; set; }
    public decimal Amount { get; set; }
    public decimal? CashTenderedAmount { get; set; }
    public decimal? CashChangeReturnedAmount { get; set; }

    public required string CurrencyCodeSnapshot
    {
        get => _currencyCodeSnapshot;
        set
        {
            _currencyCodeSnapshot = value;
            if (CurrencyDecimalDigitsSnapshot == 0)
            {
                CurrencyDecimalDigitsSnapshot = string.Equals(value, "KWD", StringComparison.OrdinalIgnoreCase)
                    ? 3
                    : 2;
            }
        }
    }

    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public string? ExternalReference { get; set; }

    [Column("provider_transaction_id")]
    public string? ProviderReference { get; set; }

    [Column("masked_display_value")]
    public string? MaskedDisplayData { get; set; }

    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime InitiatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? SucceededAtUtc { get; set; }
    public DateTime? FailedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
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

    [NotMapped]
    public string? RefundSourceType { get; set; }

    [NotMapped]
    public string? ProviderTransactionId
    {
        get => ProviderReference;
        set => ProviderReference = value;
    }

    [NotMapped]
    public string? MaskedDisplayValue
    {
        get => MaskedDisplayData;
        set => MaskedDisplayData = value;
    }
}

public sealed class InvoicePaymentStatusHistory : Entity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long InvoiceId { get; set; }
    public long InvoicePaymentId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ChangedByUserId { get; set; }
    public string? MetadataJson { get; set; }

    public InvoicePayment InvoicePayment { get; set; } = null!;
}

public sealed class InvoiceStatusHistory : Entity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long InvoiceId { get; set; }
    public required string EventType { get; set; }
    public string? FromCommercialStatus { get; set; }
    public string? ToCommercialStatus { get; set; }
    public string? FromSettlementStatus { get; set; }
    public string? ToSettlementStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ChangedByUserId { get; set; }
    public string? MetadataJson { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;

    [NotMapped]
    public string? FromStatus
    {
        get => EventType == InvoiceStatusEventTypes.Commercial
            ? FromCommercialStatus
            : FromSettlementStatus;
        set
        {
            if (EventType == InvoiceStatusEventTypes.Commercial)
            {
                FromCommercialStatus = value;
                FromSettlementStatus = null;
            }
            else
            {
                FromSettlementStatus = value;
                FromCommercialStatus = null;
            }
        }
    }

    [NotMapped]
    public string? ToStatus
    {
        get => EventType == InvoiceStatusEventTypes.Commercial
            ? ToCommercialStatus
            : ToSettlementStatus;
        set
        {
            if (EventType == InvoiceStatusEventTypes.Commercial)
            {
                ToCommercialStatus = value;
                ToSettlementStatus = null;
            }
            else
            {
                ToSettlementStatus = value;
                ToCommercialStatus = null;
            }
        }
    }
}

public sealed class SalesReturn : AuditableEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long InvoiceId { get; set; }
    public required string ReturnNumber { get; set; }
    public DateOnly LocalBusinessDate { get; set; }
    public required string CountryCodeSnapshot { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public required string Status { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal AdjustmentAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ReturnTotalAmount { get; set; }
    public required string Reason { get; set; }
    public string? IdempotencyKey { get; set; }
    public string? RequestHash { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public ICollection<SalesReturnLine> Lines { get; set; } = new List<SalesReturnLine>();
    public ICollection<SalesReturnStatusHistory> StatusHistory { get; set; } = new List<SalesReturnStatusHistory>();
    public ICollection<InvoicePayment> Refunds { get; set; } = new List<InvoicePayment>();

    [NotMapped]
    public ICollection<InvoicePayment> RefundPayments => Refunds;
}

public sealed class SalesReturnLine : AuditableEntity
{
    private string _reason = string.Empty;

    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long SalesReturnId { get; set; }
    public long InvoiceId { get; set; }
    public long InvoiceLineId { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal AdjustmentAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ReturnTotalAmount { get; set; }
    public decimal RestockQuantity { get; set; }
    public required string Disposition { get; set; }
    public required string Reason
    {
        get => _reason;
        set => _reason = value ?? string.Empty;
    }
    public int DisplayOrder { get; set; }

    public SalesReturn SalesReturn { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;

    [NotMapped]
    public string? InvoiceLineType { get; set; }
}

public sealed class SalesReturnStatusHistory : Entity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public long SalesReturnId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public long? ChangedByUserId { get; set; }
    public string? MetadataJson { get; set; }

    public SalesReturn SalesReturn { get; set; } = null!;
}

public sealed class CustomerPackage : AuditableEntity
{
    private DateOnly _startDate;
    private DateOnly _expiryDate;

    public long SalonId { get; set; }
    public long CustomerId { get; set; }
    public long ServicePackageId { get; set; }
    public long PurchaseBranchId { get; set; }
    public long PurchaseInvoiceId { get; set; }
    public long PurchaseInvoiceLineId { get; set; }
    public required string PackageCodeSnapshot { get; set; }
    public required string PackageNameEnglishSnapshot { get; set; }
    public required string PackageNameArabicSnapshot { get; set; }
    public decimal PackagePriceSnapshot { get; set; }
    public decimal PurchasedPrice { get; set; }
    public int ValidityDaysSnapshot { get; set; }
    public DateOnly PurchaseDate { get; set; }

    public DateOnly StartDate
    {
        get => _startDate;
        set
        {
            _startDate = value;
            RecalculateValidityDays();
        }
    }

    public DateOnly ExpiryDate
    {
        get => _expiryDate;
        set
        {
            _expiryDate = value;
            RecalculateValidityDays();
        }
    }

    public required string Status { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? CancellationReason { get; set; }

    public Customer Customer { get; set; } = null!;
    public ServicePackage ServicePackage { get; set; } = null!;
    public Branch PurchaseBranch { get; set; } = null!;
    public SalonInvoice PurchaseInvoice { get; set; } = null!;
    public InvoiceLine PurchaseInvoiceLine { get; set; } = null!;
    public ICollection<CustomerPackageBalance> Balances { get; set; } = new List<CustomerPackageBalance>();
    public ICollection<CustomerPackageUsageTransaction> UsageTransactions { get; set; } = new List<CustomerPackageUsageTransaction>();

    [NotMapped]
    public string? PurchaseInvoiceLineType { get; set; }

    private void RecalculateValidityDays()
    {
        if (_startDate == default || _expiryDate == default || _expiryDate < _startDate) return;
        ValidityDaysSnapshot = _expiryDate.DayNumber - _startDate.DayNumber + 1;
    }
}

public sealed class CustomerPackageBalance : AuditableEntity
{
    public long SalonId { get; set; }
    public long CustomerPackageId { get; set; }
    public long ServicePackageItemId { get; set; }
    public long ServiceId { get; set; }
    public decimal AllowedQuantitySnapshot { get; set; }
    public decimal ConsumedQuantity { get; set; }
    public decimal ExpiredQuantity { get; set; }
    public decimal CancelledQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
    public DateTime? LastTransactionAtUtc { get; set; }

    public CustomerPackage CustomerPackage { get; set; } = null!;
    public ServicePackageItem ServicePackageItem { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
    public ICollection<CustomerPackageUsageTransaction> UsageTransactions { get; set; } = new List<CustomerPackageUsageTransaction>();

    [NotMapped]
    public long ServicePackageId { get; set; }
}

public sealed class CustomerPackageUsageTransaction : AuditableEntity
{
    public long SalonId { get; set; }
    public long CustomerPackageId { get; set; }
    public long CustomerPackageBalanceId { get; set; }
    public long BranchId { get; set; }
    public long CustomerId { get; set; }
    public long ServiceId { get; set; }
    public long? InvoiceId { get; set; }
    public long? InvoiceLineId { get; set; }
    public long? SalesReturnId { get; set; }
    public long? ReversesTransactionId { get; set; }
    public required string TransactionType { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public required string Reason { get; set; }

    public CustomerPackage CustomerPackage { get; set; } = null!;
    public CustomerPackageBalance CustomerPackageBalance { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
    public SalonInvoice? Invoice { get; set; }
    public InvoiceLine? InvoiceLine { get; set; }
    public SalesReturn? SalesReturn { get; set; }
    public CustomerPackageUsageTransaction? ReversesTransaction { get; set; }
    public ICollection<CustomerPackageUsageTransaction> ReversalTransactions { get; set; } = new List<CustomerPackageUsageTransaction>();

    [NotMapped]
    public string? InvoiceLineType { get; set; }

    [NotMapped]
    public long? InvoiceLineItemReferenceId { get; set; }
}

public static class InvoiceSources
{
    public const string Pos = "POS";
    public const string Appointment = "APPOINTMENT";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Pos, Appointment };
    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Voided = "VOIDED";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Draft, Posted, Voided };
    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceCommercialStatuses
{
    public const string Draft = InvoiceStatuses.Draft;
    public const string Posted = InvoiceStatuses.Posted;
    public const string Voided = InvoiceStatuses.Voided;
    public static readonly IReadOnlySet<string> All = InvoiceStatuses.All;
    public static bool IsSupported(string? value) => InvoiceStatuses.IsSupported(value);
}

public static class InvoiceSettlementStatuses
{
    public const string Unpaid = "UNPAID";
    public const string Paid = "PAID";
    public const string PartiallyRefunded = "PARTIALLY_REFUNDED";
    public const string Refunded = "REFUNDED";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Unpaid, Paid, PartiallyRefunded, Refunded };
    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceLineTypes
{
    public const string Service = "SERVICE";
    public const string Product = "PRODUCT";
    public const string Membership = "MEMBERSHIP";
    public const string Package = "PACKAGE";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Service, Product, Membership, Package };
    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceAdjustmentScopes
{
    public const string Invoice = "INVOICE";
    public const string Line = "LINE";
}

public static class InvoiceAdjustmentTypes
{
    public const string ManualDiscount = "MANUAL_DISCOUNT";
    public const string MembershipDiscount = "MEMBERSHIP_DISCOUNT";
    public const string LoyaltyRedemption = "LOYALTY_REDEMPTION";
    public const string PackageCredit = "PACKAGE_CREDIT";
}

public static class AdjustmentCalculationMethods
{
    public const string Amount = "AMOUNT";
    public const string Percentage = "PERCENTAGE";
}

public static class InvoiceAdjustmentCalculationMethods
{
    public const string Amount = AdjustmentCalculationMethods.Amount;
    public const string Percentage = AdjustmentCalculationMethods.Percentage;
}

public static class InvoicePaymentDirections
{
    public const string Payment = "PAYMENT";
    public const string Refund = "REFUND";
}

public static class InvoiceRefundSourceTypes
{
    public const string SalesReturn = "SALES_RETURN";
    public const string InvoiceVoid = "INVOICE_VOID";
}

public static class InvoicePaymentStatuses
{
    public const string Pending = "PENDING";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";
    public static readonly IReadOnlySet<string> Terminal = new HashSet<string>(StringComparer.Ordinal) { Succeeded, Failed, Cancelled };
    public static bool IsTerminal(string? value) => value is not null && Terminal.Contains(value);
}

public static class PosPaymentMethodCodes
{
    public const string Cash = "CASH";
    public const string Card = "CARD";
    public const string Upi = "UPI";
    public const string Wamd = "WAMD";
    public static readonly IReadOnlySet<string> India = new HashSet<string>(StringComparer.Ordinal) { Cash, Card, Upi };
    public static readonly IReadOnlySet<string> Kuwait = new HashSet<string>(StringComparer.Ordinal) { Cash, Card, Wamd };
}

public static class InvoiceStatusEventTypes
{
    public const string Commercial = "COMMERCIAL";
    public const string Settlement = "SETTLEMENT";
}

public static class SalesReturnStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Voided = "VOIDED";
}

public static class SalesReturnDispositions
{
    public const string Restock = "RESTOCK";
    public const string Damaged = "DAMAGED";
    public const string NoStockEffect = "NO_STOCK_EFFECT";
}

public static class CustomerPackageStatuses
{
    public const string Active = "ACTIVE";
    public const string Consumed = "CONSUMED";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";
}

public static class CustomerPackageUsageTypes
{
    public const string Opening = "OPENING";
    public const string Consume = "CONSUME";
    public const string Reversal = "REVERSAL";
    public const string Expire = "EXPIRE";
    public const string Cancel = "CANCEL";
}

public static class CustomerPackageUsageTransactionTypes
{
    public const string Opening = CustomerPackageUsageTypes.Opening;
    public const string Consume = CustomerPackageUsageTypes.Consume;
    public const string Reversal = CustomerPackageUsageTypes.Reversal;
    public const string Expire = CustomerPackageUsageTypes.Expire;
    public const string Cancel = CustomerPackageUsageTypes.Cancel;
}
