using Salon.Application.Features.Inventory;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Inventory;

public sealed partial class StockLedgerService
{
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
        {
            throw new InventoryPurchaseConflictException(
                $"{documentType} sequence reached its maximum value.");
        }

        sequence.CurrentValue += 1;
        sequence.UpdatedByUserId = scope.UserId;
        var prefix = SafeSegment(sequence.Prefix, 20);
        var branch = SafeSegment(runtime.BranchCode, 8);
        return $"{prefix}-{branch}-{sequence.CurrentValue:D8}";
    }

    private static string SafeSegment(string value, int maximumLength)
    {
        var normalized = value.Trim().ToUpperInvariant();
        return normalized.Length <= maximumLength
            ? normalized
            : normalized[..maximumLength];
    }
}
