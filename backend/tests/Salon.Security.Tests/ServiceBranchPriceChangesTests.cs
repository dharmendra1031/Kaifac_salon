using Salon.Application.Features.Services;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Services;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ServiceBranchPriceChangesTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);

    [Fact]
    public void BaseModeEndsCurrentCustomPriceAndPreservesFutureRule()
    {
        var service = NewService();
        service.BranchPriceOverrides.Add(Rule(12m, new DateOnly(2026, 1, 1)));
        service.BranchPriceOverrides.Add(Rule(18m, new DateOnly(2026, 12, 1)));

        ServiceManagementService.ApplyBranchPrices(service, [], new Dictionary<long, DateOnly> { [1] = Today }, 7);

        Assert.Equal(new DateOnly(2026, 11, 1), service.BranchPriceOverrides.First().EffectiveTo);
        Assert.Equal(new DateOnly(2026, 12, 1), service.BranchPriceOverrides.Last().EffectiveFrom);
    }

    [Fact]
    public void CustomModeIsEffectiveTodayWithoutReplacingScheduledFuturePrice()
    {
        var service = NewService();
        service.BranchPriceOverrides.Add(Rule(18m, new DateOnly(2026, 12, 1)));

        ServiceManagementService.ApplyBranchPrices(service, [new ServiceBranchPrice(1, 15m)],
            new Dictionary<long, DateOnly> { [1] = Today }, 7);

        var current = Assert.Single(service.BranchPriceOverrides, item => item.EffectiveFrom == Today);
        Assert.Equal(15m, current.Price);
        Assert.Equal(new DateOnly(2026, 11, 30), current.EffectiveTo);
    }

    [Fact]
    public void SameDayReturnToCustomReusesTheExistingRule()
    {
        var service = NewService();
        service.BranchPriceOverrides.Add(Rule(15m, Today));

        ServiceManagementService.ApplyBranchPrices(service, [], new Dictionary<long, DateOnly> { [1] = Today }, 7);
        ServiceManagementService.ApplyBranchPrices(service, [new ServiceBranchPrice(1, 16m)],
            new Dictionary<long, DateOnly> { [1] = Today }, 7);

        var rule = Assert.Single(service.BranchPriceOverrides);
        Assert.True(rule.IsActive);
        Assert.Equal(16m, rule.Price);
    }

    [Fact]
    public void CurrentBranchPriceDoesNotChangeAnotherBranchesPrice()
    {
        var service = NewService();
        service.BranchPriceOverrides.Add(Rule(12m, new DateOnly(2026, 1, 1)));
        service.BranchPriceOverrides.Add(new BranchServicePriceOverride
        {
            SalonId = 1, BranchId = 2, Price = 25m, EffectiveFrom = new DateOnly(2026, 1, 1)
        });

        ServiceManagementService.ApplyBranchPrices(
            service,
            [new ServiceBranchPrice(1, 14m)],
            new Dictionary<long, DateOnly> { [1] = Today },
            7);

        var otherBranch = Assert.Single(service.BranchPriceOverrides, rule => rule.BranchId == 2);
        Assert.Equal(25m, otherBranch.Price);
        Assert.True(otherBranch.IsActive);
        Assert.Null(otherBranch.EffectiveTo);

        var current = Assert.Single(service.BranchPriceOverrides,
            rule => rule.BranchId == 1 && rule.IsActive &&
                rule.EffectiveFrom <= Today &&
                (!rule.EffectiveTo.HasValue || rule.EffectiveTo.Value >= Today));
        Assert.Equal(14m, current.Price);
    }

    [Fact]
    public void ReturningToBaseOnlyChangesCurrentBranchRule()
    {
        var service = NewService();
        service.BranchPriceOverrides.Add(Rule(12m, new DateOnly(2026, 1, 1)));
        service.BranchPriceOverrides.Add(new BranchServicePriceOverride
        {
            SalonId = 1, BranchId = 2, Price = 25m, EffectiveFrom = new DateOnly(2026, 1, 1)
        });

        ServiceManagementService.ApplyBranchPrices(
            service, [], new Dictionary<long, DateOnly> { [1] = Today }, 7);

        var current = Assert.Single(service.BranchPriceOverrides, rule => rule.BranchId == 1);
        Assert.Equal(Today.AddDays(-1), current.EffectiveTo);
        var other = Assert.Single(service.BranchPriceOverrides, rule => rule.BranchId == 2);
        Assert.Null(other.EffectiveTo);
    }

    private static SalonService NewService() => new()
    {
        SalonId = 1, Code = "S1", NameEnglish = "Haircut", NameArabic = "Haircut"
    };

    private static BranchServicePriceOverride Rule(decimal price, DateOnly start) => new()
    {
        SalonId = 1, BranchId = 1, Price = price, EffectiveFrom = start
    };
}
