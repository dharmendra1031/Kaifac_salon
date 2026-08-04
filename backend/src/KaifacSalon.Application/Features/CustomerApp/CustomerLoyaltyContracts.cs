namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerLoyaltySummaryResult(
    long CurrentPoints,
    long LifetimeEarnedPoints,
    long LifetimeRedeemedPoints,
    DateTime? LastTransactionAtUtc);

public sealed record CustomerLoyaltyTransactionResult(
    Guid Id,
    string TransactionType,
    long PointsDelta,
    long BalanceAfter,
    string Reason,
    string BranchName,
    DateTime OccurredAtUtc);

public sealed record CustomerLoyaltyTransactionPageResult(
    IReadOnlyCollection<CustomerLoyaltyTransactionResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public interface ICustomerLoyaltyService
{
    Task<CustomerLoyaltySummaryResult> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<CustomerLoyaltyTransactionPageResult> GetTransactionsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default);
}
