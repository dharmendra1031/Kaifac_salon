using Salon.Infrastructure.Features.Reports;
using Salon.Api.Reports;
using Salon.Application.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ReportProfitMathTests
{
    [Fact]
    public void ZeroDeductionsMakeProfitEqualSalesAndMarginOneHundredPercent()
    {
        var profit = ReportProfitMath.Profit(125m, 0m, 0m, 0m);

        Assert.Equal(125m, profit);
        Assert.Equal(100m, ReportProfitMath.MarginPercent(profit, 125m));
    }

    [Fact]
    public void RecordedProductCostCommissionAndExpensesAreAllDeducted()
    {
        var profit = ReportProfitMath.Profit(1000m, 200m, 100m, 150m);

        Assert.Equal(550m, profit);
        Assert.Equal(55m, ReportProfitMath.MarginPercent(profit, 1000m));
    }

    [Fact]
    public void ACommissionReversalReducesTheExpenseInput()
    {
        var commission = 50m - 20m;
        var profit = ReportProfitMath.Profit(100m, 10m, commission, 0m);

        Assert.Equal(60m, profit);
        Assert.Equal(60m, ReportProfitMath.MarginPercent(profit, 100m));
    }

    [Fact]
    public void ZeroSalesDoNotProduceAnInventedProfitPercentage()
    {
        var profit = ReportProfitMath.Profit(0m, 0m, 0m, 0m);

        Assert.Equal(0m, profit);
        Assert.Null(ReportProfitMath.MarginPercent(profit, 0m));
    }

    [Fact]
    public void ExpensesLargerThanRevenueShowLossAndNegativeMargin()
    {
        var profit = ReportProfitMath.Profit(100m, 60m, 40m, 20m);

        Assert.Equal(-20m, profit);
        Assert.Equal(-20m, ReportProfitMath.MarginPercent(profit, 100m));
    }
    [Theory]
    [InlineData("summary")]
    [InlineData("details")]
    public void CalculatedProfitabilityPdfRendersWithNumericTotals(string mode)
    {
        if (!OperatingSystem.IsWindows()) return;

        var detail = mode == "details";
        var headings = new[]
        {
            "Branch Code", "Branch Name", "Invoice Count", "Net Sales",
            "Product Cost", "Commission", "Other Expenses", "Net Profit", "Profit %"
        };
        if (detail) headings = new[] { "Date" }.Concat(headings).ToArray();
        var arabic = headings.Select(x => "اختبار " + x).ToArray();

        TabularReportRowResult Row(string key, decimal sales, decimal productCost,
            decimal commission)
        {
            var profit = ReportProfitMath.Profit(sales, productCost, commission, 0m);
            var margin = ReportProfitMath.MarginPercent(profit, sales);
            var labels = new[] { "101", "Branch 101 / صالون شمس الجابرية لحلاقة الرجال 1",
                "1", sales.ToString(),
                productCost.ToString(), commission.ToString(), "0",
                profit.ToString(), margin + "%" };
            var amounts = new decimal?[] { null, null, 1m, sales,
                productCost, commission, 0m, profit, margin };
            if (detail)
            {
                labels = new[] { "21/10/2026" }.Concat(labels).ToArray();
                amounts = new decimal?[] { null }.Concat(amounts).ToArray();
            }
            return new TabularReportRowResult(key, "Branch 1", "Recorded costs only", 1, sales, profit)
            {
                Dashboard = new DashboardRowColumns(headings, arabic, labels, amounts)
            };
        }

        // Reproduce the printable density of the real profitability PDF:
        // 18 date/branch detail rows formerly pushed Total onto page 2.
        var rows = Enumerable.Range(1, 18)
            .Select(i => Row(i.ToString(), i == 1 ? 100m : 20m, 0m, 0m))
            .ToArray();
        var report = new TabularReportResult(
            "branch-wise-profitability", mode, 1,
            new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 21),
            new DateTime(2026, 10, 21, 8, 0, 0, DateTimeKind.Utc),
            "KWD", 3, 1, 50, rows.Length, rows, "Branch 1");
        var pdf = DashboardStructuredPdf.Render(
            report, rows, "Branch-wise Profitability",
            ReportBrandingData.Create("Test Salon", null, null), "en", "Printed By: Test");

        Assert.True(pdf.Length > 1024);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

}
