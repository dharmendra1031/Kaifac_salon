using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosBenefitPostingService
{
    private async Task PostMembershipsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        IReadOnlyCollection<(PricedPosLine line, int index)> membershipLines,
        CancellationToken cancellationToken)
    {
        if (membershipLines.Count == 0)
            return;

        var customer = sale.Customer!;
        var planIds = membershipLines
            .Select(item => item.line.ItemId)
            .Distinct()
            .Order()
            .ToArray();
        foreach (var planId in planIds)
        {
            await AcquireMembershipRenewalLockAsync(
                scope.SalonId,
                customer.Id,
                planId,
                cancellationToken);
        }

        var plans = await _dbContext.MembershipPlans
            .Where(item =>
                item.SalonId == scope.SalonId &&
                planIds.Contains(item.Id) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var latestSubscriptions = (await _dbContext.MembershipSubscriptions
                .Where(item =>
                    item.SalonId == scope.SalonId &&
                    item.CustomerId == customer.Id &&
                    planIds.Contains(item.MembershipPlanId) &&
                    item.CancelledAtUtc == null)
                .OrderByDescending(item => item.ExpiryDate)
                .ToListAsync(cancellationToken))
            .GroupBy(item => item.MembershipPlanId)
            .ToDictionary(group => group.Key, group => group.First());

        foreach (var (pricedLine, index) in membershipLines)
        {
            if (!plans.TryGetValue(pricedLine.ItemId, out var plan))
            {
                throw new PosConflictException(
                    "Membership plan changed while the sale was being completed.");
            }

            latestSubscriptions.TryGetValue(plan.Id, out var previous);
            var startDate = previous is not null && previous.ExpiryDate >= sale.LocalBusinessDate
                ? previous.ExpiryDate.AddDays(1)
                : sale.LocalBusinessDate;
            var invoiceLine = invoiceLines[index];
            var subscription = new MembershipSubscription
            {
                SalonId = scope.SalonId,
                CustomerId = customer.Id,
                MembershipPlanId = plan.Id,
                PurchaseBranchId = runtime.BranchId,
                RenewedFromSubscriptionId = previous?.Id,
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoiceLineId = invoiceLine.Id,
                PurchaseInvoiceLineType = InvoiceLineTypes.Membership,
                PlanCodeSnapshot = plan.Code,
                PlanNameEnglishSnapshot = plan.NameEnglish,
                PlanNameArabicSnapshot = plan.NameArabic,
                PlanPriceSnapshot = pricedLine.CatalogUnitPrice,
                PurchasedPrice = pricedLine.TotalAmount,
                PaidAmount = pricedLine.TotalAmount,
                ValidityDaysSnapshot = plan.ValidityDays,
                DiscountPercentageSnapshot = plan.DiscountPercentage,
                PurchaseDate = sale.LocalBusinessDate,
                StartDate = startDate,
                ExpiryDate = startDate.AddDays(plan.ValidityDays - 1),
                CreatedByUserId = scope.UserId
            };
            _dbContext.MembershipSubscriptions.Add(subscription);
            latestSubscriptions[plan.Id] = subscription;
        }
    }

    private async Task AcquireMembershipRenewalLockAsync(
        long salonId,
        long customerId,
        long membershipPlanId,
        CancellationToken cancellationToken)
    {
        // Same-customer/same-plan checkouts must serialize before choosing the next start date.
        if (!_dbContext.Database.IsSqlServer())
            return;

        var resource = $"membership-renewal:{salonId}:{customerId}:{membershipPlanId}";
        await _dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @lockResult int;
            EXEC @lockResult = sys.sp_getapplock
                @Resource = {resource},
                @LockMode = 'Exclusive',
                @LockOwner = 'Transaction',
                @LockTimeout = 30000;
            IF @lockResult < 0
                THROW 51000, 'Could not serialize the membership renewal.', 1;
            """, cancellationToken);
    }
}
