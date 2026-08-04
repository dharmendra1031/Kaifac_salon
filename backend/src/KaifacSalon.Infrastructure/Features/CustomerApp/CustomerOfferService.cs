using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.CustomerApp;

public sealed class CustomerOfferService(
    KaifacSalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver) : ICustomerOfferService
{
    public async Task<IReadOnlyCollection<CustomerOfferResult>> GetOffersAsync(
        Guid branchId, CancellationToken cancellationToken = default)
    {
        if (branchId == Guid.Empty)
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["branchId"] = ["Branch is required."] });
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        await EnsureBranchAsync(identity.SalonId, branchId, cancellationToken);
        var now = DateTime.UtcNow;
        var hasBookings = await dbContext.Appointments.AsNoTracking().AnyAsync(
            item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId,
            cancellationToken);
        var offers = await OfferQuery(identity.SalonId, branchId, now)
            .Where(item => !item.FirstBookingOnly || !hasBookings)
            .OrderBy(item => item.EndsAtUtc)
            .ToListAsync(cancellationToken);
        var usage = await dbContext.CustomerOfferRedemptions.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId)
            .GroupBy(item => item.OfferId)
            .Select(group => new { OfferId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.OfferId, item => item.Count, cancellationToken);
        return offers
            .Where(item => item.MaximumUsesPerCustomer is null ||
                           usage.GetValueOrDefault(item.Id) < item.MaximumUsesPerCustomer)
            .Select(MapOffer).ToArray();
    }

    public async Task<CustomerCouponValidationResult> ValidateCouponAsync(
        ValidateCustomerCouponCommand command,
        CancellationToken cancellationToken = default)
    {
        command = CustomerOfferValidators.Normalize(command);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        await EnsureBranchAsync(identity.SalonId, command.BranchId, cancellationToken);
        var now = DateTime.UtcNow;
        var offer = await OfferQuery(identity.SalonId, command.BranchId, now)
            .SingleOrDefaultAsync(item => item.Code == command.Code, cancellationToken);
        if (offer is null) return Invalid(command.Code, "Coupon is unavailable or expired.");
        if (offer.FirstBookingOnly && await dbContext.Appointments.AsNoTracking().AnyAsync(
                item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId,
                cancellationToken))
            return Invalid(command.Code, "Coupon is only available for the first booking.");
        if (offer.MaximumUsesPerCustomer is int maximum &&
            await dbContext.CustomerOfferRedemptions.AsNoTracking().CountAsync(
                item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId &&
                        item.OfferId == offer.Id, cancellationToken) >= maximum)
            return Invalid(command.Code, "Coupon usage limit has been reached.");

        var restrictedIds = offer.Services.Select(item => item.ServiceId).ToHashSet();
        var eligibleIds = restrictedIds.Count == 0
            ? command.ServiceIds.ToArray()
            : command.ServiceIds.Where(restrictedIds.Contains).ToArray();
        if (eligibleIds.Length == 0) return Invalid(command.Code, "Coupon does not apply to the selected services.");
        var today = DateOnly.FromDateTime(now);
        var services = await dbContext.Services.AsNoTracking()
            .Where(item => item.SalonId == identity.SalonId && item.IsActive &&
                           item.DeletedAtUtc == null && eligibleIds.Contains(item.Id))
            .Select(item => new
            {
                item.Id,
                item.Price,
                Override = item.BranchPriceOverrides
                    .Where(value => value.BranchId == command.BranchId && value.IsActive &&
                                    value.DeletedAtUtc == null && value.EffectiveFrom <= today &&
                                    (value.EffectiveTo == null || value.EffectiveTo >= today))
                    .OrderByDescending(value => value.EffectiveFrom)
                    .Select(value => (decimal?)value.Price).FirstOrDefault()
            }).ToArrayAsync(cancellationToken);
        if (services.Length != eligibleIds.Length)
            return Invalid(command.Code, "One or more selected services are unavailable.");
        var subtotal = services.Sum(item => item.Override ?? item.Price);
        if (subtotal < offer.MinimumSpend)
            return Invalid(command.Code, $"Minimum eligible spend is {offer.MinimumSpend:0.###}.", subtotal);
        var discount = offer.DiscountType == "PERCENTAGE"
            ? subtotal * offer.DiscountValue / 100m
            : offer.DiscountValue;
        if (offer.MaximumDiscount is decimal cap) discount = Math.Min(discount, cap);
        discount = Math.Min(subtotal, Math.Max(0, discount));
        return new CustomerCouponValidationResult(
            true, offer.Code, null, subtotal, discount, subtotal - discount);
    }

    private IQueryable<CustomerOffer> OfferQuery(Guid salonId, Guid branchId, DateTime now) =>
        dbContext.CustomerOffers.AsNoTracking()
            .Include(item => item.Branches)
            .Include(item => item.Services)
            .Where(item => item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null &&
                           item.StartsAtUtc <= now && item.EndsAtUtc >= now &&
                           (!item.Branches.Any() || item.Branches.Any(value => value.BranchId == branchId)));

    private async Task EnsureBranchAsync(Guid salonId, Guid branchId, CancellationToken token)
    {
        if (!await dbContext.Branches.AsNoTracking().AnyAsync(item =>
                item.Id == branchId && item.SalonId == salonId &&
                item.IsActive && item.DeletedAtUtc == null, token))
            throw new CustomerBookingNotFoundException("Offer branch was not found.");
    }

    private static CustomerOfferResult MapOffer(CustomerOffer item) => new(
        item.Id, item.Code, item.NameEnglish, item.NameArabic,
        item.DescriptionEnglish, item.DescriptionArabic, item.DiscountType,
        item.DiscountValue, item.MaximumDiscount, item.MinimumSpend,
        item.StartsAtUtc, item.EndsAtUtc, item.FirstBookingOnly);

    private static CustomerCouponValidationResult Invalid(
        string code, string message, decimal subtotal = 0) =>
        new(false, code, message, subtotal, 0, subtotal);
}
