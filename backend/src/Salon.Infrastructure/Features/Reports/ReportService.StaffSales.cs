using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    // Staff Sales and Staff-wise Service Sales: use saved invoice-line amounts
    // and keep every displayed field in its own column.
    private async Task<TabularReportResult> GetStaffSalesReportAsync(
        string reportKey, DateOnly from, DateOnly to, DateTime asOfUtc, int page, int pageSize,
        long? branchFilterId, ReportFilterSelection filters, bool details,
        CancellationToken token)
    {
        var branches = await GetFilteredAuthorizedReportBranchesAsync(branchFilterId, token);
        var branchIds = branches.Select(b => b.BranchId).ToArray();
        var salonId = _currentUserContext.SalonId ??
            throw new UnauthorizedAccessException("Authenticated salon required.");
        var digits = Math.Clamp(branches[0].CurrencyDigits, 0, 4);
        string Money(decimal amount) => amount.ToString("N" + digits, CultureInfo.InvariantCulture);
        string Quantity(decimal amount) => amount.ToString("0.###", CultureInfo.InvariantCulture);
        string Branch(long id)
        {
            var b = branches.First(x => x.BranchId == id);
            return b.Code + " - " + b.Name;
        }

        var query = _dbContext.InvoiceLineEmployees.AsNoTracking().Where(e =>
            e.SalonId == salonId && e.IsPrimary && e.CreatedAtUtc <= asOfUtc &&
            e.InvoiceLine.CreatedAtUtc <= asOfUtc &&
            e.InvoiceLine.Invoice.CreatedAtUtc <= asOfUtc &&
            branchIds.Contains(e.InvoiceLine.Invoice.BranchId) &&
            e.InvoiceLine.Invoice.Status == InvoiceStatuses.Posted &&
            e.InvoiceLine.LineType == InvoiceLineTypes.Service &&
            e.InvoiceLine.Invoice.LocalBusinessDate >= from &&
            e.InvoiceLine.Invoice.LocalBusinessDate <= to);
        if (filters.EmployeeId is long employeeId)
            query = query.Where(e => e.EmployeeId == employeeId);
        if (filters.ServiceId is long serviceId)
            query = query.Where(e => e.InvoiceLine.ServiceId == serviceId);
        if (filters.InvoiceId is long invoiceId)
            query = query.Where(e => e.InvoiceId == invoiceId);

        var rows = new List<TabularReportRowResult>();
        var skip = (page - 1) * pageSize;
        int totalCount;
        if (!details)
        {
            if (reportKey == "staff-wise-service-sales")
            {
                var byService = query.GroupBy(e => new
                {
                    e.EmployeeId,
                    BranchId = e.InvoiceLine.Invoice.BranchId,
                    ServiceCode = e.InvoiceLine.ItemCodeSnapshot,
                    ServiceNameEnglish = e.InvoiceLine.ItemNameEnglishSnapshot,
                    ServiceNameArabic = e.InvoiceLine.ItemNameArabicSnapshot
                });
                totalCount = await byService.CountAsync(token);
                var serviceData = await byService.Select(g => new
                {
                    g.Key.EmployeeId, g.Key.BranchId, g.Key.ServiceCode,
                    g.Key.ServiceNameEnglish, g.Key.ServiceNameArabic,
                    EmployeeEnglish = g.Max(e => e.EmployeeNameEnglishSnapshot),
                    EmployeeArabic = g.Max(e => e.EmployeeNameArabicSnapshot),
                    Quantity = g.Sum(e => e.InvoiceLine.Quantity),
                    Lines = g.Count(),
                    Gross = g.Sum(e => e.InvoiceLine.GrossAmount),
                    Net = g.Sum(e => e.InvoiceLine.LineTotalAmount),
                    Discount = g.Sum(e => e.InvoiceLine.LineAdjustmentAmount +
                        e.InvoiceLine.AllocatedInvoiceAdjustmentAmount)
                })
                .OrderBy(g => g.EmployeeEnglish).ThenBy(g => g.BranchId)
                .ThenBy(g => g.ServiceNameEnglish)
                .Skip(skip).Take(pageSize).ToArrayAsync(token);

                foreach (var item in serviceData)
                {
                    var employee = FormatLocalizedReportName(item.EmployeeEnglish,
                        item.EmployeeArabic);
                    var service = FormatLocalizedReportName(
                        string.IsNullOrWhiteSpace(item.ServiceNameEnglish)
                            ? item.ServiceCode : item.ServiceNameEnglish,
                        item.ServiceNameArabic);
                    rows.Add(new TabularReportRowResult(
                        item.EmployeeId + ":" + item.BranchId + ":" + item.ServiceCode,
                        employee, service, item.Lines, item.Net, item.Discount)
                    {
                        Dashboard = new DashboardRowColumns(
                            ["Employee Name", "Branch Name", "Service Name",
                             "Total Quantity", "Gross Sales", "Discount", "Net Sales"],
                            ["اسم الموظف", "اسم الفرع", "اسم الخدمة",
                             "إجمالي الكمية", "إجمالي المبيعات", "الخصم", "صافي المبيعات"],
                            [employee, Branch(item.BranchId), service,
                             Quantity(item.Quantity), Money(item.Gross),
                             Money(item.Discount), Money(item.Net)],
                            [null, null, null, item.Quantity, item.Gross,
                             item.Discount, item.Net])
                    });
                }
            }
            else
            {
            var grouped = query.GroupBy(e => new
            {
                e.EmployeeId,
                BranchId = e.InvoiceLine.Invoice.BranchId
            });
            totalCount = await grouped.CountAsync(token);
            var groupedData = grouped.Select(g => new
            {
                g.Key.EmployeeId, g.Key.BranchId,
                Name = g.Max(e => e.EmployeeNameEnglishSnapshot),
                Services = g.Sum(e => e.InvoiceLine.Quantity),
                LineCount = g.Count(),
                Net = g.Sum(e => e.InvoiceLine.LineTotalAmount),
                Gross = g.Sum(e => e.InvoiceLine.GrossAmount),
                Discount = g.Sum(e => e.InvoiceLine.LineAdjustmentAmount +
                    e.InvoiceLine.AllocatedInvoiceAdjustmentAmount)
            });
            var ordered = reportKey == "staff-performance-ranking"
                ? groupedData.OrderByDescending(g => g.Net).ThenBy(g => g.Name)
                : groupedData.OrderBy(g => g.Name).ThenBy(g => g.BranchId);
            var data = await ordered.Skip(skip).Take(pageSize).ToArrayAsync(token);

            foreach (var item in data)
                rows.Add(new TabularReportRowResult(
                    item.EmployeeId + ":" + item.BranchId, item.Name, Branch(item.BranchId),
                    item.LineCount, item.Net, item.Discount)
                {
                    Dashboard = reportKey == "staff-performance-ranking"
                        ? new DashboardRowColumns(
                            ["Employee Name", "Branch Name", "Total Services",
                             "Net Sales", "Discount", "Sales"],
                            ["اسم الموظف", "اسم الفرع", "إجمالي الخدمات",
                             "صافي المبيعات", "الخصم", "المبيعات"],
                            [item.Name, Branch(item.BranchId), Quantity(item.Services),
                             Money(item.Net), Money(item.Discount), Money(item.Gross)],
                            [null, null, item.Services, item.Net, item.Discount, item.Gross])
                        : new DashboardRowColumns(
                            ["Employee Name", "Branch Name", "Total Services",
                             "Net Sales", "Discount"],
                            ["اسم الموظف", "اسم الفرع", "إجمالي الخدمات",
                             "صافي المبيعات", "الخصم"],
                            [item.Name, Branch(item.BranchId), Quantity(item.Services),
                             Money(item.Net), Money(item.Discount)],
                            [null, null, item.Services, item.Net, item.Discount])
                });
            }
        }
        else
        {
            totalCount = await query.CountAsync(token);
            // Keep each service together, ordered by its earliest sale date.
            IQueryable<InvoiceLineEmployee> sorted;
            if (reportKey == "staff-wise-service-sales")
            {
                var firstDates = query.GroupBy(e => new
                {
                    e.EmployeeId,
                    BranchId = e.InvoiceLine.Invoice.BranchId,
                    ServiceId = e.InvoiceLine.ServiceId ?? 0L,
                    e.InvoiceLine.ItemCodeSnapshot
                }).Select(g => new
                {
                    g.Key.EmployeeId, g.Key.BranchId, g.Key.ServiceId,
                    g.Key.ItemCodeSnapshot,
                    FirstDate = g.Min(e => e.InvoiceLine.Invoice.LocalBusinessDate)
                });
                sorted = query.Join(firstDates,
                    e => new
                    {
                        e.EmployeeId,
                        BranchId = e.InvoiceLine.Invoice.BranchId,
                        ServiceId = e.InvoiceLine.ServiceId ?? 0L,
                        e.InvoiceLine.ItemCodeSnapshot
                    },
                    g => new
                    {
                        g.EmployeeId, g.BranchId, g.ServiceId, g.ItemCodeSnapshot
                    },
                    (e, g) => new { Line = e, g.FirstDate })
                    .OrderBy(x => x.Line.EmployeeId)
                    .ThenBy(x => x.Line.InvoiceLine.Invoice.BranchId)
                    .ThenBy(x => x.FirstDate)
                    .ThenBy(x => x.Line.InvoiceLine.ServiceId)
                    .ThenBy(x => x.Line.InvoiceLine.ItemCodeSnapshot)
                    .ThenBy(x => x.Line.InvoiceLine.Invoice.LocalBusinessDate)
                    .ThenBy(x => x.Line.InvoiceLine.Invoice.InvoiceNumber)
                    .ThenBy(x => x.Line.InvoiceLine.Id)
                    .Select(x => x.Line);
            }
            else
                sorted = query.OrderBy(e => e.InvoiceLine.Invoice.LocalBusinessDate)
                    .ThenBy(e => e.EmployeeNameEnglishSnapshot)
                    .ThenBy(e => e.InvoiceLine.Invoice.InvoiceNumber)
                    .ThenBy(e => e.InvoiceLine.Id);
            var data = await sorted.Skip(skip).Take(pageSize)
                .Select(e => new
                {
                    e.Id, e.EmployeeId, e.EmployeeNameEnglishSnapshot,
                    e.EmployeeNameArabicSnapshot,
                    ServiceId = e.InvoiceLine.ServiceId,
                    BranchId = e.InvoiceLine.Invoice.BranchId,
                    Date = e.InvoiceLine.Invoice.LocalBusinessDate,
                    e.InvoiceLine.Invoice.InvoiceNumber,
                    e.InvoiceLine.ItemNameEnglishSnapshot,
                    e.InvoiceLine.ItemNameArabicSnapshot,
                    e.InvoiceLine.ItemCodeSnapshot,
                    e.InvoiceLine.Quantity,
                    Net = e.InvoiceLine.LineTotalAmount,
                    Discount = e.InvoiceLine.LineAdjustmentAmount +
                        e.InvoiceLine.AllocatedInvoiceAdjustmentAmount,
                    Sales = e.InvoiceLine.GrossAmount
                }).ToArrayAsync(token);

            foreach (var item in data)
            {
                var employee = FormatLocalizedReportName(
                    item.EmployeeNameEnglishSnapshot, item.EmployeeNameArabicSnapshot);
                var service = FormatLocalizedReportName(
                    string.IsNullOrWhiteSpace(item.ItemNameEnglishSnapshot)
                        ? item.ItemCodeSnapshot : item.ItemNameEnglishSnapshot,
                    item.ItemNameArabicSnapshot);
                var key = reportKey == "staff-wise-service-sales"
                    ? $"staff-service-line:{item.EmployeeId}:{item.BranchId}:{item.ServiceId}:{item.ItemCodeSnapshot}:{item.Id}"
                    : item.Id.ToString(CultureInfo.InvariantCulture);
                rows.Add(new TabularReportRowResult(
                    key, employee, service, 1, item.Net, item.Discount)
                {
                    Dashboard = reportKey == "staff-wise-service-sales"
                        ? new DashboardRowColumns(
                            ["Date", "Invoice No.", "Employee Name", "Branch Name",
                             "Service Name", "Quantity", "Gross Sales", "Discount", "Net Sales"],
                            ["التاريخ", "رقم الفاتورة", "اسم الموظف", "اسم الفرع",
                             "اسم الخدمة", "الكمية", "إجمالي المبيعات", "الخصم", "صافي المبيعات"],
                            [item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                             item.InvoiceNumber ?? string.Empty, employee, Branch(item.BranchId),
                             service, Quantity(item.Quantity), Money(item.Sales),
                             Money(item.Discount), Money(item.Net)],
                            [null, null, null, null, null, item.Quantity,
                             item.Sales, item.Discount, item.Net])
                        : reportKey == "staff-performance-ranking"
                        ? new DashboardRowColumns(
                            ["Employee Name", "Branch Name", "Date", "Invoice No.",
                             "Service Name", "Quantity", "Net Sales", "Discount", "Total Sales"],
                            ["اسم الموظف", "اسم الفرع", "التاريخ", "رقم الفاتورة",
                             "اسم الخدمة", "الكمية", "صافي المبيعات", "الخصم", "إجمالي المبيعات"],
                            [employee, Branch(item.BranchId),
                             item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                             item.InvoiceNumber ?? string.Empty, service, Quantity(item.Quantity),
                             Money(item.Net), Money(item.Discount), Money(item.Sales)],
                            [null, null, null, null, null, item.Quantity,
                             item.Net, item.Discount, item.Sales])
                        : new DashboardRowColumns(
                            ["Employee Name", "Branch Name", "Date", "Service Name",
                             "Invoice No.", "Quantity", "Net Sales", "Discount", "Total Sales"],
                            ["اسم الموظف", "اسم الفرع", "التاريخ", "اسم الخدمة",
                             "رقم الفاتورة", "الكمية", "صافي المبيعات", "الخصم", "إجمالي المبيعات"],
                            [employee, Branch(item.BranchId),
                             item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                             service, item.InvoiceNumber ?? string.Empty, Quantity(item.Quantity),
                             Money(item.Net), Money(item.Discount), Money(item.Sales)],
                            [null, null, null, null, null, item.Quantity,
                             item.Net, item.Discount, item.Sales])
                });
            }
        }

        return new TabularReportResult(reportKey,
            details ? "details" : "summary", branchFilterId ?? 0,
            from, to, asOfUtc, branches[0].CurrencyCode, digits,
            page, pageSize, totalCount, rows,
            branchFilterId.HasValue ? Branch(branchFilterId.Value) : "All Branches");
    }
}
