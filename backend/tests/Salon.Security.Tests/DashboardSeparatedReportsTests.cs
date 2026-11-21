using Salon.Api.Reports;
using Salon.Application.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DashboardSeparatedReportsTests
{
    private static readonly string[] Keys =
    [
        "daily-sales-summary", "monthly-sales-summary",
        "branch-wise-sales-comparison", "daily-collection-report",
        "cash-card-knet-online-summary", "top-performing-branches",
        "top-performing-staff", "top-selling-services",
        "branch-wise-profitability"
    ];

    [Fact]
    public void StaffSalesReportSupportsDedicatedStructuredPrintAndDetails()
    {
        Assert.True(DashboardStructuredPdf.Supports("staff-sales-report"));
        Assert.True(DashboardStructuredPdf.Supports("staff-wise-service-sales"));
        Assert.True(DashboardStructuredPdf.Supports("staff-performance-ranking"));
        foreach (var key in new[] { "staff-target-vs-achievement", "staff-average-bill-value",
            "staff-discount-given", "staff-wise-daily-collection", "staff-customer-count" })
        {
            Assert.True(DashboardStructuredPdf.Supports(key));
            Assert.True(ReportKeys.SupportsDetails(key));
        }
        Assert.True(ReportKeys.SupportsDetails("staff-sales-report"));
        Assert.True(ReportKeys.SupportsDetails("staff-wise-service-sales"));
        Assert.True(ReportKeys.SupportsDetails("staff-performance-ranking"));
    }

    [Fact]
    public void StaffWiseServiceDetailsAddSubtotalsWithoutDoublingGrandTotal()
    {
        TabularReportRowResult Line(string key, decimal qty, decimal gross,
            decimal discount, decimal net) =>
            new(key, "Ravi", "Service", 1, net, discount)
            {
                Dashboard = new DashboardRowColumns(
                    ["Date", "Invoice No.", "Employee Name", "Branch Name",
                     "Service Name", "Quantity", "Gross Sales", "Discount", "Net Sales"],
                    ["التاريخ", "رقم الفاتورة", "اسم الموظف", "اسم الفرع",
                     "اسم الخدمة", "الكمية", "إجمالي المبيعات", "الخصم", "صافي المبيعات"],
                    ["10/10/2026", "INV001", "Ravi", "Branch 1", "Hair Cut",
                     qty.ToString(), gross.ToString(), discount.ToString(), net.ToString()],
                    [null, null, null, null, null, qty, gross, discount, net])
            };

        var lines = new[]
        {
            Line("staff-service-line:1:1:10:HC:100", 1, 2m, 0m, 2m),
            Line("staff-service-line:1:1:10:HC:101", 2, 4m, 1m, 3m),
            Line("staff-service-line:1:1:20:FAC:102", 1, 5m, 0m, 5m)
        };
        var grouped = DashboardStructuredPdf.GroupStaffServiceDetailsRows(lines, 3);

        Assert.Equal(5, grouped.Count);
        Assert.Equal(lines[0], grouped[0]);
        Assert.Equal(lines[1], grouped[1]);
        Assert.StartsWith("staff-service-subtotal:", grouped[2].Key);
        Assert.Equal("Service Subtotal / الإجمالي الفرعي", grouped[2].Dashboard!.Cells[4]);
        Assert.Equal("3", grouped[2].Dashboard!.Cells[5]);
        Assert.Equal("6.000", grouped[2].Dashboard!.Cells[6]);
        Assert.Equal("1.000", grouped[2].Dashboard!.Cells[7]);
        Assert.Equal("5.000", grouped[2].Dashboard!.Cells[8]);
        Assert.StartsWith("staff-service-subtotal:", grouped[4].Key);
        Assert.All(grouped.Where(row => row.Key.StartsWith("staff-service-subtotal:")),
            row => Assert.All(row.Dashboard!.Totals, amount => Assert.Null(amount)));
        Assert.Equal(10m, grouped.Sum(row => row.Dashboard!.Totals[8] ?? 0m));
        Assert.Empty(DashboardStructuredPdf.GroupStaffServiceDetailsRows([], 3));
    }

    [Fact]
    public void ManagementOnlyPrintableKeysHaveARegisteredReport()
    {
        var category = ReportCatalog.All.Single(c => c.Key == "dashboard-management");
        foreach (var key in Keys)
        {
            Assert.True(DashboardStructuredPdf.Supports(key));
            Assert.True(category.Reports.Single(r => r.Key == key).IsAvailable);
        }
        Assert.False(DashboardStructuredPdf.Supports("daily-sales"));
        Assert.False(DashboardStructuredPdf.Supports("sales-summary"));
        Assert.False(DashboardStructuredPdf.Supports("branch-performance"));
        Assert.False(DashboardStructuredPdf.Supports("service-performance"));
        Assert.False(DashboardStructuredPdf.Supports("employee-sales"));
    }

    [Theory]
    [InlineData("daily-sales-summary", "details", 9, 5)]
    [InlineData("monthly-sales-summary", "summary", 6, 1)]
    [InlineData("branch-wise-profitability", "summary", 9, 2)]
    [InlineData("branch-wise-profitability", "details", 10, 3)]
    [InlineData("branch-wise-sales-comparison", "details", 7, 5)]
    [InlineData("daily-collection-report", "details", 7, 6)]
    [InlineData("cash-card-knet-online-summary", "summary", 5, 1)]
    [InlineData("top-performing-branches", "summary", 4, 1)]
    [InlineData("top-performing-staff", "summary", 3, 2)]
    [InlineData("top-selling-services", "summary", 8, 3)]
    [InlineData("top-selling-services", "details", 8, 5)]
    [InlineData("staff-sales-report", "summary", 5, 2)]
    [InlineData("staff-sales-report", "details", 9, 5)]
    [InlineData("staff-wise-service-sales", "summary", 7, 3)]
    [InlineData("staff-wise-service-sales", "details", 9, 5)]
    [InlineData("staff-target-vs-achievement", "summary", 7, 2)]
    [InlineData("staff-target-vs-achievement", "details", 10, 5)]
    [InlineData("staff-average-bill-value", "summary", 5, 2)]
    [InlineData("staff-average-bill-value", "details", 9, 4)]
    [InlineData("staff-customer-count", "summary", 6, 2)]
    [InlineData("staff-customer-count", "details", 7, 4)]
    [InlineData("staff-discount-given", "summary", 7, 4)]
    [InlineData("staff-discount-given", "details", 9, 5)]
    [InlineData("staff-wise-daily-collection", "summary", 7, 3)]
    [InlineData("staff-wise-daily-collection", "details", 8, 7)]
    [InlineData("staff-performance-ranking", "summary", 6, 2)]
    [InlineData("staff-performance-ranking", "details", 9, 5)]
    public void ManagementPdfRendersColumnSpecificBilingualLayout(
        string key, string mode, int columnCount, int firstAmountIndex)
    {
        // The RDLC PDF text engine uses Windows-native shaping.
        if (!OperatingSystem.IsWindows()) return;

        var headers = Enumerable.Range(0, columnCount)
            .Select(i => "Heading " + i).ToArray();
        var arabic = Enumerable.Range(0, columnCount)
            .Select(i => "عنوان " + i).ToArray();
        var cells = Enumerable.Range(0, columnCount)
            .Select(i => "Value " + i).ToArray();
        var totals = Enumerable.Range(0, columnCount)
            .Select(i => i >= firstAmountIndex ? (decimal?)i : null).ToArray();
        var rowKey = key == "staff-wise-service-sales" && mode == "details"
            ? "staff-service-line:1:1:10:HC:100"
            : "1";
        var rows = new[]
        {
            new TabularReportRowResult(rowKey, "Test", "Test", 1, 0, 0)
            {
                Dashboard = new DashboardRowColumns(headers, arabic, cells, totals)
            }
        };
        var report = new TabularReportResult(key, mode, 1,
            new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 19),
            new DateTime(2026, 10, 19, 8, 0, 0, DateTimeKind.Utc),
            "KWD", 3, 1, 50, rows.Length, rows, "Branch 1");
        var branding = ReportBrandingData.Create("Test Salon", null, null);
        foreach (var locale in new[] { "en", "ar" })
        {
            var pdf = DashboardStructuredPdf.Render(report, rows, key,
                branding, locale, "Printed By: Test");
            Assert.True(pdf.Length > 1024);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        }
    }
}
