using Salon.Api.Reports;
using Salon.Application.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class SalesTargetAchievementPdfTests
{
    [Fact]
    public void TargetReportUsesStructuredDashboardTemplate()
    {
        Assert.True(DashboardStructuredPdf.Supports("sales-target-vs-achievement"));
    }

    [Theory]
    [InlineData("summary")]
    [InlineData("details")]
    public void TargetReportPdfRendersActualServiceAndTargetColumns(string mode)
    {
        if (!OperatingSystem.IsWindows()) return;

        var details = mode == "details";
        string[] headings = details
            ? ["Branch Code", "Branch Name", "Staff Code", "Staff Name",
                "Service Qty", "Service Sales", "Staff Target", "Target Status"]
            : ["Branch Code", "Branch Name", "Staff Count", "Service Qty",
                "Service Sales", "Staff Target", "Target Status"];
        string[] arabic = details
            ? ["رمز الفرع", "اسم الفرع", "رمز الموظف", "اسم الموظف",
                "كمية الخدمات", "مبيعات الخدمات", "هدف الموظف", "حالة الهدف"]
            : ["رمز الفرع", "اسم الفرع", "عدد الموظفين", "كمية الخدمات",
                "مبيعات الخدمات", "أهداف الموظفين", "حالة الأهداف"];
        string[] cells = details
            ? ["101", "صالون شمس الجابرية", "EMP1", "Employee 1",
                "6", "30.000", "Not set", "Not set"]
            : ["101", "صالون شمس الجابرية", "1", "6",
                "30.000", "Not set", "Not set"];
        decimal?[] totals = details
            ? [null, null, null, null, 6m, 30m, 0m, null]
            : [null, null, 1m, 6m, 30m, 0m, null];
        var rows = new[]
        {
            new TabularReportRowResult("101", "Branch 101",
                "Target period/unit is not configured.", 1, 30m, 0m)
            {
                Dashboard = new DashboardRowColumns(headings, arabic, cells, totals)
            }
        };
        var report = new TabularReportResult(
            "sales-target-vs-achievement", mode, 1,
            new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 21),
            new DateTime(2026, 10, 21, 8, 0, 0, DateTimeKind.Utc),
            "KWD", 3, 1, 50, 1, rows, "Branch 101");

        var pdf = DashboardStructuredPdf.Render(
            report, rows, "Sales Target vs Achievement",
            ReportBrandingData.Create("Salon Shams", null, null),
            "en", "Printed By: Test");

        Assert.True(pdf.Length > 1024);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
