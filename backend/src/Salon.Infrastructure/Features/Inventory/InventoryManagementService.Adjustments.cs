using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class InventoryManagementService
{
    public async Task<StockMovementPageResult> PostAdjustmentAsync(
        PostInventoryAdjustmentCommand command,
        CancellationToken cancellationToken = default)
    {
        InventoryPurchaseValidators.ValidateAndThrow(command);
        var explicitKey = NormalizeOptional(command.IdempotencyKey);
        if (explicitKey is not null)
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, cancellationToken);
            InventoryAccessService.EnsureAdjustable(access, command.BranchId);
            var existing = await _stockLedger.FindIdempotentAsync(
                scope.SalonId,
                explicitKey,
                cancellationToken);
            if (existing is not null)
            {
                EnsureMatchingAdjustment(existing, command);
                return await MapTransactionPageAsync(scope.SalonId, existing.Id, cancellationToken);
            }
        }

        return await ExecuteSerializableAsync(async token =>
        {
            var scope = _accessService.GetScope();
            var access = await _accessService.GetAccessAsync(scope, token);
            InventoryAccessService.EnsureAdjustable(access, command.BranchId);
            var runtime = await _runtimeResolver.ResolveBranchAsync(
                scope.SalonId,
                command.BranchId,
                token);
            InventoryRuntimeResolver.EnsureBusinessDate(
                command.LocalBusinessDate,
                runtime,
                "localBusinessDate");

            var transactionType = command.TransactionType.Trim().ToUpperInvariant();
            if (transactionType == StockTransactionTypes.DamageWastage &&
                command.Lines.Any(item => item.QuantityDelta > 0))
            {
                throw new InventoryPurchaseConflictException(
                    "Damage/wastage lines must reduce stock.");
            }

            var key = explicitKey ?? $"inventory-adjustment:{Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16))}";
            var replay = await _stockLedger.FindIdempotentAsync(scope.SalonId, key, token);
            if (replay is not null)
            {
                EnsureMatchingAdjustment(replay, command);
                return await MapTransactionPageAsync(scope.SalonId, replay.Id, token);
            }

            var transaction = await _stockLedger.PostAsync(
                scope,
                runtime,
                transactionType,
                command.LocalBusinessDate,
                StockReferenceTypes.InventoryAdjustment,
                null,
                null,
                command.Reason.Trim(),
                key,
                null,
                command.Lines.Select(item => new StockPostingLine(
                    item.ProductId,
                    item.QuantityDelta,
                    item.UnitCost,
                    null)).ToArray(),
                token);

            // StockTransaction.Id SQL Server se generate hota hai. Pehle ledger graph
            // persist karo, warna audit aur outbox JSON me StockTransactionId = 0
            // permanently serialize ho jata hai.
            await SaveWithWriteHandlingAsync(
                "Inventory adjustment idempotency or stock relation conflict occurred.",
                token);

            AddAudit(
                scope,
                runtime.BranchId,
                "INVENTORY_ADJUSTMENT_POSTED",
                nameof(StockTransaction),
                transaction.Id,
                new
                {
                    transaction.TransactionNumber,
                    transaction.TransactionType,
                    Lines = transaction.Movements.Count,
                    command.Reason
                });
            AddOutbox("InventoryAdjustmentPosted", new
            {
                StockTransactionId = transaction.Id,
                transaction.TransactionNumber,
                transaction.SalonId,
                transaction.BranchId,
                transaction.TransactionType
            });
            await SaveWithWriteHandlingAsync(
                "Inventory adjustment audit or outbox relation conflict occurred.",
                token);
            return await MapTransactionPageAsync(scope.SalonId, transaction.Id, token);
        }, cancellationToken);
    }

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
}
