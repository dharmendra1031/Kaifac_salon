using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosDocumentNumberService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<string> AllocateAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        string documentType,
        string prefix,
        CancellationToken cancellationToken,
        int? posNo = null)
    {
        var sequenceDocumentType = posNo.HasValue
            ? $"{documentType}:POS:{posNo.Value}"
            : documentType;
        // Multiple split payments can reserve numbers before the transaction first calls SaveChanges.
        // Check Added/Tracked sequences too; a SQL query cannot see an uncommitted Added entity.
        var sequence = _dbContext.DocumentSequences.Local.FirstOrDefault(item =>
            item.SalonId == scope.SalonId &&
            item.BranchId == runtime.BranchId &&
            item.ScopeType == "BRANCH" &&
            item.ScopeId == runtime.BranchId &&
            item.DocumentType == sequenceDocumentType);

        sequence ??= await _dbContext.DocumentSequences.SingleOrDefaultAsync(item =>
            item.SalonId == scope.SalonId &&
            item.BranchId == runtime.BranchId &&
            item.ScopeType == "BRANCH" &&
            item.ScopeId == runtime.BranchId &&
            item.DocumentType == sequenceDocumentType,
            cancellationToken);

        if (sequence is null)
        {
            sequence = new DocumentSequence
            {
                SalonId = scope.SalonId,
                BranchId = runtime.BranchId,
                ScopeType = "BRANCH",
                ScopeId = runtime.BranchId,
                DocumentType = sequenceDocumentType,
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
        var posSegment = posNo.HasValue ? $"-P{posNo.Value}" : string.Empty;
        if (documentType != "INVOICE")
            return $"{Segment(sequence.Prefix, 20)}-{Segment(runtime.BranchCode, 8)}{posSegment}-{sequence.CurrentValue:D8}";

        // Branch code can change or share its first eight characters with another branch.
        var prefixSegment = Segment(sequence.Prefix, 20);
        var serialSegment = $"-{sequence.CurrentValue:D8}";
        var branchIdSegment = $"-B{runtime.BranchId}";
        var codeLength = Math.Min(8,
            60 - prefixSegment.Length - 1 - branchIdSegment.Length - posSegment.Length - serialSegment.Length);
        if (codeLength < 1)
            throw new PosConflictException($"{documentType} number is too long.");
        return $"{prefixSegment}-{Segment(runtime.BranchCode, codeLength)}{branchIdSegment}{posSegment}{serialSegment}";
    }

    private static string Segment(string value, int maximumLength)
    {
        var normalized = value.Trim().ToUpperInvariant();
        return normalized.Length <= maximumLength ? normalized : normalized[..maximumLength];
    }
}
