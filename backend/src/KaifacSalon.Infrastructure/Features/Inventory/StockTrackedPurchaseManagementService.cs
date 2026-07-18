using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class StockTrackedPurchaseManagementService(
    GuardedPurchaseManagementService inner,
    KaifacSalonDbContext dbContext,
    InventoryAccessService accessService)
    : IPurchaseManagementService
{
    private const string PurchaseOrderCreateScope = "PURCHASE_ORDER_CREATE";
    private readonly GuardedPurchaseManagementService _inner = inner;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;

    public Task<InventoryPurchaseOptionsResult> GetOptionsAsync(Guid branchId, CancellationToken cancellationToken = default) =>
        _inner.GetOptionsAsync(branchId, cancellationToken);

    public Task<SupplierPageResult> GetSuppliersAsync(SupplierListQuery query, CancellationToken cancellationToken = default) =>
        _inner.GetSuppliersAsync(query, cancellationToken);

    public Task<SupplierDetailsResult> GetSupplierAsync(Guid id, CancellationToken cancellationToken = default) =>
        _inner.GetSupplierAsync(id, cancellationToken);

    public Task<SupplierDetailsResult> CreateSupplierAsync(CreateSupplierCommand command, CancellationToken cancellationToken = default) =>
        _inner.CreateSupplierAsync(command, cancellationToken);

    public Task<SupplierDetailsResult> UpdateSupplierAsync(UpdateSupplierCommand command, CancellationToken cancellationToken = default) =>
        _inner.UpdateSupplierAsync(command, cancellationToken);

    public Task<SupplierDetailsResult> SetSupplierStatusAsync(SetSupplierStatusCommand command, CancellationToken cancellationToken = default) =>
        _inner.SetSupplierStatusAsync(command, cancellationToken);

    public Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(PurchaseOrderListQuery query, CancellationToken cancellationToken = default) =>
        _inner.GetPurchaseOrdersAsync(query, cancellationToken);

    public Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        _inner.GetPurchaseOrderAsync(id, cancellationToken);

    public async Task<PurchaseOrderDetailsResult> CreatePurchaseOrderAsync(
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        if (!await HasStoredCreateRequestAsync(command.IdempotencyKey, cancellationToken))
        {
            await EnsureStockTrackedProductsAsync(
                command.Lines.Select(item => item.ProductId),
                cancellationToken);
        }
        return await _inner.CreatePurchaseOrderAsync(command, cancellationToken);
    }

    public async Task<PurchaseOrderDetailsResult> UpdatePurchaseOrderAsync(
        UpdatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        await EnsureStockTrackedProductsAsync(command.Lines.Select(item => item.ProductId), cancellationToken);
        return await _inner.UpdatePurchaseOrderAsync(command, cancellationToken);
    }

    public Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        _inner.SubmitPurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        _inner.ApprovePurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        _inner.RejectPurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        _inner.CancelPurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(PurchaseOrderLifecycleCommand command, CancellationToken cancellationToken = default) =>
        _inner.ClosePurchaseOrderAsync(command, cancellationToken);

    public Task<GoodsReceiptPageResult> GetGoodsReceiptsAsync(GoodsReceiptListQuery query, CancellationToken cancellationToken = default) =>
        _inner.GetGoodsReceiptsAsync(query, cancellationToken);

    public Task<GoodsReceiptDetailsResult> GetGoodsReceiptAsync(Guid id, CancellationToken cancellationToken = default) =>
        _inner.GetGoodsReceiptAsync(id, cancellationToken);

    public Task<GoodsReceiptDetailsResult> CreateGoodsReceiptAsync(CreateGoodsReceiptCommand command, CancellationToken cancellationToken = default) =>
        _inner.CreateGoodsReceiptAsync(command, cancellationToken);

    public Task<GoodsReceiptDetailsResult> UpdateGoodsReceiptAsync(UpdateGoodsReceiptCommand command, CancellationToken cancellationToken = default) =>
        _inner.UpdateGoodsReceiptAsync(command, cancellationToken);

    public Task<GoodsReceiptDetailsResult> PostGoodsReceiptAsync(PostGoodsReceiptCommand command, CancellationToken cancellationToken = default) =>
        _inner.PostGoodsReceiptAsync(command, cancellationToken);

    public Task<GoodsReceiptDetailsResult> VoidGoodsReceiptAsync(VoidGoodsReceiptCommand command, CancellationToken cancellationToken = default) =>
        _inner.VoidGoodsReceiptAsync(command, cancellationToken);

    private async Task<bool> HasStoredCreateRequestAsync(
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return false;
        var scope = _accessService.GetScope();
        var requestScope = $"{PurchaseOrderCreateScope}:{scope.SalonId:N}";
        var key = idempotencyKey.Trim();
        return await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(item =>
                item.Scope == requestScope &&
                item.IdempotencyKey == key,
                cancellationToken);
    }

    private async Task EnsureStockTrackedProductsAsync(
        IEnumerable<Guid> productIds,
        CancellationToken cancellationToken)
    {
        var scope = _accessService.GetScope();
        var ids = productIds.Distinct().ToArray();
        var validCount = await _dbContext.Products
            .AsNoTracking()
            .CountAsync(item =>
                item.SalonId == scope.SalonId &&
                ids.Contains(item.Id) &&
                item.IsActive &&
                item.TrackStock &&
                item.DeletedAtUtc == null,
                cancellationToken);
        if (validCount != ids.Length)
        {
            throw new InventoryPurchaseConflictException(
                "Purchase orders can contain only active stock-tracked products from the current salon.");
        }
    }
}
