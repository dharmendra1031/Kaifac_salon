using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using System.Globalization;

namespace Salon.Infrastructure.Features.Reports;

// Read-only financial views for Dashboard / Management only.
// No database migrations, new tables, or modifications to Sales report queries.
public sealed partial class ReportService
{
    private static readonly IReadOnlySet<string> ManagementKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "branch-wise-profitability", "sales-target-vs-achievement",
            "expense-summary", "management-kpi-report"
        };

    private static bool IsManagementReport(string key) => ManagementKeys.Contains(key);

    private sealed record DailySales(long BranchId, DateOnly Date,
        int Invoices, decimal Net, decimal Refunds);
    private sealed record DailyCost(long BranchId, DateOnly Date,
        int ProductLines, int MissingCosts, decimal Amount);
    private sealed record DailyCommission(long BranchId, DateOnly Date,
        int Entries, decimal Amount);
    private sealed record StaffTarget(long BranchId, long EmployeeId,
        string Code, string Name, int Target);
    private sealed record StaffSales(long BranchId, long EmployeeId,
        string Code, string Name, int Lines, decimal Quantity, decimal Amount);

    private async Task<TabularReportResult> GetManagementReportAsync(
        string reportKey, DateOnly from, DateOnly to, DateTime asOfUtc,
        int page, int pageSize, long? branchFilterId, bool details,
        CancellationToken token)
    {
        // Uses the existing role and branch authorization rules.
        var branches = await GetFilteredAuthorizedReportBranchesAsync(
            branchFilterId, token);
        var salonId = _currentUserContext.SalonId ??
            throw new UnauthorizedAccessException("An authenticated salon is required.");
        var authorizedIds = branches.Select(b => b.BranchId).ToArray();

        var salesData = await _dbContext.SalonInvoices.AsNoTracking()
            .Where(i => i.SalonId == salonId &&
                authorizedIds.Contains(i.BranchId) &&
                i.Status == InvoiceStatuses.Posted &&
                i.CreatedAtUtc <= asOfUtc &&
                i.LocalBusinessDate >= from &&
                i.LocalBusinessDate <= to)
            .GroupBy(i => new { i.BranchId, i.LocalBusinessDate })
            .Select(g => new
            {
                g.Key.BranchId, Date = g.Key.LocalBusinessDate,
                Invoices = g.Count(),
                BeforeRefunds = g.Sum(i => i.GrandTotalAmount)
            })
            .ToArrayAsync(token);

        // RefundedAmount on SalonInvoice is mutable and reflects NOW, not the
        // requested historical snapshot. Rebuild refunds from completed
        // payment events up to asOfUtc for the same invoice business date.
        var refundData = await ReportFinancialTime.SucceededAsOf(
                _dbContext.InvoicePayments.AsNoTracking(), asOfUtc)
            .Where(p => p.SalonId == salonId &&
                authorizedIds.Contains(p.BranchId) &&
                p.Direction == InvoicePaymentDirections.Refund &&
                p.CreatedAtUtc <= asOfUtc &&
                p.Invoice.SalonId == salonId &&
                p.Invoice.Status == InvoiceStatuses.Posted &&
                p.Invoice.CreatedAtUtc <= asOfUtc &&
                p.Invoice.LocalBusinessDate >= from &&
                p.Invoice.LocalBusinessDate <= to)
            .GroupBy(p => new { p.Invoice.BranchId, p.Invoice.LocalBusinessDate })
            .Select(g => new
            {
                g.Key.BranchId, Date = g.Key.LocalBusinessDate,
                Refunded = g.Sum(p => p.Amount)
            })
            .ToArrayAsync(token);
        var refundsByDay = refundData.ToDictionary(
            r => (r.BranchId, r.Date), r => r.Refunded);
        var sales = salesData.Select(x =>
        {
            var refunds = refundsByDay.GetValueOrDefault((x.BranchId, x.Date));
            return new DailySales(x.BranchId, x.Date, x.Invoices,
                x.BeforeRefunds - refunds, refunds);
        }).ToArray();

        DailyCost[] costs = [];
        DailyCommission[] commissions = [];
        if (reportKey is "branch-wise-profitability" or "expense-summary"
            or "management-kpi-report")
        {
            var productData = await _dbContext.InvoiceLines.AsNoTracking()
                .Where(i => i.SalonId == salonId &&
                    authorizedIds.Contains(i.Invoice.BranchId) &&
                    i.Invoice.Status == InvoiceStatuses.Posted &&
                    i.Invoice.CreatedAtUtc <= asOfUtc &&
                    i.CreatedAtUtc <= asOfUtc &&
                    i.LineType == InvoiceLineTypes.Product &&
                    i.Invoice.LocalBusinessDate >= from &&
                    i.Invoice.LocalBusinessDate <= to)
                .GroupBy(i => new
                {
                    i.Invoice.BranchId, i.Invoice.LocalBusinessDate
                })
                .Select(g => new
                {
                    g.Key.BranchId, Date = g.Key.LocalBusinessDate,
                    ProductLines = g.Count(),
                    MissingCosts = g.Count(i => i.ProductTotalCostSnapshot == null),
                    Amount = g.Sum(i => i.ProductTotalCostSnapshot ?? 0m)
                })
                .ToArrayAsync(token);
            costs = productData.Select(x => new DailyCost(x.BranchId,
                x.Date, x.ProductLines, x.MissingCosts, x.Amount)).ToArray();

            var commissionData = await _dbContext.EmployeeCommissions.AsNoTracking()
                .Where(c => c.SalonId == salonId &&
                    authorizedIds.Contains(c.BranchId) &&
                    (c.Status == EmployeeCommissionStatuses.Earned ||
                        (reportKey == "branch-wise-profitability" &&
                         c.Status == EmployeeCommissionStatuses.Reversed)) &&
                    c.CreatedAtUtc <= asOfUtc &&
                    c.LocalBusinessDate >= from &&
                    c.LocalBusinessDate <= to)
                .GroupBy(c => new { c.BranchId, c.LocalBusinessDate })
                .Select(g => new
                {
                    g.Key.BranchId, Date = g.Key.LocalBusinessDate,
                    Entries = g.Count(), Amount = g.Sum(c => c.CommissionAmount)
                })
                .ToArrayAsync(token);
            commissions = commissionData.Select(x => new DailyCommission(
                x.BranchId, x.Date, x.Entries, x.Amount)).ToArray();
        }

        StaffTarget[] targets = [];
        StaffSales[] staffSales = [];
        if (reportKey == "sales-target-vs-achievement")
        {
            // The existing Employee.Target field is a snapshot target and has no
            // period or branch date range. Never pro-rate it or fabricate periods.
            var staffData = await _dbContext.EmployeeBranchAssignments.AsNoTracking()
                .Where(a => a.SalonId == salonId &&
                    authorizedIds.Contains(a.BranchId) &&
                    a.IsActive && a.DeletedAtUtc == null &&
                    a.CreatedAtUtc <= asOfUtc &&
                    a.Employee.IsActive && a.Employee.DeletedAtUtc == null)
                .Select(a => new
                {
                    a.BranchId, a.EmployeeId, a.Employee.Code,
                    Name = a.Employee.NameEnglish, a.Employee.Target
                })
                .ToArrayAsync(token);
            targets = staffData.Select(x => new StaffTarget(x.BranchId,
                x.EmployeeId, x.Code, x.Name, x.Target)).ToArray();

            var achievements = await _dbContext.InvoiceLineEmployees.AsNoTracking()
                .Where(a => a.SalonId == salonId &&
                    authorizedIds.Contains(a.InvoiceLine.Invoice.BranchId) &&
                    a.IsPrimary &&
                    a.InvoiceLine.LineType == InvoiceLineTypes.Service &&
                    a.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
                    a.CreatedAtUtc <= asOfUtc &&
                    a.InvoiceLine.CreatedAtUtc <= asOfUtc &&
                    a.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
                    a.InvoiceLine.Invoice.LocalBusinessDate >= from &&
                    a.InvoiceLine.Invoice.LocalBusinessDate <= to)
                .GroupBy(a => new
                {
                    a.InvoiceLine.Invoice.BranchId, a.EmployeeId
                })
                .Select(g => new
                {
                    g.Key.BranchId, g.Key.EmployeeId,
                    Code = g.Max(a => a.EmployeeCodeSnapshot),
                    Name = g.Max(a => a.EmployeeNameEnglishSnapshot),
                    Lines = g.Count(),
                    Quantity = g.Sum(a => a.InvoiceLine.Quantity),
                    Amount = g.Sum(a => a.InvoiceLine.LineTotalAmount)
                })
                .ToArrayAsync(token);
            staffSales = achievements.Select(x => new StaffSales(
                x.BranchId, x.EmployeeId, x.Code, x.Name,
                x.Lines, x.Quantity, x.Amount)).ToArray();
        }

        var rows = new List<TabularReportRowResult>();
        foreach (var branch in branches)
        {
            var code = branch.Code + " - " + branch.Name;
            var branchSales = sales.Where(x => x.BranchId == branch.BranchId).ToArray();
            var branchCosts = costs.Where(x => x.BranchId == branch.BranchId).ToArray();
            var branchCommissions = commissions.Where(x => x.BranchId == branch.BranchId).ToArray();
            var net = branchSales.Sum(x => x.Net);
            var refunds = branchSales.Sum(x => x.Refunds);
            var count = branchSales.Sum(x => x.Invoices);
            var productCost = branchCosts.Sum(x => x.Amount);
            var missingProductCosts = branchCosts.Sum(x => x.MissingCosts);
            var earnedCommission = branchCommissions.Sum(x => x.Amount);
            var contribution = net - productCost - earnedCommission;

            string Key(DateOnly date, string category) =>
                branch.BranchId.ToString(CultureInfo.InvariantCulture) + ":" +
                date.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ":" + category;
            string Date(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            string Money(decimal x) => x.ToString("N" +
                Math.Clamp(branch.CurrencyDigits, 0, 4), CultureInfo.InvariantCulture);
            var incomplete = missingProductCosts > 0
                ? $" | Missing product cost on {missingProductCosts} lines" : "";

            if (reportKey == "branch-wise-profitability")
            {
                // Calculated profit uses recorded product cost, net commission and
                // recorded expenses. No operating-expense ledger is currently
                // connected to this report, so that input is 0 until integrated.
                // Missing product cost is unknown, not a recorded zero.
                var english = details
                    ? new[] { "Date", "Branch Code", "Branch Name", "Invoice Count",
                        "Net Sales", "Product Cost", "Commission",
                        "Other Expenses", "Net Profit", "Profit %" }
                    : new[] { "Branch Code", "Branch Name", "Invoice Count",
                        "Net Sales", "Product Cost", "Commission",
                        "Other Expenses", "Net Profit", "Profit %" };
                var arabic = details
                    ? new[] { "التاريخ", "رمز الفرع", "اسم الفرع", "عدد الفواتير",
                        "صافي المبيعات", "تكلفة المنتجات", "العمولة",
                        "مصاريف أخرى", "صافي الربح", "نسبة الربح" }
                    : new[] { "رمز الفرع", "اسم الفرع", "عدد الفواتير",
                        "صافي المبيعات", "تكلفة المنتجات", "العمولة",
                        "مصاريف أخرى", "صافي الربح", "نسبة الربح" };

                void AddProfitRow(string rowKey, string dateText, int invoices,
                    decimal salesAmount, decimal cogs, decimal commission,
                    decimal otherExpenses, int missingCosts)
                {
                    decimal? profit = missingCosts == 0
                        ? ReportProfitMath.Profit(salesAmount, cogs, commission, otherExpenses)
                        : null;
                    decimal? margin = profit.HasValue
                        ? ReportProfitMath.MarginPercent(profit.Value, salesAmount)
                        : null;
                    // Always display the actual branch master value from the
                    // database. Never fabricate or hardcode an English name.
                    var cells = new List<string>();
                    if (details) cells.Add(dateText);
                    cells.AddRange([branch.Code, branch.Name,
                        invoices.ToString(CultureInfo.InvariantCulture),
                        Money(salesAmount), missingCosts > 0 ? "N/A" : Money(cogs),
                        Money(commission), Money(otherExpenses),
                        profit.HasValue ? Money(profit.Value) : "N/A",
                        margin.HasValue
                            ? margin.Value.ToString("0.##", CultureInfo.InvariantCulture) + "%"
                            : "N/A"]);
                    var totals = new List<decimal?>();
                    if (details) totals.Add(null);
                    totals.AddRange([null, null, invoices, salesAmount,
                        missingCosts > 0 ? null : cogs,
                        commission, otherExpenses, profit, margin]);
                    var note = "Calculated from recorded values; operating expenses not yet linked (0 assumed).";
                    if (missingCosts > 0)
                        note += $" Missing product cost on {missingCosts} line(s); profit unavailable.";
                    rows.Add(new TabularReportRowResult(rowKey, branch.Name,
                        note, invoices, salesAmount, profit ?? 0m)
                    {
                        Dashboard = new DashboardRowColumns(english, arabic,
                            cells.ToArray(), totals.ToArray())
                    });
                }

                if (!details)
                    AddProfitRow(branch.BranchId.ToString(CultureInfo.InvariantCulture), "",
                        count, net, productCost, earnedCommission,
                        0m, missingProductCosts);
                else
                {
                    var profitDates = branchSales.Select(x => x.Date)
                        .Concat(branchCosts.Select(x => x.Date))
                        .Concat(branchCommissions.Select(x => x.Date))
                        .Distinct().OrderBy(x => x).ToArray();
                    foreach (var profitDate in profitDates)
                    {
                        var profitSale = branchSales.FirstOrDefault(x => x.Date == profitDate);
                        var profitCost = branchCosts.FirstOrDefault(x => x.Date == profitDate);
                        var profitCommission = branchCommissions.FirstOrDefault(x => x.Date == profitDate);
                        // Date first for a correct all-branches chronological detail report.
                        var rowKey = profitDate.ToString("yyyyMMdd",
                            CultureInfo.InvariantCulture) + ":" +
                            branch.BranchId.ToString(CultureInfo.InvariantCulture) + ":profit";
                        AddProfitRow(rowKey, Date(profitDate),
                            profitSale?.Invoices ?? 0, profitSale?.Net ?? 0m,
                            profitCost?.Amount ?? 0m, profitCommission?.Amount ?? 0m,
                            0m, profitCost?.MissingCosts ?? 0);
                    }
                }
                continue;
            }

            if (reportKey == "sales-target-vs-achievement")
            {
                // Employee.Target has no period, currency or unit in the current
                // schema. Report it as a configured value, not a comparable KWD
                // sales goal. Do not invent achievement percentages.
                // Historical primary-staff sales must remain visible even when
                // an employee is no longer active in this branch.
                var configured = targets.Where(x => x.BranchId == branch.BranchId)
                    .GroupBy(x => x.EmployeeId)
                    .Select(g => g.First())
                    .ToArray();
                var salesStaff = staffSales.Where(x => x.BranchId == branch.BranchId)
                    .ToArray();
                var configuredById = configured.ToDictionary(x => x.EmployeeId);
                var salesById = salesStaff.ToDictionary(x => x.EmployeeId);
                var staffIds = configuredById.Keys.Concat(salesById.Keys)
                    .Distinct().ToArray();

                var headings = details
                    ? new[] { "Branch Code", "Branch Name", "Staff Code", "Staff Name",
                        "Service Qty", "Service Sales", "Staff Target", "Target Status" }
                    : new[] { "Branch Code", "Branch Name", "Staff Count",
                        "Service Qty", "Service Sales", "Staff Target", "Target Status" };
                var headingsArabic = details
                    ? new[] { "رمز الفرع", "اسم الفرع", "رمز الموظف", "اسم الموظف",
                        "كمية الخدمات", "مبيعات الخدمات", "هدف الموظف", "حالة الهدف" }
                    : new[] { "رمز الفرع", "اسم الفرع", "عدد الموظفين",
                        "كمية الخدمات", "مبيعات الخدمات", "أهداف الموظفين", "حالة الأهداف" };

                string Qty(decimal value) =>
                    value.ToString("0.###", CultureInfo.InvariantCulture);
                string TargetStatus(int value) =>
                    value <= 0 ? "Not set" : "Period/unit not specified";

                if (!details)
                {
                    var qty = salesStaff.Sum(x => x.Quantity);
                    var revenue = salesStaff.Sum(x => x.Amount);
                    var targetSum = configured.Sum(x => (decimal)x.Target);
                    var configuredCount = configured.Count(x => x.Target > 0);
                    var status = configuredCount == 0 ? "Not set" :
                        configuredCount < staffIds.Length ? "Partially set" :
                        "Period/unit not specified";
                    var cells = new[] { branch.Code, branch.Name,
                        staffIds.Length.ToString(CultureInfo.InvariantCulture),
                        Qty(qty), Money(revenue),
                        configuredCount == 0 ? "Not set" : Qty(targetSum), status };
                    decimal?[] totals = [null, null, staffIds.Length, qty,
                        revenue, targetSum, null];
                    rows.Add(new TabularReportRowResult(branch.BranchId.ToString(),
                        branch.Name,
                        "Service sales from posted invoices (primary staff); targets have no defined period or unit.",
                        staffIds.Length, revenue, targetSum)
                    {
                        Dashboard = new DashboardRowColumns(headings, headingsArabic, cells, totals)
                    });
                }
                else
                {
                    foreach (var employeeId in staffIds.OrderBy(id =>
                        configuredById.TryGetValue(id, out var c) ? c.Name :
                        salesById[id].Name))
                    {
                        configuredById.TryGetValue(employeeId, out var employee);
                        salesById.TryGetValue(employeeId, out var actual);
                        var qty = actual?.Quantity ?? 0m;
                        var revenue = actual?.Amount ?? 0m;
                        var target = employee?.Target ?? 0;
                        var cells = new[] { branch.Code, branch.Name,
                            employee?.Code ?? actual?.Code ?? "",
                            employee?.Name ?? actual?.Name ?? "",
                            Qty(qty), Money(revenue),
                            target > 0 ? target.ToString(CultureInfo.InvariantCulture) : "Not set",
                            TargetStatus(target) };
                        decimal?[] totals = [null, null, null, null, qty,
                            revenue, target, null];
                        rows.Add(new TabularReportRowResult(
                            branch.BranchId + ":" + employeeId,
                            employee?.Name ?? actual?.Name ?? "",
                            "Primary staff service sales; target period/unit is not configured.",
                            actual?.Lines ?? 0, revenue, target)
                        {
                            Dashboard = new DashboardRowColumns(headings, headingsArabic,
                                cells, totals)
                        });
                    }
                }
                continue;
            }

            if (reportKey == "expense-summary")
            {
                if (!details)
                {
                    rows.Add(new TabularReportRowResult(branch.BranchId + ":cogs", code,
                        "Recorded direct cost: product COGS; not full operating expenses" + incomplete,
                        branchCosts.Sum(x => x.ProductLines), productCost, 0));
                    rows.Add(new TabularReportRowResult(branch.BranchId + ":commission", code,
                        "Recorded direct cost: earned staff commissions; excludes payroll/overheads",
                        branchCommissions.Sum(x => x.Entries), earnedCommission, 0));
                }
                else
                {
                    foreach (var day in branchCosts)
                        rows.Add(new TabularReportRowResult(Key(day.Date, "cogs"),
                            "Product COGS", Date(day.Date) + " | " + code +
                            (day.MissingCosts > 0 ? " | Missing cost snapshots" : ""),
                            day.ProductLines, day.Amount, 0));
                    foreach (var day in branchCommissions)
                        rows.Add(new TabularReportRowResult(Key(day.Date, "commission"),
                            "Earned commissions", Date(day.Date) + " | " + code,
                            day.Entries, day.Amount, 0));
                }
                continue;
            }

            if (!details)
            {
                var info = $"Average invoice {Money(count == 0 ? 0 : net / count)} | " +
                    $"Product COGS {Money(productCost)} | Earned commissions {Money(earnedCommission)} | " +
                    "Known-cost contribution " + Money(contribution) + incomplete;
                rows.Add(new TabularReportRowResult(branch.BranchId.ToString(),
                    code, info, count, net, refunds));
                continue;
            }

            var days = branchSales.Select(x => x.Date)
                .Concat(branchCosts.Select(x => x.Date))
                .Concat(branchCommissions.Select(x => x.Date))
                .Distinct().OrderBy(x => x).ToArray();
            foreach (var day in days)
            {
                var sale = branchSales.FirstOrDefault(x => x.Date == day);
                var cost = branchCosts.FirstOrDefault(x => x.Date == day);
                var commission = branchCommissions.FirstOrDefault(x => x.Date == day);
                var revenue = sale?.Net ?? 0m;
                var costAmount = cost?.Amount ?? 0m;
                var commissionAmount = commission?.Amount ?? 0m;
                var invoiceCount = sale?.Invoices ?? 0;
                var info = $"Refunds {Money(sale?.Refunds ?? 0)} | " +
                    $"Avg invoice {Money(invoiceCount == 0 ? 0 : revenue / invoiceCount)} | " +
                    $"Product COGS {Money(costAmount)} | Commission {Money(commissionAmount)}";
                if ((cost?.MissingCosts ?? 0) > 0)
                    info += " | Missing product cost snapshots";
                rows.Add(new TabularReportRowResult(Key(day, "daily"),
                    Date(day) + " | " + code, info, invoiceCount,
                    revenue, sale?.Refunds ?? 0m));
            }
        }

        // Explicit deterministic ordering gives stable pagination and CSV/PDF parity.
        var ordered = rows.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray();
        return new TabularReportResult(reportKey, details ? "details" : "summary",
            branchFilterId ?? 0, from, to, asOfUtc,
            branches[0].CurrencyCode, branches[0].CurrencyDigits,
            page, pageSize, ordered.Length,
            ordered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            branchFilterId is null ? "All Branches" :
                branches[0].Code + " - " + branches[0].Name);
    }
}
