using KaifacSalon.Application.Features.CustomerBenefits;

namespace KaifacSalon.Api.Endpoints.CustomerBenefits;

public sealed record CreateMembershipSubscriptionRequest(
    Guid CustomerId,
    Guid MembershipPlanId,
    Guid PurchaseBranchId,
    DateOnly StartDate,
    decimal PaidAmount)
{
    public CreateMembershipSubscriptionCommand ToCommand() =>
        new(CustomerId, MembershipPlanId, PurchaseBranchId, StartDate, PaidAmount);
}

public sealed record RenewMembershipSubscriptionRequest(
    Guid PurchaseBranchId,
    DateOnly StartDate,
    decimal PaidAmount,
    long VersionNumber)
{
    public RenewMembershipSubscriptionCommand ToCommand(Guid id) =>
        new(id, PurchaseBranchId, StartDate, PaidAmount, VersionNumber);
}

public sealed record CancelMembershipSubscriptionRequest(
    string Reason,
    long VersionNumber)
{
    public CancelMembershipSubscriptionCommand ToCommand(Guid id) =>
        new(id, Reason, VersionNumber);
}

public sealed record MembershipSubscriptionBranchOptionResponse(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    bool CanManage)
{
    public static MembershipSubscriptionBranchOptionResponse FromResult(
        MembershipSubscriptionBranchOptionResult result) =>
        new(result.Id, result.Code, result.Name, result.IsActive, result.CanManage);
}

public sealed record MembershipSubscriptionPlanBranchOptionResponse(
    Guid BranchId,
    decimal EffectivePrice)
{
    public static MembershipSubscriptionPlanBranchOptionResponse FromResult(
        MembershipSubscriptionPlanBranchOptionResult result) =>
        new(result.BranchId, result.EffectivePrice);
}

public sealed record MembershipSubscriptionPlanOptionResponse(
    Guid Id,
    string Code,
    string NameEnglish,
    string NameArabic,
    decimal DefaultPrice,
    int ValidityDays,
    decimal DiscountPercentage,
    IReadOnlyCollection<MembershipSubscriptionPlanBranchOptionResponse> Branches)
{
    public static MembershipSubscriptionPlanOptionResponse FromResult(
        MembershipSubscriptionPlanOptionResult result) =>
        new(
            result.Id,
            result.Code,
            result.NameEnglish,
            result.NameArabic,
            result.DefaultPrice,
            result.ValidityDays,
            result.DiscountPercentage,
            result.Branches
                .Select(MembershipSubscriptionPlanBranchOptionResponse.FromResult)
                .ToArray());
}

public sealed record MembershipSubscriptionOptionsResponse(
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<MembershipSubscriptionBranchOptionResponse> Branches,
    IReadOnlyCollection<MembershipSubscriptionPlanOptionResponse> Plans)
{
    public static MembershipSubscriptionOptionsResponse FromResult(
        MembershipSubscriptionOptionsResult result) =>
        new(
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.TodayLocalDate,
            result.Branches
                .Select(MembershipSubscriptionBranchOptionResponse.FromResult)
                .ToArray(),
            result.Plans
                .Select(MembershipSubscriptionPlanOptionResponse.FromResult)
                .ToArray());
}

public sealed record MembershipSubscriptionCustomerOptionResponse(
    Guid Id,
    string Code,
    string FullName,
    string Mobile)
{
    public static MembershipSubscriptionCustomerOptionResponse FromResult(
        MembershipSubscriptionCustomerOptionResult result) =>
        new(result.Id, result.Code, result.FullName, result.Mobile);
}

public sealed record MembershipSubscriptionResponse(
    Guid Id,
    Guid CustomerId,
    string CustomerCode,
    string CustomerName,
    string CustomerMobile,
    Guid MembershipPlanId,
    string PlanCode,
    string PlanNameEnglish,
    string PlanNameArabic,
    Guid PurchaseBranchId,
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
    Guid? RenewedFromSubscriptionId,
    Guid? RenewalSubscriptionId,
    long VersionNumber)
{
    public static MembershipSubscriptionResponse FromResult(
        MembershipSubscriptionResult result) =>
        new(
            result.Id,
            result.CustomerId,
            result.CustomerCode,
            result.CustomerName,
            result.CustomerMobile,
            result.MembershipPlanId,
            result.PlanCode,
            result.PlanNameEnglish,
            result.PlanNameArabic,
            result.PurchaseBranchId,
            result.PurchaseBranchCode,
            result.PurchaseBranchName,
            result.PlanPrice,
            result.PurchasedPrice,
            result.PaidAmount,
            result.ValidityDays,
            result.DiscountPercentage,
            result.PurchaseDate,
            result.StartDate,
            result.ExpiryDate,
            result.Status,
            result.CancelledAtUtc,
            result.CancellationReason,
            result.RenewedFromSubscriptionId,
            result.RenewalSubscriptionId,
            result.VersionNumber);
}

public sealed record MembershipSubscriptionListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<MembershipSubscriptionResponse> Items)
{
    public static MembershipSubscriptionListResponse FromResult(
        MembershipSubscriptionListResult result) =>
        new(
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.CurrencyCode,
            result.CurrencySymbol,
            result.CurrencyDecimalDigits,
            result.TodayLocalDate,
            result.Items.Select(MembershipSubscriptionResponse.FromResult).ToArray());
}
