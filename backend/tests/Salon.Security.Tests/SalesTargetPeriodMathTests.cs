using Salon.Infrastructure.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class SalesTargetPeriodMathTests
{
    [Fact]
    public void FullMonthTargetIsNotDuplicatedByDateDetails()
    {
        var from = new DateOnly(2026, 10, 1);
        var to = new DateOnly(2026, 10, 31);
        var allocations = Enumerable.Range(0, 31)
            .Select(n => SalesTargetPeriodMath.ForDay(100m, from, from.AddDays(n), 3))
            .ToArray();

        Assert.Equal(100m, allocations.Sum());
        Assert.Equal(100m, SalesTargetPeriodMath.ForPeriod(100m, from, to, 3));
    }

    [Fact]
    public void PartialMonthAndCrossMonthTargetsUseActualCalendarDays()
    {
        var from = new DateOnly(2026, 10, 16);
        var to = new DateOnly(2026, 11, 15);
        var expected = decimal.Round(310m * 16 / 31, 3,
            MidpointRounding.AwayFromZero)
            + decimal.Round(310m * 15 / 30, 3,
                MidpointRounding.AwayFromZero);
        Assert.Equal(expected, SalesTargetPeriodMath.ForPeriod(310m, from, to, 3));
    }

    [Fact]
    public void MissingOrZeroTargetDisplaysZeroPercentAndZeroTargetStatus()
    {
        Assert.Equal(0m, SalesTargetPeriodMath.AchievementPercent(null, 100m));
        Assert.Equal(0m, SalesTargetPeriodMath.AchievementPercent(0m, 100m));
        Assert.Equal("Zero Target", SalesTargetPeriodMath.Status(null, 100m));
        Assert.Equal("Zero Target", SalesTargetPeriodMath.Status(0m, 100m));
        Assert.Equal(125m, SalesTargetPeriodMath.AchievementPercent(80m, 100m));
        Assert.Equal("Achieved", SalesTargetPeriodMath.Status(80m, 100m));
        Assert.Equal("Below target", SalesTargetPeriodMath.Status(80m, 60m));
    }

    [Fact]
    public void DetailRowsSkipOnlyDaysWithoutSalesAndWithoutASavedGoal()
    {
        Assert.False(SalesTargetPeriodMath.IncludeDailyDetail(0, null));
        Assert.False(SalesTargetPeriodMath.IncludeDailyDetail(0, 0m));
        Assert.True(SalesTargetPeriodMath.IncludeDailyDetail(1, null));
        Assert.True(SalesTargetPeriodMath.IncludeDailyDetail(0, 100m));
    }
}
