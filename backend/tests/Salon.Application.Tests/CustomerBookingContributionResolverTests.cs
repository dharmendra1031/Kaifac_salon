using Salon.Application.Features.CustomerApp;
using Xunit;

namespace Salon.Application.Tests;

public sealed class CustomerBookingContributionResolverTests
{
    [Theory]
    [InlineData("PERCENTAGE")]
    [InlineData("percentage")]
    public void Percentage_assigns_full_contribution_to_the_selected_employee(string method)
    {
        Assert.Equal(100m, CustomerBookingContributionResolver.ResolveSingleEmployeeValue(method));
    }

    [Theory]
    [InlineData("ROLE_BASED")]
    [InlineData("INDIVIDUAL")]
    public void Non_percentage_methods_defer_value_resolution(string method)
    {
        Assert.Null(CustomerBookingContributionResolver.ResolveSingleEmployeeValue(method));
    }
}
