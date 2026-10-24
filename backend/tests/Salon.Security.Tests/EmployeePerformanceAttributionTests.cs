using Salon.Infrastructure.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class EmployeePerformanceAttributionTests
{
    [Fact]
    public void SingleInvoiceEmployeeGetsFullQuantityAndActualInvoiceAmount()
    {
        Assert.Equal(new decimal[] { 1m }, EmployeePerformanceAttribution.Allocate(1m, [null], 3));
        Assert.Equal(new decimal[] { 15m }, EmployeePerformanceAttribution.Allocate(15m, [null], 3));
    }

    [Fact]
    public void MasterServiceSkillIsNotRequiredForInvoiceAttribution()
    {
        // The calculation uses only the employee contribution saved on the invoice.
        // A service-master skill assignment is deliberately not an input.
        Assert.Equal(new decimal[] { 5m }, EmployeePerformanceAttribution.Allocate(5m, [null], 3));
        Assert.Equal(new decimal[] { 10m }, EmployeePerformanceAttribution.Allocate(10m, [null], 3));
        Assert.Equal(new decimal[] { 15m }, EmployeePerformanceAttribution.Allocate(15m, [null], 3));
        var aliTotal = new[] { 5m, 10m, 15m }.Sum(amount =>
            EmployeePerformanceAttribution.Allocate(amount, [null], 3).Single());
        Assert.Equal(30m, aliTotal);
    }

    [Fact]
    public void TwoInvoiceEmployeesUseRecordedContributionAndPreserveTotal()
    {
        Assert.Equal(new decimal[] { 9m, 6m },
            EmployeePerformanceAttribution.Allocate(15m, [60m, 40m], 3));
        Assert.Equal(new decimal[] { 0.6m, 0.4m },
            EmployeePerformanceAttribution.Allocate(1m, [60m, 40m], 3));
    }

    [Fact]
    public void DefaultSharingPreservesRoundingRemainder()
    {
        var amounts = EmployeePerformanceAttribution.Allocate(
            10m, [null, null, null], 3);
        Assert.Equal(10m, amounts.Sum());
        Assert.Equal(new decimal[] { 3.333m, 3.333m, 3.334m }, amounts);
    }

    [Fact]
    public void MissingInvoiceEmployeeDoesNotInventAnEmployeeShare()
    {
        Assert.Empty(EmployeePerformanceAttribution.Allocate(15m, [], 3));
    }
}
