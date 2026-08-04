namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerMembershipResult(
    Guid Id,
    string PlanCode,
    string PlanNameEnglish,
    string PlanNameArabic,
    decimal PurchasedPrice,
    decimal DiscountPercentage,
    DateOnly StartDate,
    DateOnly ExpiryDate,
    string Status);

public sealed record CustomerPackageBalanceResult(
    Guid ServiceId,
    string ServiceNameEnglish,
    string ServiceNameArabic,
    decimal AllowedQuantity,
    decimal ConsumedQuantity,
    decimal RemainingQuantity);

public sealed record CustomerPackageResult(
    Guid Id,
    string PackageCode,
    string PackageNameEnglish,
    string PackageNameArabic,
    DateOnly StartDate,
    DateOnly ExpiryDate,
    string Status,
    IReadOnlyCollection<CustomerPackageBalanceResult> Balances);

public sealed record CustomerBenefitsResult(
    int ActiveMembershipCount,
    int ActivePackageCount,
    CustomerMembershipResult? CurrentMembership,
    IReadOnlyCollection<CustomerPackageResult> ActivePackages);

public interface ICustomerBenefitService
{
    Task<CustomerBenefitsResult> GetBenefitsAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<CustomerMembershipResult>> GetMembershipsAsync(
        CancellationToken cancellationToken = default);
}
