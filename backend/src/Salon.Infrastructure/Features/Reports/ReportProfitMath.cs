namespace Salon.Infrastructure.Features.Reports;

// The profitability report uses currently recorded values; unrecorded
// expenses must be disclosed separately from an actual recorded zero.
public static class ReportProfitMath
{
    public static decimal Profit(
        decimal netSales, decimal productCost, decimal commission, decimal otherExpenses) =>
        netSales - productCost - commission - otherExpenses;

    public static decimal? MarginPercent(decimal profit, decimal netSales) =>
        netSales == 0m ? null : 100m * profit / netSales;
}
