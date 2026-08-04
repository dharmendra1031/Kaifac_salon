namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerOfferResult(
    Guid Id, string Code, string NameEnglish, string NameArabic,
    string? DescriptionEnglish, string? DescriptionArabic,
    string DiscountType, decimal DiscountValue, decimal? MaximumDiscount,
    decimal MinimumSpend, DateTime StartsAtUtc, DateTime EndsAtUtc,
    bool FirstBookingOnly);

public sealed record ValidateCustomerCouponCommand(
    string Code, Guid BranchId, IReadOnlyCollection<Guid> ServiceIds);

public sealed record CustomerCouponValidationResult(
    bool IsValid, string Code, string? Message,
    decimal EligibleSubtotal, decimal DiscountAmount, decimal TotalAfterDiscount);

public interface ICustomerOfferService
{
    Task<IReadOnlyCollection<CustomerOfferResult>> GetOffersAsync(
        Guid branchId, CancellationToken cancellationToken = default);
    Task<CustomerCouponValidationResult> ValidateCouponAsync(
        ValidateCustomerCouponCommand command, CancellationToken cancellationToken = default);
}

public static class CustomerOfferValidators
{
    public static ValidateCustomerCouponCommand Normalize(ValidateCustomerCouponCommand command)
    {
        var errors = new Dictionary<string, string[]>();
        var code = command.Code.Trim().ToUpperInvariant();
        var serviceIds = command.ServiceIds ?? [];
        if (code.Length is < 2 or > 50) errors["code"] = ["Coupon code must be between 2 and 50 characters."];
        if (command.BranchId == Guid.Empty) errors["branchId"] = ["Branch is required."];
        if (serviceIds.Count == 0)
            errors["serviceIds"] = ["At least one service is required."];
        else if (serviceIds.Any(item => item == Guid.Empty) || serviceIds.Distinct().Count() != serviceIds.Count)
            errors["serviceIds"] = ["Service ids must be valid and unique."];
        if (errors.Count > 0) throw new CustomerBookingValidationException(errors);
        return new ValidateCustomerCouponCommand(code, command.BranchId, serviceIds);
    }
}
