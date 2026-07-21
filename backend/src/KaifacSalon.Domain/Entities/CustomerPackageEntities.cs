namespace KaifacSalon.Domain.Entities;

public sealed class CustomerPackage : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ServicePackageId { get; set; }
    public Guid PurchaseBranchId { get; set; }
    public Guid PurchaseInvoiceId { get; set; }
    public Guid PurchaseInvoiceLineId { get; set; }
    public required string PackageCodeSnapshot { get; set; }
    public required string PackageNameEnglishSnapshot { get; set; }
    public required string PackageNameArabicSnapshot { get; set; }
    public decimal PurchasePriceSnapshot { get; set; }
    public int ValidityDaysSnapshot { get; set; }
    public DateOnly PurchaseDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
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
}

public sealed class CustomerPackageBalance : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerPackageId { get; set; }
    public Guid ServicePackageItemId { get; set; }
    public Guid ServiceId { get; set; }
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
}

public sealed class CustomerPackageUsageTransaction : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerPackageId { get; set; }
    public Guid CustomerPackageBalanceId { get; set; }
    public Guid BranchId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid InvoiceId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid? SalesReturnId { get; set; }
    public required string TransactionType { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public Guid? ReversesTransactionId { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public string? Reason { get; set; }

    public CustomerPackage CustomerPackage { get; set; } = null!;
    public CustomerPackageBalance CustomerPackageBalance { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
    public SalonInvoice Invoice { get; set; } = null!;
    public InvoiceLine InvoiceLine { get; set; } = null!;
    public SalesReturn? SalesReturn { get; set; }
    public CustomerPackageUsageTransaction? ReversesTransaction { get; set; }
    public ICollection<CustomerPackageUsageTransaction> ReversalTransactions { get; set; } =
        new List<CustomerPackageUsageTransaction>();
}
