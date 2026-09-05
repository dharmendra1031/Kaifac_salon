using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Inventory;

/// <summary>
/// Stock ledger invariant boundary. Posting/reversal and document numbering
/// live in adjacent partial files so stock accounting remains centralized.
/// </summary>
public sealed partial class StockLedgerService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed record StockPostingLine(
    long ProductId,
    decimal QuantityDelta,
    decimal? UnitCost,
    long? SourceLineId);
