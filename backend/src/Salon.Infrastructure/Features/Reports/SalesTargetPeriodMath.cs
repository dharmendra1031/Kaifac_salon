using System.Globalization;

namespace Salon.Infrastructure.Features.Reports;

/// <summary>
/// Monthly KWD targets are recurring amounts. Partial month report filters use
/// the actual calendar days in each selected month. Day-level allocations
/// carry rounding remainders so PDF detail totals equal summary targets.
/// </summary>
public static class SalesTargetPeriodMath
{
    public static decimal ForDay(decimal monthlyAmount, DateOnly rangeStart,
        DateOnly day, int currencyDigits)
    {
        if (monthlyAmount <= 0m || day < rangeStart)
            return 0m;

        var digits = Math.Clamp(currencyDigits, 0, 4);
        var startDay = day.Year == rangeStart.Year && day.Month == rangeStart.Month
            ? rangeStart.Day : 1;
        var days = DateTime.DaysInMonth(day.Year, day.Month);
        var elapsed = day.Day - startDay + 1;
        if (elapsed <= 0) return 0m;

        decimal Round(int count) => decimal.Round(
            monthlyAmount * count / days, digits, MidpointRounding.AwayFromZero);
        return Round(elapsed) - Round(elapsed - 1);
    }

    public static decimal ForPeriod(decimal monthlyAmount, DateOnly from,
        DateOnly to, int currencyDigits)
    {
        if (monthlyAmount <= 0m || from > to) return 0m;
        var total = 0m;
        for (var day = from; day <= to;)
        {
            total += ForDay(monthlyAmount, from, day, currencyDigits);
            if (day == to) break;
            day = day.AddDays(1);
        }
        return total;
    }

    // If no goal was saved, rows with no business activity add noise only.
    // A configured goal must still show on zero-sales days for a complete
    // date-wise target allocation and matching summary/detail totals.
    public static bool IncludeDailyDetail(int activityCount, decimal? monthlyTarget) =>
        activityCount > 0 || monthlyTarget.GetValueOrDefault() > 0m;

    public static decimal? AchievementPercent(decimal? target, decimal achieved) =>
        target.HasValue && target.Value > 0m
            ? decimal.Round(100m * achieved / target.Value, 2,
                MidpointRounding.AwayFromZero)
            : 0m;

    // Positive = sales above target; negative = sales below target.
    public static decimal SalesDifference(decimal achieved, decimal target) =>
        achieved - target;

    public static string SalesDifferenceText(decimal achieved, decimal target, int currencyDigits)
    {
        var difference = SalesDifference(achieved, target);
        var digits = Math.Clamp(currencyDigits, 0, 4);
        return (difference > 0m ? "+" : "") +
            difference.ToString("N" + digits, CultureInfo.InvariantCulture);
    }

    public static string Status(decimal? target, decimal achieved) =>
        !target.HasValue || target.Value <= 0m
            ? "Zero Target"
            : achieved >= target.Value ? "Achieved" : "Below target";
}
