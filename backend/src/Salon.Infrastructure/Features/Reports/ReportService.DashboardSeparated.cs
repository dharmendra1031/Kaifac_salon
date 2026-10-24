using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using System.Globalization;

namespace Salon.Infrastructure.Features.Reports;

// Dashboard / Management only. These report keys must not reuse or modify
// Sales Reports' summary/detail/print queries.
public sealed partial class ReportService
{
    private static readonly IReadOnlySet<string> DashboardSeparatedKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales-summary", "monthly-sales-summary",
            "branch-wise-sales-comparison", "daily-collection-report",
            "cash-card-knet-online-summary", "top-performing-branches",
            "top-performing-staff", "top-selling-services"
        };

    private async Task<TabularReportResult> GetDashboardSeparatedReportAsync(
        string key, DateOnly from, DateOnly to, DateTime asOfUtc,
        int page, int pageSize, long? branchFilterId,
        ReportFilterSelection filters, bool details, CancellationToken token)
    {
        var branches = await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
        var ids = branches.Select(b => b.BranchId).ToArray();
        var salonId = _currentUserContext.SalonId ??
            throw new UnauthorizedAccessException("Authenticated salon required.");
        var digits = Math.Clamp(branches[0].CurrencyDigits, 0, 4);
        string Money(decimal value) => value.ToString("N" + digits, CultureInfo.InvariantCulture);
        string Number(decimal value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        string Date(DateOnly date) => date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        string Branch(long id) => branches.First(b => b.BranchId == id).Code + " - " +
            branches.First(b => b.BranchId == id).Name;
        static decimal?[] Totals(params decimal?[] values) => values;

        var invoiceQuery = _dbContext.SalonInvoices.AsNoTracking().Where(i =>
            i.SalonId == salonId && ids.Contains(i.BranchId) &&
            i.Status == InvoiceStatuses.Posted && i.CreatedAtUtc <= asOfUtc &&
            i.LocalBusinessDate >= from && i.LocalBusinessDate <= to);
        if (filters.InvoiceId is long invoiceId)
            invoiceQuery = invoiceQuery.Where(i => i.Id == invoiceId);
        if (filters.CustomerId is long customerId)
            invoiceQuery = invoiceQuery.Where(i => i.CustomerId == customerId);

        var invoiceSource = await invoiceQuery.Select(i => new
        {
            i.Id, i.BranchId, Date = i.LocalBusinessDate, i.InvoiceNumber,
            i.CustomerNameSnapshot, i.CustomerMobileSnapshot,
            i.GuestName, i.GuestMobileNormalized, i.CashierNameSnapshot,
            i.GrossAmount, i.LineAdjustmentAmount, i.InvoiceAdjustmentAmount,
            i.TaxAmount, i.GrandTotalAmount, i.RefundedAmount
        }).ToArrayAsync(token);
        var invoiceIds = invoiceSource.Select(i => i.Id).ToArray();

        // Primary employee snapshots are attributed to the invoice, separately
        // from the cashier. Do not copy cashier names into the employee column.
        var primaryStaff = await _dbContext.InvoiceLineEmployees.AsNoTracking()
            .Where(e => e.SalonId == salonId && e.IsPrimary &&
                invoiceIds.Contains(e.InvoiceId) && e.CreatedAtUtc <= asOfUtc)
            .Select(e => new
            {
                e.InvoiceId, e.InvoiceLineId, e.EmployeeId,
                e.EmployeeCodeSnapshot, e.EmployeeNameEnglishSnapshot
            }).ToArrayAsync(token);
        var staffByInvoice = primaryStaff.GroupBy(x => x.InvoiceId)
            .ToDictionary(g => g.Key, g => string.Join(", ", g
                .Select(x => x.EmployeeNameEnglishSnapshot)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)));
        var staffByLine = primaryStaff.GroupBy(x => x.InvoiceLineId)
            .ToDictionary(g => g.Key, g => string.Join(", ", g
                .Select(x => x.EmployeeNameEnglishSnapshot)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)));
        string Staff(long invoiceId) =>
            staffByInvoice.TryGetValue(invoiceId, out var names) && names.Length > 0
                ? names : "Not assigned";
        string StaffForLine(long lineId) =>
            staffByLine.TryGetValue(lineId, out var names) && names.Length > 0
                ? names : "Not assigned";
        string Customer(string? name, string? guestName) =>
            !string.IsNullOrWhiteSpace(name) ? name :
            !string.IsNullOrWhiteSpace(guestName) ? guestName : "Walk-in Customer";
        string Mobile(string? number, string? guestNumber) =>
            !string.IsNullOrWhiteSpace(number) ? number :
            !string.IsNullOrWhiteSpace(guestNumber) ? guestNumber : "—";
        decimal Net(decimal gross, decimal refunded) => gross - refunded;
        decimal Discount(decimal line, decimal invoice) => line + invoice;

        var rows = new List<TabularReportRowResult>();
        void Add(string id, string[] en, string[] ar, string[] cells,
            decimal?[] totals, string label = "", string detail = "")
        {
            if (en.Length != ar.Length || en.Length != cells.Length ||
                en.Length != totals.Length)
                throw new InvalidOperationException("Dashboard report column contract mismatch.");
            rows.Add(new TabularReportRowResult(id, label, detail, 0, 0m, 0m)
            {
                Dashboard = new DashboardRowColumns(en, ar, cells, totals)
            });
        }

        if (key is "daily-sales-summary" or "monthly-sales-summary")
        {
            if (!details)
            {
                // Both reports show one row per business date; the monthly report
                // defaults to a full calendar month but still honors edited dates.
                foreach (var group in invoiceSource.GroupBy(i => i.Date).OrderBy(g => g.Key))
                {
                    var gross = group.Sum(i => i.GrossAmount);
                    var discount = group.Sum(i => Discount(i.LineAdjustmentAmount, i.InvoiceAdjustmentAmount));
                    var tax = group.Sum(i => i.TaxAmount);
                    var net = group.Sum(i => Net(i.GrandTotalAmount, i.RefundedAmount));
                    var label = Date(group.Key);
                    Add(label,
                        ["Date", "Invoice Count", "Gross Sales", "Discount", "Tax", "Net Sales"],
                        ["التاريخ", "عدد الفواتير", "إجمالي المبيعات", "الخصم", "الضريبة", "صافي المبيعات"],
                        [label, Number(group.Count()), Money(gross), Money(discount), Money(tax), Money(net)],
                        Totals(null, group.Count(), gross, discount, tax, net));
                }
            }
            else
            {
                foreach (var i in invoiceSource.OrderBy(i => i.Date).ThenBy(i => i.InvoiceNumber))
                    Add(i.Id.ToString(CultureInfo.InvariantCulture),
                        ["Date", "Invoice No.", "Customer", "Mobile", "Cashier", "Gross Sales", "Discount", "Tax", "Net Sales"],
                        ["التاريخ", "رقم الفاتورة", "العميل", "الجوال", "أمين الصندوق", "إجمالي المبيعات", "الخصم", "الضريبة", "صافي المبيعات"],
                        [Date(i.Date), i.InvoiceNumber ?? i.Id.ToString(), Customer(i.CustomerNameSnapshot, i.GuestName),
                         Mobile(i.CustomerMobileSnapshot, i.GuestMobileNormalized), i.CashierNameSnapshot ?? "—",
                         Money(i.GrossAmount), Money(Discount(i.LineAdjustmentAmount, i.InvoiceAdjustmentAmount)),
                         Money(i.TaxAmount), Money(Net(i.GrandTotalAmount, i.RefundedAmount))],
                        Totals(null, null, null, null, null, i.GrossAmount,
                            Discount(i.LineAdjustmentAmount, i.InvoiceAdjustmentAmount),
                            i.TaxAmount, Net(i.GrandTotalAmount, i.RefundedAmount)));
            }
        }
        else if (key is "branch-wise-sales-comparison" or "top-performing-branches")
        {
            if (!details)
            {
                // Include authorized zero-sales branches for a real comparison.
                var branchOrder = key == "top-performing-branches"
                    ? branches.OrderByDescending(b => invoiceSource
                        .Where(i => i.BranchId == b.BranchId)
                        .Sum(i => Net(i.GrandTotalAmount, i.RefundedAmount)))
                        .ThenBy(b => b.Name)
                    : branches.OrderBy(b => b.Name);
                foreach (var b in branchOrder)
                {
                    var group = invoiceSource.Where(i => i.BranchId == b.BranchId).ToArray();
                    var gross = group.Sum(i => i.GrossAmount);
                    var discount = group.Sum(i => Discount(i.LineAdjustmentAmount, i.InvoiceAdjustmentAmount));
                    var net = group.Sum(i => Net(i.GrandTotalAmount, i.RefundedAmount));
                    var refunds = group.Sum(i => i.RefundedAmount);
                    var bn = Branch(b.BranchId);
                    if (key == "top-performing-branches")
                        Add(b.BranchId.ToString(),
                            ["Branch", "Invoice Count", "Net Sales", "Refunds"],
                            ["الفرع", "عدد الفواتير", "صافي المبيعات", "المرتجعات"],
                            [bn, Number(group.Length), Money(net), Money(refunds)],
                            Totals(null, group.Length, net, refunds));
                    else
                        Add(b.BranchId.ToString(),
                            ["Branch", "Invoice Count", "Gross Sales", "Discount", "Tax", "Net Sales"],
                            ["الفرع", "عدد الفواتير", "إجمالي المبيعات", "الخصم", "الضريبة", "صافي المبيعات"],
                            [bn, Number(group.Length), Money(gross), Money(discount),
                             Money(group.Sum(i => i.TaxAmount)), Money(net)],
                            Totals(null, group.Length, gross, discount, group.Sum(i => i.TaxAmount), net));
                }
            }
            else
                foreach (var i in key == "branch-wise-sales-comparison"
                    ? invoiceSource.OrderBy(i => i.Date).ThenBy(i => i.BranchId).ThenBy(i => i.InvoiceNumber)
                    : invoiceSource.OrderBy(i => i.BranchId).ThenBy(i => i.Date).ThenBy(i => i.InvoiceNumber))
                    Add(i.Id.ToString(),
                        ["Date", "Branch", "Invoice No.", "Customer", "Employee", "Gross Sales", "Net Sales"],
                        ["التاريخ", "الفرع", "رقم الفاتورة", "العميل", "الموظف", "إجمالي المبيعات", "صافي المبيعات"],
                        [Date(i.Date), Branch(i.BranchId), i.InvoiceNumber ?? i.Id.ToString(),
                            Customer(i.CustomerNameSnapshot, i.GuestName), Staff(i.Id),
                            Money(i.GrossAmount), Money(Net(i.GrandTotalAmount, i.RefundedAmount))],
                        Totals(null, null, null, null, null, i.GrossAmount, Net(i.GrandTotalAmount, i.RefundedAmount)));
        }
        else if (key is "daily-collection-report" or "cash-card-knet-online-summary")
        {
            // A later refund belongs to its actual successful-payment day, not
            // the original invoice day. Date boundaries use each branch's zone.
            var branchZones = await _dbContext.Branches.AsNoTracking()
                .Where(b => b.SalonId == salonId && ids.Contains(b.Id))
                .Select(b => new { b.Id, TimeZoneId = b.Settings.TimeZoneId ?? b.TimeZoneId })
                .ToArrayAsync(token);
            var timeZones = branchZones.ToDictionary(
                b => b.Id, b => TimeZoneInfo.FindSystemTimeZoneById(b.TimeZoneId));
            var utcBounds = timeZones.Values
                .Select(zone => ReportFinancialTime.UtcBounds(from, to, zone)).ToArray();
            var earliestUtc = utcBounds.Min(bound => bound.StartUtc);
            var latestUtcExclusive = utcBounds.Max(bound => bound.EndUtcExclusive);

            // Successful transactions can belong to invoices that were voided
            // later. Collection is a cash-flow ledger, not a posted-invoice sale.
            var paymentEvents = await ReportFinancialTime.SucceededAsOf(
                    _dbContext.InvoicePayments.AsNoTracking(), asOfUtc)
                .Where(p => p.SalonId == salonId && ids.Contains(p.BranchId) &&
                    p.CreatedAtUtc <= asOfUtc &&
                    p.SucceededAtUtc >= earliestUtc &&
                    p.SucceededAtUtc < latestUtcExclusive &&
                    p.Invoice.CreatedAtUtc <= asOfUtc &&
                    (!filters.InvoiceId.HasValue || p.InvoiceId == filters.InvoiceId.Value) &&
                    (!filters.CustomerId.HasValue || p.Invoice.CustomerId == filters.CustomerId.Value) &&
                    (filters.PaymentMethodCode == null ||
                        p.MethodCodeSnapshot == filters.PaymentMethodCode))
                .Select(p => new
                {
                    p.Id, p.InvoiceId, p.BranchId,
                    SucceededAtUtc = p.SucceededAtUtc!.Value,
                    p.Invoice.InvoiceNumber, p.Invoice.CashierNameSnapshot,
                    p.Invoice.CustomerNameSnapshot, p.Invoice.GuestName,
                    p.MethodCodeSnapshot, p.MethodNameSnapshot,
                    p.Amount, p.Direction
                }).ToArrayAsync(token);
            var payments = paymentEvents.Select(p => new
            {
                p.Id, p.InvoiceId, p.BranchId,
                Date = ReportFinancialTime.LocalDate(p.SucceededAtUtc, timeZones[p.BranchId]),
                p.InvoiceNumber, p.CashierNameSnapshot,
                p.CustomerNameSnapshot, p.GuestName,
                p.MethodCodeSnapshot, p.MethodNameSnapshot,
                p.Amount, p.Direction
            }).Where(p => p.Date >= from && p.Date <= to).ToArray();
            if (!details)
            {
                var groups = key == "daily-collection-report"
                    ? payments.GroupBy(p => Date(p.Date) + "|" + p.MethodCodeSnapshot)
                    : payments.GroupBy(p => p.MethodCodeSnapshot);
                foreach (var g in groups.OrderBy(g => g.Key))
                {
                    var paid = g.Where(p => p.Direction == InvoicePaymentDirections.Payment).Sum(p => p.Amount);
                    var refunded = g.Where(p => p.Direction == InvoicePaymentDirections.Refund).Sum(p => p.Amount);
                    var method = g.First().MethodNameSnapshot;
                    var label = key == "daily-collection-report"
                        ? Date(g.First().Date) : method;
                    var en = key == "daily-collection-report"
                        ? new[] { "Date", "Payment Method", "Transactions", "Collected", "Refunded", "Net Collected" }
                        : new[] { "Payment Method", "Transactions", "Collected", "Refunded", "Net Collected" };
                    var ar = key == "daily-collection-report"
                        ? new[] { "التاريخ", "طريقة الدفع", "المعاملات", "المحصل", "المسترد", "صافي التحصيل" }
                        : new[] { "طريقة الدفع", "المعاملات", "المحصل", "المسترد", "صافي التحصيل" };
                    var cells = key == "daily-collection-report"
                        ? new[] { label, method, Number(g.Count()), Money(paid), Money(refunded), Money(paid-refunded) }
                        : new[] { label, Number(g.Count()), Money(paid), Money(refunded), Money(paid-refunded) };
                    var totals = key == "daily-collection-report"
                        ? Totals(null, null, g.Count(), paid, refunded, paid-refunded)
                        : Totals(null, g.Count(), paid, refunded, paid-refunded);
                    Add(g.Key, en, ar, cells, totals);
                }
            }
            else
                foreach (var p in payments.OrderBy(p => p.Date).ThenBy(p => p.InvoiceNumber))
                    Add(p.Id.ToString(),
                        ["Date", "Invoice No.", "Cashier", "Employee", "Customer", "Payment Method", "Amount"],
                        ["التاريخ", "رقم الفاتورة", "أمين الصندوق", "الموظف", "العميل", "طريقة الدفع", "المبلغ"],
                        [Date(p.Date), p.InvoiceNumber ?? p.InvoiceId.ToString(),
                            p.CashierNameSnapshot ?? "—", Staff(p.InvoiceId),
                            Customer(p.CustomerNameSnapshot, p.GuestName),
                            p.MethodNameSnapshot,
                            Money(p.Direction == InvoicePaymentDirections.Refund ? -p.Amount : p.Amount)],
                        Totals(null, null, null, null, null, null,
                            p.Direction == InvoicePaymentDirections.Refund ? -p.Amount : p.Amount));
        }
        else if (key is "top-performing-staff" or "top-selling-services")
        {
            var serviceLines = await _dbContext.InvoiceLines.AsNoTracking()
                .Where(l => l.SalonId == salonId &&
                    invoiceIds.Contains(l.InvoiceId) &&
                    l.LineType == InvoiceLineTypes.Service &&
                    l.CreatedAtUtc <= asOfUtc &&
                    (!filters.ServiceId.HasValue || l.ServiceId == filters.ServiceId.Value))
                .Select(l => new
                {
                    l.Id, l.InvoiceId, l.ServiceId, l.ItemCodeSnapshot,
                    l.ItemNameEnglishSnapshot, l.Quantity,
                    l.ChargedUnitPriceSnapshot, l.GrossAmount,
                    l.LineAdjustmentAmount, l.AllocatedInvoiceAdjustmentAmount,
                    l.TaxAmount, l.LineTotalAmount
                }).ToArrayAsync(token);
            var invoiceById = invoiceSource.ToDictionary(i => i.Id);
            var lineById = serviceLines.ToDictionary(l => l.Id);

            if (key == "top-performing-staff")
            {
                // Credit employees recorded on the invoice line, independent of
                // Employee Service Master skill assignments. Other reports keep
                // their existing primary-employee logic.
                var invoiceEmployees = await _dbContext.InvoiceLineEmployees.AsNoTracking()
                    .Where(e => e.SalonId == salonId &&
                        invoiceIds.Contains(e.InvoiceId) &&
                        e.CreatedAtUtc <= asOfUtc)
                    .Select(e => new
                    {
                        e.InvoiceLineId, e.EmployeeId,
                        e.EmployeeCodeSnapshot, e.EmployeeNameEnglishSnapshot,
                        e.IsPrimary, e.ContributionMethod, e.ContributionValue
                    }).ToArrayAsync(token);

                var credited = new List<(long LineId, long EmployeeId,
                    string Code, string Name, decimal Quantity, decimal Gross, decimal Net)>();

                foreach (var group in invoiceEmployees
                    .Where(e => lineById.ContainsKey(e.InvoiceLineId))
                    .GroupBy(e => e.InvoiceLineId))
                {
                    var members = group.OrderByDescending(e => e.IsPrimary)
                        .ThenBy(e => e.EmployeeId)
                        .DistinctBy(e => e.EmployeeId).ToArray();
                    var line = lineById[group.Key];
                    var contributions = members.All(e =>
                        e.ContributionMethod == AppointmentContributionMethods.Percentage &&
                        e.ContributionValue.HasValue)
                        ? members.Select(e => e.ContributionValue).ToArray()
                        : members.Select(_ => (decimal?)null).ToArray();

                    var quantities = EmployeePerformanceAttribution.Allocate(
                        line.Quantity, contributions, 3);
                    var grossAmounts = EmployeePerformanceAttribution.Allocate(
                        line.GrossAmount, contributions, digits);
                    var netAmounts = EmployeePerformanceAttribution.Allocate(
                        line.LineTotalAmount, contributions, digits);

                    for (var index = 0; index < members.Length; index++)
                    {
                        var employee = members[index];
                        credited.Add((line.Id, employee.EmployeeId,
                            employee.EmployeeCodeSnapshot, employee.EmployeeNameEnglishSnapshot,
                            quantities[index], grossAmounts[index], netAmounts[index]));
                    }
                }

                // Keep any invoice service with no employee record visible,
                // but never guess an employee or assign it to the cashier.
                var creditedLineIds = credited.Select(s => s.LineId).ToHashSet();
                foreach (var line in serviceLines.Where(l => !creditedLineIds.Contains(l.Id)))
                    credited.Add((line.Id, 0, "—", "Not assigned",
                        line.Quantity, line.GrossAmount, line.LineTotalAmount));

                var staffLines = credited
                    .Where(s => !filters.EmployeeId.HasValue ||
                        s.EmployeeId == filters.EmployeeId.Value).ToArray();
                if (!details)
                {
                    foreach (var g in staffLines.GroupBy(s => new
                        { s.EmployeeId, s.Code, s.Name })
                        .OrderByDescending(g => g.Sum(x => x.Quantity)))
                    {
                        var qty = g.Sum(x => x.Quantity);
                        var gross = g.Sum(x => x.Gross);
                        var amount = g.Sum(x => x.Net);
                        Add(g.Key.EmployeeId.ToString(),
                            ["Employee Code", "Employee Name", "Total Service Quantity", "Gross Sales", "Net Sales"],
                            ["رمز الموظف", "اسم الموظف", "إجمالي كمية الخدمات", "إجمالي المبيعات", "صافي المبيعات"],
                            [g.Key.Code, g.Key.Name,
                             Number(qty), Money(gross), Money(amount)],
                            Totals(null, null, qty, gross, amount));
                    }
                }
                else
                {
                    foreach (var s in staffLines.OrderBy(s => invoiceById[lineById[s.LineId].InvoiceId].Date))
                    {
                        var l = lineById[s.LineId];
                        var inv = invoiceById[l.InvoiceId];
                        Add(s.LineId + ":" + s.EmployeeId,
                            ["Date", "Employee Code", "Employee Name", "Service", "Invoice No.", "Customer",
                             "Quantity", "Unit Amount", "Gross Sales", "Net Sales"],
                            ["التاريخ", "رمز الموظف", "اسم الموظف", "الخدمة", "رقم الفاتورة", "العميل",
                             "الكمية", "سعر الوحدة", "إجمالي المبيعات", "صافي المبيعات"],
                            [Date(inv.Date), s.Code, s.Name,
                             l.ItemNameEnglishSnapshot, inv.InvoiceNumber ?? inv.Id.ToString(),
                             Customer(inv.CustomerNameSnapshot, inv.GuestName), Number(s.Quantity),
                             Money(l.ChargedUnitPriceSnapshot), Money(s.Gross), Money(s.Net)],
                            Totals(null, null, null, null, null, null, s.Quantity,
                                null, s.Gross, s.Net));
                    }
                }
            }
            else if (!details)
            {
                foreach (var g in serviceLines.GroupBy(l => new
                    { Date = invoiceById[l.InvoiceId].Date, l.ItemCodeSnapshot, l.ItemNameEnglishSnapshot })
                    .OrderBy(g => g.Key.Date).ThenBy(g => g.Key.ItemNameEnglishSnapshot))
                {
                    var qty = g.Sum(x => x.Quantity);
                    var gross = g.Sum(x => x.GrossAmount);
                    var discount = g.Sum(x => x.LineAdjustmentAmount + x.AllocatedInvoiceAdjustmentAmount);
                    var tax = g.Sum(x => x.TaxAmount);
                    var amount = g.Sum(x => x.LineTotalAmount);
                    Add(Date(g.Key.Date) + ":" + g.Key.ItemCodeSnapshot,
                        ["Date", "Service Code", "Service Name", "Total Quantity", "Gross Sales", "Discount", "Tax", "Net Sales"],
                        ["التاريخ", "رمز الخدمة", "اسم الخدمة", "الكمية الإجمالية", "إجمالي المبيعات", "الخصم", "الضريبة", "صافي المبيعات"],
                        [Date(g.Key.Date), g.Key.ItemCodeSnapshot, g.Key.ItemNameEnglishSnapshot,
                         Number(qty), Money(gross), Money(discount), Money(tax), Money(amount)],
                        Totals(null, null, null, qty, gross, discount, tax, amount));
                }
            }
            else
            {
                foreach (var l in serviceLines.OrderBy(l => invoiceById[l.InvoiceId].Date).ThenBy(l => l.Id))
                {
                    var inv = invoiceById[l.InvoiceId];
                    Add(l.Id.ToString(),
                        ["Date", "Service Name", "Customer Name", "Employee Name", "Service Price", "Quantity", "Total Amount", "Tax"],
                        ["التاريخ", "اسم الخدمة", "اسم العميل", "اسم الموظف", "سعر الخدمة", "الكمية", "المبلغ الإجمالي", "الضريبة"],
                        [Date(inv.Date), l.ItemNameEnglishSnapshot,
                         Customer(inv.CustomerNameSnapshot, inv.GuestName), StaffForLine(l.Id),
                         Money(l.ChargedUnitPriceSnapshot), Number(l.Quantity),
                         Money(l.LineTotalAmount), Money(l.TaxAmount)],
                        Totals(null, null, null, null, null, l.Quantity, l.LineTotalAmount, l.TaxAmount));
                }
            }
        }

        // Keep summary ranking stable and all authorized branches visible.
        var list = rows.ToArray();
        return new TabularReportResult(key, details ? "details" : "summary",
            branchFilterId ?? 0, from, to, asOfUtc,
            branches[0].CurrencyCode, branches[0].CurrencyDigits,
            page, pageSize, list.Length,
            list.Skip((page-1)*pageSize).Take(pageSize).ToArray(),
            branchFilterId is null ? "All Branches" : Branch(branches[0].BranchId));
    }
}
