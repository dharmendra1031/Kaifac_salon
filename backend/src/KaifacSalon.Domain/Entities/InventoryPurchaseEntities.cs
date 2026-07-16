namespace KaifacSalon.Domain.Entities;

public sealed class Supplier : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? ContactPerson { get; set; }
    public string? MobileNormalized { get; set; }
    public string? EmailNormalized { get; set; }
    public string? TaxRegistrationNumber { get; set; }
    public string? AddressEnglish { get; set; }
    public string? AddressArabic { get; set; }
    public int PaymentTermsDays { get; set; }
    public string? Notes { get; set; }

    public Salon Salon { get; set; } = null!;
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
}

public sealed class PurchaseOrder : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid SupplierId { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public required string Status { get; set; }
    public required string SupplierCodeSnapshot { get; set; }
    public required string SupplierNameEnglishSnapshot { get; set; }
    public required string SupplierNameArabicSnapshot { get; set; }
    public string? SupplierMobileSnapshot { get; set; }
    public string? SupplierTaxRegistrationSnapshot { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public DateOnly LocalOrderDate { get; set; }
    public DateOnly? ExpectedDeliveryDate { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public string? RejectionReason { get; set; }
    public string? CancellationReason { get; set; }
    public string? CloseReason { get; set; }
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public ICollection<PurchaseOrderLine> Lines { get; set; } = new List<PurchaseOrderLine>();
    public ICollection<PurchaseOrderStatusHistory> StatusHistory { get; set; } =
        new List<PurchaseOrderStatusHistory>();
    public ICollection<GoodsReceipt> GoodsReceipts { get; set; } = new List<GoodsReceipt>();
}

public sealed class PurchaseOrderLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid ProductId { get; set; }
    public required string ProductCodeSnapshot { get; set; }
    public required string ProductNameEnglishSnapshot { get; set; }
    public required string ProductNameArabicSnapshot { get; set; }
    public required string UnitOfMeasureSnapshot { get; set; }
    public decimal OrderedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal UnitCostSnapshot { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public ICollection<GoodsReceiptLine> GoodsReceiptLines { get; set; } =
        new List<GoodsReceiptLine>();
}

public sealed class PurchaseOrderStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public Guid BranchIdSnapshot { get; set; }
    public string? MetadataJson { get; set; }

    public PurchaseOrder PurchaseOrder { get; set; } = null!;
}

public sealed class GoodsReceipt : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid SupplierId { get; set; }
    public string? ReceiptNumber { get; set; }
    public required string Status { get; set; }
    public string? SupplierInvoiceNumber { get; set; }
    public DateOnly? SupplierInvoiceDate { get; set; }
    public DateOnly LocalReceiptDate { get; set; }
    public required string CurrencyCodeSnapshot { get; set; }
    public int CurrencyDecimalDigitsSnapshot { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime? PostedAtUtc { get; set; }
    public DateTime? VoidedAtUtc { get; set; }
    public string? VoidReason { get; set; }
    public Guid? PostedStockTransactionId { get; set; }
    public Guid? ReversalStockTransactionId { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Supplier Supplier { get; set; } = null!;
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public StockTransaction? PostedStockTransaction { get; set; }
    public StockTransaction? ReversalStockTransaction { get; set; }
    public ICollection<GoodsReceiptLine> Lines { get; set; } = new List<GoodsReceiptLine>();
    public ICollection<GoodsReceiptStatusHistory> StatusHistory { get; set; } =
        new List<GoodsReceiptStatusHistory>();
}

public sealed class GoodsReceiptLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid GoodsReceiptId { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid PurchaseOrderLineId { get; set; }
    public Guid ProductId { get; set; }
    public required string ProductCodeSnapshot { get; set; }
    public required string ProductNameEnglishSnapshot { get; set; }
    public required string ProductNameArabicSnapshot { get; set; }
    public required string UnitOfMeasureSnapshot { get; set; }
    public decimal AcceptedQuantity { get; set; }
    public decimal RejectedQuantity { get; set; }
    public decimal UnitCostSnapshot { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int DisplayOrder { get; set; }
    public string? RejectionReason { get; set; }
    public string? Notes { get; set; }

    public GoodsReceipt GoodsReceipt { get; set; } = null!;
    public PurchaseOrderLine PurchaseOrderLine { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public sealed class GoodsReceiptStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid GoodsReceiptId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public Guid BranchIdSnapshot { get; set; }
    public string? MetadataJson { get; set; }

    public GoodsReceipt GoodsReceipt { get; set; } = null!;
}

public sealed class StockTransaction : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public required string TransactionNumber { get; set; }
    public required string TransactionType { get; set; }
    public DateOnly LocalBusinessDate { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public required string SourceReferenceType { get; set; }
    public Guid? SourceReferenceId { get; set; }
    public string? SourceReferenceNumber { get; set; }
    public Guid? ReversesTransactionId { get; set; }
    public string? Reason { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime PostedAtUtc { get; set; }
    public Guid? PostedByUserId { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public StockTransaction? ReversesTransaction { get; set; }
    public ICollection<StockTransaction> ReversalTransactions { get; set; } =
        new List<StockTransaction>();
    public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();
}

public sealed class StockMovement : Entity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public Guid StockTransactionId { get; set; }
    public Guid ProductId { get; set; }
    public Guid? SourceLineId { get; set; }
    public decimal QuantityDelta { get; set; }
    public decimal QuantityBefore { get; set; }
    public decimal QuantityAfter { get; set; }
    public decimal UnitCostSnapshot { get; set; }
    public decimal AverageCostBefore { get; set; }
    public decimal AverageCostAfter { get; set; }
    public DateTime OccurredAtUtc { get; set; }

    public Branch Branch { get; set; } = null!;
    public Product Product { get; set; } = null!;
    public StockTransaction StockTransaction { get; set; } = null!;
}

public sealed class InventoryTransfer : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid SourceBranchId { get; set; }
    public Guid DestinationBranchId { get; set; }
    public string? TransferNumber { get; set; }
    public required string Status { get; set; }
    public DateOnly LocalTransferDate { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? ShippedAtUtc { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public Guid? OutboundStockTransactionId { get; set; }
    public Guid? InboundStockTransactionId { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch SourceBranch { get; set; } = null!;
    public Branch DestinationBranch { get; set; } = null!;
    public StockTransaction? OutboundStockTransaction { get; set; }
    public StockTransaction? InboundStockTransaction { get; set; }
    public ICollection<InventoryTransferLine> Lines { get; set; } =
        new List<InventoryTransferLine>();
    public ICollection<InventoryTransferStatusHistory> StatusHistory { get; set; } =
        new List<InventoryTransferStatusHistory>();
}

public sealed class InventoryTransferLine : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid InventoryTransferId { get; set; }
    public Guid ProductId { get; set; }
    public required string ProductCodeSnapshot { get; set; }
    public required string ProductNameEnglishSnapshot { get; set; }
    public required string ProductNameArabicSnapshot { get; set; }
    public required string UnitOfMeasureSnapshot { get; set; }
    public decimal RequestedQuantity { get; set; }
    public decimal ShippedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal UnitCostSnapshot { get; set; }
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }

    public InventoryTransfer InventoryTransfer { get; set; } = null!;
    public Product Product { get; set; } = null!;
}

public sealed class InventoryTransferStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid InventoryTransferId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public Guid? BranchIdSnapshot { get; set; }
    public string? MetadataJson { get; set; }

    public InventoryTransfer InventoryTransfer { get; set; } = null!;
}

public static class PurchaseOrderStatuses
{
    public const string Draft = "DRAFT";
    public const string Submitted = "SUBMITTED";
    public const string Approved = "APPROVED";
    public const string PartiallyReceived = "PARTIALLY_RECEIVED";
    public const string Received = "RECEIVED";
    public const string Closed = "CLOSED";
    public const string Rejected = "REJECTED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Submitted,
        Approved,
        PartiallyReceived,
        Received,
        Closed,
        Rejected,
        Cancelled
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class PurchaseOrderLifecycle
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [PurchaseOrderStatuses.Draft] = new HashSet<string>(StringComparer.Ordinal)
            {
                PurchaseOrderStatuses.Submitted,
                PurchaseOrderStatuses.Cancelled
            },
            [PurchaseOrderStatuses.Submitted] = new HashSet<string>(StringComparer.Ordinal)
            {
                PurchaseOrderStatuses.Approved,
                PurchaseOrderStatuses.Rejected,
                PurchaseOrderStatuses.Cancelled
            },
            [PurchaseOrderStatuses.Approved] = new HashSet<string>(StringComparer.Ordinal)
            {
                PurchaseOrderStatuses.PartiallyReceived,
                PurchaseOrderStatuses.Received,
                PurchaseOrderStatuses.Cancelled
            },
            [PurchaseOrderStatuses.PartiallyReceived] = new HashSet<string>(StringComparer.Ordinal)
            {
                PurchaseOrderStatuses.Received
            },
            [PurchaseOrderStatuses.Received] = new HashSet<string>(StringComparer.Ordinal)
            {
                PurchaseOrderStatuses.Closed
            },
            [PurchaseOrderStatuses.Closed] = new HashSet<string>(StringComparer.Ordinal),
            [PurchaseOrderStatuses.Rejected] = new HashSet<string>(StringComparer.Ordinal),
            [PurchaseOrderStatuses.Cancelled] = new HashSet<string>(StringComparer.Ordinal)
        };

    public static bool CanTransition(string fromStatus, string toStatus) =>
        AllowedTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);

    public static bool CanEdit(string status) => status == PurchaseOrderStatuses.Draft;

    public static bool CanReceive(string status) =>
        status is PurchaseOrderStatuses.Approved or PurchaseOrderStatuses.PartiallyReceived;
}

public static class GoodsReceiptStatuses
{
    public const string Draft = "DRAFT";
    public const string Posted = "POSTED";
    public const string Voided = "VOIDED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Posted,
        Voided
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InventoryTransferStatuses
{
    public const string Draft = "DRAFT";
    public const string Approved = "APPROVED";
    public const string InTransit = "IN_TRANSIT";
    public const string Received = "RECEIVED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Draft,
        Approved,
        InTransit,
        Received,
        Cancelled
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class InventoryTransferLifecycle
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [InventoryTransferStatuses.Draft] = new HashSet<string>(StringComparer.Ordinal)
            {
                InventoryTransferStatuses.Approved,
                InventoryTransferStatuses.Cancelled
            },
            [InventoryTransferStatuses.Approved] = new HashSet<string>(StringComparer.Ordinal)
            {
                InventoryTransferStatuses.InTransit,
                InventoryTransferStatuses.Cancelled
            },
            [InventoryTransferStatuses.InTransit] = new HashSet<string>(StringComparer.Ordinal)
            {
                InventoryTransferStatuses.Received
            },
            [InventoryTransferStatuses.Received] = new HashSet<string>(StringComparer.Ordinal),
            [InventoryTransferStatuses.Cancelled] = new HashSet<string>(StringComparer.Ordinal)
        };

    public static bool CanTransition(string fromStatus, string toStatus) =>
        AllowedTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);
}

public static class StockTransactionTypes
{
    public const string OpeningBalance = "OPENING_BALANCE";
    public const string PurchaseReceipt = "PURCHASE_RECEIPT";
    public const string PurchaseReceiptReversal = "PURCHASE_RECEIPT_REVERSAL";
    public const string ManualAdjustment = "MANUAL_ADJUSTMENT";
    public const string DamageWastage = "DAMAGE_WASTAGE";
    public const string TransferOut = "TRANSFER_OUT";
    public const string TransferIn = "TRANSFER_IN";
    public const string SupplierReturn = "SUPPLIER_RETURN";
    public const string PosSale = "POS_SALE";
    public const string PosVoid = "POS_VOID";
    public const string CustomerReturn = "CUSTOMER_RETURN";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        OpeningBalance,
        PurchaseReceipt,
        PurchaseReceiptReversal,
        ManualAdjustment,
        DamageWastage,
        TransferOut,
        TransferIn,
        SupplierReturn,
        PosSale,
        PosVoid,
        CustomerReturn
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}

public static class StockReferenceTypes
{
    public const string GoodsReceipt = "GOODS_RECEIPT";
    public const string InventoryAdjustment = "INVENTORY_ADJUSTMENT";
    public const string InventoryTransfer = "INVENTORY_TRANSFER";
    public const string Invoice = "INVOICE";
    public const string OpeningBalance = "OPENING_BALANCE";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        GoodsReceipt,
        InventoryAdjustment,
        InventoryTransfer,
        Invoice,
        OpeningBalance
    };

    public static bool IsSupported(string? value) => value is not null && All.Contains(value);
}
