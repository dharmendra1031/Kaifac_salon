using Salon.Api.Reports;
using Salon.Application.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DashboardManagementReportsTests
{
    public static IEnumerable<object[]> Keys()
    {
        yield return ["branch-wise-profitability"];
        yield return ["sales-target-vs-achievement"];
        yield return ["expense-summary"];
        yield return ["management-kpi-report"];
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void NewManagementReportsHaveOwnReadyAndDetailContract(string key)
    {
        var report = ReportCatalog.All
            .Single(category => category.Key == "dashboard-management")
            .Reports.Single(def => def.Key == key);
        Assert.True(report.IsAvailable);
        Assert.True(report.SupportsDetails);
        Assert.Equal(key, ReportKeys.Normalize(key));
        Assert.DoesNotContain(ReportCatalog.All
            .Single(category => category.Key == "sales-reports").Reports,
            definition => definition.Key == key);
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void ManagementReportsUseExistingPdfTemplate(string key)
    {
        // ReportViewer's font shaping requires Windows.
        if (!OperatingSystem.IsWindows()) return;

        var title = ReportCatalog.All
            .Single(category => category.Key == "dashboard-management")
            .Reports.Single(def => def.Key == key).Title;
        foreach (var view in new[] { "summary", "details" })
        foreach (var language in new[] { "en", "ar" })
        {
            var rows = new[] { new TabularReportRowResult(
                "B1", "Test branch", "Recorded direct costs only", 2, 15m, 7m) };
            var report = new TabularReportResult(
                key, view, 1,
                new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 19),
                new DateTime(2026, 10, 19, 8, 0, 0, DateTimeKind.Utc),
                "KWD", 3, 1, 50, 1, rows, "Branch 1");
            var pdf = TabularReportPdf.Render(
                report, rows, title,
                ReportBrandingData.Create("Test salon", null, null),
                language, "Printed By: Test");
            Assert.True(pdf.Length > 1024);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        }
    }

    [Fact]
    public void ManagementCatalogSeparatesBranchAndStaffMonthlySalesTargets()
    {
        var dashboard = ReportCatalog.All.Single(c => c.Key == "dashboard-management");

        Assert.Contains(dashboard.Reports, report =>
            report.Key == "sales-target-vs-achievement" &&
            report.Title == "Sales Target vs Achievement - Branch wise" &&
            report.IsAvailable && report.SupportsDetails);

        Assert.Contains(dashboard.Reports, report =>
            report.Key == "sales-target-vs-achievement-staff-wise" &&
            report.Title == "Sales Target vs Achievement - Staff wise" &&
            report.IsAvailable && report.SupportsDetails);

        Assert.True(ReportKeys.SupportsDetails("sales-target-vs-achievement"));
        Assert.True(ReportKeys.SupportsDetails("sales-target-vs-achievement-staff-wise"));
    }
}
