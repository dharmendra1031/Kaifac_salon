using KaifacSalon.Application.Features.CustomerApp;
using Xunit;

namespace KaifacSalon.Application.Tests;

public sealed class CustomerOfferValidatorTests
{
    [Fact]
    public void Normalize_NormalizesValidCouponRequest()
    {
        var branchId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();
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
            var serviceId = Guid.NewGuid();
            CustomerOfferValidators.Normalize(new ValidateCustomerCouponCommand(
                "CODE", Guid.NewGuid(), [serviceId, serviceId]));
        });

    [Fact]
    public void Normalize_RejectsMissingContext() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerOfferValidators.Normalize(
                new ValidateCustomerCouponCommand("", Guid.Empty, [])));
}
