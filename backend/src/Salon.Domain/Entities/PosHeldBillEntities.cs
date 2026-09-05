namespace Salon.Domain.Entities;

/// <summary>
/// Durable POS checkout snapshot. A held bill is not an invoice and never posts
/// stock, tax, payment or accounting entries until a real POS sale completes.
/// </summary>
public sealed class PosHeldBill : AuditableEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public required string Label { get; set; }
    public int SchemaVersion { get; set; }
    public required string DraftJson { get; set; }
    public string? ContextJson { get; set; }
    public int ItemCount { get; set; }
    public string? GuestNameSnapshot { get; set; }
    public string? GuestMobileSnapshot { get; set; }
    public string Status { get; set; } = PosHeldBillStatuses.Active;
    public DateTime? ConsumedAtUtc { get; set; }
    public long? ConsumedInvoiceId { get; set; }
    public DateTime? DiscardedAtUtc { get; set; }
    public long? DiscardedByUserId { get; set; }
}

public static class PosHeldBillStatuses
{
    public const string Active = "ACTIVE";
    public const string Consumed = "CONSUMED";
    public const string Discarded = "DISCARDED";
}
