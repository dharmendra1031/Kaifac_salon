using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class GuardedInventoryManagementService(
    InventoryManagementService inner,
    KaifacSalonDbContext dbContext,
    InventoryAccessService accessService)
    : IInventoryManagementService
{
    private readonly InventoryManagementService _inner = inner;
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly InventoryAccessService _accessService = accessService;

    public Task<InventoryBalancePageResult> GetBalancesAsync(
        InventoryBalanceQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetBalancesAsync(query, cancellationToken);

    public Task<StockMovementPageResult> GetMovementsAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetMovementsAsync(query, cancellationToken);

    public async Task<StockMovementPageResult> PostAdjustmentAsync(
        PostInventoryAdjustmentCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var key = NormalizeOptional(command.IdempotencyKey);
        if (key is null)
        {
            return await _inner.PostAdjustmentAsync(command, cancellationToken);
        }

        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        InventoryAccessService.EnsureAdjustable(access, command.BranchId);
        var existing = await _dbContext.StockTransactions
            .AsNoTracking()
            .Include(item => item.Branch)
            .Include(item => item.Movements)
                .ThenInclude(item => item.Product)
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.IdempotencyKey == key,
                cancellationToken);
        if (existing is null)
        {
            return await _inner.PostAdjustmentAsync(command, cancellationToken);
        }

        EnsureMatchingAdjustment(existing, command);
        var items = existing.Movements
            .OrderBy(item => item.Product.Code)
            .Select(item => new StockMovementResult(
                item.Id,
                item.StockTransactionId,
                existing.TransactionNumber,
                existing.TransactionType,
                item.BranchId,
                existing.Branch.Code,
                item.ProductId,
                item.Product.Code,
                item.Product.NameEnglish,
                item.QuantityDelta,
                item.QuantityBefore,
                item.QuantityAfter,
                item.UnitCostSnapshot,
                item.AverageCostBefore,
                item.AverageCostAfter,
                existing.SourceReferenceType,
                existing.SourceReferenceId,
                existing.SourceReferenceNumber,
                existing.Reason,
                item.OccurredAtUtc))
            .ToArray();
        return new StockMovementPageResult(
            items,
            1,
            items.Length,
            items.Length,
            items.Length == 0 ? 0 : 1);
    }

    public Task<InventoryTransferPageResult> GetTransfersAsync(
        InventoryTransferListQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetTransfersAsync(query, cancellationToken);

    public Task<InventoryTransferDetailsResult> GetTransferAsync(
        Guid id,
        CancellationToken cancellationToken = default) =>
        _inner.GetTransferAsync(id, cancellationToken);

    public Task<InventoryTransferDetailsResult> CreateTransferAsync(
        CreateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CreateTransferAsync(command, cancellationToken);

    public Task<InventoryTransferDetailsResult> UpdateTransferAsync(
        UpdateInventoryTransferCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.UpdateTransferAsync(command, cancellationToken);

    public Task<InventoryTransferDetailsResult> ApproveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ApproveTransferAsync(command, cancellationToken);

    public Task<InventoryTransferDetailsResult> ShipTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ShipTransferAsync(command, cancellationToken);

    public Task<InventoryTransferDetailsResult> ReceiveTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.ReceiveTransferAsync(command, cancellationToken);

    public Task<InventoryTransferDetailsResult> CancelTransferAsync(
        InventoryTransferLifecycleCommand command,
        CancellationToken cancellationToken = default) =>
        _inner.CancelTransferAsync(command, cancellationToken);

    public Task<IReadOnlyCollection<BarcodeLabelResult>> GetBarcodeLabelsAsync(
        BarcodeLabelQuery query,
        CancellationToken cancellationToken = default) =>
        _inner.GetBarcodeLabelsAsync(query, cancellationToken);

    private static void EnsureMatchingAdjustment(
        StockTransaction existing,
        PostInventoryAdjustmentCommand command)
    {
        var type = command.TransactionType.Trim().ToUpperInvariant();
        if (existing.BranchId != command.BranchId ||
            existing.TransactionType != type ||
            existing.LocalBusinessDate != command.LocalBusinessDate ||
            existing.SourceReferenceType != StockReferenceTypes.InventoryAdjustment ||
            existing.Reason != command.Reason.Trim() ||
            existing.Movements.Count != command.Lines.Count)
        {
            throw new InventoryPurchaseConflictException(
                "The idempotency key was already used with a different inventory-adjustment request.");
        }

        var movements = existing.Movements.ToDictionary(item => item.ProductId);
        foreach (var line in command.Lines)
        {
            if (!movements.TryGetValue(line.ProductId, out var movement) ||
                movement.QuantityDelta != line.QuantityDelta ||
                line.UnitCost.HasValue && movement.UnitCostSnapshot != line.UnitCost.Value)
            {
                throw new InventoryPurchaseConflictException(
                    "The idempotency key was already used with a different inventory-adjustment request.");
            }
        }
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
