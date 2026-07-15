using KaifacSalon.Application.Features.Loyalty;

namespace KaifacSalon.Api.Endpoints.Loyalty;

public sealed record EarnLoyaltyPointsRequest(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId)
{
    public EarnLoyaltyPointsCommand ToCommand() =>
        new(
            CustomerId,
            BranchId,
            Points,
            Reason,
            IdempotencyKey,
            ReferenceType,
            ReferenceId);
}

public sealed record RedeemLoyaltyPointsRequest(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId)
{
    public RedeemLoyaltyPointsCommand ToCommand() =>
        new(
            CustomerId,
            BranchId,
            Points,
            Reason,
            IdempotencyKey,
            ReferenceType,
            ReferenceId);
}

public sealed record ExpireLoyaltyPointsRequest(
    Guid CustomerId,
    Guid BranchId,
    long Points,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId)
{
    public ExpireLoyaltyPointsCommand ToCommand() =>
        new(
            CustomerId,
            BranchId,
            Points,
            Reason,
            IdempotencyKey,
            ReferenceType,
            ReferenceId);
}

public sealed record AdjustLoyaltyPointsRequest(
    Guid CustomerId,
    Guid BranchId,
    long PointsDelta,
    string Reason,
    string IdempotencyKey,
    string? ReferenceType,
    string? ReferenceId)
{
    public AdjustLoyaltyPointsCommand ToCommand() =>
        new(
            CustomerId,
            BranchId,
            PointsDelta,
            Reason,
            IdempotencyKey,
            ReferenceType,
            ReferenceId);
}

public sealed record ReverseLoyaltyTransactionRequest(
    Guid BranchId,
    string Reason,
    string IdempotencyKey)
{
    public ReverseLoyaltyTransactionCommand ToCommand(Guid transactionId) =>
        new(transactionId, BranchId, Reason, IdempotencyKey);
}

public sealed record LoyaltyBranchOptionResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanAdjust)
{
    public static LoyaltyBranchOptionResponse FromResult(
        LoyaltyBranchOptionResult result) =>
        new(result.Id, result.Code, result.Name, result.IsActive, result.CanAdjust);
}

public sealed record LoyaltyOptionsResponse(
    IReadOnlyCollection<LoyaltyBranchOptionResponse> Branches)
{
    public static LoyaltyOptionsResponse FromResult(LoyaltyOptionsResult result) =>
        new(result.Branches.Select(LoyaltyBranchOptionResponse.FromResult).ToArray());
}

public sealed record LoyaltyCustomerOptionResponse(
    Guid Id,
    string Code,
    string FullName,
    string Mobile,
    long CurrentPoints)
{
    public static LoyaltyCustomerOptionResponse FromResult(
        LoyaltyCustomerOptionResult result) =>
        new(
            result.Id,
            result.Code,
            result.FullName,
            result.Mobile,
            result.CurrentPoints);
}

public sealed record LoyaltyAccountSummaryResponse(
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
    long VersionNumber)
{
    public static LoyaltyAccountSummaryResponse FromResult(
        LoyaltyAccountSummaryResult result) =>
        new(
            result.AccountId,
            result.CustomerId,
            result.CustomerCode,
            result.CustomerName,
            result.CustomerMobile,
            result.CurrentPoints,
            result.LifetimeEarnedPoints,
            result.LifetimeRedeemedPoints,
            result.LifetimeExpiredPoints,
            result.LifetimeAdjustmentPoints,
            result.LifetimeReversalPoints,
            result.LastTransactionAtUtc,
            result.VersionNumber);
}

public sealed record LoyaltyTransactionResponse(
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
    long VersionNumber)
{
    public static LoyaltyTransactionResponse FromResult(
        LoyaltyTransactionResult result) =>
        new(
            result.Id,
            result.LoyaltyAccountId,
            result.CustomerId,
            result.CustomerCode,
            result.CustomerName,
            result.BranchId,
            result.BranchCode,
            result.BranchName,
            result.TransactionType,
            result.PointsDelta,
            result.BalanceBefore,
            result.BalanceAfter,
            result.SourceType,
            result.ReferenceType,
            result.ReferenceId,
            result.Reason,
            result.IdempotencyKey,
            result.ReversesTransactionId,
            result.ReversalTransactionId,
            result.OccurredAtUtc,
            result.VersionNumber);
}

public sealed record LoyaltyAccountDetailResponse(
    LoyaltyAccountSummaryResponse Account,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<LoyaltyTransactionResponse> Transactions)
{
    public static LoyaltyAccountDetailResponse FromResult(
        LoyaltyAccountDetailResult result) =>
        new(
            LoyaltyAccountSummaryResponse.FromResult(result.Account),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.Transactions.Select(LoyaltyTransactionResponse.FromResult).ToArray());
}

public sealed record LoyaltyTransactionListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<LoyaltyTransactionResponse> Items)
{
    public static LoyaltyTransactionListResponse FromResult(
        LoyaltyTransactionListResult result) =>
        new(
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.Items.Select(LoyaltyTransactionResponse.FromResult).ToArray());
}
