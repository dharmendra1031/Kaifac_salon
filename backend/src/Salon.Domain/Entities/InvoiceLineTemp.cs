namespace Salon.Domain.Entities;

public sealed class InvoiceLineTemp : AuditableEntity
{
    public long SalonId { get; set; }
    public long BranchId { get; set; }
    public int PosNo { get; set; }
    public long UserId { get; set; }
    public required string LineKey { get; set; }
    public int DisplayOrder { get; set; }
    public required string LineJson { get; set; }
    public required string DraftContextJson { get; set; }
}
