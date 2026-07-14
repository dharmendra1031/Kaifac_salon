namespace KaifacSalon.Application.Features.Loyalty;

public static class LoyaltyPermissionCodes
{
    public const string View = "loyalty.view";
    public const string Manage = "loyalty.manage";
    public const string Adjust = "loyalty.adjust";
}

public static class LoyaltyTransactionTypeCodes
{
    public const string Earn = "EARN";
    public const string Redeem = "REDEEM";
    public const string Expire = "EXPIRE";
    public const string Adjustment = "ADJUSTMENT";
    public const string Reversal = "REVERSAL";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [Earn, Redeem, Expire, Adjustment, Reversal],
        StringComparer.OrdinalIgnoreCase);
}

public static class LoyaltySourceTypeCodes
{
    public const string Manual = "MANUAL";
    public const string Pos = "POS";
    public const string System = "SYSTEM";
    public const string Migration = "MIGRATION";
}

public sealed record LoyaltyBranchOptionResult(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanAdjust);

public sealed record LoyaltyOptionsResult(
    IReadOnlyCollection<LoyaltyBranchOptionResult> Branches);

public sealed record LoyaltyCustomerOptionResult(
    Guid Id,
    string Code,
    string FullName,
    string Mobile,
    long CurrentPoints);

public sealed record LoyaltyAccountSummaryResult(
    Guid? AccountId,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerMobile,
    long CurrentPoints,
    long LifetimeEarnedPoints,
    long LifetimeRedeemedPoints,
    long LifetimeExpiredPoints,
    long LifetimeAdjustmentPoints,
    long LifetimeReversalPoints,
    DateTime? LastTransactionAtUtc,
    long VersionNumber);

public sealed record LoyaltyTransactionResult(
    Guid Id,
    Guid LoyaltyAccountId,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    Guid BranchId,
    string BranchCode,
    string BranchName,
    string TransactionType,
    long PointsDelta,
    long BalanceBefore,
    long BalanceAfter,
    string SourceType,
    string? ReferenceType,
    string? ReferenceId,
    string Reason,
    string IdempotencyKey,
    Guid? ReversesTransactionId,
    Guid? ReversalTransactionId,
    DateTime OccurredAtUtc,
    long VersionNumber);

public sealed record LoyaltyAccountDetailResult(
    LoyaltyAccountSummaryResult Account,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<LoyaltyTransactionResult> Transactions);

public sealed record LoyaltyTransactionListResult(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<LoyaltyTransactionResult> Items);

public sealed record EarnLoyaltyPointsCommand(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId);

public sealed record RedeemLoyaltyPointsCommand(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId);

public sealed record ExpireLoyaltyPointsCommand(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId);

public sealed record AdjustLoyaltyPointsCommand(
    Guid CustomerId,
    Guid BranchId,
    long PointsDelta,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId);

public sealed record ReverseLoyaltyTransactionCommand(
    Guid TransactionId,
    Guid BranchId,
    string Reason,
    string IdempotencyKey);

public interface ILoyaltyManagementService
{
    Task<LoyaltyOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<LoyaltyCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default);

    Task<LoyaltyAccountDetailResult> GetAccountAsync(
        Guid customerId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionListResult> GetTransactionsAsync(
        int page,
        int pageSize,
        Guid? customerId,
        Guid? branchId,
        string? transactionType,
        string? search,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionResult> EarnAsync(
        EarnLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionResult> RedeemAsync(
        RedeemLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionResult> ExpireAsync(
        ExpireLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionResult> AdjustAsync(
        AdjustLoyaltyPointsCommand command,
        CancellationToken cancellationToken = default);

    Task<LoyaltyTransactionResult> ReverseAsync(
        ReverseLoyaltyTransactionCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class LoyaltyValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Loyalty request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class LoyaltyNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class LoyaltyConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class LoyaltyConcurrencyException()
    : InvalidOperationException(
        "The loyalty account was changed by another request. Refresh and try again.")
{
}

public sealed class LoyaltyAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
