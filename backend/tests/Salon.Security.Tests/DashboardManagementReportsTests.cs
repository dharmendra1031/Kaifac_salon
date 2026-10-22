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
        yield return ["sales-target-vs-achievement-staff-wise"];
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

    [Theory]
    [InlineData("sales-target-vs-achievement", "Sales Target vs Achievement - Branch wise")]
    [InlineData("sales-target-vs-achievement-staff-wise", "Sales Target vs Achievement - Staff wise")]
    public void SalesTargetReportsAreIndependentAndBilingual(string key, string title)
    {
        var definition = ReportCatalog.All
            .Single(category => category.Key == "dashboard-management")
            .Reports.Single(report => report.Key == key);
        Assert.Equal(title, definition.Title);

        if (!OperatingSystem.IsWindows()) return;
        foreach (var details in new[] { false, true })
        foreach (var language in new[] { "en", "ar" })
        {
            var staff = key.EndsWith("-staff-wise", StringComparison.Ordinal);
            var headings = staff
                ? (details
                    ? new[] { "Date", "Branch Code(s)", "Staff Code", "Staff Name", "Service Qty",
                        "Target", "Achieved", "Difference", "Achievement %", "Target Status" }
                    : new[] { "Staff Code", "Staff Name", "Branch Code(s)", "Service Qty",
                        "Target", "Achieved", "Difference", "Achievement %", "Target Status" })
                : (details
                    ? new[] { "Date", "Branch Code", "Branch Name", "Invoices", "Target",
                        "Achieved", "Difference", "Achievement %", "Status" }
                    : new[] { "Branch Code", "Branch Name", "Invoices", "Target",
                        "Achieved", "Difference", "Achievement %", "Status" });
            var headingsArabic = staff
                ? (details
                    ? new[] { "التاريخ", "رموز الفروع", "رمز الموظف", "اسم الموظف", "كمية الخدمات",
                        "الهدف", "المحقق", "الفرق", "نسبة الإنجاز", "حالة الهدف" }
                    : new[] { "رمز الموظف", "اسم الموظف", "رموز الفروع", "كمية الخدمات",
                        "الهدف", "المحقق", "الفرق", "نسبة الإنجاز", "حالة الهدف" })
                : (details
                    ? new[] { "التاريخ", "رمز الفرع", "اسم الفرع", "الفواتير", "الهدف",
                        "المحقق", "الفرق", "نسبة الإنجاز", "الحالة" }
                    : new[] { "رمز الفرع", "اسم الفرع", "الفواتير", "الهدف",
                        "المحقق", "الفرق", "نسبة الإنجاز", "الحالة" });
            var cells = staff
                ? (details
                    ? new[] { "01/10/2026", "B1", "E1", "Employee", "1",
                        "100.000", "80.000", "-20.000", "80%", "Below target" }
                    : new[] { "E1", "Employee", "B1", "1", "100.000",
                        "80.000", "-20.000", "80%", "Below target" })
                : (details
                    ? new[] { "01/10/2026", "B1", "Branch", "1", "100.000",
                        "80.000", "-20.000", "80%", "Below target" }
                    : new[] { "B1", "Branch", "1", "100.000",
                        "80.000", "-20.000", "80%", "Below target" });
            decimal?[] totals = staff
                ? (details
                    ? [null, null, null, null, 1m, 100m, 80m, -20m, null, null]
                    : [null, null, null, 1m, 100m, 80m, -20m, null, null])
                : (details
                    ? [null, null, null, 1m, 100m, 80m, -20m, null, null]
                    : [null, null, 1m, 100m, 80m, -20m, null, null]);
            var row = new TabularReportRowResult("B1", "Branch", "Test row", 1, 80m, 100m)
            {
                Dashboard = new DashboardRowColumns(headings, headingsArabic, cells, totals)
            };
            var report = new TabularReportResult(key,
                details ? "details" : "summary", 0,
                new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31),
                new DateTime(2026, 10, 31, 8, 0, 0, DateTimeKind.Utc),
                "KWD", 3, 1, 50, 1, [row], "All Branches");
            var pdf = DashboardStructuredPdf.Render(report, [row], title,
                ReportBrandingData.Create("Test salon", null, null),
                language, "Printed By: Test");
            Assert.True(pdf.Length > 1024);
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        }
    }
}
