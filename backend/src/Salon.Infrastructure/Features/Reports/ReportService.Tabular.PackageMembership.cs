using System.Globalization;
using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularPackageMembershipAsync(TabularReportContext context)
    {
        var reportKey = context.ReportKey;
        var from = context.From;
        var to = context.To;
        var asOfUtc = context.AsOfUtc;
        var page = context.Page;
        var pageSize = context.PageSize;
        var token = context.Token;
        var branchFilterId = context.BranchFilterId;
        var filters = context.Filters;
        var branch = context.Branch;
        var skip = context.Skip;
        var hasActiveSalesFilters = context.HasActiveSalesFilters;
        var matchingSalesInvoiceIds = context.MatchingSalesInvoiceIds;
        var serviceFilterId = context.ServiceFilterId;
        var matchingServiceLineIds = MatchingServiceLineIds(serviceFilterId.GetValueOrDefault());
        var employeeFilterId = context.EmployeeFilterId;
        var productFilterId = context.ProductFilterId;
        var appointments = context.Appointments;
        var resultBranchId = branch.BranchId;
        var resultCurrencyCode = branch.CurrencyCode;
        var resultCurrencyDigits = branch.CurrencyDigits;
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "active-packages":
                {
                    var activePackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Status == CustomerPackageStatuses.Active &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await activePackageQuery.CountAsync(token);

                    rows = await activePackageQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            item.Balances.Count,
                            item.PurchasedPrice,
                            item.Balances.Sum(balance => balance.RemainingQuantity)))
                        .ToArrayAsync(token);

                    break;
                }

            case "expired-packages":
            case "package-expiry-report":
                {
                    var packageExpiryQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.ExpiryDate >= from &&
                            item.ExpiryDate <= to);

                    totalCount = await packageExpiryQuery.CountAsync(token);

                    rows = await packageExpiryQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy") +
                                " · " + item.Status,
                            item.Balances.Count,
                            item.PurchasedPrice,
                            item.Balances.Sum(balance => balance.RemainingQuantity)))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-utilization":
                {
                    var packageUsageStart = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var packageUsageEnd = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var packageUtilizationQuery = _dbContext.CustomerPackageUsageTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == CustomerPackageUsageTypes.Consume &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.OccurredAtUtc >= packageUsageStart &&
                            item.OccurredAtUtc < packageUsageEnd)
                        .GroupBy(item => new
                        {
                            item.CustomerPackage.PackageCodeSnapshot,
                            item.CustomerPackage.PackageNameEnglishSnapshot
                        });

                    totalCount = await packageUtilizationQuery.CountAsync(token);

                    rows = await packageUtilizationQuery
                        .OrderByDescending(group =>
                            group.Sum(item => Math.Abs(item.QuantityDelta)))
                        .ThenBy(group => group.Key.PackageNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PackageCodeSnapshot,
                            group.Key.PackageNameEnglishSnapshot,
                            "Package redemption",
                            group.Count(),
                            group.Sum(item => Math.Abs(item.QuantityDelta)),
                            group.Select(item => item.CustomerPackageId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-balance":
                {
                    var packageBalanceQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Status != CustomerPackageStatuses.Cancelled);

                    totalCount = await packageBalanceQuery.CountAsync(token);

                    rows = await packageBalanceQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PackageNameEnglishSnapshot +
                                " · " + item.Status +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            item.Balances.Count,
                            item.Balances.Sum(balance => balance.RemainingQuantity),
                            item.Balances.Sum(balance => balance.AllowedQuantitySnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "customer-wise-package":
                {
                    var customerPackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            item.Customer.Code,
                            item.Customer.FullName
                        });

                    totalCount = await customerPackageQuery.CountAsync(token);

                    rows = await customerPackageQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PurchasedPrice))
                        .ThenBy(group => group.Key.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.Code,
                            group.Key.FullName,
                            "Package purchases",
                            group.Count(),
                            group.Sum(item => item.PurchasedPrice),
                            group.Count(item =>
                                item.Status == CustomerPackageStatuses.Active)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-package":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchPackageQuery = _dbContext.CustomerPackages
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.PurchaseBranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.PurchaseBranchId,
                            item.PurchaseBranch.Code,
                            item.PurchaseBranch.Name
                        });

                    totalCount = await branchPackageQuery.CountAsync(token);

                    rows = await branchPackageQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PurchasedPrice))
                        .ThenBy(group => group.Key.PurchaseBranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PurchaseBranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Package purchases",
                            group.Count(),
                            group.Sum(item => item.PurchasedPrice),
                            group.Count(item =>
                                item.Status == CustomerPackageStatuses.Active)))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-redemption-report":
                {
                    var redemptionStart = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var redemptionEnd = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var redemptionQuery = _dbContext.CustomerPackageUsageTransactions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.TransactionType == CustomerPackageUsageTypes.Consume &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.OccurredAtUtc >= redemptionStart &&
                            item.OccurredAtUtc < redemptionEnd);

                    totalCount = await redemptionQuery.CountAsync(token);

                    rows = await redemptionQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.CustomerPackage.PackageNameEnglishSnapshot +
                                " · " + item.Service.NameEnglish +
                                " · " + item.OccurredAtUtc.ToString("dd/MM/yyyy HH:mm"),
                            1,
                            Math.Abs(item.QuantityDelta),
                            item.BalanceAfter))
                        .ToArrayAsync(token);

                    break;
                }

            case "package-performance":
                var packageQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Package && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await packageQuery.CountAsync(token); rows = await packageQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Package sales", group.Count(), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.Quantity))).ToArrayAsync(token); break;
            case "new-customers":
                var newCustomerQuery = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.CustomerId != null && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to &&
                        !_dbContext.SalonInvoices.Any(previous => previous.SalonId == item.SalonId && previous.CreatedAtUtc <= asOfUtc && previous.BranchId == item.BranchId && previous.Status == InvoiceStatuses.Posted && previous.CustomerId == item.CustomerId && previous.LocalBusinessDate < from))
                    .GroupBy(item => new { item.CustomerId, item.CustomerCodeSnapshot, item.CustomerNameSnapshot, item.CustomerMobileSnapshot });
                totalCount = await newCustomerQuery.CountAsync(token); rows = await newCustomerQuery.OrderBy(group => group.Key.CustomerNameSnapshot).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.CustomerId!.Value.ToString(), group.Key.CustomerNameSnapshot ?? "Customer", group.Key.CustomerMobileSnapshot ?? group.Key.CustomerCodeSnapshot ?? "", group.Count(), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), 0)).ToArrayAsync(token); break;
            case "returning-customers":
            case "customer-spending":
                var customerSpendingQuery = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoiceStatuses.Posted && item.CustomerId != null && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.CustomerId, item.CustomerCodeSnapshot, item.CustomerNameSnapshot }).Where(group => reportKey == "customer-spending" || group.Count() > 1);
                totalCount = await customerSpendingQuery.CountAsync(token); rows = await customerSpendingQuery.OrderByDescending(group => group.Sum(item => item.GrandTotalAmount - item.RefundedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.CustomerId!.Value.ToString(), group.Key.CustomerNameSnapshot ?? "Customer", group.Key.CustomerCodeSnapshot ?? "", group.Count(), group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), 0)).ToArrayAsync(token); break;
            case "active-membership":
                {
                    var activeMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await activeMembershipQuery.CountAsync(token);

                    rows = await activeMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · " + item.StartDate.ToString("dd/MM/yyyy") +
                                " to " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            1,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "expired-membership":
            case "membership-expiry-upcoming":
                {
                    var expiryMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.ExpiryDate >= from &&
                            item.ExpiryDate <= to);

                    totalCount = await expiryMembershipQuery.CountAsync(token);

                    rows = await expiryMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            1,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-renewal":
                {
                    var renewalQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.RenewedFromSubscriptionId != null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to);

                    totalCount = await renewalQuery.CountAsync(token);

                    rows = await renewalQuery
                        .OrderByDescending(item => item.PurchaseDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Renewed " + item.PurchaseDate.ToString("dd/MM/yyyy"),
                            1,
                            item.PaidAmount,
                            item.RenewedFromSubscriptionId ?? 0))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-utilization":
                {
                    var utilizationQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.MembershipSubscriptionId != null &&
                            item.AdjustmentType == InvoiceAdjustmentTypes.MembershipDiscount &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            SubscriptionId = item.MembershipSubscriptionId!.Value,
                            CustomerName = item.MembershipSubscription!.Customer.FullName,
                            item.MembershipSubscription.PlanNameEnglishSnapshot
                        });

                    totalCount = await utilizationQuery.CountAsync(token);

                    rows = await utilizationQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.CustomerName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.SubscriptionId.ToString(),
                            group.Key.CustomerName,
                            group.Key.PlanNameEnglishSnapshot,
                            group.Select(item => item.InvoiceId).Distinct().Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-balance":
                {
                    var balanceQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to);

                    totalCount = await balanceQuery.CountAsync(token);

                    var balancePage = await balanceQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            CustomerName = item.Customer.FullName,
                            item.PlanNameEnglishSnapshot,
                            item.ExpiryDate,
                            item.DiscountPercentageSnapshot
                        })
                        .ToArrayAsync(token);

                    rows = balancePage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.CustomerName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            1,
                            Math.Max(0, item.ExpiryDate.DayNumber - to.DayNumber + 1),
                            item.DiscountPercentageSnapshot))
                        .ToArray();

                    break;
                }

            case "customer-wise-membership":
                {
                    var customerMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            item.Customer.Code,
                            item.Customer.FullName
                        });

                    totalCount = await customerMembershipQuery.CountAsync(token);

                    rows = await customerMembershipQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PaidAmount))
                        .ThenBy(group => group.Key.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.Code,
                            group.Key.FullName,
                            "Membership purchases",
                            group.Count(),
                            group.Sum(item => item.PaidAmount),
                            group.Average(item => item.DiscountPercentageSnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-membership":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.PurchaseBranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.PurchaseDate >= from &&
                            item.PurchaseDate <= to)
                        .GroupBy(item => new
                        {
                            item.PurchaseBranchId,
                            item.PurchaseBranch.Code,
                            item.PurchaseBranch.Name
                        });

                    totalCount = await branchMembershipQuery.CountAsync(token);

                    rows = await branchMembershipQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.PaidAmount))
                        .ThenBy(group => group.Key.PurchaseBranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PurchaseBranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Membership purchases",
                            group.Count(),
                            group.Sum(item => item.PaidAmount),
                            group.Average(item => item.DiscountPercentageSnapshot)))
                        .ToArrayAsync(token);

                    break;
                }

            case "unused-membership-report":
                {
                    var unusedMembershipQuery = _dbContext.MembershipSubscriptions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.PurchaseBranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CancelledAtUtc == null &&
                            item.StartDate <= to &&
                            item.ExpiryDate >= to &&
                            !_dbContext.InvoiceAdjustments.Any(adjustment =>
                                adjustment.SalonId == branch.SalonId &&
                                adjustment.MembershipSubscriptionId == item.Id &&
                                adjustment.AdjustmentType ==
                                    InvoiceAdjustmentTypes.MembershipDiscount &&
                                adjustment.Invoice.Status == InvoiceStatuses.Posted &&
                                adjustment.CreatedAtUtc <= asOfUtc));

                    totalCount = await unusedMembershipQuery.CountAsync(token);

                    rows = await unusedMembershipQuery
                        .OrderBy(item => item.ExpiryDate)
                        .ThenBy(item => item.Customer.FullName)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Customer.FullName,
                            item.PlanNameEnglishSnapshot +
                                " · Expiry " + item.ExpiryDate.ToString("dd/MM/yyyy"),
                            0,
                            item.PaidAmount,
                            item.DiscountPercentageSnapshot))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-discount-report":
                {
                    var membershipDiscountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.MembershipSubscriptionId != null &&
                            item.AdjustmentType == InvoiceAdjustmentTypes.MembershipDiscount &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.MembershipSubscription!.PlanCodeSnapshot,
                            item.MembershipSubscription.PlanNameEnglishSnapshot
                        });

                    totalCount = await membershipDiscountQuery.CountAsync(token);

                    rows = await membershipDiscountQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.PlanNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.PlanCodeSnapshot,
                            group.Key.PlanNameEnglishSnapshot,
                            "Membership discount",
                            group.Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Select(item => item.InvoiceId).Distinct().Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "membership-performance":
                var membershipPerformanceQuery = _dbContext.MembershipSubscriptions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.PurchaseBranchId == branch.BranchId && item.PurchaseDate >= from && item.PurchaseDate <= to)
                    .GroupBy(item => new { item.PlanCodeSnapshot, item.PlanNameEnglishSnapshot });
                totalCount = await membershipPerformanceQuery.CountAsync(token); rows = await membershipPerformanceQuery.OrderByDescending(group => group.Sum(item => item.PaidAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.PlanCodeSnapshot, group.Key.PlanNameEnglishSnapshot, "Membership sales", group.Count(), group.Sum(item => item.PaidAmount), group.Sum(item => item.DiscountPercentageSnapshot))).ToArrayAsync(token); break;
            case "loyalty-activity":
                var loyaltyStart = from.ToDateTime(TimeOnly.MinValue); var loyaltyEnd = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
                var loyaltyActivityQuery = _dbContext.LoyaltyTransactions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.OccurredAtUtc >= loyaltyStart && item.OccurredAtUtc < loyaltyEnd)
                    .GroupBy(item => item.TransactionType);
                totalCount = await loyaltyActivityQuery.CountAsync(token); rows = await loyaltyActivityQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Loyalty transactions", group.Count(), group.Sum(item => item.PointsDelta), 0)).ToArrayAsync(token); break;
            case "employee-sales":
                var employeeSalesQuery = _dbContext.InvoiceLineEmployees.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.IsPrimary && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.LineType == InvoiceLineTypes.Service && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value) && (!serviceFilterId.HasValue || matchingServiceLineIds.Contains(item.InvoiceLineId)))
                    .GroupBy(item => new { item.EmployeeCodeSnapshot, item.EmployeeNameEnglishSnapshot });
                totalCount = await employeeSalesQuery.CountAsync(token); rows = await employeeSalesQuery.OrderByDescending(group => group.Sum(item => item.InvoiceLine.LineTotalAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.EmployeeCodeSnapshot, group.Key.EmployeeNameEnglishSnapshot, "Primary service sales", group.Count(), group.Sum(item => item.InvoiceLine.LineTotalAmount), 0)).ToArrayAsync(token); break;
            case "staff-customer-count":
                {
                    var customerCountQuery = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                        .GroupBy(item => new
                        {
                            item.EmployeeId, item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });
                    totalCount = await customerCountQuery.CountAsync(token);
                    var customerPage = await customerCountQuery.Select(group => new
                    {
                        group.Key.EmployeeCodeSnapshot,
                        group.Key.EmployeeNameEnglishSnapshot,
                        Arabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                        Customers = group.Select(item => item.InvoiceLine.Invoice.CustomerId)
                            .Where(id => id != null).Distinct().Count(),
                        WalkInInvoices = group.Where(item => item.InvoiceLine.Invoice.CustomerId == null)
                            .Select(item => item.InvoiceId).Distinct().Count(),
                        Invoices = group.Select(item => item.InvoiceId).Distinct().Count(),
                        Net = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                    })
                    .OrderByDescending(item => item.Customers)
                    .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                    .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = customerPage.Select(item =>
                    {
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.Arabic);
                        var net = item.Net.ToString("N" + resultCurrencyDigits,
                            CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.EmployeeCodeSnapshot, name, "Unique customers served",
                            item.Customers, item.Net, item.Invoices)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Registered Customers",
                                 "Walk-in Invoices", "Invoice Count", "Net Service Sales (KWD)"],
                                ["اسم الموظف", "اسم الفرع", "العملاء المسجلون",
                                 "فواتير الزوار", "عدد الفواتير", "صافي مبيعات الخدمات"],
                                [name, branch.Code + " - " + branch.Name,
                                 item.Customers.ToString(CultureInfo.InvariantCulture),
                                 item.WalkInInvoices.ToString(CultureInfo.InvariantCulture),
                                 item.Invoices.ToString(CultureInfo.InvariantCulture), net],
                                [null, null, item.Customers, item.WalkInInvoices, item.Invoices, item.Net])
                        };
                    }).ToArray();
                    break;
                }
            case "staff-average-bill-value":
                {
                    var staffBillsQuery = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                        .GroupBy(item => new
                        {
                            item.EmployeeId, item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });
                    totalCount = await staffBillsQuery.CountAsync(token);
                    var staffBillsPage = await staffBillsQuery
                        .Select(group => new
                        {
                            group.Key.EmployeeId, group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            Arabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                            InvoiceCount = group.Select(item => item.InvoiceId).Distinct().Count(),
                            Revenue = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.InvoiceCount > 0
                            ? item.Revenue / item.InvoiceCount : 0m)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = staffBillsPage.Select(item =>
                    {
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.Arabic);
                        var average = item.InvoiceCount > 0
                            ? item.Revenue / item.InvoiceCount : 0m;
                        var shownAverage = decimal.Truncate(average * 1000m) / 1000m;
                        string Money(decimal value) => value.ToString(
                            "N" + resultCurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.EmployeeCodeSnapshot, name, "Average staff service bill",
                            item.InvoiceCount, shownAverage, item.Revenue)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Invoice Count",
                                 "Net Service Sales (KWD)", "Avg. Net Sale / Invoice"],
                                ["اسم الموظف", "اسم الفرع", "عدد الفواتير",
                                 "صافي مبيعات الخدمات", "متوسط صافي البيع للفاتورة"],
                                [name, branch.Code + " - " + branch.Name,
                                 item.InvoiceCount.ToString(CultureInfo.InvariantCulture),
                                 Money(item.Revenue), shownAverage.ToString("N3", CultureInfo.InvariantCulture)],
                                [null, null, item.InvoiceCount, item.Revenue, null])
                        };
                    }).ToArray();
                    break;
                }
            case "staff-discount-given":
                {
                    var staffDiscountQuery = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount > 0m &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                        .GroupBy(item => new
                        {
                            item.EmployeeId, item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot
                        });
                    totalCount = await staffDiscountQuery.CountAsync(token);
                    var discounts = await staffDiscountQuery
                        .Select(group => new
                        {
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            EmployeeArabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                            group.Key.ItemNameEnglishSnapshot,
                            group.Key.ItemNameArabicSnapshot,
                            Invoices = group.Select(item => item.InvoiceId).Distinct().Count(),
                            Gross = group.Sum(item => item.InvoiceLine.GrossAmount),
                            Discount = group.Sum(item => item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount),
                            Net = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.Discount)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = discounts.Select(item =>
                    {
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.EmployeeArabic);
                        var service = FormatLocalizedReportName(
                            item.ItemNameEnglishSnapshot, item.ItemNameArabicSnapshot);
                        string Money(decimal value) => value.ToString(
                            "N" + resultCurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.EmployeeCodeSnapshot + ":" + item.ItemNameEnglishSnapshot,
                            name, service, item.Invoices, item.Discount, item.Gross)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Service Name",
                                 "Discounted Invoices", "Gross Sales", "Discount Amount", "Net Sales"],
                                ["اسم الموظف", "اسم الفرع", "اسم الخدمة",
                                 "الفواتير المخفضة", "إجمالي المبيعات", "مبلغ الخصم", "صافي المبيعات"],
                                [name, branch.Code + " - " + branch.Name, service,
                                 item.Invoices.ToString(CultureInfo.InvariantCulture),
                                 Money(item.Gross), Money(item.Discount), Money(item.Net)],
                                [null, null, null, null, item.Gross,
                                 item.Discount, item.Net])
                        };
                    }).ToArray();
                    break;
                }
            case "staff-target-vs-achievement":
                {
                    var employeeQuery = _dbContext.EmployeeBranchAssignments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.IsActive && item.DeletedAtUtc == null &&
                            item.Employee.IsActive && item.Employee.DeletedAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                        .OrderBy(item => item.Employee.NameEnglish)
                        .Select(item => new
                        {
                            item.EmployeeId, item.Employee.Code,
                            item.Employee.NameEnglish, item.Employee.NameArabic,
                            item.Employee.Target
                        });
                    totalCount = await employeeQuery.CountAsync(token);
                    var employeePage = await employeeQuery.Skip(skip)
                        .Take(pageSize).ToArrayAsync(token);
                    var employeeIds = employeePage.Select(item => item.EmployeeId).ToArray();
                    var achievementRows = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            employeeIds.Contains(item.EmployeeId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.EmployeeId)
                        .Select(group => new
                        {
                            EmployeeId = group.Key,
                            Transactions = group.Select(item => item.InvoiceId).Distinct().Count(),
                            Achievement = group.Sum(item => item.InvoiceLine.LineTotalAmount),
                            Gross = group.Sum(item => item.InvoiceLine.GrossAmount),
                            Quantity = group.Sum(item => item.InvoiceLine.Quantity)
                        }).ToArrayAsync(token);
                    var byEmployee = achievementRows.ToDictionary(item => item.EmployeeId);
                    rows = employeePage.Select(item =>
                    {
                        byEmployee.TryGetValue(item.EmployeeId, out var achievement);
                        var target = (decimal)item.Target;
                        var achieved = achievement?.Achievement ?? 0m;
                        var transactions = achievement?.Transactions ?? 0;
                        var quantity = achievement?.Quantity ?? 0m;
                        var price = achievement is not null && achievement.Quantity > 0m
                            ? achievement.Gross / achievement.Quantity : 0m;
                        var name = FormatLocalizedReportName(item.NameEnglish, item.NameArabic);
                        string Money(decimal value) => value.ToString(
                            "N" + resultCurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.Code, name,
                            $"Target {target:0.###} · Achievement {(target > 0m ? achieved / target * 100m : 0m):0.##}%",
                            transactions, achieved, target)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Target", "Achieved Sales",
                                 "Transactions", "Service Qty", "Avg. Unit Price"],
                                ["اسم الموظف", "اسم الفرع", "الهدف", "المبيعات المحققة",
                                 "المعاملات", "كمية الخدمات", "متوسط سعر الوحدة"],
                                [name, branch.Code + " - " + branch.Name,
                                 Money(target), Money(achieved),
                                 transactions.ToString(CultureInfo.InvariantCulture),
                                 quantity.ToString("0.###", CultureInfo.InvariantCulture),
                                 Money(price)],
                                [null, null, target, achieved, transactions, quantity, null])
                            {
                                WeightedNumerator = achievement?.Gross ?? 0m,
                                WeightedDenominator = achievement?.Quantity ?? 0m
                            }
                        };
                    }).ToArray();
                    break;
                }

            case "commission-performance":
                var commissionQuery = _dbContext.EmployeeCommissions.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to &&
                        (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                    .GroupBy(item => new { item.Employee.Code, item.Employee.NameEnglish });
                totalCount = await commissionQuery.CountAsync(token); rows = await commissionQuery.OrderByDescending(group => group.Sum(item => item.CommissionAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Commission", group.Count(), group.Sum(item => item.CommissionAmount), group.Sum(item => item.BasisAmount))).ToArrayAsync(token); break;
            case "attendance-summary":
                var attendanceQuery = _dbContext.AttendanceRecords.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.LocalAttendanceDate >= from && item.LocalAttendanceDate <= to &&
                    (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                    .GroupBy(item => new { item.Employee.Code, item.Employee.NameEnglish });
                totalCount = await attendanceQuery.CountAsync(token); rows = await attendanceQuery.OrderByDescending(group => group.Sum(item => item.WorkedMinutes)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Attendance", group.Count(), group.Sum(item => item.WorkedMinutes), group.Sum(item => item.OvertimeMinutes))).ToArrayAsync(token); break;
            case "payroll-summary":
                var payrollQuery = _dbContext.PayrollEntries.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.PayrollPeriod.StartDate <= to && item.PayrollPeriod.EndDate >= from && item.Employee.BranchAssignments.Any(assignment => assignment.BranchId == branch.BranchId && assignment.IsActive && assignment.DeletedAtUtc == null)).OrderBy(item => item.EmployeeNameSnapshot).ThenBy(item => item.Id)
                    .Select(item => new TabularReportRowResult(item.Id.ToString(), item.EmployeeNameSnapshot, item.PayrollPeriod.Status, item.AbsentDays, item.NetAmount, item.CommissionAmount));
                totalCount = await payrollQuery.CountAsync(token); rows = await payrollQuery.Skip(skip).Take(pageSize).ToArrayAsync(token); break;
            case "brand-wise-sales":
                {
                    var brandQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.ProductId != null &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => item.Product!.Brand ?? "Unbranded");

                    totalCount = await brandQuery.CountAsync(token);

                    rows = await brandQuery
                        .OrderByDescending(group => group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key,
                            group.Key,
                            "Product brand sales",
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item => item.ProductTotalCostSnapshot ?? 0m)))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-product-sales":
                {
                    var staffProductQuery = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Product &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value))
                        .GroupBy(item => new
                        {
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });

                    totalCount = await staffProductQuery.CountAsync(token);

                    rows = await staffProductQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.InvoiceLine.LineTotalAmount))
                        .ThenBy(group => group.Key.EmployeeNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            "Primary product sales",
                            (int)group.Sum(item => item.InvoiceLine.Quantity),
                            group.Sum(item => item.InvoiceLine.LineTotalAmount),
                            group.Sum(item =>
                                item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount)))
                        .ToArrayAsync(token);

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}
