using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Inventory;

public sealed class StockLedgerService(KaifacSalonDbContext dbContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;

    public async Task<StockTransaction?> FindIdempotentAsync(
        Guid salonId,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var key = NormalizeOptional(idempotencyKey);
        if (key is null) return null;
        return await _dbContext.StockTransactions
            .AsNoTracking()
            .Include(item => item.Movements)
            .SingleOrDefaultAsync(item =>
                item.SalonId == salonId &&
                item.IdempotencyKey == key,
                cancellationToken);
    }

    public async Task<StockTransaction> PostAsync(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        string transactionType,
        DateOnly localBusinessDate,
        string sourceReferenceType,
        Guid? sourceReferenceId,
        string? sourceReferenceNumber,
        string? reason,
        string? idempotencyKey,
        Guid? reversesTransactionId,
        IReadOnlyCollection<StockPostingLine> lines,
        CancellationToken cancellationToken)
    {
        if (!StockTransactionTypes.IsSupported(transactionType))
            throw new InventoryPurchaseConflictException($"Stock transaction type '{transactionType}' is not supported.");
        if (!StockReferenceTypes.IsSupported(sourceReferenceType))
            throw new InventoryPurchaseConflictException($"Stock reference type '{sourceReferenceType}' is not supported.");
        if (lines.Count == 0)
            throw new InventoryPurchaseConflictException("A stock transaction requires at least one movement.");
        if (lines.Any(item => item.QuantityDelta == 0) ||
            lines.Any(item => item.ProductId == Guid.Empty) ||
            lines.GroupBy(item => item.ProductId).Any(group => group.Count() > 1))
            throw new InventoryPurchaseConflictException("Stock transaction product movements must be unique and non-zero.");

        var key = NormalizeOptional(idempotencyKey);
        if (key is not null)
        {
            var existing = await _dbContext.StockTransactions
                .Include(item => item.Movements)
                .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId && item.IdempotencyKey == key, cancellationToken);
            if (existing is not null)
            {
                if (existing.TransactionType != transactionType ||
                    existing.BranchId != runtime.BranchId ||
                    existing.SourceReferenceType != sourceReferenceType ||
                    existing.SourceReferenceId != sourceReferenceId)
                {
                    throw new InventoryPurchaseConflictException(
                        "The idempotency key was already used for a different stock transaction.");
                }
                return existing;
            }
        }

        if (reversesTransactionId.HasValue)
        {
            var alreadyReversed = await _dbContext.StockTransactions
                .AsNoTracking()
                .AnyAsync(item =>
                    item.SalonId == scope.SalonId &&
                    item.ReversesTransactionId == reversesTransactionId.Value,
                    cancellationToken);
            if (alreadyReversed)
                throw new InventoryPurchaseConflictException("This stock transaction already has a reversal.");
        }

        var productIds = lines.Select(item => item.ProductId).ToArray();
        var products = await _dbContext.Products
            .Where(item =>
                item.SalonId == scope.SalonId &&
                productIds.Contains(item.Id) &&
                item.IsActive &&
                item.TrackStock &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        if (products.Count != productIds.Length)
            throw new InventoryPurchaseConflictException(
                "Every stock line must reference an active stock-tracked product from the current salon.");

        var balances = await _dbContext.BranchStockBalances
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                productIds.Contains(item.ProductId))
            .ToDictionaryAsync(item => item.ProductId, cancellationToken);

        var now = DateTime.UtcNow;
        var transaction = new StockTransaction
        {
            SalonId = scope.SalonId,
            BranchId = runtime.BranchId,
            TransactionNumber = await AllocateNumberAsync(
                scope, runtime, "STOCK_TRANSACTION", "STK", cancellationToken),
            TransactionType = transactionType,
            LocalBusinessDate = localBusinessDate,
            TimeZoneIdSnapshot = runtime.TimeZoneId,
            SourceReferenceType = sourceReferenceType,
            SourceReferenceId = sourceReferenceId,
            SourceReferenceNumber = NormalizeOptional(sourceReferenceNumber),
            ReversesTransactionId = reversesTransactionId,
            Reason = NormalizeOptional(reason),
            IdempotencyKey = key,
            PostedAtUtc = now,
            PostedByUserId = scope.UserId,
            CreatedByUserId = scope.UserId
        };

        foreach (var line in lines.OrderBy(item => products[item.ProductId].Code))
        {
            if (!balances.TryGetValue(line.ProductId, out var balance))
            {
                balance = new BranchStockBalance
                {
                    SalonId = scope.SalonId,
                    BranchId = runtime.BranchId,
                    ProductId = line.ProductId,
                    QuantityOnHand = 0,
                    QuantityReserved = 0,
                    AverageUnitCost = 0,
                    CreatedByUserId = scope.UserId
                };
                balances.Add(line.ProductId, balance);
                _dbContext.BranchStockBalances.Add(balance);
            }

            var before = balance.QuantityOnHand;
            var after = before + line.QuantityDelta;
            if (after < 0)
                throw new InventoryPurchaseConflictException(
                    $"Product '{products[line.ProductId].Code}' has insufficient stock at branch '{runtime.BranchCode}'.");
            if (balance.QuantityReserved > after)
                throw new InventoryPurchaseConflictException(
                    $"Product '{products[line.ProductId].Code}' cannot move below its reserved quantity.");

            var averageBefore = balance.AverageUnitCost;
            var unitCost = line.UnitCost ?? averageBefore;
            if (unitCost < 0)
                throw new InventoryPurchaseConflictException("Stock unit cost cannot be negative.");

            var priorValue = before * averageBefore;
            var movementValue = line.QuantityDelta * unitCost;
            var valueAfter = priorValue + movementValue;
            if (valueAfter < 0)
            {
                throw new InventoryPurchaseConflictException(
                    $"Product '{products[line.ProductId].Code}' stock value would become negative. Review the reversal or unit cost.");
            }
            var averageAfter = after == 0
                ? 0
                : decimal.Round(valueAfter / after, 4, MidpointRounding.AwayFromZero);

            balance.QuantityOnHand = after;
            balance.AverageUnitCost = averageAfter;
            balance.LastMovementAtUtc = now;
            balance.UpdatedByUserId = scope.UserId;

            transaction.Movements.Add(new StockMovement
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                StockTransactionId = transaction.Id,
                ProductId = line.ProductId,
                SourceLineId = line.SourceLineId,
                QuantityDelta = line.QuantityDelta,
                QuantityBefore = before,
                QuantityAfter = after,
                UnitCostSnapshot = unitCost,
                AverageCostBefore = averageBefore,
                AverageCostAfter = averageAfter,
                OccurredAtUtc = now
            });
        }

        _dbContext.StockTransactions.Add(transaction);
        return transaction;
    }

    public async Task<StockTransaction> ReverseAsync(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        StockTransaction original,
        string reversalType,
        string reason,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (original.SalonId != scope.SalonId || original.BranchId != runtime.BranchId)
            throw new InventoryPurchaseNotFoundException("Original stock transaction was not found.");

        var movements = original.Movements.Count > 0
            ? original.Movements
            : await _dbContext.StockMovements
                .Where(item => item.StockTransactionId == original.Id && item.SalonId == scope.SalonId)
                .ToListAsync(cancellationToken);
        if (movements.Count == 0)
            throw new InventoryPurchaseConflictException("Original stock transaction has no movements to reverse.");

        return await PostAsync(
            scope,
            runtime,
            reversalType,
            original.LocalBusinessDate,
            original.SourceReferenceType,
            original.SourceReferenceId,
            original.SourceReferenceNumber,
            reason,
            idempotencyKey,
            original.Id,
            movements.Select(item => new StockPostingLine(
                item.ProductId,
                -item.QuantityDelta,
                item.UnitCostSnapshot,
                item.SourceLineId)).ToArray(),
            cancellationToken);
    }

    public async Task<string> AllocateNumberAsync(
        InventoryScope scope,
        InventoryBranchRuntime runtime,
        string documentType,
        string defaultPrefix,
        CancellationToken cancellationToken)
    {
        var sequence = await _dbContext.DocumentSequences
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                item.ScopeType == "BRANCH" &&
                item.ScopeId == runtime.BranchId &&
                item.DocumentType == documentType,
                cancellationToken);
        if (sequence is null)
        {
            sequence = new DocumentSequence
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                ScopeType = "BRANCH",
                ScopeId = runtime.BranchId,
                DocumentType = documentType,
                Prefix = defaultPrefix,
                CurrentValue = 0,
                ResetPolicy = "NEVER",
                CreatedByUserId = scope.UserId
            };
            _dbContext.DocumentSequences.Add(sequence);
        }
        if (sequence.CurrentValue == long.MaxValue)
            throw new InventoryPurchaseConflictException($"{documentType} sequence reached its maximum value.");

        sequence.CurrentValue += 1;
        sequence.UpdatedByUserId = scope.UserId;
        var prefix = SafeSegment(sequence.Prefix, 20);
        var branch = SafeSegment(runtime.BranchCode, 8);
        return $"{prefix}-{branch}-{sequence.CurrentValue:D8}";
    }

    private static string SafeSegment(string value, int maximumLength)
    {
        var normalized = value.Trim().ToUpperInvariant();
        return normalized.Length <= maximumLength ? normalized : normalized[..maximumLength];
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record StockPostingLine(
    Guid ProductId,
    decimal QuantityDelta,
    decimal? UnitCost,
    Guid? SourceLineId);
