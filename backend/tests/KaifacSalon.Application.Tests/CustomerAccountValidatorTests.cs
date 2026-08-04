using KaifacSalon.Application.Features.CustomerApp;
using Xunit;

namespace KaifacSalon.Application.Tests;

public sealed class CustomerAccountValidatorTests
{
    [Theory]
    [InlineData("12345678")]
    [InlineData("a secure passphrase")]
    public void ValidatePassword_AcceptsSupportedPassword(string password) =>
        CustomerAccountValidators.ValidatePassword(password);

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void ValidatePassword_RejectsShortPassword(string password) =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerAccountValidators.ValidatePassword(password));

    [Fact]
    public void ValidatePassword_RejectsOverlongPassword() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerAccountValidators.ValidatePassword(new string('x', 129)));
}
