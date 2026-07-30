using KaifacSalon.Application.Features.CustomerApp;
using Xunit;

namespace KaifacSalon.Application.Tests;

public sealed class CustomerActivationValidatorTests
{
    [Fact]
    public void Valid_activation_passes_validation()
    {
        CustomerActivationValidator.ValidateAndThrow(
            new ActivateCustomerAccountCommand(new string('A', 48), "SecurePass123!"));
    }

    [Theory]
    [InlineData("short", "SecurePass123!", "ActivationCode")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA", "short", "Password")]
    public void Invalid_activation_returns_field_error(
        string activationCode,
        string password,
        string field)
    {
        var exception = Assert.Throws<CustomerActivationValidationException>(() =>
            CustomerActivationValidator.ValidateAndThrow(
                new ActivateCustomerAccountCommand(activationCode, password)));

        Assert.Contains(field, exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Oversized_password_is_rejected()
    {
        var exception = Assert.Throws<CustomerActivationValidationException>(() =>
            CustomerActivationValidator.ValidateAndThrow(
                new ActivateCustomerAccountCommand(new string('A', 48), new string('x', 129))));

        Assert.Contains(nameof(ActivateCustomerAccountCommand.Password), exception.Errors.Keys);
    }
}
