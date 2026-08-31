using System.Security.Cryptography;
using System.Text;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Pos;

internal sealed class PosBenefitPostingService(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task PostPurchasesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        CancellationToken cancellationToken)
    {
        if (sale.Customer is null) return;

        var membershipLineIndexes = sale.Lines.Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Membership).ToArray();
        var packageLineIndexes = sale.Lines.Select((line, index) => (line, index))
            .Where(item => item.line.Type == InvoiceLineTypes.Package).ToArray();

        await PostMembershipsAsync(
            scope, runtime, sale, invoice, invoiceLines, membershipLineIndexes, cancellationToken);
        await PostPackagesAsync(
            scope, runtime, sale, invoice, invoiceLines, packageLineIndexes, cancellationToken);
    }

    private async Task PostMembershipsAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        IReadOnlyCollection<(PricedPosLine line, int index)> membershipLines,
        CancellationToken cancellationToken)
    {
        if (membershipLines.Count == 0) return;
        var customer = sale.Customer!;
        var planIds = membershipLines.Select(item => item.line.ItemId).Distinct().Order().ToArray();
        foreach (var planId in planIds)
        {
            await AcquireMembershipRenewalLockAsync(
                scope.SalonId,
                customer.Id,
                planId,
                cancellationToken);
        }
        var plans = await _dbContext.MembershipPlans
            .Where(item => item.SalonId == scope.SalonId && planIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var latestSubscriptions = (await _dbContext.MembershipSubscriptions
            .Where(item => item.SalonId == scope.SalonId && item.CustomerId == customer.Id &&
                           planIds.Contains(item.MembershipPlanId) && item.CancelledAtUtc == null)
            .OrderByDescending(item => item.ExpiryDate)
            .ToListAsync(cancellationToken))
            .GroupBy(item => item.MembershipPlanId)
            .ToDictionary(group => group.Key, group => group.First());

        foreach (var (pricedLine, index) in membershipLines)
        {
            if (!plans.TryGetValue(pricedLine.ItemId, out var plan))
                throw new PosConflictException("Membership plan changed while the sale was being completed.");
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

    private async Task PostPackagesAsync(
        PosScope scope,
        PosBranchRuntime runtime,
        PricedPosSale sale,
        SalonInvoice invoice,
        IReadOnlyList<InvoiceLine> invoiceLines,
        IReadOnlyCollection<(PricedPosLine line, int index)> packageLines,
        CancellationToken cancellationToken)
    {
        if (packageLines.Count == 0) return;
        var customer = sale.Customer!;
        var packageIds = packageLines.Select(item => item.line.ItemId).Distinct().ToArray();
        var packages = await _dbContext.ServicePackages
            .Include(item => item.Items.Where(packageItem => packageItem.IsActive && packageItem.DeletedAtUtc == null))
            .Where(item => item.SalonId == scope.SalonId && packageIds.Contains(item.Id) &&
                           item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        foreach (var (pricedLine, index) in packageLines)
        {
            if (!packages.TryGetValue(pricedLine.ItemId, out var package) || package.Items.Count == 0)
                throw new PosConflictException("Service package changed while the sale was being completed.");
            var invoiceLine = invoiceLines[index];
            var purchasedPackage = new CustomerPackage
            {
                SalonId = scope.SalonId,
                CustomerId = customer.Id,
                ServicePackageId = package.Id,
                PurchaseBranchId = runtime.BranchId,
                PurchaseInvoiceId = invoice.Id,
                PurchaseInvoiceLineId = invoiceLine.Id,
                PurchaseInvoiceLineType = InvoiceLineTypes.Package,
                PackageCodeSnapshot = package.Code,
                PackageNameEnglishSnapshot = package.NameEnglish,
                PackageNameArabicSnapshot = package.NameArabic,
                PackagePriceSnapshot = pricedLine.CatalogUnitPrice,
                PurchasedPrice = pricedLine.TotalAmount,
                PurchaseDate = sale.LocalBusinessDate,
                StartDate = sale.LocalBusinessDate,
                ExpiryDate = sale.LocalBusinessDate.AddDays(package.ValidityDays - 1),
                Status = CustomerPackageStatuses.Active,
                CreatedByUserId = scope.UserId
            };

            foreach (var item in package.Items.OrderBy(item => item.DisplayOrder))
            {
                var allowed = (decimal)item.AllowedQuantity;
                var balance = new CustomerPackageBalance
                {
                    SalonId = scope.SalonId,
                    CustomerPackageId = purchasedPackage.Id,
                    ServicePackageId = package.Id,
                    ServicePackageItemId = item.Id,
                    ServiceId = item.ServiceId,
                    AllowedQuantitySnapshot = allowed,
                    ConsumedQuantity = 0,
                    ExpiredQuantity = 0,
                    CancelledQuantity = 0,
                    RemainingQuantity = allowed,
                    LastTransactionAtUtc = DateTime.UtcNow,
                    CreatedByUserId = scope.UserId
                };
                purchasedPackage.Balances.Add(balance);
                purchasedPackage.UsageTransactions.Add(new CustomerPackageUsageTransaction
                {
                    SalonId = scope.SalonId,
                    CustomerPackageId = purchasedPackage.Id,
                    CustomerPackageBalanceId = balance.Id,
                    BranchId = runtime.BranchId,
                    CustomerId = customer.Id,
                    ServiceId = item.ServiceId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = invoiceLine.Id,
                    InvoiceLineType = InvoiceLineTypes.Package,
                    InvoiceLineItemReferenceId = package.Id,
                    TransactionType = CustomerPackageUsageTypes.Opening,
                    QuantityDelta = allowed,
                    BalanceBefore = 0,
                    BalanceAfter = allowed,
                    IdempotencyKey = Hash($"{invoice.CompletionIdempotencyKey}|PACKAGE|{item.Id}"),
                    RequestHash = Hash($"{invoice.Id}|{invoiceLine.Id}|{item.Id}|{allowed}"),
                    OccurredAtUtc = DateTime.UtcNow,
                    Reason = "Package purchased through POS.",
                    CreatedByUserId = scope.UserId
                });
            }
            _dbContext.CustomerPackages.Add(purchasedPackage);
        }
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private async Task AcquireMembershipRenewalLockAsync(
        Guid salonId,
        Guid customerId,
        Guid membershipPlanId,
        CancellationToken cancellationToken)
    {
        // Serializable isolation alone cannot reliably protect an empty key range on every
        // production index shape. A transaction-owned SQL Server application lock makes
        // same-customer/same-plan checkouts queue, so the second checkout observes the first
        // subscription and starts on the following day. Sorted plan IDs prevent lock inversion.
        if (!_dbContext.Database.IsSqlServer()) return;

        var resource = $"membership-renewal:{salonId:N}:{customerId:N}:{membershipPlanId:N}";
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
