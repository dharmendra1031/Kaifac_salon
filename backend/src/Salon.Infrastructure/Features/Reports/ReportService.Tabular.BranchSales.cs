using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularBranchSalesAsync(TabularReportContext context)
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
            case "branch-product-sales":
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

                    var branchProductQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await branchProductQuery.CountAsync(token);

                    rows = await branchProductQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.ItemCodeSnapshot}",
                            group.Key.ItemNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            (int)group.Sum(item => item.Quantity),
                            group.Sum(item => item.LineTotalAmount),
                            group.Sum(item =>
                                item.ProductTotalCostSnapshot ?? 0m)))
                        .ToArrayAsync(token);

                    break;
                }

            case "new-customer-by-branch":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId, token);
                    var reportBranchIds = reportBranches.Select(item => item.BranchId).ToArray();
                    SetBranchReportMetadata(reportBranches, branchFilterId,
                        ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);

                    // Count each registered customer exactly once in the salon:
                    // their earliest posted invoice, by business date then ID.
                    var firstInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(invoice =>
                            invoice.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(invoice.BranchId) &&
                            invoice.CustomerId != null &&
                            invoice.Status == InvoiceStatuses.Posted &&
                            invoice.CreatedAtUtc <= asOfUtc &&
                            invoice.LocalBusinessDate >= from &&
                            invoice.LocalBusinessDate <= to &&
                            !_dbContext.SalonInvoices.Any(previous =>
                                previous.SalonId == invoice.SalonId &&
                                previous.CustomerId == invoice.CustomerId &&
                                previous.Status == InvoiceStatuses.Posted &&
                                previous.CreatedAtUtc <= asOfUtc &&
                                (previous.LocalBusinessDate < invoice.LocalBusinessDate ||
                                 (previous.LocalBusinessDate == invoice.LocalBusinessDate &&
                                  previous.Id < invoice.Id))));

                    var byBranch = firstInvoices
                        .GroupBy(invoice => new {
                            invoice.BranchId, invoice.Branch.Code, invoice.Branch.Name
                        });

                    totalCount = await byBranch.CountAsync(token);
                    var summaries = await byBranch
                        .Select(group => new {
                            group.Key.BranchId,
                            group.Key.Code,
                            group.Key.Name,
                            NewCustomers = group.Count(),
                            FirstInvoiceNet = group.Sum(invoice =>
                                invoice.GrandTotalAmount - invoice.RefundedAmount)
                        })
                        .OrderBy(item => item.BranchId)
                        .Skip(skip).Take(pageSize)
                        .ToArrayAsync(token);

                    rows = summaries.Select(item => new TabularReportRowResult(
                        item.BranchId.ToString(),
                        item.Code + " - " + item.Name,
                        "First posted invoice in salon during selected dates",
                        item.NewCustomers,
                        item.FirstInvoiceNet,
                        0m)).ToArray();
                    break;
                }

            case "branch-customer-count":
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

                    var branchCustomerQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchCustomerQuery.CountAsync(token);

                    var customerPage = await branchCustomerQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            RegisteredCustomers = group
                                .Where(item => item.CustomerId != null)
                                .Select(item => item.CustomerId)
                                .Distinct()
                                .Count(),
                            GuestCustomers = group
                                .Where(item => item.CustomerId == null)
                                .Select(item =>
                                    item.GuestMobileNormalized ??
                                    item.GuestName ??
                                    item.InvoiceNumber ??
                                    "Guest")
                                .Distinct()
                                .Count(),
                            InvoiceCount = group.Count(),
                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount)
                        })
                        .OrderByDescending(item =>
                            item.RegisteredCustomers +
                            item.GuestCustomers)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            $"Registered {item.RegisteredCustomers} · Guests {item.GuestCustomers}",
                            item.RegisteredCustomers + item.GuestCustomers,
                            item.NetSales,
                            item.InvoiceCount))
                        .ToArray();

                    break;
                }

            case "branch-staff-performance":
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

                    var staffQuery = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.InvoiceLine.Invoice.BranchId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.InvoiceLine.Invoice.BranchId,
                            BranchCode = item.InvoiceLine.Invoice.Branch.Code,
                            BranchName = item.InvoiceLine.Invoice.Branch.Name,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        });

                    totalCount = await staffQuery.CountAsync(token);

                    rows = await staffQuery
                        .OrderByDescending(group =>
                            group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .ThenBy(group => group.Key.EmployeeNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.EmployeeId}",
                            group.Key.EmployeeNameEnglishSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount),
                            group.Sum(item =>
                                item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount)))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-inventory":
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

                    var inventoryQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId));

                    totalCount = await inventoryQuery.CountAsync(token);

                    rows = await inventoryQuery
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.Product.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            $"{item.BranchId}:{item.ProductId}",
                            item.Product.NameEnglish,
                            item.Branch.Code + " - " + item.Branch.Name +
                                " · " + item.Product.Code,
                            (int)item.QuantityOnHand,
                            item.QuantityOnHand * item.AverageUnitCost,
                            item.QuantityReserved))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-stock-movement":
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

                    var movementQuery = _dbContext.StockMovements
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.StockTransaction.LocalBusinessDate >= from &&
                            item.StockTransaction.LocalBusinessDate <= to);

                    totalCount = await movementQuery.CountAsync(token);

                    rows = await movementQuery
                        .OrderByDescending(item => item.OccurredAtUtc)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Product.NameEnglish,
                            item.Branch.Code + " - " + item.Branch.Name +
                                " · " + item.StockTransaction.TransactionType,
                            1,
                            item.QuantityDelta,
                            item.QuantityAfter))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-stock-valuation":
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

                    var valuationQuery = _dbContext.BranchStockBalances
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId))
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await valuationQuery.CountAsync(token);

                    var valuationPage = await valuationQuery
                        .Select(group => new
                        {
                            group.Key.BranchId,
                            BranchCode = group.Key.Code,
                            BranchName = group.Key.Name,
                            ProductCount = group.Count(),
                            Quantity = group.Sum(item =>
                                item.QuantityOnHand),
                            Value = group.Sum(item =>
                                item.QuantityOnHand *
                                item.AverageUnitCost)
                        })
                        .OrderByDescending(item => item.Value)
                        .ThenBy(item => item.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = valuationPage
                        .Select(item => new TabularReportRowResult(
                            item.BranchId.ToString(),
                            $"{item.BranchCode} - {item.BranchName}",
                            $"Products {item.ProductCount}",
                            item.ProductCount,
                            item.Value,
                            item.Quantity))
                        .ToArray();

                    break;
                }

            case "branch-wise-discount":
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

                    var discountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.CalculatedAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.Invoice.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.AdjustmentType
                        });

                    totalCount = await discountQuery.CountAsync(token);

                    rows = await discountQuery
                        .OrderByDescending(group =>
                            group.Sum(item => item.CalculatedAmount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.AdjustmentType}",
                            group.Key.AdjustmentType,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item => item.CalculatedAmount),
                            group.Select(item => item.InvoiceId)
                                .Distinct()
                                .Count()))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-payment-method":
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

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.MethodCodeSnapshot,
                            item.MethodNameSnapshot
                        });

                    totalCount = await paymentQuery.CountAsync(token);

                    rows = await paymentQuery
                        .OrderByDescending(group =>
                            group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount))
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            $"{group.Key.BranchId}:{group.Key.MethodCodeSnapshot}",
                            group.Key.MethodNameSnapshot,
                            group.Key.BranchCode + " - " + group.Key.BranchName,
                            group.Count(),
                            group.Sum(item =>
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount),
                            group
                                .Where(item =>
                                    item.Direction == InvoicePaymentDirections.Refund)
                                .Sum(item => (decimal?)item.Amount) ?? 0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "receivable-report":
                {
                    var receivableQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.BalanceDueAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to);

                    totalCount = await receivableQuery.CountAsync(token);

                    var receivablePage = await receivableQuery
                        .OrderByDescending(item => item.BalanceDueAmount)
                        .ThenBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrandTotalAmount,
                            item.BalanceDueAmount
                        })
                        .ToArrayAsync(token);

                    rows = receivablePage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";

                            var mobile =
                                ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized);

                            var customerText = string.IsNullOrWhiteSpace(mobile)
                                ? customerName
                                : $"{customerName} · {mobile}";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerText}",
                                1,
                                item.BalanceDueAmount,
                                item.GrandTotalAmount);
                        })
                        .ToArray();

                    break;
                }

            case "customer-outstanding":
                {
                    var customerOutstandingQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.BalanceDueAmount > 0m &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.CustomerId,
                            Name =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer",
                            Mobile =
                                (item.CustomerMobileSnapshot != null && item.CustomerMobileSnapshot.Trim() != ""
                                    ? item.CustomerMobileSnapshot
                                    : item.GuestMobileNormalized ?? string.Empty)
                        });

                    totalCount = await customerOutstandingQuery.CountAsync(token);

                    var customerOutstandingPage = await customerOutstandingQuery
                        .Select(group => new
                        {
                            group.Key.CustomerId,
                            group.Key.Name,
                            group.Key.Mobile,
                            InvoiceCount = group.Count(),
                            Outstanding = group.Sum(item => item.BalanceDueAmount),
                            Invoiced = group.Sum(item => item.GrandTotalAmount)
                        })
                        .OrderByDescending(item => item.Outstanding)
                        .ThenBy(item => item.Name)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerOutstandingPage
                        .Select(item => new TabularReportRowResult(
                            item.CustomerId?.ToString() ?? $"{item.Name}:{item.Mobile}",
                            item.Name,
                            string.IsNullOrWhiteSpace(item.Mobile)
                                ? "No mobile"
                                : item.Mobile,
                            item.InvoiceCount,
                            item.Outstanding,
                            item.Invoiced))
                        .ToArray();

                    break;
                }

            case "refund-return-report":
                {
                    var returnQuery = _dbContext.SalesReturns
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)));

                    totalCount = await returnQuery.CountAsync(token);

                    rows = await returnQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.ReturnNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ReturnNumber,
                            item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString(),
                            item.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · " + item.Reason,
                            item.Lines.Count,
                            item.ReturnTotalAmount,
                            item.TaxAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "cancelled-invoice-report":
                {
                    // The invoice domain keeps commercial states as DRAFT / POSTED / VOIDED.
                    // A cancelled posted invoice is therefore represented by a VOIDED invoice;
                    // keep this report separate so its title, filters and detail view remain explicit.
                    var cancelledQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await cancelledQuery.CountAsync(token);

                    var cancelledPage = await cancelledQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name
                        })
                        .ToArrayAsync(token);

                    var cancelledEmployees =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            cancelledPage.Select(item => item.Id).ToArray(),
                            token);

                    rows = cancelledPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";

                            var employeeText =
                                cancelledEmployees.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · " +
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName}" +
                                employeeText +
                                $" · {item.VoidReason ?? "Cancelled"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }

            case "void-invoice-report":
                {
                    var voidQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await voidQuery.CountAsync(token);

                    var voidPage = await voidQuery
                        .OrderByDescending(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            voidPage.Select(item => item.Id).ToArray(),
                            token);

                    rows = voidPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : " · Employee: Not assigned";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · " +
                                $"{item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer"}" +
                                employeeText +
                                $" · {item.VoidReason ?? "No reason recorded"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "net-sales-vs-gross-sales":
                {
                    // A null branch filter means all branches authorized for this
                    // user. Never widen to unassigned or unauthorized branches.
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId, token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();
                    SetBranchReportMetadata(
                        reportBranches, branchFilterId,
                        ref resultBranchId, ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var netGrossQuery = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to)
                        .Where(item =>
                            !hasActiveSalesFilters ||
                            matchingSalesInvoiceIds.Contains(item.Id))
                        .GroupBy(item => item.LocalBusinessDate);

                    totalCount = await netGrossQuery.CountAsync(token);

                    var netGrossPage = await netGrossQuery
                        .Select(group => new
                        {
                            Date = group.Key,
                            InvoiceCount = group.Count(),
                            GrossSales = group.Sum(item => item.GrossAmount),
                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount - item.RefundedAmount)
                        })
                        .OrderBy(item => item.Date)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = netGrossPage
                        .Select(item => new TabularReportRowResult(
                            item.Date.ToString("dd/MM/yyyy"),
                            item.Date.ToString("dd/MM/yyyy"),
                            "Gross vs net sales",
                            item.InvoiceCount,
                            item.GrossSales,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "daily-sales":
                {
                    var dailyBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId, token);
                    var dailyBranchIds = dailyBranches.Select(item => item.BranchId).ToArray();
                    SetBranchReportMetadata(dailyBranches, branchFilterId,
                        ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);

                    var dailyInvoiceQuery =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                dailyBranchIds.Contains(item.BranchId) &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate == from).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    var dailyTotal = await dailyInvoiceQuery
                        .GroupBy(_ => 1)
                        .Select(group => new
                        {
                            InvoiceCount = group.Count(),

                            NetSales = group.Sum(item =>
                                item.GrandTotalAmount -
                                item.RefundedAmount),

                            Refunds = group.Sum(item =>
                                item.RefundedAmount)
                        })
                        .SingleOrDefaultAsync(token);

                    if (dailyTotal is null)
                    {
                        totalCount = 0;
                        rows = [];
                    }
                    else
                    {
                        totalCount = 1;

                        rows =
                        [
                            new TabularReportRowResult(
                from.ToString("dd/MM/yyyy"),
                from.ToString("dd/MM/yyyy"),
                "Daily sales",
                dailyTotal.InvoiceCount,
                dailyTotal.NetSales,
                dailyTotal.Refunds)
                        ];
                    }

                    break;
                }

            case "invoice-wise-sales":
                {
                    var invoiceReportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId, token);
                    var invoiceReportBranchIds = invoiceReportBranches
                        .Select(item => item.BranchId).ToArray();
                    SetBranchReportMetadata(
                        invoiceReportBranches, branchFilterId,
                        ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);
                    var invoiceQuery =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                invoiceReportBranchIds.Contains(item.BranchId) &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    if (filters.InvoiceId is long invoiceId)
                    {
                        invoiceQuery = invoiceQuery.Where(item => item.Id == invoiceId);
                    }

                    totalCount =
                        await invoiceQuery.CountAsync(token);

                    var invoicePage = await invoiceQuery
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = invoicePage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var customerMobile =
                                ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized);

                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : " · Employee: Not assigned";

                            var detail =
                                string.IsNullOrWhiteSpace(customerMobile)
                                    ? $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName}{employeeText}"
                                    : $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName} · {customerMobile}{employeeText}";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber
                                    ?? item.Id.ToString(),
                                detail,
                                1,
                                item.GrandTotalAmount -
                                    item.RefundedAmount,
                                item.RefundedAmount);
                        })
                        .ToArray();

                    break;
                }


            case "customer-wise-sales":
                {
                    var customerGroups =
                        _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.BranchId == branch.BranchId &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)))
                            .GroupBy(item => new
                            {
                                item.CustomerId,

                                Name =
                                    item.CustomerNameSnapshot
                                    ?? item.GuestName
                                    ?? "Walk-in Customer",

                                Mobile =
                                    (item.CustomerMobileSnapshot != null && item.CustomerMobileSnapshot.Trim() != ""
                                        ? item.CustomerMobileSnapshot
                                        : item.GuestMobileNormalized ?? string.Empty)
                            });

                    totalCount =
                        await customerGroups.CountAsync(token);

                    var customerPage = await customerGroups
                        .Select(group => new
                        {
                            group.Key.CustomerId,
                            group.Key.Name,
                            group.Key.Mobile,

                            InvoiceCount =
                                group.Count(),

                            NetSales =
                                group.Sum(item =>
                                    item.GrandTotalAmount -
                                    item.RefundedAmount),

                            Refunds =
                                group.Sum(item =>
                                    item.RefundedAmount)
                        })
                        .OrderByDescending(item =>
                            item.NetSales)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = customerPage
                        .Select(item =>
                            new TabularReportRowResult(
                                item.CustomerId?.ToString()
                                    ?? $"{item.Name}:{item.Mobile}",

                                item.Name,

                                string.IsNullOrWhiteSpace(
                                    item.Mobile)
                                    ? "Walk-in / no mobile"
                                    : item.Mobile,

                                item.InvoiceCount,
                                item.NetSales,
                                item.Refunds))
                        .ToArray();

                    break;
                }

            case "sales-summary":
                var dateReportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                    branchFilterId, token);
                var dateReportBranchIds = dateReportBranches
                    .Select(item => item.BranchId).ToArray();
                SetBranchReportMetadata(
                    dateReportBranches, branchFilterId,
                    ref resultBranchId, ref resultCurrencyCode, ref resultCurrencyDigits);
                var dailyGroups = _dbContext.SalonInvoices.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && dateReportBranchIds.Contains(item.BranchId) && item.Status == InvoiceStatuses.Posted && item.LocalBusinessDate >= from && item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id))).GroupBy(item => item.LocalBusinessDate);
                totalCount = await dailyGroups.CountAsync(token);
                var dailyPage = await dailyGroups.Select(group => new { Date = group.Key, Count = group.Count(), Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount), Refunds = group.Sum(item => item.RefundedAmount) }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = dailyPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd/MM/yyyy"), item.Date.ToString("dd/MM/yyyy"), "Daily sales", item.Count, item.Net, item.Refunds)).ToArray(); break;
            case "tax-summary":
                var taxPageGroups = _dbContext.InvoiceLineTaxComponents.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc && item.InvoiceLine.Invoice.BranchId == branch.BranchId && item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted && item.InvoiceLine.Invoice.LocalBusinessDate >= from && item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceLine.InvoiceId)) && (!serviceFilterId.HasValue || matchingServiceLineIds.Contains(item.InvoiceLineId)) && (!productFilterId.HasValue || item.InvoiceLine.ProductId == productFilterId.Value))
                    .GroupBy(item => new { item.ComponentCodeSnapshot, item.ComponentNameEnglishSnapshot, item.TaxRatePercentage });
                totalCount = await taxPageGroups.CountAsync(token);
                rows = await taxPageGroups.OrderBy(group => group.Key.ComponentCodeSnapshot).ThenBy(group => group.Key.TaxRatePercentage).Skip(skip).Take(pageSize)
                    .Select(group => new TabularReportRowResult(group.Key.ComponentCodeSnapshot, group.Key.ComponentNameEnglishSnapshot, group.Key.ComponentCodeSnapshot, group.Count(), group.Sum(item => item.TaxAmount), group.Sum(item => item.TaxableAmount))).ToArrayAsync(token); break;
            case "discount-performance":
                var discountPageQuery = _dbContext.InvoiceAdjustments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to && item.CalculatedAmount > 0).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)))
                    .GroupBy(item => item.AdjustmentType);
                totalCount = await discountPageQuery.CountAsync(token); rows = await discountPageQuery.OrderByDescending(group => group.Sum(item => item.CalculatedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Discount source", group.Count(), group.Sum(item => item.CalculatedAmount), group.Select(item => item.InvoiceId).Distinct().Count())).ToArrayAsync(token); break;
            case "payment-reconciliation":
                var paymentPageQuery = _dbContext.InvoicePayments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.MethodCodeSnapshot, item.MethodNameSnapshot });
                totalCount = await paymentPageQuery.CountAsync(token); rows = await paymentPageQuery.OrderByDescending(group => group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.MethodCodeSnapshot, group.Key.MethodNameSnapshot, "Payment method", group.Count(), group.Sum(item => item.Direction == InvoicePaymentDirections.Refund ? -item.Amount : item.Amount), group.Where(item => item.Direction == InvoicePaymentDirections.Refund).Sum(item => item.Amount))).ToArrayAsync(token); break;
            case "refund-reconciliation":
                var refundGroups = _dbContext.InvoicePayments.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.BranchId == branch.BranchId && item.Direction == InvoicePaymentDirections.Refund && item.Status == InvoicePaymentStatuses.Succeeded && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to).GroupBy(item => item.Invoice.LocalBusinessDate);
                totalCount = await refundGroups.CountAsync(token);
                var refundPage = await refundGroups.Select(group => new { Date = group.Key, Count = group.Count(), Amount = group.Sum(item => item.Amount), Invoices = group.Select(item => item.InvoiceId).Distinct().Count() }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = refundPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd/MM/yyyy"), item.Date.ToString("dd/MM/yyyy"), "Refunds", item.Count, item.Amount, item.Invoices)).ToArray(); break;
            case "sales-performance":
                var salesPageQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.LineType, item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
                totalCount = await salesPageQuery.CountAsync(token); rows = await salesPageQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.LineType + ":" + group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, group.Key.LineType, (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount))).ToArrayAsync(token); break;
            //case "branch-performance":
            //    var branchRows = (await GetBranchPerformanceAsync(from, to, token)).Rows;
            //    totalCount = branchRows.Count; rows = branchRows.Skip(skip).Take(pageSize).Select(item => new TabularReportRowResult(item.BranchId.ToString(), item.BranchName, item.BranchCode + " / " + item.CurrencyCode, item.InvoiceCount, item.NetSales, item.Refunds)).ToArray(); break;
            case "top-performing-branches":
            case "branch-performance":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToHashSet();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    if (hasActiveSalesFilters)
                    {
                        // Filtered branch totals must use the SAME invoice set
                        // as invoice-level Details and filtered PDF/CSV.
                        var matched = await _dbContext.SalonInvoices
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                reportBranchIds.Contains(item.BranchId) &&
                                item.Status == InvoiceStatuses.Posted &&
                                item.CreatedAtUtc <= asOfUtc &&
                                item.LocalBusinessDate >= from &&
                                item.LocalBusinessDate <= to &&
                                matchingSalesInvoiceIds.Contains(item.Id))
                            .GroupBy(item => new
                            {
                                item.BranchId,
                                item.Branch.Code,
                                item.Branch.Name
                            })
                            .Select(group => new
                            {
                                group.Key.BranchId,
                                group.Key.Code,
                                group.Key.Name,
                                InvoiceCount = group.Count(),
                                Net = group.Sum(item => item.GrandTotalAmount - item.RefundedAmount),
                                Refunds = group.Sum(item => item.RefundedAmount)
                            })
                            .OrderBy(item => item.BranchId)
                            .ToArrayAsync(token);

                        totalCount = matched.Length;
                        var rankedMatches = matched.AsEnumerable();
                        if (reportKey == "top-performing-branches")
                            rankedMatches = rankedMatches.OrderByDescending(item => item.Net)
                                .ThenBy(item => item.BranchId);
                        rows = rankedMatches.Skip(skip).Take(pageSize)
                            .Select(item => new TabularReportRowResult(
                                item.BranchId.ToString(),
                                item.Code + " - " + item.Name,
                                "Filtered branch sales",
                                item.InvoiceCount,
                                item.Net,
                                item.Refunds))
                            .ToArray();
                    }
                    else
                    {
                    var branchRows = (await GetBranchPerformanceCoreAsync(
                            from,
                            to,
                            asOfUtc,
                            token))
                        .Rows
                        .Where(item =>
                            reportBranchIds.Contains(item.BranchId))
                        .ToArray();

                    totalCount = branchRows.Length;

                    var rankedBranches = branchRows.AsEnumerable();
                    if (reportKey == "top-performing-branches")
                        rankedBranches = rankedBranches.OrderByDescending(item => item.NetSales)
                            .ThenBy(item => item.BranchId);
                    rows = rankedBranches
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item =>
                            new TabularReportRowResult(
                                item.BranchId.ToString(),
                                $"{item.BranchCode} - {item.BranchName}",
                                item.CurrencyCode,
                                item.InvoiceCount,
                                item.NetSales,
                                item.Refunds))
                        .ToArray();
                    }

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}
