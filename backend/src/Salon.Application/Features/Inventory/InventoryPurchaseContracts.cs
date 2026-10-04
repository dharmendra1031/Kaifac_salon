namespace Salon.Application.Features.Inventory;

public static class InventoryPurchasePermissionCodes
{
    public const string ProductsView = "products.view";
    public const string InventoryView = "inventory.view";
    public const string InventoryAdjust = "inventory.adjust";
    public const string InventoryTransfer = "inventory.transfer";
    public const string PurchaseView = "purchase.view";
    public const string PurchaseManage = "purchase.manage";
    public const string PurchaseApprove = "purchase.approve";
    public const string PurchaseReceive = "purchase.receive";
}

public sealed record InventoryBranchOptionResult(
    long Id,
    string Code,
    string Name,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    bool CanViewInventory,
    bool CanAdjust,
    bool CanTransfer,
    bool CanManagePurchases,
    bool CanApprovePurchases,
    bool CanReceivePurchases);

public sealed record InventoryProductOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string UnitOfMeasure,
    string? PrimaryBarcode,
    decimal RetailPrice,
    decimal? BranchPrice,
    decimal ReorderLevel,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal AvailableQuantity,
    decimal AverageUnitCost,
    bool IsAvailableForSale,
    bool TrackStock);

public sealed record SupplierOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? Mobile,
    bool IsActive);

public sealed record InventoryPurchaseOptionsResult(
    DateOnly TodayLocalDate,
    IReadOnlyCollection<InventoryBranchOptionResult> Branches,
    IReadOnlyCollection<InventoryProductOptionResult> Products,
    IReadOnlyCollection<SupplierOptionResult> Suppliers,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength);

public sealed record SupplierListQuery(
    string? Search,
    bool? IsActive,
    int Page,
    int PageSize);

public sealed record SupplierSummaryResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ContactPerson,
    string? Mobile,
    string? Email,
    int PaymentTermsDays,
    bool IsActive,
    long VersionNumber);

public sealed record SupplierDetailsResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ContactPerson,
    string? Mobile,
    string? Email,
    string? TaxRegistrationNumber,
    string? AddressEnglish,
    string? AddressArabic,
    int PaymentTermsDays,
    string? Notes,
    bool IsActive,
    long VersionNumber);

public sealed record SupplierPageResult(
    IReadOnlyCollection<SupplierSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record CreateSupplierCommand(
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ContactPerson,
    string? Mobile,
    string? Email,
    string? TaxRegistrationNumber,
    string? AddressEnglish,
    string? AddressArabic,
    int PaymentTermsDays,
    string? Notes);

public sealed record UpdateSupplierCommand(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    string? ContactPerson,
    string? Mobile,
    string? Email,
    string? TaxRegistrationNumber,
    string? AddressEnglish,
    string? AddressArabic,
    int PaymentTermsDays,
    string? Notes,
    long VersionNumber);

public sealed record SetSupplierStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public sealed record PurchaseOrderLineInput(
    long ProductId,
    decimal OrderedQuantity,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes);

public sealed record CreatePurchaseOrderCommand(
    long BranchId,
    long SupplierId,
    DateOnly LocalOrderDate,
    DateOnly? ExpectedDeliveryDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes,
    IReadOnlyCollection<PurchaseOrderLineInput> Lines,
    string? IdempotencyKey);

public sealed record UpdatePurchaseOrderCommand(
    long Id,
    long BranchId,
    long SupplierId,
    DateOnly LocalOrderDate,
    DateOnly? ExpectedDeliveryDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes,
    IReadOnlyCollection<PurchaseOrderLineInput> Lines,
    long VersionNumber);

public sealed record PurchaseOrderLifecycleCommand(
    long Id,
    long VersionNumber,
    string? Reason);

public sealed record PurchaseOrderListQuery(
    long? BranchId,
    long? SupplierId,
    DateOnly From,
    DateOnly To,
    string? Status,
    string? Search,
    int Page,
    int PageSize);

public sealed record PurchaseOrderLineResult(
    long Id,
    long ProductId,
    string ProductCode,
    string ProductNameEnglish,
    string ProductNameArabic,
    string UnitOfMeasure,
    decimal OrderedQuantity,
    decimal ReceivedQuantity,
    decimal RemainingQuantity,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    int DisplayOrder,
    string? Notes,
    long VersionNumber);

public sealed record PurchaseOrderStatusHistoryResult(
    long Id,
    string? FromStatus,
    string ToStatus,
    string? Reason,
    DateTime ChangedAtUtc,
    long? ChangedByUserId,
    long BranchIdSnapshot,
    string? MetadataJson);

public sealed record PurchaseOrderSummaryResult(
    long Id,
    string? PurchaseOrderNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long SupplierId,
    string SupplierCode,
    string SupplierName,
    string Status,
    DateOnly LocalOrderDate,
    DateOnly? ExpectedDeliveryDate,
    string CurrencyCode,
    decimal TotalAmount,
    int LineCount,
    long VersionNumber);

public sealed record PurchaseOrderDetailsResult(
    long Id,
    string? PurchaseOrderNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long SupplierId,
    string SupplierCode,
    string SupplierNameEnglish,
    string SupplierNameArabic,
    string? SupplierMobile,
    string? SupplierTaxRegistration,
    string Status,
    DateOnly LocalOrderDate,
    DateOnly? ExpectedDeliveryDate,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    decimal SubtotalAmount,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    string? Notes,
    string? RejectionReason,
    string? CancellationReason,
    string? CloseReason,
    DateTime? SubmittedAtUtc,
    DateTime? ApprovedAtUtc,
    DateTime? RejectedAtUtc,
    DateTime? CancelledAtUtc,
    DateTime? ClosedAtUtc,
    IReadOnlyCollection<PurchaseOrderLineResult> Lines,
    IReadOnlyCollection<PurchaseOrderStatusHistoryResult> StatusHistory,
    long VersionNumber);

public sealed record PurchaseOrderPageResult(
    IReadOnlyCollection<PurchaseOrderSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record GoodsReceiptLineInput(
    long PurchaseOrderLineId,
    decimal AcceptedQuantity,
    decimal RejectedQuantity,
    decimal UnitCost,
    decimal TaxAmount,
    string? RejectionReason,
    string? Notes);

public sealed record CreateGoodsReceiptCommand(
    long PurchaseOrderId,
    DateOnly LocalReceiptDate,
    string? SupplierInvoiceNumber,
    DateOnly? SupplierInvoiceDate,
    string? Notes,
    IReadOnlyCollection<GoodsReceiptLineInput> Lines,
    string? IdempotencyKey);

public sealed record UpdateGoodsReceiptCommand(
    long Id,
    DateOnly LocalReceiptDate,
    string? SupplierInvoiceNumber,
    DateOnly? SupplierInvoiceDate,
    string? Notes,
    IReadOnlyCollection<GoodsReceiptLineInput> Lines,
    long VersionNumber);

public sealed record PostGoodsReceiptCommand(
    long Id,
    long VersionNumber,
    string? IdempotencyKey);

public sealed record VoidGoodsReceiptCommand(
    long Id,
    long VersionNumber,
    string Reason,
    string? IdempotencyKey);

public sealed record GoodsReceiptListQuery(
    long? BranchId,
    long? PurchaseOrderId,
    long? SupplierId,
    DateOnly From,
    DateOnly To,
    string? Status,
    string? Search,
    int Page,
    int PageSize);

public sealed record GoodsReceiptLineResult(
    long Id,
    long PurchaseOrderLineId,
    long ProductId,
    string ProductCode,
    string ProductNameEnglish,
    string ProductNameArabic,
    string UnitOfMeasure,
    decimal AcceptedQuantity,
    decimal RejectedQuantity,
    decimal UnitCost,
    decimal TaxAmount,
    decimal TotalAmount,
    int DisplayOrder,
    string? RejectionReason,
    string? Notes,
    long VersionNumber);

public sealed record GoodsReceiptSummaryResult(
    long Id,
    string? ReceiptNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long PurchaseOrderId,
    string? PurchaseOrderNumber,
    long SupplierId,
    string SupplierName,
    string Status,
    DateOnly LocalReceiptDate,
    string CurrencyCode,
    decimal TotalAmount,
    long VersionNumber);

public sealed record GoodsReceiptDetailsResult(
    long Id,
    string? ReceiptNumber,
    long BranchId,
    string BranchCode,
    string BranchName,
    long PurchaseOrderId,
    string? PurchaseOrderNumber,
    long SupplierId,
    string SupplierName,
    string Status,
    DateOnly LocalReceiptDate,
    string? SupplierInvoiceNumber,
    DateOnly? SupplierInvoiceDate,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    decimal SubtotalAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    string? Notes,
    string? VoidReason,
    DateTime? PostedAtUtc,
    DateTime? VoidedAtUtc,
    long? PostedStockTransactionId,
    long? ReversalStockTransactionId,
    IReadOnlyCollection<GoodsReceiptLineResult> Lines,
    long VersionNumber);

public sealed record GoodsReceiptPageResult(
    IReadOnlyCollection<GoodsReceiptSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record InventoryBalanceQuery(
    long BranchId,
    string? Search,
    bool LowStockOnly,
    bool ActiveOnly,
    int Page,
    int PageSize);

public sealed record InventoryBalanceResult(
    long BranchId,
    long ProductId,
    string ProductCode,
    string ProductNameEnglish,
    string ProductNameArabic,
    string UnitOfMeasure,
    string? PrimaryBarcode,
    decimal QuantityOnHand,
    decimal QuantityReserved,
    decimal AvailableQuantity,
    decimal ReorderLevel,
    decimal AverageUnitCost,
    decimal StockValue,
    bool IsLowStock,
    DateTime? LastMovementAtUtc,
    long VersionNumber);

public sealed record InventoryBalancePageResult(
    IReadOnlyCollection<InventoryBalanceResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    int LowStockCount,
    decimal StockValue);

public sealed record StockMovementQuery(
    long? BranchId,
    long? ProductId,
    DateOnly From,
    DateOnly To,
    string? TransactionType,
    string? Search,
    int Page,
    int PageSize);

public sealed record StockMovementResult(
    long Id,
    long StockTransactionId,
    string TransactionNumber,
    string TransactionType,
    long BranchId,
    string BranchCode,
    long ProductId,
    string ProductCode,
    string ProductName,
    decimal QuantityDelta,
    decimal QuantityBefore,
    decimal QuantityAfter,
    decimal UnitCost,
    decimal AverageCostBefore,
    decimal AverageCostAfter,
    string SourceReferenceType,
    long? SourceReferenceId,
    string? SourceReferenceNumber,
    string? Reason,
    DateTime OccurredAtUtc);

public sealed record StockMovementPageResult(
    IReadOnlyCollection<StockMovementResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record InventoryAdjustmentLineInput(
    long ProductId,
    decimal QuantityDelta,
    decimal? UnitCost,
    string? Notes);

public sealed record PostInventoryAdjustmentCommand(
    long BranchId,
    DateOnly LocalBusinessDate,
    string TransactionType,
    string Reason,
    IReadOnlyCollection<InventoryAdjustmentLineInput> Lines,
    string? IdempotencyKey);

public sealed record InventoryTransferLineInput(
    long ProductId,
    decimal Quantity,
    string? Notes);

public sealed record CreateInventoryTransferCommand(
    long SourceBranchId,
    long DestinationBranchId,
    DateOnly LocalTransferDate,
    string? Notes,
    IReadOnlyCollection<InventoryTransferLineInput> Lines,
    string? IdempotencyKey);

public sealed record UpdateInventoryTransferCommand(
    long Id,
    long SourceBranchId,
    long DestinationBranchId,
    DateOnly LocalTransferDate,
    string? Notes,
    IReadOnlyCollection<InventoryTransferLineInput> Lines,
    long VersionNumber);

public sealed record InventoryTransferLifecycleCommand(
    long Id,
    long VersionNumber,
    string? Reason,
    string? IdempotencyKey);

public sealed record InventoryTransferListQuery(
    long? BranchId,
    DateOnly From,
    DateOnly To,
    string? Status,
    string? Search,
    int Page,
    int PageSize);

public sealed record InventoryTransferLineResult(
    long Id,
    long ProductId,
    string ProductCode,
    string ProductNameEnglish,
    string ProductNameArabic,
    string UnitOfMeasure,
    decimal RequestedQuantity,
    decimal ShippedQuantity,
    decimal ReceivedQuantity,
    decimal UnitCost,
    int DisplayOrder,
    string? Notes,
    long VersionNumber);

public sealed record InventoryTransferSummaryResult(
    long Id,
    string? TransferNumber,
    long SourceBranchId,
    string SourceBranchName,
    long DestinationBranchId,
    string DestinationBranchName,
    string Status,
    DateOnly LocalTransferDate,
    int LineCount,
    long VersionNumber);

public sealed record InventoryTransferDetailsResult(
    long Id,
    string? TransferNumber,
    long SourceBranchId,
    string SourceBranchCode,
    string SourceBranchName,
    long DestinationBranchId,
    string DestinationBranchCode,
    string DestinationBranchName,
    string Status,
    DateOnly LocalTransferDate,
    string TimeZoneId,
    string? Notes,
    string? CancellationReason,
    DateTime? ApprovedAtUtc,
    DateTime? ShippedAtUtc,
    DateTime? ReceivedAtUtc,
    DateTime? CancelledAtUtc,
    long? OutboundStockTransactionId,
    long? InboundStockTransactionId,
    IReadOnlyCollection<InventoryTransferLineResult> Lines,
    long VersionNumber);

public sealed record InventoryTransferPageResult(
    IReadOnlyCollection<InventoryTransferSummaryResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public sealed record BarcodeLabelQuery(
    long BranchId,
    IReadOnlyCollection<long> ProductIds,
    int CopiesPerProduct,
    bool UsePrimaryBarcode);

public sealed record BarcodeLabelResult(
    long ProductId,
    string ProductCode,
    string ProductNameEnglish,
    string ProductNameArabic,
    string Barcode,
    string BarcodeType,
    decimal Price,
    string CurrencyCode,
    string BranchName,
    int Copies);

public interface IPurchaseManagementService
{
    Task<InventoryPurchaseOptionsResult> GetOptionsAsync(
        long branchId,
        CancellationToken cancellationToken = default);

    Task<SupplierPageResult> GetSuppliersAsync(
        SupplierListQuery query,
        CancellationToken cancellationToken = default);

    Task<SupplierDetailsResult> GetSupplierAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<SupplierDetailsResult> CreateSupplierAsync(
        CreateSupplierCommand command,
        CancellationToken cancellationToken = default);

    Task<SupplierDetailsResult> UpdateSupplierAsync(
        UpdateSupplierCommand command,
        CancellationToken cancellationToken = default);

    Task<SupplierDetailsResult> SetSupplierStatusAsync(
        SetSupplierStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(
        PurchaseOrderListQuery query,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> CreatePurchaseOrderAsync(
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> UpdatePurchaseOrderAsync(
        UpdatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptPageResult> GetGoodsReceiptsAsync(
        GoodsReceiptListQuery query,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptDetailsResult> GetGoodsReceiptAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptDetailsResult> CreateGoodsReceiptAsync(
        CreateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptDetailsResult> UpdateGoodsReceiptAsync(
        UpdateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptDetailsResult> PostGoodsReceiptAsync(
        PostGoodsReceiptCommand command,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptDetailsResult> VoidGoodsReceiptAsync(
        VoidGoodsReceiptCommand command,
        CancellationToken cancellationToken = default);
}

public interface IInventoryManagementService
{
    Task<InventoryBalancePageResult> GetBalancesAsync(
        InventoryBalanceQuery query,
        CancellationToken cancellationToken = default);

    Task<StockMovementPageResult> GetMovementsAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken = default);

    Task<StockMovementPageResult> PostAdjustmentAsync(
        PostInventoryAdjustmentCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferPageResult> GetTransfersAsync(
        InventoryTransferListQuery query,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> GetTransferAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> CreateTransferAsync(
        CreateInventoryTransferCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> UpdateTransferAsync(
        UpdateInventoryTransferCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> ApproveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> ShipTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> ReceiveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<InventoryTransferDetailsResult> CancelTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<BarcodeLabelResult>> GetBarcodeLabelsAsync(
        BarcodeLabelQuery query,
        CancellationToken cancellationToken = default);
}

public sealed class InventoryPurchaseValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Inventory or purchase request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class InventoryPurchaseNotFoundException(string message)
    : KeyNotFoundException(message);

public sealed class InventoryPurchaseConflictException(string message)
    : InvalidOperationException(message);

public sealed class InventoryPurchaseConcurrencyException()
    : InvalidOperationException("This inventory or purchase record changed. Refresh and try again.");

public sealed class InventoryPurchaseAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
