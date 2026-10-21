using Salon.Infrastructure.Features.Reports;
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
}
