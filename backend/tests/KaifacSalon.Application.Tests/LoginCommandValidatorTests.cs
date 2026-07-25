using KaifacSalon.Application.Features.Authentication;
using Xunit;

namespace KaifacSalon.Application.Tests;

public sealed class LoginCommandValidatorTests
{
    [Fact]
    public void Valid_credentials_pass_validation()
    {
        LoginCommandValidator.ValidateAndThrow(new LoginCommand("owner@example.com", "secure-password"));
    }

    [Theory]
    [InlineData("", "password", "Login")]
    [InlineData("owner@example.com", "", "Password")]
    public void Missing_credentials_return_field_error(string login, string password, string field)
    {
        var exception = Assert.Throws<AuthenticationValidationException>(() =>
            LoginCommandValidator.ValidateAndThrow(new LoginCommand(login, password)));

        Assert.Contains(field, exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Oversized_password_is_rejected()
    {
        var exception = Assert.Throws<AuthenticationValidationException>(() =>
            LoginCommandValidator.ValidateAndThrow(new LoginCommand("owner@example.com", new string('x', 129))));

        Assert.Contains(nameof(LoginCommand.Password), exception.Errors.Keys);
    }
}
