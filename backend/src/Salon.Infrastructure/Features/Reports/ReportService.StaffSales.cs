using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    // Staff Sales only: use saved invoice-line amounts and keep every displayed
    // field in its own column. Other staff/sales reports retain their queries.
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
                Discount = g.Sum(e => e.InvoiceLine.LineAdjustmentAmount +
                    e.InvoiceLine.AllocatedInvoiceAdjustmentAmount),
                Sales = g.Sum(e => e.InvoiceLine.GrossAmount)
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
                    Dashboard = new DashboardRowColumns(
                        ["Employee Name", "Branch Name", "Total Services",
                         "Net Sales", "Discount", "Sales"],
                        ["اسم الموظف", "اسم الفرع", "إجمالي الخدمات",
                         "صافي المبيعات", "الخصم", "المبيعات"],
                        [item.Name, Branch(item.BranchId), Quantity(item.Services),
                         Money(item.Net), Money(item.Discount), Money(item.Sales)],
                        [null, null, item.Services, item.Net, item.Discount, item.Sales])
                });
        }
        else
        {
            totalCount = await query.CountAsync(token);
            var data = await query
                .OrderBy(e => e.EmployeeNameEnglishSnapshot)
                .ThenBy(e => e.InvoiceLine.Invoice.LocalBusinessDate)
                .ThenBy(e => e.InvoiceLine.Invoice.InvoiceNumber)
                .ThenBy(e => e.InvoiceLine.Id)
                .Skip(skip).Take(pageSize)
                .Select(e => new
                {
                    e.Id, e.EmployeeNameEnglishSnapshot,
                    e.EmployeeNameArabicSnapshot,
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
                rows.Add(new TabularReportRowResult(
                    item.Id.ToString(CultureInfo.InvariantCulture), employee, service,
                    1, item.Net, item.Discount)
                {
                    Dashboard = new DashboardRowColumns(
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
