using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class GuardedPurchaseManagementService(
    PurchaseManagementService inner,
    KaifacSalonDbContext dbContext,
    InventoryAccessService accessService)
    : IPurchaseManagementService
{
    private readonly PurchaseManagementService _inner = inner;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;

    public Task<InventoryPurchaseOptionsResult> GetOptionsAsync(
        Guid branchId,
        CancellationToken cancellationToken = default) =>
        _inner.GetOptionsAsync(branchId, cancellationToken);

    public Task<SupplierPageResult> GetSuppliersAsync(
        SupplierListQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetSuppliersAsync(query, cancellationToken);

    public Task<SupplierDetailsResult> GetSupplierAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetSupplierAsync(id, cancellationToken);

    public Task<SupplierDetailsResult> CreateSupplierAsync(
        CreateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateSupplierAsync(command, cancellationToken);

    public Task<SupplierDetailsResult> UpdateSupplierAsync(
        UpdateSupplierCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdateSupplierAsync(command, cancellationToken);

    public Task<SupplierDetailsResult> SetSupplierStatusAsync(
        SetSupplierStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.SetSupplierStatusAsync(command, cancellationToken);

    public Task<PurchaseOrderPageResult> GetPurchaseOrdersAsync(
        PurchaseOrderListQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetPurchaseOrdersAsync(query, cancellationToken);

    public Task<PurchaseOrderDetailsResult> GetPurchaseOrderAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetPurchaseOrderAsync(id, cancellationToken);

    public Task<PurchaseOrderDetailsResult> CreatePurchaseOrderAsync(
        CreatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreatePurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> UpdatePurchaseOrderAsync(
        UpdatePurchaseOrderCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdatePurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> SubmitPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.SubmitPurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> ApprovePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ApprovePurchaseOrderAsync(command, cancellationToken);

    public Task<PurchaseOrderDetailsResult> RejectPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.RejectPurchaseOrderAsync(command, cancellationToken);

    public async Task<PurchaseOrderDetailsResult> CancelPurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = await _inner.GetPurchaseOrderAsync(command.Id, cancellationToken);
        var hasPostedReceipt = await _dbContext.GoodsReceipts
            .AsNoTracking()
            .AnyAsync(item =>
                item.PurchaseOrderId == order.Id &&
                item.Status == GoodsReceiptStatuses.Posted,
                cancellationToken);
        if (hasPostedReceipt)
        {
            throw new InventoryPurchaseConflictException(
                "A purchase order with posted goods receipts cannot be cancelled. Void every posted receipt first.");
        }

        return await _inner.CancelPurchaseOrderAsync(command, cancellationToken);
    }

    public Task<PurchaseOrderDetailsResult> ClosePurchaseOrderAsync(
        PurchaseOrderLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ClosePurchaseOrderAsync(command, cancellationToken);

    public Task<GoodsReceiptPageResult> GetGoodsReceiptsAsync(
        GoodsReceiptListQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetGoodsReceiptsAsync(query, cancellationToken);

    public Task<GoodsReceiptDetailsResult> GetGoodsReceiptAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetGoodsReceiptAsync(id, cancellationToken);

    public async Task<GoodsReceiptDetailsResult> CreateGoodsReceiptAsync(
        CreateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var normalizedKey = NormalizeOptional(command.IdempotencyKey);
        if (normalizedKey is not null)
        {
            var existing = await _dbContext.GoodsReceipts
                .AsNoTracking()
                .Include(item => item.Lines)
                .SingleOrDefaultAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.IdempotencyKey == normalizedKey,
                    cancellationToken);
            if (existing is not null)
            {
                var existingResult = await _inner.GetGoodsReceiptAsync(
                    existing.Id,
                    cancellationToken);
                if (!MatchesCreateReceipt(existing, command))
                {
                    throw new InventoryPurchaseConflictException(
                        "The idempotency key was already used with a different goods-receipt request.");
                }

                return existingResult;
            }
        }

        await EnsureReceiptQuantitiesAsync(
            scope.SalonId,
            command.PurchaseOrderId,
            command.Lines,
            cancellationToken);
        return await _inner.CreateGoodsReceiptAsync(command, cancellationToken);
    }

    public async Task<GoodsReceiptDetailsResult> UpdateGoodsReceiptAsync(
        UpdateGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var scope = _accessService.GetScope();
        var receipt = await _dbContext.GoodsReceipts
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.Id == command.Id)
            .Select(item => new { item.PurchaseOrderId, item.Status })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InventoryPurchaseNotFoundException("Goods receipt was not found.");
        if (receipt.Status != GoodsReceiptStatuses.Draft)
        {
            throw new InventoryPurchaseConflictException("Only draft goods receipts can be edited.");
        }

        await EnsureReceiptQuantitiesAsync(
            scope.SalonId,
            receipt.PurchaseOrderId,
            command.Lines,
            cancellationToken);
        return await _inner.UpdateGoodsReceiptAsync(command, cancellationToken);
    }

    public Task<GoodsReceiptDetailsResult> PostGoodsReceiptAsync(
        PostGoodsReceiptCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.PostGoodsReceiptAsync(command, cancellationToken);

    public async Task<GoodsReceiptDetailsResult> VoidGoodsReceiptAsync(
        VoidGoodsReceiptCommand command,
        CancellationToken cancellationToken = default)
    {
        var receipt = await _inner.GetGoodsReceiptAsync(command.Id, cancellationToken);
        var purchaseOrderStatus = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Where(item => item.Id == receipt.PurchaseOrderId)
            .Select(item => item.Status)
            .SingleAsync(cancellationToken);
        if (purchaseOrderStatus == PurchaseOrderStatuses.Closed)
        {
            throw new InventoryPurchaseConflictException(
                "A goods receipt cannot be voided after its purchase order is closed.");
        }

        return await _inner.VoidGoodsReceiptAsync(command, cancellationToken);
    }

    private async Task EnsureReceiptQuantitiesAsync(
        Guid salonId,
        Guid purchaseOrderId,
        IReadOnlyCollection<GoodsReceiptLineInput> inputs,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Lines)
            .SingleOrDefaultAsync(item =>
                item.SalonId == salonId &&
                item.Id == purchaseOrderId,
                cancellationToken)
            ?? throw new InventoryPurchaseNotFoundException("Purchase order was not found.");

        var linesById = order.Lines.ToDictionary(item => item.Id);
        var index = 0;
        foreach (var input in inputs)
        {
            if (!linesById.TryGetValue(input.PurchaseOrderLineId, out var line))
            {
                throw Validation(
                    $"lines[{index}].purchaseOrderLineId",
                    "Purchase-order line was not found.");
            }

            var remaining = line.OrderedQuantity - line.ReceivedQuantity;
            if (input.AcceptedQuantity + input.RejectedQuantity > remaining)
            {
                throw Validation(
                    $"lines[{index}]",
                    "Accepted plus rejected quantity cannot exceed the remaining ordered quantity.");
            }

            if (input.RejectedQuantity > 0 &&
                string.IsNullOrWhiteSpace(input.RejectionReason))
            {
                throw Validation(
                    $"lines[{index}].rejectionReason",
                    "A rejection reason is required when rejected quantity is greater than zero.");
            }

            index++;
        }
    }

    private static bool MatchesCreateReceipt(
        GoodsReceipt existing,
        CreateGoodsReceiptCommand command)
    {
        if (existing.PurchaseOrderId != command.PurchaseOrderId ||
            existing.LocalReceiptDate != command.LocalReceiptDate ||
            existing.SupplierInvoiceNumber != NormalizeOptional(command.SupplierInvoiceNumber) ||
            existing.SupplierInvoiceDate != command.SupplierInvoiceDate ||
            existing.Notes != NormalizeOptional(command.Notes) ||
            existing.Lines.Count != command.Lines.Count)
        {
            return false;
        }

        var existingByOrderLine = existing.Lines.ToDictionary(item => item.PurchaseOrderLineId);
        return command.Lines.All(input =>
            existingByOrderLine.TryGetValue(input.PurchaseOrderLineId, out var line) &&
            line.AcceptedQuantity == input.AcceptedQuantity &&
            line.RejectedQuantity == input.RejectedQuantity &&
            line.UnitCostSnapshot == input.UnitCost &&
            line.TaxAmount == input.TaxAmount &&
            line.RejectionReason == NormalizeOptional(input.RejectionReason) &&
            line.Notes == NormalizeOptional(input.Notes));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static InventoryPurchaseValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}
