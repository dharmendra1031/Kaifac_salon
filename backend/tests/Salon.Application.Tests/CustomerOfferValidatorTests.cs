using Salon.Application.Features.CustomerApp;
using Xunit;

namespace Salon.Application.Tests;

public sealed class CustomerOfferValidatorTests
{
    [Fact]
    public void Normalize_NormalizesValidCouponRequest()
    {
        var branchId = Random.Shared.NextInt64(1, long.MaxValue);
        var serviceId = Random.Shared.NextInt64(1, long.MaxValue);
        var result = CustomerOfferValidators.Normalize(
            new ValidateCustomerCouponCommand(" welcome20 ", branchId, [serviceId]));
        Assert.Equal("WELCOME20", result.Code);
        Assert.Equal(branchId, result.BranchId);
        Assert.Equal(serviceId, Assert.Single(result.ServiceIds));
    }

    [Fact]
    public void Normalize_RejectsDuplicateServices() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
        {
            var serviceId = Random.Shared.NextInt64(1, long.MaxValue);
            CustomerOfferValidators.Normalize(new ValidateCustomerCouponCommand(
                "CODE", Random.Shared.NextInt64(1, long.MaxValue), [serviceId, serviceId]));
        });

    [Fact]
    public void Normalize_RejectsMissingContext() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerOfferValidators.Normalize(
                new ValidateCustomerCouponCommand("", 0, [])));
}
