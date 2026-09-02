using Salon.Application.Features.CustomerApp;
using Xunit;

namespace Salon.Application.Tests;

public sealed class CustomerPreferenceValidatorTests
{
    [Fact]
    public void ValidateReview_AcceptsValidReview() =>
        CustomerPreferenceValidators.ValidateReview(
            new UpsertCustomerReviewCommand(Random.Shared.NextInt64(1, long.MaxValue), 5, "Great visit"));

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void ValidateReview_RejectsInvalidRating(int rating) =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerPreferenceValidators.ValidateReview(
                new UpsertCustomerReviewCommand(Random.Shared.NextInt64(1, long.MaxValue), rating, null)));

    [Theory]
    [InlineData("service", CustomerFavouriteTargetTypes.Service)]
    [InlineData(" EMPLOYEE ", CustomerFavouriteTargetTypes.Employee)]
    public void NormalizeTargetType_NormalizesSupportedType(string input, string expected) =>
        Assert.Equal(expected, CustomerPreferenceValidators.NormalizeTargetType(input));

    [Fact]
    public void NormalizeTargetType_RejectsUnknownType() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerPreferenceValidators.NormalizeTargetType("PRODUCT"));
}
