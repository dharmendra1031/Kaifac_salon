using System.Globalization;
using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetSalesDetailFinanceAsync(SalesDetailContext context)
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
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "refund-return-report":
                {
                    var returnLines = _dbContext.SalesReturnLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.SalesReturn.Status == SalesReturnStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.CreatedAtUtc <= asOfUtc &&
                            item.SalesReturn.LocalBusinessDate >= from &&
                            item.SalesReturn.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.SalesReturn.InvoiceId)));

                    totalCount = await returnLines.CountAsync(token);

                    var returnPage = await returnLines
                        .OrderBy(item => item.SalesReturn.LocalBusinessDate)
                        .ThenBy(item => item.SalesReturn.ReturnNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.ReturnedQuantity,
                            item.ReturnTotalAmount,
                            item.TaxAmount,
                            item.Reason,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot,
                            item.SalesReturn.Invoice.CustomerNameSnapshot,
                            item.SalesReturn.Invoice.GuestName,
                            item.SalesReturn.Invoice.CustomerMobileSnapshot,
                            item.SalesReturn.Invoice.GuestMobileNormalized,
                            item.SalesReturn.ReturnNumber,
                            item.SalesReturn.LocalBusinessDate,
                            item.SalesReturn.Invoice.InvoiceNumber
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            returnPage.Select(item => item.InvoiceLineId).Distinct().ToArray(),
                            token);

                    rows = returnPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ReturnNumber,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · {item.ItemNameEnglishSnapshot}{employeeText} · Qty {item.ReturnedQuantity:0.###} · {item.Reason}",
                                1,
                                item.ReturnTotalAmount,
                                item.TaxAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? "",
                                    item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer",
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                                        ? item.ItemNameEnglishSnapshot
                                        : item.ItemNameEnglishSnapshot + Environment.NewLine + item.ItemNameArabicSnapshot,
                                    employeeText.Replace(" · Employee: ", ""),
                                    item.ReturnedQuantity.ToString("0.###"))
                                {
                                    Reference = item.ReturnNumber,
                                    Reason = item.Reason ?? ""
                                }
                            };
                        })
                        .ToArray();

                    break;
                }

            case "cancelled-invoice-report":
                {
                    var cancelledInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    // Keep cancelled details at invoice level. This prevents
                    // one cancelled invoice with multiple items from inflating
                    // the detail count beyond the summary invoice count.
                    totalCount = await cancelledInvoices.CountAsync(token);

                    var cancelledPage = await cancelledInvoices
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
                            item.GuestName,
                            item.CustomerMobileSnapshot,
                            item.GuestMobileNormalized,
                            item.VoidReason,
                            item.GrandTotalAmount,
                            item.RefundedAmount,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = cancelledPage
                        .Select(item => item.Id)
                        .ToArray();

                    var cancelledLines = await _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.CreatedAtUtc <= asOfUtc)
                        .OrderBy(item => item.InvoiceId)
                        .ThenBy(item => item.DisplayOrder)
                        .ThenBy(item => item.Id)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            item.ItemNameArabicSnapshot,
                            item.Quantity
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            cancelledLines.Select(item => item.Id).ToArray(),
                            token);

                    var detailByInvoice = cancelledLines
                        .GroupBy(item => item.InvoiceId)
                        .ToDictionary(
                            group => group.Key,
                            group => string.Join(
                                "; ",
                                group.Select(line =>
                                {
                                    var itemName =
                                        string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                            ? line.ItemCodeSnapshot
                                            : line.ItemNameEnglishSnapshot;

                                    var employeeText =
                                        employeeNamesByLine.TryGetValue(
                                            line.Id,
                                            out var employeeNames)
                                            ? $" · Employee: {employeeNames}"
                                            : " · Employee: Not assigned";

                                    return $"{itemName} x {line.Quantity:0.###}{employeeText}";
                                })));

                    var cancelledStaff = cancelledLines
                        .GroupBy(line => line.InvoiceId)
                        .ToDictionary(group => group.Key, group => string.Join(", ",
                            group.Select(line => employeeNamesByLine.TryGetValue(line.Id, out var names)
                                ? names : string.Empty)
                            .Where(name => !string.IsNullOrWhiteSpace(name)).Distinct()));

                    var cancelledItems = cancelledLines
                        .GroupBy(line => line.InvoiceId)
                        .ToDictionary(group => group.Key, group => string.Join(Environment.NewLine,
                            group.Select(line => string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                ? line.ItemNameEnglishSnapshot
                                : line.ItemNameEnglishSnapshot + Environment.NewLine + line.ItemNameArabicSnapshot)));

                    rows = cancelledPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var itemDetails =
                                detailByInvoice.TryGetValue(
                                    item.Id,
                                    out var details)
                                    ? details
                                    : "No invoice lines";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · " +
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName} · " +
                                $"Items: {itemDetails} · {item.VoidReason ?? "Cancelled"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? item.Id.ToString(),
                                    customerName,
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    cancelledItems.TryGetValue(item.Id, out var names) ? names : "",
                                    cancelledStaff.TryGetValue(item.Id, out var staff) ? staff : "", "1")
                                {
                                    Branch = item.BranchCode + " - " + item.BranchName,
                                    Reason = item.VoidReason ?? "Cancelled"
                                }
                            };
                        })
                        .ToArray();

                    break;
                }


            case "void-invoice-report":
                {
                    var voidInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoiceStatuses.Voided &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await voidInvoices.CountAsync(token);

                    var voidPage = await voidInvoices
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
                            item.GuestName,
                            item.CustomerMobileSnapshot,
                            item.GuestMobileNormalized,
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
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer"}{employeeText} · {item.VoidReason ?? "No reason recorded"}",
                                1,
                                item.GrandTotalAmount,
                                item.RefundedAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? item.Id.ToString(),
                                    item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer",
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    "Voided", employeeText.Replace(" · Employee: ", ""), "1")
                                {
                                    Reason = item.VoidReason ?? "No reason recorded"
                                }
                            };
                        })
                        .ToArray();

                    break;
                }

            case "tax-summary":
                {
                    var taxLines = _dbContext.InvoiceLineTaxComponents
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceLine.InvoiceId)) && (!serviceFilterId.HasValue || matchingServiceLineIds.Contains(item.InvoiceLineId)) && (!productFilterId.HasValue || item.InvoiceLine.ProductId == productFilterId.Value));

                    totalCount = await taxLines.CountAsync(token);

                    var taxPage = await taxLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceLine.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.ComponentNameEnglishSnapshot,
                            item.TaxRatePercentage,
                            item.TaxableAmount,
                            item.TaxAmount,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot,
                            item.InvoiceLine.Invoice.CustomerNameSnapshot,
                            item.InvoiceLine.Invoice.GuestName,
                            item.InvoiceLine.Invoice.CustomerMobileSnapshot,
                            item.InvoiceLine.Invoice.GuestMobileNormalized,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            taxPage.Select(item => item.InvoiceLineId).Distinct().ToArray(),
                            token);

                    rows = taxPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ComponentNameEnglishSnapshot,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · {item.ItemNameEnglishSnapshot}{employeeText} · Tax {item.TaxRatePercentage:0.###}%",
                                1,
                                item.TaxAmount,
                                item.TaxableAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? "",
                                    item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer",
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                                        ? item.ItemNameEnglishSnapshot
                                        : item.ItemNameEnglishSnapshot + Environment.NewLine + item.ItemNameArabicSnapshot,
                                    employeeText.Replace(" · Employee: ", ""), "1")
                                {
                                    Category = item.ComponentNameEnglishSnapshot,
                                    Reference = item.TaxRatePercentage.ToString("0.###") + "%"
                                }
                            };
                        })
                        .ToArray();

                    break;
                }

            case "payment-reconciliation":
                {
                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    var paymentPage = await paymentQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var signedAmount =
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                item.MethodNameSnapshot,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.Direction} · Cashier: {item.CashierNameSnapshot ?? "Unknown"}{employeeText}",
                                1,
                                signedAmount,
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? item.Amount
                                    : 0m);
                        })
                        .ToArray();

                    break;
                }

            case "cash-collection":
            case "knet-collection":
            case "card-collection":
            case "online-payment-collection":
            case "wamd-payment-collection":
            case "bank-transfer-collection":
                {
                    var methodCodes = GetCollectionMethodCodes(reportKey);

                    var paymentQuery = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            methodCodes.Contains(item.MethodCodeSnapshot) &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await paymentQuery.CountAsync(token);

                    var paymentPage = await paymentQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                item.MethodNameSnapshot,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · Cashier: {item.CashierNameSnapshot ?? "Unknown"}{employeeText}",
                                1,
                                item.Amount,
                                0m);
                        })
                        .ToArray();

                    break;
                }

            case "staff-wise-daily-collection":
                {
                    var payments = _dbContext.InvoicePayments.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(e =>
                                e.InvoiceId == item.InvoiceId && e.EmployeeId == employeeFilterId.Value &&
                                e.CreatedAtUtc <= asOfUtc)));
                    totalCount = await payments.CountAsync(token);
                    var paymentPage = await payments
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.CashierNameSnapshot)
                        .ThenBy(item => item.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(item => new
                        {
                            item.Id, item.PaymentNumber, item.Direction,
                            item.MethodNameSnapshot, item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        }).ToArrayAsync(token);
                    rows = paymentPage.Select(item =>
                    {
                        var cashier = item.CashierNameSnapshot ?? "Unknown Cashier";
                        var refund = item.Direction == InvoicePaymentDirections.Refund;
                        var amount = refund ? -item.Amount : item.Amount;
                        var date = item.LocalBusinessDate.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        string Money(decimal value) => value.ToString(
                            "N" + branch.CurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.Id.ToString(CultureInfo.InvariantCulture),
                            item.PaymentNumber, date, 1, amount, refund ? item.Amount : 0m)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Date", "Cashier Name", "Branch Name", "Invoice No.",
                                 "Payment No.", "Payment Method", "Type", "Amount"],
                                ["التاريخ", "اسم أمين الصندوق", "اسم الفرع", "رقم الفاتورة",
                                 "رقم الدفع", "طريقة الدفع", "النوع", "المبلغ"],
                                [date, cashier, branch.Code + " - " + branch.Name,
                                 item.InvoiceNumber ?? "", item.PaymentNumber,
                                 item.MethodNameSnapshot,
                                 refund ? "Refund / استرداد" : "Payment / دفع",
                                 Money(amount)],
                                [null, null, null, null, null, null, null, amount])
                        };
                    }).ToArray();
                    break;
                }

            case "cashier-wise-collection":
                {
                    var cashierPayments = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Direction == InvoicePaymentDirections.Payment &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await cashierPayments.CountAsync(token);

                    var paymentPage = await cashierPayments
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.CashierNameSnapshot)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Amount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CashierNameSnapshot
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var cashier =
                                item.CashierNameSnapshot ??
                                "Unknown Cashier";

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                cashier,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.MethodNameSnapshot}{employeeText}",
                                1,
                                item.Amount,
                                0m);
                        })
                        .ToArray();

                    break;
                }

            case "branch-collection-report":
            case "branch-wise-payment-method":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var branchPayments = _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await branchPayments.CountAsync(token);

                    var paymentPage = await branchPayments
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.PaymentNumber)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            paymentPage.Select(item => item.InvoiceId).Distinct().ToArray(),
                            token);

                    rows = paymentPage
                        .Select(item =>
                        {
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.InvoiceId,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;
                            var signedAmount =
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? -item.Amount
                                    : item.Amount;

                            return new TabularReportRowResult(
                                item.PaymentNumber,
                                $"{item.BranchCode} - {item.BranchName}",
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber ?? item.InvoiceId.ToString()} · {item.MethodNameSnapshot} · {item.Direction}{employeeText}",
                                1,
                                signedAmount,
                                item.Direction == InvoicePaymentDirections.Refund
                                    ? item.Amount
                                    : 0m);
                        })
                        .ToArray();

                    break;
                }

            case "staff-wise-collection":
                {
                    var payments = await _dbContext.InvoicePayments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Status == InvoicePaymentStatuses.Succeeded &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceId,
                            item.PaymentNumber,
                            item.MethodNameSnapshot,
                            item.Direction,
                            item.Amount,
                            InvoiceNumber =
                                item.Invoice.InvoiceNumber ??
                                item.InvoiceId.ToString(),
                            item.Invoice.LocalBusinessDate,
                            InvoiceTotal = item.Invoice.GrandTotalAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = payments
                        .Select(item => item.InvoiceId)
                        .Distinct()
                        .ToArray();

                    var staffShares = await _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceIds.Contains(item.InvoiceId) &&
                            item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.CreatedAtUtc <= asOfUtc)
                        .GroupBy(item => new
                        {
                            item.InvoiceId,
                            item.EmployeeId,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot
                        })
                        .Select(group => new
                        {
                            group.Key.InvoiceId,
                            group.Key.EmployeeId,
                            group.Key.EmployeeCodeSnapshot,
                            group.Key.EmployeeNameEnglishSnapshot,
                            ServiceValue = group.Sum(item =>
                                item.InvoiceLine.LineTotalAmount)
                        })
                        .ToArrayAsync(token);

                    var allocations =
                        (from payment in payments
                         join staff in staffShares
                             on payment.InvoiceId equals staff.InvoiceId
                         where payment.InvoiceTotal > 0m &&
                               staff.ServiceValue > 0m
                         let allocated =
                             payment.Amount *
                             (staff.ServiceValue /
                              payment.InvoiceTotal)
                         select new
                         {
                             payment.Id,
                             payment.PaymentNumber,
                             payment.MethodNameSnapshot,
                             payment.Direction,
                             payment.InvoiceNumber,
                             payment.LocalBusinessDate,
                             staff.EmployeeCodeSnapshot,
                             staff.EmployeeNameEnglishSnapshot,
                             Allocated = allocated
                         })
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.PaymentNumber)
                        .ToArray();

                    totalCount = allocations.Length;

                    rows = allocations
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            $"{item.PaymentNumber}:{item.EmployeeCodeSnapshot}",
                            item.EmployeeNameEnglishSnapshot,
                            $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · {item.MethodNameSnapshot} · {item.Direction} · Allocated by primary service share",
                            1,
                            item.Direction == InvoicePaymentDirections.Refund
                                ? -item.Allocated
                                : item.Allocated,
                            item.Direction == InvoicePaymentDirections.Refund
                                ? item.Allocated
                                : 0m))
                        .ToArray();

                    break;
                }

            case "commission-performance":
                {
                    var commissionQuery = _dbContext.EmployeeCommissions
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value));

                    totalCount = await commissionQuery.CountAsync(token);

                    rows = await commissionQuery
                        .OrderBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.Employee.NameEnglish)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            item.Employee.NameEnglish,
                            item.LocalBusinessDate.ToString("dd/MM/yyyy") +
                                " · Invoice " +
                                (item.Invoice.InvoiceNumber ?? item.InvoiceId.ToString()) +
                                " · " + item.Status,
                            1,
                            item.CommissionAmount,
                            item.BasisAmount))
                        .ToArrayAsync(token);

                    break;
                }

            case "staff-customer-count":
                {
                    var customerLines = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId && item.IsPrimary &&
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
                            item.EmployeeId,
                            CustomerId = item.InvoiceLine.Invoice.CustomerId
                        });
                    totalCount = await customerLines.CountAsync(token);
                    var customers = await customerLines.Select(group => new
                    {
                        group.Key.EmployeeId, group.Key.CustomerId,
                        EmployeeName = group.Max(item => item.EmployeeNameEnglishSnapshot),
                        EmployeeArabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                        CustomerName = group.Max(item => item.InvoiceLine.Invoice.CustomerNameSnapshot),
                        CustomerCode = group.Max(item => item.InvoiceLine.Invoice.CustomerCodeSnapshot),
                        Mobile = group.Max(item => item.InvoiceLine.Invoice.CustomerMobileSnapshot),
                        Invoices = group.Select(item => item.InvoiceId).Distinct().Count(),
                        Quantity = group.Sum(item => item.InvoiceLine.Quantity),
                        Net = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                    })
                    .OrderBy(item => item.EmployeeName)
                    .ThenBy(item => item.CustomerName)
                    .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = customers.Select(item =>
                    {
                        var employee = FormatLocalizedReportName(
                            item.EmployeeName, item.EmployeeArabic);
                        var customer = item.CustomerId is null
                            ? "Walk-in / Unregistered"
                            : string.IsNullOrWhiteSpace(item.CustomerName)
                                ? item.CustomerCode ?? "—" : item.CustomerName;
                        var net = item.Net.ToString("N" + branch.CurrencyDigits,
                            CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.EmployeeId + ":" + item.CustomerId, employee, customer,
                            item.Invoices, item.Net, item.Quantity)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Customer Name", "Mobile",
                                 "Invoice Count", "Service Qty", "Net Service Sales (KWD)"],
                                ["اسم الموظف", "اسم الفرع", "اسم العميل", "الجوال",
                                 "عدد الفواتير", "كمية الخدمات", "صافي مبيعات الخدمات"],
                                [employee, branch.Code + " - " + branch.Name, customer,
                                 item.CustomerId is null ? "—" : item.Mobile ?? "—",
                                 item.Invoices.ToString(CultureInfo.InvariantCulture),
                                 item.Quantity.ToString("0.###", CultureInfo.InvariantCulture), net],
                                [null, null, null, null, item.Invoices, item.Quantity, item.Net])
                        };
                    }).ToArray();
                    break;
                }

            case "staff-average-bill-value":
                {
                    // An average bill is per employee/invoice, not a service-name composite.
                    var invoiceGroups = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId && item.IsPrimary &&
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
                            item.EmployeeId, item.EmployeeNameEnglishSnapshot, item.InvoiceId,
                            Date = item.InvoiceLine.Invoice.LocalBusinessDate,
                            InvoiceNo = item.InvoiceLine.Invoice.InvoiceNumber
                        });
                    totalCount = await invoiceGroups.CountAsync(token);
                    var bills = await invoiceGroups
                        .Select(group => new
                        {
                            group.Key.EmployeeId, group.Key.EmployeeNameEnglishSnapshot,
                            Arabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                            group.Key.InvoiceId, group.Key.Date, group.Key.InvoiceNo,
                            Services = group.Count(),
                            Quantity = group.Sum(item => item.InvoiceLine.Quantity),
                            Gross = group.Sum(item => item.InvoiceLine.GrossAmount),
                            Discount = group.Sum(item => item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount),
                            Net = group.Sum(item => item.InvoiceLine.LineTotalAmount)
                        })
                        .OrderBy(item => item.Date).ThenBy(item => item.InvoiceNo)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .Skip(skip).Take(pageSize).ToArrayAsync(token);
                    rows = bills.Select(item =>
                    {
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.Arabic);
                        string Money(decimal amount) => amount.ToString(
                            "N" + branch.CurrencyDigits, CultureInfo.InvariantCulture);
                        var date = item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
                        var invoice = item.InvoiceNo ?? item.InvoiceId.ToString(CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.InvoiceId + ":" + item.EmployeeId, name, invoice,
                            item.Services, item.Net, item.Discount)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Date", "Invoice No.",
                                 "Service Lines", "Quantity", "Gross Service Sales", "Discount", "Net Service Sales (KWD)"],
                                ["اسم الموظف", "اسم الفرع", "التاريخ", "رقم الفاتورة",
                                 "بنود الخدمات", "الكمية", "إجمالي المبيعات", "الخصم", "صافي المبيعات"],
                                [name, branch.Code + " - " + branch.Name, date, invoice,
                                 item.Services.ToString(CultureInfo.InvariantCulture),
                                 item.Quantity.ToString("0.###", CultureInfo.InvariantCulture),
                                 Money(item.Gross), Money(item.Discount), Money(item.Net)],
                                [null, null, null, null, item.Services, item.Quantity,
                                 item.Gross, item.Discount, item.Net])
                        };
                    }).ToArray();
                    break;
                }

            case "staff-discount-given":
                {
                    var discountedLines = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId && item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount > 0m &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value));
                    totalCount = await discountedLines.CountAsync(token);
                    var discounts = await discountedLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.InvoiceLine.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(item => new
                        {
                            item.Id, item.EmployeeNameEnglishSnapshot,
                            item.EmployeeNameArabicSnapshot,
                            Date = item.InvoiceLine.Invoice.LocalBusinessDate,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot,
                            item.InvoiceLine.Quantity,
                            Gross = item.InvoiceLine.GrossAmount,
                            Discount = item.InvoiceLine.LineAdjustmentAmount +
                                item.InvoiceLine.AllocatedInvoiceAdjustmentAmount,
                            Net = item.InvoiceLine.LineTotalAmount
                        }).ToArrayAsync(token);
                    rows = discounts.Select(item =>
                    {
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.EmployeeNameArabicSnapshot);
                        var service = FormatLocalizedReportName(
                            item.ItemNameEnglishSnapshot, item.ItemNameArabicSnapshot);
                        string Money(decimal amount) => amount.ToString(
                            "N" + branch.CurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.Id.ToString(CultureInfo.InvariantCulture), name, service,
                            1, item.Discount, item.Gross)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Date", "Invoice No.",
                                 "Service Name", "Quantity", "Gross Sales", "Discount Amount", "Net Sales"],
                                ["اسم الموظف", "اسم الفرع", "التاريخ", "رقم الفاتورة",
                                 "اسم الخدمة", "الكمية", "إجمالي المبيعات", "مبلغ الخصم", "صافي المبيعات"],
                                [name, branch.Code + " - " + branch.Name,
                                 item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                 item.InvoiceNumber ?? "", service,
                                 item.Quantity.ToString("0.###", CultureInfo.InvariantCulture),
                                 Money(item.Gross), Money(item.Discount), Money(item.Net)],
                                [null, null, null, null, null, item.Quantity,
                                 item.Gross, item.Discount, item.Net])
                        };
                    }).ToArray();
                    break;
                }

            case "staff-target-vs-achievement":
                {
                    var staffLines = _dbContext.InvoiceLineEmployees.AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId && item.IsPrimary &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to &&
                            (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value));
                    totalCount = await staffLines.CountAsync(token);
                    var data = await staffLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.InvoiceLine.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(item => new
                        {
                            item.Id, item.EmployeeId, item.InvoiceId,
                            InvoiceLineId = item.InvoiceLine.Id,
                            item.EmployeeNameEnglishSnapshot,
                            item.EmployeeNameArabicSnapshot,
                            Date = item.InvoiceLine.Invoice.LocalBusinessDate,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot,
                            Target = item.Employee.Target,
                            Achievement = item.InvoiceLine.LineTotalAmount,
                            Quantity = item.InvoiceLine.Quantity,
                            Price = item.InvoiceLine.ChargedUnitPriceSnapshot
                        }).ToArrayAsync(token);
                    var invoiceIds = data.Select(item => item.InvoiceId).Distinct().ToArray();
                    var employeeIds = data.Select(item => item.EmployeeId).Distinct().ToArray();
                    var firstLines = await staffLines
                        .Where(item => invoiceIds.Contains(item.InvoiceId) &&
                            employeeIds.Contains(item.EmployeeId))
                        .GroupBy(item => new { item.EmployeeId, item.InvoiceId })
                        .Select(group => new
                        {
                            group.Key.EmployeeId, group.Key.InvoiceId,
                            FirstLineId = group.Min(item => item.InvoiceLine.Id)
                        }).ToArrayAsync(token);
                    var firstLineByInvoice = firstLines.ToDictionary(
                        item => (item.EmployeeId, item.InvoiceId), item => item.FirstLineId);
                    rows = data.Select(item =>
                    {
                        var isFirstInvoiceLine = firstLineByInvoice.TryGetValue(
                            (item.EmployeeId, item.InvoiceId), out var firstLineId) &&
                            item.InvoiceLineId == firstLineId;
                        var name = FormatLocalizedReportName(
                            item.EmployeeNameEnglishSnapshot, item.EmployeeNameArabicSnapshot);
                        var service = FormatLocalizedReportName(
                            item.ItemNameEnglishSnapshot, item.ItemNameArabicSnapshot);
                        string Money(decimal amount) => amount.ToString(
                            "N" + branch.CurrencyDigits, CultureInfo.InvariantCulture);
                        return new TabularReportRowResult(
                            item.Id.ToString(CultureInfo.InvariantCulture), name, service,
                            isFirstInvoiceLine ? 1 : 0,
                            item.Achievement, (decimal)item.Target)
                        {
                            Dashboard = new DashboardRowColumns(
                                ["Employee Name", "Branch Name", "Date", "Invoice No.",
                                 "Service Name", "Service Qty", "Transactions", "Target",
                                 "Achieved Sales", "Unit Price"],
                                ["اسم الموظف", "اسم الفرع", "التاريخ", "رقم الفاتورة",
                                 "اسم الخدمة", "الكمية", "المعاملات", "الهدف",
                                 "المبيعات المحققة", "سعر الوحدة"],
                                [name, branch.Code + " - " + branch.Name,
                                 item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                                 item.InvoiceNumber ?? "", service,
                                 item.Quantity.ToString("0.###", CultureInfo.InvariantCulture),
                                 isFirstInvoiceLine ? "1" : "—",
                                 Money((decimal)item.Target), Money(item.Achievement), Money(item.Price)],
                                [null, null, null, null, null, item.Quantity,
                                 isFirstInvoiceLine ? 1m : 0m, null, item.Achievement, null])
                        };
                    }).ToArray();
                    break;
                }

            case "customer-birthday-report":
                {
                    var customers = await _dbContext.Customers
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsActive &&
                            item.DeletedAtUtc == null &&
                            item.DateOfBirth != null &&
                            item.CreatedAtUtc <= asOfUtc)
                        .Select(item => new
                        {
                            item.Id,
                            item.Code,
                            item.FullName,
                            item.MobileNormalized,
                            DateOfBirth = item.DateOfBirth!.Value
                        })
                        .ToArrayAsync(token);

                    var matches = customers
                        .Select(item =>
                        {
                            DateOnly? birthday = null;
                            for (var year = from.Year; year <= to.Year; year++)
                            {
                                if (item.DateOfBirth.Day >
                                    DateTime.DaysInMonth(
                                        year,
                                        item.DateOfBirth.Month))
                                {
                                    continue;
                                }

                                var candidate = new DateOnly(
                                    year,
                                    item.DateOfBirth.Month,
                                    item.DateOfBirth.Day);

                                if (candidate >= from &&
                                    candidate <= to)
                                {
                                    birthday = candidate;
                                    break;
                                }
                            }

                            return new
                            {
                                item.Id,
                                item.Code,
                                item.FullName,
                                item.MobileNormalized,
                                item.DateOfBirth,
                                Birthday = birthday
                            };
                        })
                        .Where(item => item.Birthday.HasValue)
                        .OrderBy(item => item.Birthday)
                        .ThenBy(item => item.FullName)
                        .ToArray();

                    totalCount = matches.Length;

                    rows = matches
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.Code,
                            item.FullName,
                            $"{item.Birthday!.Value:dd/MM/yyyy} · Mobile {item.MobileNormalized} · DOB {item.DateOfBirth:dd/MM/yyyy}",
                            1,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "branch-service-performance":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var serviceLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.Invoice.BranchId) &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await serviceLines.CountAsync(token);

                    var servicePage = await serviceLines
                        .OrderBy(item => item.Invoice.BranchId)
                        .ThenBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.ItemNameEnglishSnapshot,
                            item.Quantity,
                            item.LineTotalAmount,
                            item.TaxAmount,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            servicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = servicePage
                        .Select(item =>
                        {
                            var employeeName =
                                employeeNamesByLine.TryGetValue(
                                    item.Id,
                                    out var names)
                                    ? names
                                    : "Not assigned";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.ItemNameEnglishSnapshot,
                                $"{item.BranchCode} - {item.BranchName} · {item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · Employee: {employeeName} · Qty {item.Quantity:0.###}",
                                1,
                                item.LineTotalAmount,
                                item.TaxAmount);
                        })
                        .ToArray();

                    break;
                }

            case "branch-performance":
                {
                    var reportBranches =
                        await GetFilteredAuthorizedReportBranchesAsync(
                            branchFilterId,
                            token);
                    var authorizedBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            authorizedBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
                        .OrderBy(item => item.BranchId)
                        .ThenBy(item => item.LocalBusinessDate)
                        .ThenBy(item => item.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.BranchId,
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name,
                            item.InvoiceNumber,
                            item.LocalBusinessDate,
                            item.CustomerNameSnapshot,
                            item.GuestName,
                            item.CustomerMobileSnapshot,
                            item.GuestMobileNormalized,
                            CustomerRecordMobile = item.Customer != null
                                ? item.Customer.MobileNormalized : null,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);
                    var invoiceLineDetails = await GetInvoiceLinePrintDetailsAsync(
                        branch.SalonId,
                        invoicePage.Select(item => item.Id).ToArray(),
                        asOfUtc, token);

                    rows = invoicePage
                        .Select(item =>
                        {
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                $"{item.BranchId}:{item.Id}",
                                item.InvoiceNumber ?? item.Id.ToString(),
                                $"{item.BranchCode} - {item.BranchName} · {item.LocalBusinessDate:dd/MM/yyyy} · {customerName}{employeeText}",
                                1,
                                item.GrandTotalAmount - item.RefundedAmount,
                                item.RefundedAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? item.Id.ToString(), customerName,
                                    ReportCustomerMobile(
                                        item.CustomerMobileSnapshot,
                                        item.GuestMobileNormalized,
                                        item.CustomerRecordMobile),
                                    invoiceLineDetails.TryGetValue(item.Id, out var serviceLines)
                                        ? serviceLines.Services : string.Empty,
                                    employeeText.Replace(" · Employee: ", ""),
                                    invoiceLineDetails.TryGetValue(item.Id, out var quantityLines)
                                        ? quantityLines.TotalQuantity.ToString("0.###") : "0")
                                {
                                    Branch = item.BranchCode + " - " + item.BranchName,
                                    Product = invoiceLineDetails.TryGetValue(item.Id, out var productLines)
                                        ? productLines.Products : string.Empty
                                }
                            };
                        })
                        .ToArray();

                    break;
                }
            default: return null;
        }
        return new TabularCaseResult(branch.BranchId, branch.CurrencyCode, branch.CurrencyDigits, totalCount, rows);
    }
}
