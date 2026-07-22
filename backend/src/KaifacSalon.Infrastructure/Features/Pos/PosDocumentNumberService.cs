using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Pos;

internal sealed class PosDocumentNumberService(KaifacSalonDbContext dbContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;

    public async Task<string> AllocateAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        string documentType,
        string prefix,
        CancellationToken cancellationToken)
    {
        var sequence = await _dbContext.DocumentSequences.SingleOrDefaultAsync(item =>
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
                Prefix = prefix,
                CurrentValue = 0,
                ResetPolicy = "NEVER",
                CreatedByUserId = scope.UserId
            };
            _dbContext.DocumentSequences.Add(sequence);
        }

        if (sequence.CurrentValue == long.MaxValue)
            throw new PosConflictException($"{documentType} number sequence is exhausted.");

        sequence.CurrentValue += 1;
        sequence.UpdatedByUserId = scope.UserId;
        return $"{Segment(sequence.Prefix, 20)}-{Segment(runtime.BranchCode, 8)}-{sequence.CurrentValue:D8}";
    }

    private static string Segment(string value, int maximumLength)
    {
        var normalized = value.Trim().ToUpperInvariant();
        return normalized.Length <= maximumLength ? normalized : normalized[..maximumLength];
    }
}
