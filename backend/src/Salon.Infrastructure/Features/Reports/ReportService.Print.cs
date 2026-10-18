using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    public async Task<SalesPrintReportResult> GetSalesPrintReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null)
    {
        filters ??= new ReportFilterSelection();
        ValidateRange(from, to);

        asOfUtc = asOfUtc.Kind switch
        {
            DateTimeKind.Utc => asOfUtc,
            DateTimeKind.Local => asOfUtc.ToUniversalTime(),
            _ => DateTime.SpecifyKind(asOfUtc, DateTimeKind.Utc)
        };

        if (asOfUtc > DateTime.UtcNow.AddMinutes(1))
        {
            throw new ArgumentException("Report snapshot time cannot be in the future.");
        }

        // Keep the printed dataset consistent with the All Branches screen filter.
        // Daily and branch-performance already use native authorized multi-branch queries.
        if (branchFilterId is null &&
            reportKey is not ("daily-sales" or "branch-performance"))
        {
            var branches = await GetFilteredAuthorizedReportBranchesAsync(null, token);
            var branchReports = new List<SalesPrintReportResult>(branches.Length);
            foreach (var authorizedBranch in branches)
            {
                branchReports.Add(await GetSalesPrintReportAsync(
                    reportKey, from, to, asOfUtc, token,
                    authorizedBranch.BranchId, filters));
            }

            var combined = branchReports.SelectMany(item => item.Rows).ToArray();
            if (reportKey == "sales-summary")
            {
                // Date-wise PDF: one consolidated business-date row, not an
                // unexplained duplicate date for each branch.
                combined = combined.GroupBy(item => item.Date)
                    .OrderBy(group => DateOnly.ParseExact(
                        group.Key, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture))
                    .Select(group =>
                    {
                        var first = group.First();
                        return first with
                        {
                            BranchCode = string.Empty,
                            BranchName = "All Branches",
                            InvoiceCount = group.Sum(item => item.InvoiceCount),
                            GrossSales = group.Sum(item => item.GrossSales),
                            Discounts = group.Sum(item => item.Discounts),
                            Tax = group.Sum(item => item.Tax),
                            Refunds = group.Sum(item => item.Refunds),
                            NetSales = group.Sum(item => item.NetSales)
                        };
                    }).ToArray();
            }
            else
            {
                // An ungrouped PDF row must identify its originating branch.
                combined = combined.Select(item => item with
                {
                    ItemName = string.IsNullOrWhiteSpace(item.ItemName)
                        ? item.ItemName
                        : item.BranchCode + " · " + item.ItemName,
                    // Invoice numbers already carry their branch code. Keep
                    // Customer Name limited to the actual customer, not branch text.
                    CustomerName = reportKey == "invoice-wise-sales" ||
                        string.IsNullOrWhiteSpace(item.CustomerName)
                            ? item.CustomerName
                            : item.BranchCode + " · " + item.CustomerName
                }).ToArray();
            }

            // Multi-branch invoice summaries must follow business-date order
            // rather than restarting dates when the next branch is appended.
            if (reportKey == "invoice-wise-sales")
            {
                combined = combined
                    .OrderBy(item => DateOnly.ParseExact(
                        item.Date, "dd/MM/yyyy",
                        System.Globalization.CultureInfo.InvariantCulture))
                    .ThenBy(item => item.InvoiceNumber, StringComparer.Ordinal)
                    .ToArray();
            }

            return branchReports[0] with
            {
                Rows = combined,
                BranchDisplay = "All Branches"
            };
        }

        return reportKey switch
        {
            "daily-sales" =>
                await GetDailySalesPrintAsync(
                    from,
                    asOfUtc,
                    token,
                    branchFilterId,
                    filters),

            "sales-summary" =>
                await GetDateWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId,
                    filters),

            "invoice-wise-sales" =>
                await GetInvoiceWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId,
                    filters),

            "branch-performance" =>
                await GetBranchWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "service-performance" =>
                await GetServiceWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "staff-wise-sales" =>
                await GetStaffWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            "customer-wise-sales" =>
                await GetCustomerWiseSalesPrintAsync(
                    from,
                    to,
                    asOfUtc,
                    token,
                    branchFilterId),

            _ => throw new KeyNotFoundException(
                $"Sales report '{reportKey}' was not found.")
        };
    }

    private async Task<SalesPrintReportResult> GetDailySalesPrintAsync(
        DateOnly date,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId,
        ReportFilterSelection filters)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
        var reportBranchIds = reportBranches.Select(item => item.BranchId).ToArray();

        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);
        var hasLineSelection = filters.ServiceId.HasValue ||
            filters.EmployeeId.HasValue || filters.ProductId.HasValue;
        var selectedLines = _dbContext.InvoiceLines.AsNoTracking()
            .Where(line =>
                (!filters.ServiceId.HasValue || line.ServiceId == filters.ServiceId.Value) &&
                (!filters.ProductId.HasValue || line.ProductId == filters.ProductId.Value) &&
                (!filters.EmployeeId.HasValue || _dbContext.InvoiceLineEmployees.Any(employee =>
                    employee.InvoiceLineId == line.Id &&
                    employee.EmployeeId == filters.EmployeeId.Value)));

        // Daily Sales Summary is invoice-wise: one row for each posted invoice.
        // Use the original cashier snapshot; fall back to its creator for older invoices.
        var invoices = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                reportBranchIds.Contains(item.BranchId) &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate == date &&
                matchingSalesInvoiceIds.Contains(item.Id) &&
                (!hasLineSelection || selectedLines.Any(line => line.InvoiceId == item.Id)))
            .OrderBy(item => item.LocalBusinessDate)
            .ThenBy(item => item.InvoiceNumber)
            .ThenBy(item => item.Id)
            .Select(item => new
            {
                item.Id,
                item.InvoiceNumber,
                item.LocalBusinessDate,
                BranchCode = item.Branch.Code,
                BranchName = item.Branch.Name,
                item.CreatedByUserId,
                item.CashierNameSnapshot,
                item.GrandTotalAmount,
                item.GrossAmount,
                item.LineAdjustmentAmount,
                item.InvoiceAdjustmentAmount,
                item.TaxAmount,
                item.RefundedAmount
            })
            .ToArrayAsync(token);

        var missingCashierIds = invoices
            .Where(item =>
                string.IsNullOrWhiteSpace(item.CashierNameSnapshot) &&
                item.CreatedByUserId.HasValue)
            .Select(item => item.CreatedByUserId!.Value)
            .Distinct()
            .ToArray();

        var fallbackCashierNames = missingCashierIds.Length == 0
            ? new Dictionary<long, string>()
            : await _dbContext.AppUsers.AsNoTracking()
                .Where(user =>
                    user.SalonId == branch.SalonId &&
                    missingCashierIds.Contains(user.Id))
                .Select(user => new { user.Id, user.FullName })
                .ToDictionaryAsync(user => user.Id, user => user.FullName, token);

        var rows = invoices.Select(item =>
        {
            var cashier = item.CashierNameSnapshot;
            if (string.IsNullOrWhiteSpace(cashier))
            {
                cashier = item.CreatedByUserId is long userId &&
                    fallbackCashierNames.TryGetValue(userId, out var originalUserName)
                    ? originalUserName
                    : "—";
            }

            return new SalesPrintRowResult(
                item.LocalBusinessDate.ToString("yyyy-MM-dd"),
                item.InvoiceNumber ?? item.Id.ToString(),
                item.BranchCode,
                item.BranchName,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                0m,
                1,
                item.GrossAmount,
                item.LineAdjustmentAmount + item.InvoiceAdjustmentAmount,
                item.TaxAmount,
                item.RefundedAmount,
                item.GrandTotalAmount - item.RefundedAmount,
                reportBranches[0].CurrencyCode)
            {
                CashierName = cashier,
                InvoiceAmount = item.GrandTotalAmount
            };
        }).ToArray();

        return new SalesPrintReportResult(
     "daily-sales",
     "Daily Sales Report",
     date,
     date,
     reportBranches[0].CurrencyCode,
     reportBranches[0].CurrencyDigits,
     rows,
            branchFilterId is null ? "All Branches" : BuildBranchValue(branch.Code, branch.Name));
    }

    // ============================================================
    // 2. DATE-WISE SALES REPORT
    // Key: sales-summary
    // ============================================================

    private async Task<SalesPrintReportResult> GetDateWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId,
        ReportFilterSelection filters)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);
        var matchingSalesInvoiceIds = MatchingSalesInvoiceIds(filters);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to &&
                matchingSalesInvoiceIds.Contains(item.Id))
            .GroupBy(item => item.LocalBusinessDate)
            .Select(group => new
            {
                Date = group.Key,
                InvoiceCount = group.Count(),

                GrossSales = group.Sum(item =>
                    item.GrossAmount),

                Discounts = group.Sum(item =>
                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount),

                Tax = group.Sum(item =>
                    item.TaxAmount),

                Refunds = group.Sum(item =>
                    item.RefundedAmount),

                NetSales = group.Sum(item =>
                    item.GrandTotalAmount -
                    item.RefundedAmount)
            })
            .OrderBy(item => item.Date)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    item.Date.ToString("dd/MM/yyyy"),
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    string.Empty,
                    string.Empty,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "sales-summary",
            "Date-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 3. INVOICE-WISE SALES REPORT
    // Key: invoice-wise-sales
    // ============================================================

    private async Task<SalesPrintReportResult> GetInvoiceWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId,
        ReportFilterSelection filters)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to &&
                (filters.InvoiceId == null ||
                    item.Id == filters.InvoiceId.Value))
            .OrderBy(item => item.LocalBusinessDate)
            .ThenBy(item => item.InvoiceNumber)
            .Select(item => new
            {
                item.Id,
                item.InvoiceNumber,
                item.LocalBusinessDate,

                item.CustomerNameSnapshot,
                item.CustomerMobileSnapshot,

                item.GuestName,
                item.GuestMobileNormalized,

                item.GrossAmount,
                item.LineAdjustmentAmount,
                item.InvoiceAdjustmentAmount,
                item.TaxAmount,
                item.RefundedAmount,
                item.GrandTotalAmount
            })
            .ToArrayAsync(token);

        var employeeNamesByInvoice =
            await GetPrimaryEmployeeNamesByInvoiceAsync(
                data.Select(item => item.Id).ToArray(),
                token);

        var rows = data
            .Select(item =>
            {
                var customerName =
                    item.CustomerNameSnapshot
                    ?? item.GuestName
                    ?? "Walk-in Customer";

                var customerMobile =
                    item.CustomerMobileSnapshot
                    ?? item.GuestMobileNormalized
                    ?? string.Empty;

                return new SalesPrintRowResult(
                    item.LocalBusinessDate.ToString("yyyy-MM-dd"),

                    item.InvoiceNumber
                        ?? item.Id.ToString(),

                    branchInfo.Code,
                    branchInfo.Name,

                    customerName,
                    customerMobile,

                    string.Empty,
                    string.Empty,

                    0m,
                    1,

                    item.GrossAmount,

                    item.LineAdjustmentAmount +
                    item.InvoiceAdjustmentAmount,

                    item.TaxAmount,
                    item.RefundedAmount,

                    item.GrandTotalAmount -
                    item.RefundedAmount,

                    branch.CurrencyCode)
                {
                    StaffName = employeeNamesByInvoice.TryGetValue(item.Id, out var staffNames)
                        ? staffNames : "—"
                };
            })
            .ToArray();

        return new SalesPrintReportResult(
            "invoice-wise-sales",
            "Invoice-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 4. BRANCH-WISE SALES REPORT
    // Key: branch-performance
    // ============================================================

    private async Task<SalesPrintReportResult> GetBranchWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var currentBranch =
            await GetReportBranchAsync(branchFilterId, token);

        // Existing authorization + branch calculation ko reuse kar rahe hain.
        var report =
            await GetBranchPerformanceCoreAsync(
                from,
                to,
                asOfUtc,
                token);

        var rows = report.Rows
            .Where(item =>
                branchFilterId is null ||
                item.BranchId == branchFilterId.Value)
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    item.BranchCode,
                    item.BranchName,

                    string.Empty,
                    string.Empty,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    item.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "branch-performance",
            "Branch-wise Sales Report",
            from,
            to,
            currentBranch.CurrencyCode,
            currentBranch.CurrencyDigits,
            rows,
            branchFilterId is null
                ? "All Branches"
                : BuildBranchValue(currentBranch.Code, currentBranch.Name));
    }


    // ============================================================
    // 5. SERVICE-WISE SALES REPORT
    // Key: service-performance
    // ============================================================

    private async Task<SalesPrintReportResult> GetServiceWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch =
            await GetReportBranchAsync(branchFilterId, token);

        var branchInfo =
            await GetPrintBranchInfoAsync(
                branch,
                token);

        var employeeNames =
            await GetPrimaryEmployeeNamesByServiceAsync(
                branch,
                from,
                to,
                asOfUtc,
                token);

        var data = await _dbContext.InvoiceLines
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.CreatedAtUtc <= asOfUtc &&
                item.Invoice.CreatedAtUtc <= asOfUtc &&

                item.Invoice.BranchId ==
                    branch.BranchId &&

                item.Invoice.Status ==
                    InvoiceStatuses.Posted &&

                item.LineType ==
                    InvoiceLineTypes.Service &&

                item.Invoice.LocalBusinessDate >=
                    from &&

                item.Invoice.LocalBusinessDate <=
                    to)
            .GroupBy(item => new
            {
                item.ItemCodeSnapshot,
                item.ItemNameEnglishSnapshot
            })
            .Select(group => new
            {
                ItemCode =
                    group.Key.ItemCodeSnapshot,

                ItemName =
                    group.Key.ItemNameEnglishSnapshot,

                ItemNameArabic =
                    group.Max(item => item.ItemNameArabicSnapshot),

                Quantity =
                    group.Sum(item =>
                        item.Quantity),

                GrossSales =
                    group.Sum(item =>
                        item.GrossAmount),

                Discounts =
                    group.Sum(item =>
                        item.LineAdjustmentAmount +
                        item.AllocatedInvoiceAdjustmentAmount),

                Tax =
                    group.Sum(item =>
                        item.TaxAmount),

                NetSales =
                    group.Sum(item =>
                        item.LineTotalAmount)
            })
            .OrderByDescending(item =>
                item.NetSales)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    string.Empty,
                    string.Empty,

                    item.ItemCode,
                    FormatLocalizedReportName(item.ItemName, item.ItemNameArabic) +
                    (employeeNames.TryGetValue(item.ItemCode, out var names)
                        ? Environment.NewLine + "Employee / الموظف: " + names
                        : string.Empty),

                    item.Quantity,

                    0,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,

                    0m,

                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "service-performance",
            "Service-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // 6. CUSTOMER-WISE SALES REPORT
    // Key: customer-wise-sales
    // ============================================================

    private async Task<SalesPrintReportResult> GetStaffWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch = await GetReportBranchAsync(branchFilterId, token);
        var branchInfo = await GetPrintBranchInfoAsync(branch, token);

        var data = await _dbContext.InvoiceLineEmployees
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
                item.InvoiceLine.Invoice.LocalBusinessDate <= to)
            .GroupBy(item => new
            {
                item.EmployeeCodeSnapshot,
                item.EmployeeNameEnglishSnapshot
            })
            .Select(group => new
            {
                StaffCode = group.Key.EmployeeCodeSnapshot,
                StaffName = group.Key.EmployeeNameEnglishSnapshot,
                StaffNameArabic = group.Max(item => item.EmployeeNameArabicSnapshot),
                ServiceQuantity = group.Sum(item => item.InvoiceLine.Quantity),
                GrossSales = group.Sum(item => item.InvoiceLine.GrossAmount),
                Discounts = group.Sum(item =>
                    item.InvoiceLine.LineAdjustmentAmount +
                    item.InvoiceLine.AllocatedInvoiceAdjustmentAmount),
                Tax = group.Sum(item => item.InvoiceLine.TaxAmount),
                NetSales = group.Sum(item => item.InvoiceLine.LineTotalAmount)
            })
            .OrderByDescending(item => item.NetSales)
            .ThenBy(item => item.StaffName)
            .ToArrayAsync(token);

        var rows = data
            .Select(item => new SalesPrintRowResult(
                string.Empty,
                string.Empty,
                branchInfo.Code,
                branchInfo.Name,
                string.Empty,
                string.Empty,
                item.StaffCode,
                FormatLocalizedReportName(item.StaffName, item.StaffNameArabic),
                item.ServiceQuantity,
                0,
                item.GrossSales,
                item.Discounts,
                item.Tax,
                0m,
                item.NetSales,
                branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "staff-wise-sales",
            "Staff-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    private async Task<SalesPrintReportResult> GetCustomerWiseSalesPrintAsync(
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token,
        long? branchFilterId)
    {
        var branch =
            await GetReportBranchAsync(branchFilterId, token);

        var branchInfo =
            await GetPrintBranchInfoAsync(
                branch,
                token);

        var data = await _dbContext.SalonInvoices
            .AsNoTracking()
            .Where(item =>
                item.SalonId == branch.SalonId &&
                item.BranchId == branch.BranchId &&
                item.Status == InvoiceStatuses.Posted &&
                item.CreatedAtUtc <= asOfUtc &&
                item.LocalBusinessDate >= from &&
                item.LocalBusinessDate <= to)
            .GroupBy(item => new
            {
                item.CustomerId,

                Name =
                    item.CustomerNameSnapshot
                    ?? item.GuestName
                    ?? "Walk-in Customer",

                Mobile =
                    item.CustomerMobileSnapshot
                    ?? item.GuestMobileNormalized
                    ?? string.Empty
            })
            .Select(group => new
            {
                group.Key.CustomerId,
                group.Key.Name,
                group.Key.Mobile,

                InvoiceCount =
                    group.Count(),

                GrossSales =
                    group.Sum(item =>
                        item.GrossAmount),

                Discounts =
                    group.Sum(item =>
                        item.LineAdjustmentAmount +
                        item.InvoiceAdjustmentAmount),

                Tax =
                    group.Sum(item =>
                        item.TaxAmount),

                Refunds =
                    group.Sum(item =>
                        item.RefundedAmount),

                NetSales =
                    group.Sum(item =>
                        item.GrandTotalAmount -
                        item.RefundedAmount)
            })
            .OrderByDescending(item =>
                item.NetSales)
            .ToArrayAsync(token);

        var rows = data
            .Select(item =>
                new SalesPrintRowResult(
                    string.Empty,
                    string.Empty,

                    branchInfo.Code,
                    branchInfo.Name,

                    item.Name,
                    item.Mobile,

                    string.Empty,
                    string.Empty,

                    0m,
                    item.InvoiceCount,

                    item.GrossSales,
                    item.Discounts,
                    item.Tax,
                    item.Refunds,
                    item.NetSales,

                    branch.CurrencyCode))
            .ToArray();

        return new SalesPrintReportResult(
            "customer-wise-sales",
            "Customer-wise Sales Report",
            from,
            to,
            branch.CurrencyCode,
            branch.CurrencyDigits,
            rows,
            BuildBranchValue(branchInfo.Code, branchInfo.Name));
    }


    // ============================================================
    // COMMON PRINT HELPER
    // ============================================================

    // If master English/Arabic names contain identical display text,
    // show it once rather than printing duplicated lines in bilingual PDFs.
    private static string FormatLocalizedReportName(string? english, string? arabic)
    {
        var primary = english?.Trim() ?? string.Empty;
        var secondary = arabic?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(primary))
            return secondary;
        if (string.IsNullOrWhiteSpace(secondary) ||
            string.Equals(primary, secondary, StringComparison.OrdinalIgnoreCase))
            return primary;

        return primary + Environment.NewLine + secondary;
    }

    private static string BuildBranchValue(
        string? branchCode,
        string? branchName)
    {
        var code = branchCode?.Trim() ?? string.Empty;
        var name = branchName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
        {
            return name;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return code;
        }

        return $"{code} - {name}";
    }

    private async Task<PrintBranchInfo> GetPrintBranchInfoAsync(
        ReportBranch branch,
        CancellationToken token)
    {
        var branchInfo = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branch.BranchId &&
                item.SalonId == branch.SalonId)
            .Select(item => new
            {
                item.Code,
                item.Name
            })
            .SingleAsync(token);

        return new PrintBranchInfo(
            branchInfo.Code,
            branchInfo.Name);
    }

    private sealed record PrintBranchInfo(
        string Code,
        string Name);

    private sealed record AuthorizedReportBranch(
        long BranchId,
        string Code,
        string Name,
        string CurrencyCode,
        int CurrencyDigits);

    private sealed record ReportBranch(
        long BranchId,
        long SalonId,
        string CurrencyCode,
        int CurrencyDigits,
        string Code,
        string Name);
}
