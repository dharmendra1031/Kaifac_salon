namespace KaifacSalon.Domain.Entities;

public sealed class LoyaltyAccount : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public long CurrentPoints { get; set; }
    public DateTime? LastTransactionAtUtc { get; set; }

    public Customer Customer { get; set; } = null!;
    public ICollection<LoyaltyTransaction> Transactions { get; set; } =
        new List<LoyaltyTransaction>();
}

public sealed class LoyaltyTransaction : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid LoyaltyAccountId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? ReversesTransactionId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? InvoiceLineId { get; set; }
    public Guid? SalesReturnId { get; set; }

    public required string TransactionType { get; set; }
    public long PointsDelta { get; set; }
    public long BalanceBefore { get; set; }
    public long BalanceAfter { get; set; }
    public required string SourceType { get; set; }
    public string? ReferenceType { get; set; }
    public string? ReferenceId { get; set; }
    public required string Reason { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime OccurredAtUtc { get; set; }

    public LoyaltyAccount LoyaltyAccount { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public LoyaltyTransaction? ReversesTransaction { get; set; }
    public ICollection<LoyaltyTransaction> ReversalTransactions { get; set; } =
        new List<LoyaltyTransaction>();
    public SalonInvoice? Invoice { get; set; }
    public InvoiceLine? InvoiceLine { get; set; }
    public SalesReturn? SalesReturn { get; set; }
}
