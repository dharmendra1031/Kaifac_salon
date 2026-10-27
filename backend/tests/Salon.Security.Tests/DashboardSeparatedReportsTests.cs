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
        Assert.True(ReportKeys.SupportsDetails("staff-sales-report"));
        Assert.True(ReportKeys.SupportsDetails("staff-wise-service-sales"));
        Assert.True(ReportKeys.SupportsDetails("staff-performance-ranking"));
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
    [InlineData("staff-performance-ranking", "summary", 5, 2)]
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
        var rows = new[]
        {
            new TabularReportRowResult("1", "Test", "Test", 1, 0, 0)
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
