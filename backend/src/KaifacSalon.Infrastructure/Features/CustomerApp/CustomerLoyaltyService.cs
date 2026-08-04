using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerLoyaltyService(
    KaifacSalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver) : ICustomerLoyaltyService
{
    public async Task<CustomerLoyaltySummaryResult> GetSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var account = await dbContext.LoyaltyAccounts.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId &&
                           item.CustomerId == identity.CustomerId)
            .Select(item => new { item.CurrentPoints, item.LastTransactionAtUtc })
            .SingleOrDefaultAsync(cancellationToken);
        if (account is null) return new CustomerLoyaltySummaryResult(0, 0, 0, null);
        var transactions = dbContext.LoyaltyTransactions.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId &&
                           item.CustomerId == identity.CustomerId);
        var earned = await transactions.Where(item => item.PointsDelta > 0)
            .SumAsync(item => (long?)item.PointsDelta, cancellationToken) ?? 0;
        var redeemed = -(await transactions.Where(item => item.TransactionType == "REDEEM")
            .SumAsync(item => (long?)item.PointsDelta, cancellationToken) ?? 0);
        return new CustomerLoyaltySummaryResult(
            account.CurrentPoints, earned, redeemed, account.LastTransactionAtUtc);
    }

    public async Task<CustomerLoyaltyTransactionPageResult> GetTransactionsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["page"] = ["Page must be positive and page size must be between 1 and 100."] });
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var query = dbContext.LoyaltyTransactions.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId &&
                           item.CustomerId == identity.CustomerId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(item => item.OccurredAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(item => new CustomerLoyaltyTransactionResult(
                item.Id, item.TransactionType, item.PointsDelta,
                item.BalanceAfter, item.Reason, item.Branch.Name,
                item.OccurredAtUtc))
            .ToArrayAsync(cancellationToken);
        return new CustomerLoyaltyTransactionPageResult(
            items, page, pageSize, total,
            total == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize));
    }

}
