using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    // These reports deliberately use posted invoices rather than customer creation dates:
    // a registered customer becomes a paying customer only after their first posted sale.
    private async Task<TabularCaseResult?> GetTabularCustomerInsightsAsync(TabularReportContext context)
    {
        var from = context.From;
        var to = context.To;
        var asOfUtc = context.AsOfUtc;
        var branch = context.Branch;
        var token = context.Token;
        var skip = context.Skip;
        var pageSize = context.PageSize;

        if (context.ReportKey == "branch-new-vs-existing-customers")
        {
            var branches = await GetFilteredAuthorizedReportBranchesAsync(context.BranchFilterId, token);
            var authorizedBranchIds = branches.Select(item => item.BranchId).ToArray();
            long resultBranchId = branch.BranchId;
            var resultCurrencyCode = branch.CurrencyCode;
            var resultCurrencyDigits = branch.CurrencyDigits;
            SetBranchReportMetadata(branches, context.BranchFilterId,
                ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);

            // Distinct by customer and branch: multiple bills never inflate customer counts.
            var branchCustomers = await _dbContext.SalonInvoices.AsNoTracking()
                .Where(invoice =>
                    invoice.SalonId == branch.SalonId &&
                    authorizedBranchIds.Contains(invoice.BranchId) &&
                    invoice.CustomerId != null &&
                    invoice.Status == InvoiceStatuses.Posted &&
                    invoice.CreatedAtUtc <= asOfUtc &&
                    invoice.LocalBusinessDate >= from &&
                    invoice.LocalBusinessDate <= to)
                .Select(invoice => new { invoice.BranchId, CustomerId = invoice.CustomerId!.Value })
                .Distinct()
                .ToArrayAsync(token);

            // Prior activity is salon-wide, even if the prior purchase was at another branch.
            var previousCustomerIds = (await _dbContext.SalonInvoices.AsNoTracking()
                .Where(invoice =>
                    invoice.SalonId == branch.SalonId &&
                    invoice.CustomerId != null &&
                    invoice.Status == InvoiceStatuses.Posted &&
                    invoice.CreatedAtUtc <= asOfUtc &&
                    invoice.LocalBusinessDate < from)
                .Select(invoice => invoice.CustomerId!.Value)
                .Distinct()
                .ToArrayAsync(token)).ToHashSet();

            var byBranch = branchCustomers
                .GroupBy(item => item.BranchId)
                .ToDictionary(
                    group => group.Key,
                    group => (
                        NewCustomers: group.Count(item => !previousCustomerIds.Contains(item.CustomerId)),
                        ExistingCustomers: group.Count(item => previousCustomerIds.Contains(item.CustomerId))));

            var rows = branches
                .OrderBy(item => item.BranchId)
                .Skip(skip)
                .Take(pageSize)
                .Select(item =>
                {
                    byBranch.TryGetValue(item.BranchId, out var totals);
                    return new TabularReportRowResult(
                        item.BranchId.ToString(),
                        item.Code + " - " + item.Name,
                        $"New {totals.NewCustomers} · Existing {totals.ExistingCustomers} · distinct registered customers",
                        totals.NewCustomers + totals.ExistingCustomers,
                        totals.NewCustomers,
                        totals.ExistingCustomers);
                })
                .ToArray();
            return new TabularCaseResult(
                resultBranchId, resultCurrencyCode, resultCurrencyDigits, branches.Length, rows);
        }

        if (context.ReportKey == "branch-wise-activity")
        {
            var branches = await GetFilteredAuthorizedReportBranchesAsync(context.BranchFilterId, token);
            var branchIds = branches.Select(item => item.BranchId).ToArray();
            long resultBranchId = branch.BranchId;
            var resultCurrencyCode = branch.CurrencyCode;
            var resultCurrencyDigits = branch.CurrencyDigits;
            SetBranchReportMetadata(branches, context.BranchFilterId,
                ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);

            var auditFromUtc = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            var auditToUtc = DateTime.SpecifyKind(to.AddDays(1).ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            var activity = await _dbContext.AuditLogs.AsNoTracking()
                .Where(item =>
                    item.SalonId == branch.SalonId &&
                    item.BranchId.HasValue &&
                    branchIds.Contains(item.BranchId.Value) &&
                    item.CreatedAtUtc >= auditFromUtc &&
                    item.CreatedAtUtc < auditToUtc &&
                    item.CreatedAtUtc <= asOfUtc)
                .GroupBy(item => item.BranchId!.Value)
                .Select(group => new
                {
                    BranchId = group.Key,
                    Events = group.Count(),
                    Users = group.Where(item => item.UserId != null)
                        .Select(item => item.UserId).Distinct().Count(),
                    Actions = group.Select(item => item.Action).Distinct().Count(),
                    LastActivity = group.Max(item => item.CreatedAtUtc)
                })
                .ToArrayAsync(token);

            var byBranch = activity.ToDictionary(item => item.BranchId);
            var rows = branches.OrderBy(item => item.BranchId)
                .Skip(skip).Take(pageSize)
                .Select(item =>
                {
                    var found = byBranch.TryGetValue(item.BranchId, out var totals);
                    return new TabularReportRowResult(
                        item.BranchId.ToString(),
                        item.Code + " - " + item.Name,
                        found ? $"Last event {totals!.LastActivity:dd/MM/yyyy HH:mm:ss} UTC" : "No activity in selected period",
                        found ? totals!.Events : 0,
                        found ? totals!.Users : 0m,
                        found ? totals!.Actions : 0m);
                }).ToArray();

            return new TabularCaseResult(
                resultBranchId, resultCurrencyCode, resultCurrencyDigits, branches.Length, rows);
        }

        if (context.ReportKey is not (
            "customer-retention-report" or "customer-retention" or
            "customer-churn" or "customer-reactivation-report"))
        {
            return null;
        }

        // Churn and reactivation compare equal-length periods; don't use a fixed
        // 30-day window when the user selects a different reporting range.
        var comparisonDays = to.DayNumber - from.DayNumber + 1;
        var previousFrom = from.AddDays(-comparisonDays);
        var previousTo = from.AddDays(-1);
        var isChurn = context.ReportKey == "customer-churn";
        var invoiceFrom = isChurn ? previousFrom : from;
        var invoiceTo = isChurn ? previousTo : to;

        var invoices = _dbContext.SalonInvoices.AsNoTracking()
            .Where(invoice =>
                invoice.SalonId == branch.SalonId &&
                invoice.BranchId == branch.BranchId &&
                invoice.CustomerId != null &&
                invoice.Status == InvoiceStatuses.Posted &&
                invoice.CreatedAtUtc <= asOfUtc);

        var periodInvoices = invoices
            .Where(invoice =>
                invoice.LocalBusinessDate >= invoiceFrom &&
                invoice.LocalBusinessDate <= invoiceTo);

        IQueryable<long> customerIds = context.ReportKey switch
        {
            "customer-retention-report" or "customer-retention" =>
                periodInvoices.Where(invoice =>
                    invoices.Any(previous =>
                        previous.CustomerId == invoice.CustomerId &&
                        previous.LocalBusinessDate < from))
                    .Select(invoice => invoice.CustomerId!.Value).Distinct(),

            "customer-churn" =>
                periodInvoices.Where(invoice =>
                    !invoices.Any(current =>
                        current.CustomerId == invoice.CustomerId &&
                        current.LocalBusinessDate >= from &&
                        current.LocalBusinessDate <= to))
                    .Select(invoice => invoice.CustomerId!.Value).Distinct(),

            _ => periodInvoices.Where(invoice =>
                    invoices.Any(earlier =>
                        earlier.CustomerId == invoice.CustomerId &&
                        earlier.LocalBusinessDate < previousFrom) &&
                    !invoices.Any(recent =>
                        recent.CustomerId == invoice.CustomerId &&
                        recent.LocalBusinessDate >= previousFrom &&
                        recent.LocalBusinessDate <= previousTo))
                .Select(invoice => invoice.CustomerId!.Value).Distinct()
        };

        var groups = periodInvoices
            .Where(invoice => customerIds.Contains(invoice.CustomerId!.Value))
            .GroupBy(invoice => invoice.CustomerId!.Value)
            .Select(group => new
            {
                CustomerId = group.Key,
                InvoiceCount = group.Count(),
                NetSales = group.Sum(invoice =>
                    invoice.GrandTotalAmount - invoice.RefundedAmount)
            });

        var totalCount = await groups.CountAsync(token);
        var currentPage = await groups
            .OrderByDescending(item => item.NetSales)
            .ThenBy(item => item.CustomerId)
            .Skip(skip)
            .Take(pageSize)
            .ToArrayAsync(token);

        var pageCustomerIds = currentPage.Select(item => item.CustomerId).ToArray();
        var customers = await _dbContext.Customers.AsNoTracking()
            .Where(customer =>
                customer.SalonId == branch.SalonId &&
                pageCustomerIds.Contains(customer.Id))
            .Select(customer => new { customer.Id, customer.Code, customer.FullName, customer.MobileNormalized })
            .ToDictionaryAsync(item => item.Id, token);

        var description = context.ReportKey switch
        {
            "customer-churn" => $"Bought {previousFrom:dd/MM/yyyy}–{previousTo:dd/MM/yyyy}; no purchases {from:dd/MM/yyyy}–{to:dd/MM/yyyy}",
            "customer-reactivation-report" => $"Returned {from:dd/MM/yyyy}–{to:dd/MM/yyyy} after no purchases {previousFrom:dd/MM/yyyy}–{previousTo:dd/MM/yyyy}",
            _ => $"Returning customer · {from:dd/MM/yyyy}–{to:dd/MM/yyyy}"
        };

        var resultRows = currentPage.Select(item =>
        {
            customers.TryGetValue(item.CustomerId, out var customer);
            return new TabularReportRowResult(
                customer?.Code ?? item.CustomerId.ToString(),
                customer?.FullName ?? $"Customer {item.CustomerId}",
                (customer?.MobileNormalized ?? string.Empty) + " · " + description,
                item.InvoiceCount,
                item.NetSales,
                item.InvoiceCount == 0 ? 0m : item.NetSales / item.InvoiceCount);
        }).ToArray();

        return new TabularCaseResult(
            branch.BranchId, branch.CurrencyCode, branch.CurrencyDigits, totalCount, resultRows);
    }
}
