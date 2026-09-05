namespace Salon.Application.Features.CustomerBenefits;

public static class MembershipSubscriptionStatusCodes
{
    public const string Scheduled = "SCHEDULED";
    public const string Active = "ACTIVE";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [Scheduled, Active, Expired, Cancelled],
        StringComparer.OrdinalIgnoreCase);
}

public sealed record MembershipSubscriptionBranchOptionResult(
    long Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanManage);

public sealed record MembershipSubscriptionPlanBranchOptionResult(
    long BranchId,
    decimal EffectivePrice);

public sealed record MembershipSubscriptionPlanOptionResult(
    long Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal DefaultPrice,
    int ValidityDays,
    decimal DiscountPercentage,
    IReadOnlyCollection<MembershipSubscriptionPlanBranchOptionResult> Branches);

public sealed record MembershipSubscriptionOptionsResult(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<MembershipSubscriptionBranchOptionResult> Branches,
    IReadOnlyCollection<MembershipSubscriptionPlanOptionResult> Plans);

public sealed record MembershipSubscriptionCustomerOptionResult(
    long Id,
    string Code,
    string FullName,
    string Mobile);

public sealed record MembershipSubscriptionResult(
    long Id,
    long CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerMobile,
    long MembershipPlanId,
    string PlanCode,
    string PlanNameEnglish,
    string PlanNameArabic,
    long PurchaseBranchId,
    string PurchaseBranchCode,
    string PurchaseBranchName,
    decimal PlanPrice,
    decimal PurchasedPrice,
    decimal PaidAmount,
    int ValidityDays,
    decimal DiscountPercentage,
    DateOnly PurchaseDate,
    DateOnly StartDate,
    DateOnly ExpiryDate,
    string Status,
    DateTime? CancelledAtUtc,
    string? CancellationReason,
    long? RenewedFromSubscriptionId,
    long? RenewalSubscriptionId,
    long VersionNumber);

public sealed record MembershipSubscriptionListResult(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<MembershipSubscriptionResult> Items);

public sealed record CreateMembershipSubscriptionCommand(
    long CustomerId,
    long MembershipPlanId,
    long PurchaseBranchId,
    DateOnly StartDate,
    decimal PaidAmount);

public sealed record RenewMembershipSubscriptionCommand(
    long Id,
    long PurchaseBranchId,
    DateOnly StartDate,
    decimal PaidAmount,
    long VersionNumber);

public sealed record CancelMembershipSubscriptionCommand(
    long Id,
    string Reason,
    long VersionNumber);

public interface IMembershipSubscriptionManagementService
{
    Task<MembershipSubscriptionOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<MembershipSubscriptionCustomerOptionResult>> SearchCustomersAsync(
        string search,
        int limit,
        CancellationToken cancellationToken = default);

    Task<MembershipSubscriptionListResult> GetSubscriptionsAsync(
        int page,
        int pageSize,
        long? branchId,
        long? customerId,
        long? membershipPlanId,
        string? status,
        string? search,
        CancellationToken cancellationToken = default);

    Task<MembershipSubscriptionResult> GetSubscriptionAsync(
        long id,
        CancellationToken cancellationToken = default);

    Task<MembershipSubscriptionResult> CreateSubscriptionAsync(
        CreateMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default);

    Task<MembershipSubscriptionResult> RenewSubscriptionAsync(
        RenewMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default);

    Task<MembershipSubscriptionResult> CancelSubscriptionAsync(
        CancelMembershipSubscriptionCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class MembershipSubscriptionValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Membership subscription request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class MembershipSubscriptionNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class MembershipSubscriptionConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class MembershipSubscriptionConcurrencyException()
    : InvalidOperationException(
        "This membership subscription was changed by another user. Refresh the page and try again.")
{
}

public sealed class MembershipSubscriptionAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
