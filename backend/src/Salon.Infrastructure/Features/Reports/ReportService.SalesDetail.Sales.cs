using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    // Invoice snapshots are the historical source of truth. An empty snapshot
    // is not a usable number: fall back only to a saved guest/mobile value.
    // Never manufacture a phone number from a name, employee or branch field.
    private static string ReportCustomerMobile(string? snapshot, string? guest, string? linkedCustomer = null)
    {
        if (!string.IsNullOrWhiteSpace(snapshot)) return snapshot.Trim();
        if (!string.IsNullOrWhiteSpace(guest)) return guest.Trim();
        return string.IsNullOrWhiteSpace(linkedCustomer) ? string.Empty : linkedCustomer.Trim();
    }

    // Read the saved invoice lines once per printed page. Keep invoice totals
    // on the invoice row; do not multiply them by the number of sold items.
    private sealed record InvoiceLinePrintDetails(
        string Services, string Products, decimal TotalQuantity);

    private async Task<Dictionary<long, InvoiceLinePrintDetails>> GetInvoiceLinePrintDetailsAsync(
        long salonId, long[] invoiceIds, DateTime asOfUtc, CancellationToken token)
    {
        if (invoiceIds.Length == 0)
            return new Dictionary<long, InvoiceLinePrintDetails>();

        var lines = await _dbContext.InvoiceLines.AsNoTracking()
            .Where(line => line.SalonId == salonId &&
                invoiceIds.Contains(line.InvoiceId) &&
                line.CreatedAtUtc <= asOfUtc)
            .OrderBy(line => line.InvoiceId)
            .ThenBy(line => line.DisplayOrder)
            .ThenBy(line => line.Id)
            .Select(line => new
            {
                line.InvoiceId,
                line.LineType,
                line.ItemNameEnglishSnapshot,
                line.ItemNameArabicSnapshot,
                line.ItemCodeSnapshot,
                line.Quantity
            })
            .ToArrayAsync(token);

        return lines.GroupBy(line => line.InvoiceId).ToDictionary(
            group => group.Key,
            group => new InvoiceLinePrintDetails(
                string.Join(Environment.NewLine,
                    group.Where(line => line.LineType == InvoiceLineTypes.Service)
                        .Select(line =>
                            (string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                ? line.ItemCodeSnapshot : line.ItemNameEnglishSnapshot) +
                            " × " + line.Quantity.ToString("0.###") +
                            (string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                ? string.Empty : " / " + line.ItemNameArabicSnapshot))),
                string.Join(Environment.NewLine,
                    group.Where(line => line.LineType == InvoiceLineTypes.Product)
                        .Select(line =>
                            (string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                ? line.ItemCodeSnapshot : line.ItemNameEnglishSnapshot) +
                            " × " + line.Quantity.ToString("0.###") +
                            (string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                ? string.Empty : " / " + line.ItemNameArabicSnapshot))),
                group.Where(line => line.LineType == InvoiceLineTypes.Service ||
                                    line.LineType == InvoiceLineTypes.Product)
                    .Sum(line => line.Quantity)));
    }

    private async Task<TabularCaseResult?> GetSalesDetailSalesAsync(SalesDetailContext context)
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
        var employeeFilterId = context.EmployeeFilterId;
        var productFilterId = context.ProductFilterId;
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "daily-sales":
            case "sales-summary":
                {
                    var salesBranchIds = reportKey == "daily-sales" ||
                        (reportKey == "sales-summary" && branchFilterId is null)
                        ? (await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token))
                            .Select(item => item.BranchId).ToArray()
                        : new[] { branch.BranchId };

                    // One row per sold line (services for Daily, services and
                    // products for Date-wise). Do not multiply amounts when
                    // multiple staff are assigned to the same line.
                    var filteredLines = _dbContext.InvoiceLines.AsNoTracking()
                        .Where(item => item.SalonId == branch.SalonId &&
                            salesBranchIds.Contains(item.Invoice.BranchId) &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            (item.LineType == InvoiceLineTypes.Service ||
                             (reportKey == "sales-summary" &&
                              item.LineType == InvoiceLineTypes.Product)) &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc)
                        .Where(item =>
                            (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) &&
                            (!filters.InvoiceId.HasValue || item.InvoiceId == filters.InvoiceId.Value) &&
                            (!serviceFilterId.HasValue || item.ServiceId == serviceFilterId.Value) &&
                            (!productFilterId.HasValue || item.ProductId == productFilterId.Value) &&
                            (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(employee =>
                                employee.InvoiceLineId == item.Id &&
                                employee.EmployeeId == employeeFilterId.Value)));

                    // Daily details show one day; date-wise details show every
                    // invoice's SERVICE lines across the selected date range.
                    // Apply dates before Count/Skip/Take so pagination stays consistent.
                    filteredLines = reportKey == "daily-sales"
                        ? filteredLines.Where(item => item.Invoice.LocalBusinessDate == from)
                        : filteredLines.Where(item =>
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to);

                    totalCount = await filteredLines.CountAsync(token);
                    var pageLines = await filteredLines
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.DisplayOrder)
                        .ThenBy(item => item.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.CustomerNameSnapshot,
                            item.Invoice.GuestName,
                            item.Invoice.CustomerMobileSnapshot,
                            item.Invoice.GuestMobileNormalized,
                            CustomerRecordMobile = item.Invoice.Customer != null
                                ? item.Invoice.Customer.MobileNormalized : null,
                            item.ItemNameEnglishSnapshot,
                            item.ItemNameArabicSnapshot,
                            item.ItemCodeSnapshot,
                            item.LineType,
                            item.ChargedUnitPriceSnapshot,
                            item.Quantity,
                            item.GrossAmount,
                            item.LineTotalAmount
                        })
                        .ToArrayAsync(token);

                    var employees = await GetAssignedEmployeeNamesByLineAsync(
                        pageLines.Select(item => item.Id).ToArray(), token);

                    rows = pageLines.Select(item =>
                    {
                        var customerName = !string.IsNullOrWhiteSpace(item.CustomerNameSnapshot)
                            ? item.CustomerNameSnapshot
                            : !string.IsNullOrWhiteSpace(item.GuestName)
                                ? item.GuestName : "Walk-in Customer";
                        var customerMobile = ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized, item.CustomerRecordMobile);
                        var localizedItemName = FormatLocalizedReportName(
                            string.IsNullOrWhiteSpace(item.ItemNameEnglishSnapshot)
                                ? item.ItemCodeSnapshot
                                : item.ItemNameEnglishSnapshot,
                            item.ItemNameArabicSnapshot);
                        var isDateWiseProduct = reportKey == "sales-summary" &&
                            item.LineType == InvoiceLineTypes.Product;
                        var serviceName = isDateWiseProduct ? string.Empty : localizedItemName;
                        var productName = isDateWiseProduct ? localizedItemName : string.Empty;

                        // Never attribute an unassigned line to a cashier.
                        var employeeNames = employees.TryGetValue(item.Id, out var assigned)
                            ? assigned : "—";

                        return new TabularReportRowResult(
                            item.Id.ToString(),
                            item.InvoiceNumber ?? item.Id.ToString(),
                            $"{item.LocalBusinessDate:dd/MM/yyyy} | {customerName} | {customerMobile} | {localizedItemName} | {employeeNames}",
                            1,
                            reportKey == "sales-summary"
                                ? item.GrossAmount : item.LineTotalAmount,
                            item.ChargedUnitPriceSnapshot)
                        {
                            Sales = new(
                                item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                item.InvoiceNumber ?? item.Id.ToString(),
                                customerName, customerMobile, serviceName, employeeNames,
                                item.Quantity.ToString("0.###"))
                            {
                                Branch = item.BranchCode + " - " + item.BranchName,
                                Product = productName
                            }
                        };
                    }).ToArray();
                    break;
                }

            case "new-customer-by-branch":
                {
                    var authorizedBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId, token);
                    var authorizedIds = authorizedBranches
                        .Select(item => item.BranchId).ToArray();

                    var firstInvoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(invoice =>
                            invoice.SalonId == branch.SalonId &&
                            authorizedIds.Contains(invoice.BranchId) &&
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

                    totalCount = await firstInvoices.CountAsync(token);
                    var firstPage = await firstInvoices
                        .OrderBy(invoice => invoice.LocalBusinessDate)
                        .ThenBy(invoice => invoice.Id)
                        .Skip(skip).Take(pageSize)
                        .Select(invoice => new
                        {
                            invoice.Id,
                            invoice.InvoiceNumber,
                            invoice.LocalBusinessDate,
                            invoice.CustomerNameSnapshot,
                            invoice.CustomerMobileSnapshot,
                            invoice.Branch.Code,
                            invoice.Branch.Name,
                            invoice.GrandTotalAmount,
                            invoice.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    rows = firstPage.Select(invoice => new TabularReportRowResult(
                        invoice.Id.ToString(),
                        invoice.InvoiceNumber ?? invoice.Id.ToString(),
                        invoice.Code + " - " + invoice.Name + " · " +
                            (invoice.CustomerNameSnapshot ?? "Registered Customer"),
                        1,
                        invoice.GrandTotalAmount - invoice.RefundedAmount,
                        invoice.RefundedAmount)
                    {
                        Sales = new(
                            invoice.LocalBusinessDate.ToString("dd/MM/yyyy"),
                            invoice.InvoiceNumber ?? invoice.Id.ToString(),
                            invoice.CustomerNameSnapshot ?? "Registered Customer",
                            invoice.CustomerMobileSnapshot ?? "",
                            "", "", "1")
                        {
                            Branch = invoice.Code + " - " + invoice.Name
                        }
                    }).ToArray();
                    break;
                }

            case "customer-wise-sales":
            case "net-sales-vs-gross-sales":
                {
                    var reportBranchIds = reportKey is "net-sales-vs-gross-sales" or "customer-wise-sales"
                        ? (await GetFilteredAuthorizedReportBranchesAsync(
                            branchFilterId, token))
                            .Select(item => item.BranchId)
                            .ToArray()
                        : new[] { branch.BranchId };

                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    invoices = reportKey == "daily-sales"
                        ? invoices.Where(item => item.LocalBusinessDate == from)
                        : invoices.Where(item => item.LocalBusinessDate >= from && item.LocalBusinessDate <= to);

                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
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
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            CustomerRecordMobile = item.Customer != null ? item.Customer.MobileNormalized : null,
                            item.GrossAmount,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByInvoice =
                        await GetPrimaryEmployeeNamesByInvoiceAsync(
                            invoicePage.Select(item => item.Id).ToArray(),
                            token);
                    var invoiceLineDetails = reportKey == "customer-wise-sales"
                        ? await GetInvoiceLinePrintDetailsAsync(
                            branch.SalonId,
                            invoicePage.Select(item => item.Id).ToArray(),
                            asOfUtc, token)
                        : new Dictionary<long, InvoiceLinePrintDetails>();

                    rows = invoicePage
                        .Select(item =>
                        {
                            var invoiceNumber = item.InvoiceNumber ?? item.Id.ToString();
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var mobile = ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized, item.CustomerRecordMobile);
                            var employeeText =
                                employeeNamesByInvoice.TryGetValue(
                                    item.Id,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            var label = reportKey == "customer-wise-sales"
                                ? customerName
                                : invoiceNumber;

                            var detail = reportKey switch
                            {
                                "customer-wise-sales" =>
                                    $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {invoiceNumber}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText,
                                "daily-sales" =>
                                    $"{customerName}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText,
                                _ =>
                                    $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName}" +
                                    (string.IsNullOrWhiteSpace(mobile) ? string.Empty : $" · {mobile}") +
                                    employeeText
                            };

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                label,
                                detail,
                                1,
                                reportKey == "net-sales-vs-gross-sales"
                                    ? item.GrossAmount
                                    : item.GrandTotalAmount - item.RefundedAmount,
                                reportKey == "net-sales-vs-gross-sales"
                                    ? item.GrandTotalAmount - item.RefundedAmount
                                    : item.RefundedAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    invoiceNumber, customerName, mobile,
                                    invoiceLineDetails.TryGetValue(item.Id, out var serviceLines)
                                        ? serviceLines.Services : string.Empty,
                                    employeeNamesByInvoice.TryGetValue(item.Id, out var assignedStaff)
                                        ? assignedStaff : string.Empty,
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

            case "invoice-wise-sales":
                {
                    var invoiceBranchIds = branchFilterId is null
                        ? (await GetFilteredAuthorizedReportBranchesAsync(null, token))
                            .Select(item => item.BranchId).ToArray()
                        : new[] { branch.BranchId };
                    var invoices = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            invoiceBranchIds.Contains(item.BranchId) &&
                            item.Status == InvoiceStatuses.Posted &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalBusinessDate >= from &&
                            item.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.Id)));

                    if (filters.InvoiceId is long invoiceId)
                    {
                        invoices = invoices.Where(item => item.Id == invoiceId);
                    }

                    // Details stay invoice-level so the invoice count always
                    // reconciles with the summary. Line items are folded into
                    // the invoice detail text instead of becoming extra rows.
                    totalCount = await invoices.CountAsync(token);

                    var invoicePage = await invoices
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
                            BranchCode = item.Branch.Code,
                            BranchName = item.Branch.Name,
                            item.CustomerNameSnapshot,
                            item.CustomerMobileSnapshot,
                            item.GuestName,
                            item.GuestMobileNormalized,
                            CustomerRecordMobile = item.Customer != null ? item.Customer.MobileNormalized : null,
                            item.GrandTotalAmount,
                            item.RefundedAmount
                        })
                        .ToArrayAsync(token);

                    var invoiceIds = invoicePage
                        .Select(item => item.Id)
                        .ToArray();

                    var detailLines = await _dbContext.InvoiceLines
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
                            item.LineType,
                            item.Quantity
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetAssignedEmployeeNamesByLineAsync(
                            detailLines.Select(item => item.Id).ToArray(),
                            token);

                    var detailByInvoice = detailLines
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

                                    var bilingualName = string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                        ? itemName : itemName + Environment.NewLine + line.ItemNameArabicSnapshot;
                                    return $"{bilingualName} x {line.Quantity:0.###}";
                                })));

                    var invoiceItems = detailLines
                        .GroupBy(line => line.InvoiceId)
                        .ToDictionary(group => group.Key, group => new
                        {
                            // One compact bilingual line per sold item, without
                            // mixing any staff or branch text into item names.
                            Items = string.Join(Environment.NewLine,
                                group.Where(line => line.LineType != InvoiceLineTypes.Product)
                                    .Select(line =>
                                    {
                                        var english = string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                            ? line.ItemCodeSnapshot : line.ItemNameEnglishSnapshot;
                                        return english + " × " + line.Quantity.ToString("0.###") +
                                            (string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                                ? string.Empty : " / " + line.ItemNameArabicSnapshot);
                                    })),
                            Products = string.Join(Environment.NewLine,
                                group.Where(line => line.LineType == InvoiceLineTypes.Product)
                                    .Select(line =>
                                    {
                                        var english = string.IsNullOrWhiteSpace(line.ItemNameEnglishSnapshot)
                                            ? line.ItemCodeSnapshot : line.ItemNameEnglishSnapshot;
                                        return english + " × " + line.Quantity.ToString("0.###") +
                                            (string.IsNullOrWhiteSpace(line.ItemNameArabicSnapshot)
                                                ? string.Empty : " / " + line.ItemNameArabicSnapshot);
                                    })),
                            Staff = string.Join(", ", group.Select(line =>
                                employeeNamesByLine.TryGetValue(line.Id, out var names)
                                    ? names : string.Empty)
                                .Where(name => !string.IsNullOrWhiteSpace(name))
                                .Distinct()),
                            Quantity = group.Sum(line => line.Quantity)
                        });

                    rows = invoicePage
                        .Select(item =>
                        {
                            var invoiceNumber =
                                item.InvoiceNumber ?? item.Id.ToString();

                            var customerName =
                                item.CustomerNameSnapshot
                                ?? item.GuestName
                                ?? "Walk-in Customer";

                            var mobile =
                                ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized, item.CustomerRecordMobile);

                            var itemDetails =
                                detailByInvoice.TryGetValue(
                                    item.Id,
                                    out var details)
                                    ? details
                                    : "No invoice lines";

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                invoiceNumber,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {customerName}" +
                                (string.IsNullOrWhiteSpace(mobile)
                                    ? string.Empty
                                    : $" · {mobile}") +
                                $" · Items: {itemDetails}",
                                1,
                                item.GrandTotalAmount - item.RefundedAmount,
                                item.RefundedAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    invoiceNumber, customerName, mobile,
                                    invoiceItems.TryGetValue(item.Id, out var lineInfo) ? lineInfo.Items : "",
                                    invoiceItems.TryGetValue(item.Id, out var staffInfo) ? staffInfo.Staff : "",
                                    invoiceItems.TryGetValue(item.Id, out var quantityInfo)
                                        ? quantityInfo.Quantity.ToString("0.###") : "")
                                {
                                    Branch = item.BranchCode + " - " + item.BranchName,
                                    Product = invoiceItems.TryGetValue(item.Id, out var productInfo)
                                        ? productInfo.Products : ""
                                }
                            };
                        })
                        .ToArray();

                    break;
                }


            case "service-performance":
            case "service-wise-quantity":
            case "service-wise-revenue":
            case "service-wise-discount":
            case "service-wise-tax":
                {
                    var serviceLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!serviceFilterId.HasValue || item.ServiceId == serviceFilterId.Value) && (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(emp => emp.InvoiceLineId == item.Id && emp.IsPrimary && emp.EmployeeId == employeeFilterId.Value)));

                    totalCount = await serviceLines.CountAsync(token);

                    var servicePage = await serviceLines
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            item.ItemNameArabicSnapshot,
                            item.Quantity,
                            item.LineAdjustmentAmount,
                            item.AllocatedInvoiceAdjustmentAmount,
                            item.TaxableBaseAmount,
                            item.LineTotalAmount,
                            item.TaxAmount,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            BranchCode = item.Invoice.Branch.Code,
                            BranchName = item.Invoice.Branch.Name,
                            item.Invoice.CustomerNameSnapshot,
                            item.Invoice.GuestName,
                            item.Invoice.CustomerMobileSnapshot,
                            item.Invoice.GuestMobileNormalized
                        })
                        .ToArrayAsync(token);

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            servicePage.Select(item => item.Id).ToArray(),
                            token);

                    rows = servicePage
                        .Select(item =>
                        {
                            var customerName = item.CustomerNameSnapshot ?? item.GuestName ?? "Walk-in Customer";
                            var employeeName =
                                employeeNamesByLine.TryGetValue(
                                    item.Id,
                                    out var names)
                                    ? names
                                    : "Not assigned";

                            var value = reportKey switch
                            {
                                "service-wise-quantity" => item.Quantity,
                                "service-wise-discount" =>
                                    item.LineAdjustmentAmount +
                                    item.AllocatedInvoiceAdjustmentAmount,
                                "service-wise-tax" => item.TaxAmount,
                                _ => item.LineTotalAmount
                            };

                            var secondaryValue = reportKey switch
                            {
                                "service-wise-quantity" => item.LineTotalAmount,
                                "service-wise-discount" => item.LineTotalAmount,
                                "service-wise-tax" => item.TaxableBaseAmount,
                                _ => item.TaxAmount
                            };

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                FormatLocalizedReportName(
                                    item.ItemNameEnglishSnapshot,
                                    item.ItemNameArabicSnapshot),
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · Employee: {employeeName} · {customerName} · Qty {item.Quantity:0.###}",
                                1,
                                value,
                                secondaryValue)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? string.Empty, customerName,
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    FormatLocalizedReportName(
                                    item.ItemNameEnglishSnapshot,
                                    item.ItemNameArabicSnapshot),
                                    employeeName, item.Quantity.ToString("0.###"))
                                {
                                    Branch = item.BranchCode + " - " + item.BranchName
                                }
                            };
                        })
                        .ToArray();

                    break;
                }

            case "employee-sales":
                {
                    var staffServiceLines = _dbContext.InvoiceLineEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.IsPrimary &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.InvoiceLine.Invoice.BranchId == branch.BranchId &&
                            item.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                            item.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                            item.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                            item.InvoiceLine.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!employeeFilterId.HasValue || item.EmployeeId == employeeFilterId.Value) && (!serviceFilterId.HasValue || item.InvoiceLine.ServiceId == serviceFilterId.Value));

                    totalCount = await staffServiceLines.CountAsync(token);

                    var staffPage = await staffServiceLines
                        .OrderBy(item => item.InvoiceLine.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.EmployeeNameEnglishSnapshot)
                        .ThenBy(item => item.InvoiceLine.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.EmployeeCodeSnapshot,
                            item.EmployeeNameEnglishSnapshot,
                            item.EmployeeNameArabicSnapshot,
                            item.InvoiceLine.ItemNameEnglishSnapshot,
                            item.InvoiceLine.ItemNameArabicSnapshot,
                            item.InvoiceLine.ItemCodeSnapshot,
                            item.InvoiceLine.Quantity,
                            item.InvoiceLine.LineTotalAmount,
                            item.InvoiceLine.TaxAmount,
                            item.InvoiceLine.LineAdjustmentAmount,
                            item.InvoiceLine.AllocatedInvoiceAdjustmentAmount,
                            item.InvoiceLine.Invoice.InvoiceNumber,
                            item.InvoiceLine.Invoice.LocalBusinessDate,
                            BranchCode = item.InvoiceLine.Invoice.Branch.Code,
                            BranchName = item.InvoiceLine.Invoice.Branch.Name,
                            item.InvoiceLine.Invoice.CustomerNameSnapshot,
                            item.InvoiceLine.Invoice.GuestName,
                            item.InvoiceLine.Invoice.CustomerMobileSnapshot,
                            item.InvoiceLine.Invoice.GuestMobileNormalized
                        })
                        .ToArrayAsync(token);

                    rows = staffPage
                        .Select(item =>
                        {
                            var customerName =
                                item.CustomerNameSnapshot ??
                                item.GuestName ??
                                "Walk-in Customer";
                            var serviceName = FormatLocalizedReportName(
                                string.IsNullOrWhiteSpace(item.ItemNameEnglishSnapshot)
                                    ? item.ItemCodeSnapshot
                                    : item.ItemNameEnglishSnapshot,
                                item.ItemNameArabicSnapshot);

                                return new TabularReportRowResult(
                                    item.Id.ToString(),
                                FormatLocalizedReportName(
                                    item.EmployeeNameEnglishSnapshot,
                                    item.EmployeeNameArabicSnapshot),
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · {serviceName} · Invoice {item.InvoiceNumber} · {customerName} · Service Qty {item.Quantity:0.###}",
                                1,
                                item.LineTotalAmount,
                                item.LineAdjustmentAmount + item.AllocatedInvoiceAdjustmentAmount)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? string.Empty, customerName,
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    serviceName,
                                    FormatLocalizedReportName(
                                    item.EmployeeNameEnglishSnapshot,
                                    item.EmployeeNameArabicSnapshot),
                                    item.Quantity.ToString("0.###"))
                                {
                                    Branch = item.BranchCode + " - " + item.BranchName
                                }
                            };
                        })
                        .ToArray();

                    break;
                }

            case "product-performance":
            case "top-selling-products-report":
            case "slow-moving-products":
                {
                    var productLines = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Product &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!productFilterId.HasValue || item.ProductId == productFilterId.Value));

                    totalCount = await productLines.CountAsync(token);

                    if (totalCount > 0)
                    {
                        var productPage = await productLines
                            .OrderBy(item => item.Invoice.LocalBusinessDate)
                            .ThenBy(item => item.Invoice.InvoiceNumber)
                            .ThenBy(item => item.Id)
                            .Skip(skip)
                            .Take(pageSize)
                            .Select(item => new
                            {
                                item.Id,
                                item.ItemCodeSnapshot,
                                item.ItemNameEnglishSnapshot,
                                item.ItemNameArabicSnapshot,
                                item.Quantity,
                                item.LineTotalAmount,
                                item.ProductTotalCostSnapshot,
                                item.Invoice.InvoiceNumber,
                                item.Invoice.LocalBusinessDate,
                                BranchCode = item.Invoice.Branch.Code,
                                BranchName = item.Invoice.Branch.Name,
                                item.Invoice.CustomerNameSnapshot,
                                item.Invoice.GuestName
                            })
                            .ToArrayAsync(token);

                        var employeeNamesByLine =
                            await GetPrimaryEmployeeNamesByLineAsync(
                                productPage.Select(item => item.Id).ToArray(),
                                token);

                        rows = productPage
                            .Select(item =>
                            {
                                var customerName =
                                    item.CustomerNameSnapshot ??
                                    item.GuestName ??
                                    "Walk-in Customer";
                                var employeeText =
                                    employeeNamesByLine.TryGetValue(
                                        item.Id,
                                        out var employeeNames)
                                        ? $" · Employee: {employeeNames}"
                                        : string.Empty;

                                return new TabularReportRowResult(
                                    item.Id.ToString(),
                                    string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                                        ? item.ItemNameEnglishSnapshot
                                        : item.ItemNameEnglishSnapshot + Environment.NewLine + item.ItemNameArabicSnapshot,
                                    $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · {item.ItemCodeSnapshot} · {customerName}{employeeText} · Qty {item.Quantity:0.###}",
                                    1,
                                    item.LineTotalAmount,
                                    item.ProductTotalCostSnapshot ?? 0m)
                                {
                                    Sales = new(
                                        item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                        item.InvoiceNumber ?? string.Empty, customerName, string.Empty,
                                        string.IsNullOrWhiteSpace(item.ItemNameArabicSnapshot)
                                            ? item.ItemNameEnglishSnapshot
                                            : item.ItemNameEnglishSnapshot + Environment.NewLine + item.ItemNameArabicSnapshot,
                                        employeeNamesByLine.TryGetValue(item.Id, out var staff)
                                            ? staff : string.Empty,
                                        item.Quantity.ToString("0.###"))
                                    {
                                        Branch = item.BranchCode + " - " + item.BranchName
                                    }
                                };
                            })
                            .ToArray();
                    }
                    else if (
                        reportKey == "top-selling-products-report" ||
                        reportKey == "slow-moving-products")
                    {
                        var branchProducts = await _dbContext.BranchProductSettings
                            .AsNoTracking()
                            .Where(item =>
                                item.SalonId == branch.SalonId &&
                                item.BranchId == branch.BranchId &&
                                item.IsActive &&
                                item.DeletedAtUtc == null &&
                                item.Product.IsActive &&
                                item.Product.DeletedAtUtc == null)
                            .Select(item => new
                            {
                                item.ProductId,
                                item.Product.Code,
                                item.Product.NameEnglish,
                                item.Product.CostPrice
                            })
                            .OrderBy(item => item.NameEnglish)
                            .ToArrayAsync(token);

                        if (branchProducts.Length == 0)
                        {
                            branchProducts = await _dbContext.Products
                                .AsNoTracking()
                                .Where(item =>
                                    item.SalonId == branch.SalonId &&
                                    item.IsActive &&
                                    item.DeletedAtUtc == null)
                                .Select(item => new
                                {
                                    ProductId = item.Id,
                                    item.Code,
                                    item.NameEnglish,
                                    item.CostPrice
                                })
                                .OrderBy(item => item.NameEnglish)
                                .ToArrayAsync(token);
                        }

                        totalCount = branchProducts.Length;

                        rows = branchProducts
                            .Skip(skip)
                            .Take(pageSize)
                            .Select(item => new TabularReportRowResult(
                                item.ProductId.ToString(),
                                item.NameEnglish,
                                item.Code + " · No sale transaction in selected period",
                                0,
                                0m,
                                item.CostPrice))
                            .ToArray();
                    }
                    else
                    {
                        rows = [];
                    }

                    break;
                }

            case "discount-performance":
                {
                    var discountQuery = _dbContext.InvoiceAdjustments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to &&
                            item.CalculatedAmount > 0m).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)));

                    totalCount = await discountQuery.CountAsync(token);

                    var discountPage = await discountQuery
                        .OrderBy(item => item.Invoice.LocalBusinessDate)
                        .ThenBy(item => item.Invoice.InvoiceNumber)
                        .ThenBy(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.InvoiceLineId,
                            item.AdjustmentType,
                            item.Scope,
                            item.RequestedValue,
                            item.CalculatedAmount,
                            item.Reason,
                            item.Invoice.InvoiceNumber,
                            item.Invoice.LocalBusinessDate,
                            item.Invoice.CustomerNameSnapshot,
                            item.Invoice.GuestName,
                            item.Invoice.CustomerMobileSnapshot,
                            item.Invoice.GuestMobileNormalized
                        })
                        .ToArrayAsync(token);

                    var discountLineIds = discountPage
                        .Where(item => item.InvoiceLineId.HasValue)
                        .Select(item => item.InvoiceLineId!.Value)
                        .Distinct()
                        .ToArray();

                    var employeeNamesByLine =
                        await GetPrimaryEmployeeNamesByLineAsync(
                            discountLineIds,
                            token);

                    rows = discountPage
                        .Select(item =>
                        {
                            var employeeText =
                                item.InvoiceLineId.HasValue &&
                                employeeNamesByLine.TryGetValue(
                                    item.InvoiceLineId.Value,
                                    out var employeeNames)
                                    ? $" · Employee: {employeeNames}"
                                    : string.Empty;

                            return new TabularReportRowResult(
                                item.Id.ToString(),
                                item.AdjustmentType,
                                $"{item.LocalBusinessDate:dd/MM/yyyy} · Invoice {item.InvoiceNumber} · {item.Scope}{employeeText}" +
                                (string.IsNullOrWhiteSpace(item.Reason)
                                    ? string.Empty
                                    : $" · {item.Reason}"),
                                1,
                                item.CalculatedAmount,
                                item.RequestedValue)
                            {
                                Sales = new(
                                    item.LocalBusinessDate.ToString("dd/MM/yyyy"),
                                    item.InvoiceNumber ?? "", item.CustomerNameSnapshot
                                        ?? item.GuestName ?? "Walk-in Customer",
                                    ReportCustomerMobile(item.CustomerMobileSnapshot, item.GuestMobileNormalized),
                                    item.AdjustmentType, employeeText.Replace(" · Employee: ", ""),
                                    "1")
                                {
                                    Category = item.Scope,
                                    Reason = item.Reason ?? "",
                                    Reference = item.RequestedValue.ToString("0.###")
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
