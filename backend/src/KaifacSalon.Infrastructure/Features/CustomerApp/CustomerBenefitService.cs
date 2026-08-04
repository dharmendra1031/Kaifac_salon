using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerBenefitService(
    KaifacSalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver) : ICustomerBenefitService
{
    public async Task<CustomerBenefitsResult> GetBenefitsAsync(
        CancellationToken cancellationToken = default)
    {
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var memberships = await MembershipQuery(identity.SalonId, identity.CustomerId)
            .Where(item => item.CancelledAtUtc == null && item.ExpiryDate >= today)
            .OrderByDescending(item => item.ExpiryDate)
            .ToListAsync(cancellationToken);
        var packages = await dbContext.CustomerPackages.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId &&
                           item.CustomerId == identity.CustomerId &&
                           item.CancelledAtUtc == null &&
                           item.ExpiryDate >= today)
            .Include(item => item.Balances)
                .ThenInclude(balance => balance.Service)
            .OrderByDescending(item => item.ExpiryDate)
            .ToListAsync(cancellationToken);
        return new CustomerBenefitsResult(
            memberships.Count,
            packages.Count,
            memberships.Select(MapMembership).FirstOrDefault(),
            packages.Select(item => new CustomerPackageResult(
                item.Id,
                item.PackageCodeSnapshot,
                item.PackageNameEnglishSnapshot,
                item.PackageNameArabicSnapshot,
                item.StartDate,
                item.ExpiryDate,
                item.Status,
                item.Balances.Select(balance => new CustomerPackageBalanceResult(
                    balance.ServiceId,
                    balance.Service.NameEnglish,
                    balance.Service.NameArabic,
                    balance.AllowedQuantitySnapshot,
                    balance.ConsumedQuantity,
                    balance.RemainingQuantity)).ToArray())).ToArray());
    }

    public async Task<IReadOnlyCollection<CustomerMembershipResult>> GetMembershipsAsync(
        CancellationToken cancellationToken = default)
    {
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        return await MembershipQuery(identity.SalonId, identity.CustomerId)
            .OrderByDescending(item => item.PurchaseDate)
            .Select(item => new CustomerMembershipResult(
                item.Id,
                item.PlanCodeSnapshot,
                item.PlanNameEnglishSnapshot,
                item.PlanNameArabicSnapshot,
                item.PurchasedPrice,
                item.DiscountPercentageSnapshot,
                item.StartDate,
                item.ExpiryDate,
                item.CancelledAtUtc != null ? "CANCELLED" :
                    item.ExpiryDate < DateOnly.FromDateTime(DateTime.UtcNow) ? "EXPIRED" : "ACTIVE"))
            .ToArrayAsync(cancellationToken);
    }

    private IQueryable<KaifacSalon.Domain.Entities.MembershipSubscription> MembershipQuery(
        Guid salonId, Guid customerId) => dbContext.MembershipSubscriptions.AsNoTracking()
            .Where(item => item.SalonId == salonId &&
                           item.CustomerId == customerId);

    private static CustomerMembershipResult MapMembership(
        KaifacSalon.Domain.Entities.MembershipSubscription item) => new(
        item.Id, item.PlanCodeSnapshot, item.PlanNameEnglishSnapshot,
        item.PlanNameArabicSnapshot, item.PurchasedPrice,
        item.DiscountPercentageSnapshot, item.StartDate, item.ExpiryDate, "ACTIVE");

}
