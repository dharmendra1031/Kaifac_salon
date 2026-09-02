using Salon.Application.Features.Inventory;

namespace Salon.Api.Endpoints.Inventory;

public sealed record SaveSupplierRequest(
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
    long? VersionNumber)
{
    public CreateSupplierCommand ToCreateCommand() => new(
        Code, NameEnglish, NameArabic, ContactPerson, Mobile, Email,
        TaxRegistrationNumber, AddressEnglish, AddressArabic, PaymentTermsDays, Notes);

    public UpdateSupplierCommand ToUpdateCommand(long id) => new(
        id, Code, NameEnglish, NameArabic, ContactPerson, Mobile, Email,
        TaxRegistrationNumber, AddressEnglish, AddressArabic, PaymentTermsDays,
        Notes, VersionNumber ?? 0);
}

public sealed record SetSupplierStatusRequest(bool IsActive, long VersionNumber);

public sealed record SavePurchaseOrderLineRequest(
    long ProductId,
    decimal OrderedQuantity,
    decimal UnitCost,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes)
{
    public PurchaseOrderLineInput ToInput() => new(
        ProductId, OrderedQuantity, UnitCost, DiscountAmount, TaxAmount, Notes);
}

public sealed record SavePurchaseOrderRequest(
    long BranchId,
    long SupplierId,
    DateOnly LocalOrderDate,
    DateOnly? ExpectedDeliveryDate,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? Notes,
    IReadOnlyCollection<SavePurchaseOrderLineRequest>? Lines,
    string? IdempotencyKey,
    long? VersionNumber)
{
    private IReadOnlyCollection<PurchaseOrderLineInput> SafeLines() =>
        Lines?.Select(item => item.ToInput()).ToArray() ?? [];

    public CreatePurchaseOrderCommand ToCreateCommand() => new(
        BranchId, SupplierId, LocalOrderDate, ExpectedDeliveryDate,
        DiscountAmount, TaxAmount, Notes, SafeLines(), IdempotencyKey);

    public UpdatePurchaseOrderCommand ToUpdateCommand(long id) => new(
        id, BranchId, SupplierId, LocalOrderDate, ExpectedDeliveryDate,
        DiscountAmount, TaxAmount, Notes, SafeLines(), VersionNumber ?? 0);
}

public sealed record PurchaseOrderLifecycleRequest(long VersionNumber, string? Reason)
{
    public PurchaseOrderLifecycleCommand ToCommand(long id) => new(id, VersionNumber, Reason);
}

public sealed record SaveGoodsReceiptLineRequest(
    long PurchaseOrderLineId,
    decimal AcceptedQuantity,
    decimal RejectedQuantity,
    decimal UnitCost,
    decimal TaxAmount,
    string? RejectionReason,
    string? Notes)
{
    public GoodsReceiptLineInput ToInput() => new(
        PurchaseOrderLineId, AcceptedQuantity, RejectedQuantity,
        UnitCost, TaxAmount, RejectionReason, Notes);
}

public sealed record SaveGoodsReceiptRequest(
    long? PurchaseOrderId,
    DateOnly LocalReceiptDate,
    string? SupplierInvoiceNumber,
    DateOnly? SupplierInvoiceDate,
    string? Notes,
    IReadOnlyCollection<SaveGoodsReceiptLineRequest>? Lines,
    string? IdempotencyKey,
    long? VersionNumber)
{
    private IReadOnlyCollection<GoodsReceiptLineInput> SafeLines() =>
        Lines?.Select(item => item.ToInput()).ToArray() ?? [];

    public CreateGoodsReceiptCommand ToCreateCommand() => new(
        PurchaseOrderId ?? 0, LocalReceiptDate, SupplierInvoiceNumber,
        SupplierInvoiceDate, Notes, SafeLines(), IdempotencyKey);

    public UpdateGoodsReceiptCommand ToUpdateCommand(long id) => new(
        id, LocalReceiptDate, SupplierInvoiceNumber, SupplierInvoiceDate,
        Notes, SafeLines(), VersionNumber ?? 0);
}

public sealed record PostGoodsReceiptRequest(long VersionNumber, string? IdempotencyKey)
{
    public PostGoodsReceiptCommand ToCommand(long id) => new(id, VersionNumber, IdempotencyKey);
}

public sealed record VoidGoodsReceiptRequest(long VersionNumber, string Reason, string? IdempotencyKey)
{
    public VoidGoodsReceiptCommand ToCommand(long id) => new(id, VersionNumber, Reason, IdempotencyKey);
}

public sealed record InventoryAdjustmentLineRequest(
    long ProductId,
    decimal QuantityDelta,
    decimal? UnitCost,
    string? Notes)
{
    public InventoryAdjustmentLineInput ToInput() => new(ProductId, QuantityDelta, UnitCost, Notes);
}

public sealed record PostInventoryAdjustmentRequest(
    long BranchId,
    DateOnly LocalBusinessDate,
    string TransactionType,
    string Reason,
    IReadOnlyCollection<InventoryAdjustmentLineRequest>? Lines,
    string? IdempotencyKey)
{
    public PostInventoryAdjustmentCommand ToCommand() => new(
        BranchId, LocalBusinessDate, TransactionType, Reason,
        Lines?.Select(item => item.ToInput()).ToArray() ?? [], IdempotencyKey);
}

public sealed record SaveInventoryTransferLineRequest(long ProductId, decimal Quantity, string? Notes)
{
    public InventoryTransferLineInput ToInput() => new(ProductId, Quantity, Notes);
}

public sealed record SaveInventoryTransferRequest(
    long SourceBranchId,
    long DestinationBranchId,
    DateOnly LocalTransferDate,
    string? Notes,
    IReadOnlyCollection<SaveInventoryTransferLineRequest>? Lines,
    string? IdempotencyKey,
    long? VersionNumber)
{
    private IReadOnlyCollection<InventoryTransferLineInput> SafeLines() =>
        Lines?.Select(item => item.ToInput()).ToArray() ?? [];

    public CreateInventoryTransferCommand ToCreateCommand() => new(
        SourceBranchId, DestinationBranchId, LocalTransferDate, Notes,
        SafeLines(), IdempotencyKey);

    public UpdateInventoryTransferCommand ToUpdateCommand(long id) => new(
        id, SourceBranchId, DestinationBranchId, LocalTransferDate, Notes,
        SafeLines(), VersionNumber ?? 0);
}

public sealed record InventoryTransferLifecycleRequest(
    long VersionNumber,
    string? Reason,
    string? IdempotencyKey)
{
    public InventoryTransferLifecycleCommand ToCommand(long id) => new(
        id, VersionNumber, Reason, IdempotencyKey);
}

public sealed record BarcodeLabelRequest(
    long BranchId,
    IReadOnlyCollection<long>? ProductIds,
    int CopiesPerProduct,
    bool UsePrimaryBarcode)
{
    public BarcodeLabelQuery ToQuery() => new(
        BranchId, ProductIds?.ToArray() ?? [], CopiesPerProduct, UsePrimaryBarcode);
}
