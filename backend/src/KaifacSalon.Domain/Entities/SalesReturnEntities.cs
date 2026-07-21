namespace KaifacSalon.Domain.Entities;

public sealed class SalesReturn : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid InvoiceId { get; set; }
    public string? ReturnNumber { get; set; }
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
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }

    public SalonInvoice Invoice { get; set; } = null!;
    public ICollection<SalesReturnLine> Lines { get; set; } = new List<SalesReturnLine>();
    public ICollection<SalesReturnStatusHistory> StatusHistory { get; set; } = new List<SalesReturnStatusHistory>();
    public ICollection<InvoicePayment> RefundPayments { get; set; } = new List<InvoicePayment>();
}

public sealed class SalesReturnLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SalesReturnId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public decimal ReturnedQuantity { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal LineAdjustmentAmount { get; set; }
    public decimal InvoiceAdjustmentAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ReturnTotalAmount { get; set; }
    public decimal RestockQuantity { get; set; }
    public required string Disposition { get; set; }
    public string? Reason { get; set; }
    public int DisplayOrder { get; set; }

    public SalesReturn SalesReturn { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;
}

public sealed class SalesReturnStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SalesReturnId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public string? Reason { get; set; }
    public string? MetadataJson { get; set; }

    public SalesReturn SalesReturn { get; set; } = null!;
}
