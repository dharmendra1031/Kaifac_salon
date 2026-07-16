namespace KaifacSalon.Domain.Entities;

public sealed class SalonInvoice : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public string? InvoiceNumber { get; set; }
    public required string Source { get; set; }
    public Guid? CustomerId { get; set; }
    public string? CustomerCodeSnapshot { get; set; }
    public string? CustomerNameSnapshot { get; set; }
    public string? CustomerMobileSnapshot { get; set; }
    public string? GuestName { get; set; }
    public string? GuestMobileNormalized { get; set; }
    public required string Status { get; set; }
    public required string PaymentStatus { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public DateOnly LocalBusinessDate { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal LineDiscountAmount { get; set; }
    public string? InvoiceDiscountMethodSnapshot { get; set; }
    public decimal? InvoiceDiscountValueSnapshot { get; set; }
    public string? InvoiceDiscountReason { get; set; }
    public decimal InvoiceDiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal RoundingAmount { get; set; }
    public decimal GrandTotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public decimal TipAmount { get; set; }
    public decimal BalanceDueAmount { get; set; }
    public string? Notes { get; set; }
    public string? VoidReason { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public SalonAppointment? Appointment { get; set; }
    public Customer? Customer { get; set; }
    public ICollection<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    public ICollection<InvoiceStatusHistory> StatusHistory { get; set; } =
        new List<InvoiceStatusHistory>();
}

public sealed class InvoiceLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public required string LineType { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ProductId { get; set; }
    public Guid? AppointmentServiceId { get; set; }
    public required string ItemCodeSnapshot { get; set; }
    public required string ItemNameEnglishSnapshot { get; set; }
    public required string ItemNameArabicSnapshot { get; set; }
    public string? UnitOfMeasureSnapshot { get; set; }
    public decimal Quantity { get; set; }
    public decimal CatalogUnitPriceSnapshot { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public string? PriceOverrideReason { get; set; }
    public decimal GrossAmount { get; set; }
    public string? DiscountMethodSnapshot { get; set; }
    public decimal? DiscountValueSnapshot { get; set; }
    public string? DiscountReason { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal NetAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public SalonService? Service { get; set; }
    public Product? Product { get; set; }
    public AppointmentService? AppointmentService { get; set; }
    public ICollection<InvoiceLineEmployee> Employees { get; set; } =
        new List<InvoiceLineEmployee>();
    public ICollection<InvoiceLineTaxComponent> TaxComponents { get; set; } =
        new List<InvoiceLineTaxComponent>();
}

public sealed class InvoiceLineEmployee : Entity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid EmployeeId { get; set; }
    public required string EmployeeCodeSnapshot { get; set; }
    public required string EmployeeNameEnglishSnapshot { get; set; }
    public required string EmployeeNameArabicSnapshot { get; set; }
    public bool IsPrimary { get; set; }
    public required string ContributionMethodSnapshot { get; set; }
    public decimal? ContributionValueSnapshot { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
    public EmployeeProfile Employee { get; set; } = null!;
}

public sealed class InvoiceLineTaxComponent : Entity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid? TaxSchemeId { get; set; }
    public Guid? TaxComponentId { get; set; }
    public required string TaxCodeSnapshot { get; set; }
    public required string TaxNameEnglishSnapshot { get; set; }
    public required string TaxNameArabicSnapshot { get; set; }
    public bool PricesIncludeTaxSnapshot { get; set; }
    public decimal RateSnapshot { get; set; }
    public decimal TaxableAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public int DisplayOrder { get; set; }

    public InvoiceLine InvoiceLine { get; set; } = null!;
}

public sealed class InvoicePayment : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid? ParentPaymentId { get; set; }
    public required string PaymentNumber { get; set; }
    public Guid PaymentMethodId { get; set; }
    public required string PaymentMethodCodeSnapshot { get; set; }
    public required string PaymentMethodNameSnapshot { get; set; }
    public required string Direction { get; set; }
    public required string Status { get; set; }
    public decimal Amount { get; set; }
    public decimal TipAmount { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public string? ProviderCodeSnapshot { get; set; }
    public string? ExternalReference { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime? SettledAtUtc { get; set; }
    public string? Reason { get; set; }
    public string? FailureReason { get; set; }
    public string? MetadataJson { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public InvoicePayment? ParentPayment { get; set; }
    public ICollection<InvoicePayment> Reversals { get; set; } = new List<InvoicePayment>();
}

public sealed class InvoiceStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid InvoiceId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public Guid BranchIdSnapshot { get; set; }
    public string? MetadataJson { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
}

public static class InvoiceSources
{
    public const string Pos = "POS";
    public const string Appointment = "APPOINTMENT";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Pos,
        Appointment
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Paid = "PAID";
    public const string Voided = "VOIDED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Posted,
        Paid,
        Voided
    };

    public static readonly IReadOnlySet<string> Terminal = new HashSet<string>(StringComparer.Ordinal)
    {
        Voided
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
    public static bool IsTerminal(string? value) => value is not null && Terminal.Contains(value);
}

public static class InvoiceSettlementStatuses
{
    public const string Unpaid = "UNPAID";
    public const string PartiallyPaid = "PARTIALLY_PAID";
    public const string Paid = "PAID";
    public const string PartiallyRefunded = "PARTIALLY_REFUNDED";
    public const string Refunded = "REFUNDED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Unpaid,
        PartiallyPaid,
        Paid,
        PartiallyRefunded,
        Refunded
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceLineTypes
{
    public const string Service = "SERVICE";
    public const string Product = "PRODUCT";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Service,
        Product
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceDiscountMethods
{
    public const string Amount = "AMOUNT";
    public const string Percentage = "PERCENTAGE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Amount,
        Percentage
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoicePaymentDirections
{
    public const string Payment = "PAYMENT";
    public const string Refund = "REFUND";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Payment,
        Refund
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoicePaymentStatuses
{
    public const string Pending = "PENDING";
    public const string Succeeded = "SUCCEEDED";
    public const string Failed = "FAILED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Pending,
        Succeeded,
        Failed,
        Cancelled
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InvoiceLifecycle
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [InvoiceStatuses.Draft] = new HashSet<string>(StringComparer.Ordinal)
            {
                InvoiceStatuses.Posted,
                InvoiceStatuses.Voided
            },
            [InvoiceStatuses.Posted] = new HashSet<string>(StringComparer.Ordinal)
            {
                InvoiceStatuses.Paid,
                InvoiceStatuses.Voided
            },
            [InvoiceStatuses.Paid] = new HashSet<string>(StringComparer.Ordinal)
            {
                InvoiceStatuses.Voided
            },
            [InvoiceStatuses.Voided] = new HashSet<string>(StringComparer.Ordinal)
        };

    public static bool CanTransition(string fromStatus, string toStatus) =>
        AllowedTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);

    public static bool CanEditDraft(string status) => status == InvoiceStatuses.Draft;

    public static bool CanCollectPayment(string status) => status == InvoiceStatuses.Posted;

    public static bool CanRefundPayment(string status) => status == InvoiceStatuses.Paid;

    public static bool RequiresNumber(string status) =>
        status == InvoiceStatuses.Posted || status == InvoiceStatuses.Paid;
}
