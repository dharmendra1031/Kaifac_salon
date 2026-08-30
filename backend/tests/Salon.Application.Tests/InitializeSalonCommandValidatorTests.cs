using Salon.Application.Features.InitialSetup;
using Xunit;

namespace Salon.Application.Tests;

public sealed class InitializeSalonCommandValidatorTests
{
    [Fact]
    public void Valid_setup_request_passes_validation()
    {
        InitializeSalonCommandValidator.ValidateAndThrow(ValidCommand());
    }

    [Theory]
    [InlineData("not-a-phone+")]
    [InlineData("abc123")]
    [InlineData("++96512345678")]
    public void Malformed_business_phone_is_rejected(string phone)
    {
        var exception = Assert.Throws<InitialSetupValidationException>(() =>
            InitializeSalonCommandValidator.ValidateAndThrow(ValidCommand() with { BusinessPhone = phone }));

        Assert.Contains(nameof(InitializeSalonCommand.BusinessPhone), exception.Errors.Keys);
    }

    [Fact]
    public void Owner_login_identity_is_required()
    {
        var exception = Assert.Throws<InitialSetupValidationException>(() =>
            InitializeSalonCommandValidator.ValidateAndThrow(
                ValidCommand() with { OwnerEmail = " ", OwnerPhone = null }));

        Assert.Contains(nameof(InitializeSalonCommand.OwnerEmail), exception.Errors.Keys);
    }

    [Fact]
    public void Duplicate_languages_are_rejected_case_insensitively()
    {
        var exception = Assert.Throws<InitialSetupValidationException>(() =>
            InitializeSalonCommandValidator.ValidateAndThrow(
                ValidCommand() with { EnabledLanguageCodes = ["ar", "AR", "en"] }));

        Assert.Contains(nameof(InitializeSalonCommand.EnabledLanguageCodes), exception.Errors.Keys);
    }

    [Fact]
    public void Password_over_database_limit_is_rejected()
    {
        var exception = Assert.Throws<InitialSetupValidationException>(() =>
            InitializeSalonCommandValidator.ValidateAndThrow(
                ValidCommand() with { Password = new string('A', 129) + "a1!" }));

        Assert.Contains(nameof(InitializeSalonCommand.Password), exception.Errors.Keys);
    }

    [Fact]
    public void Whitespace_optional_emails_are_allowed()
    {
        InitializeSalonCommandValidator.ValidateAndThrow(
            ValidCommand() with { BusinessEmail = "   ", BranchEmail = "   " });
    }

    private static InitializeSalonCommand ValidCommand() => new(
        CountryCode: "KW",
        SalonCode: "KEIFAC",
        SalonName: "Keifac Salon",
        BusinessPhone: "+965 1234 5678",
        BusinessEmail: "salon@example.com",
        BranchCode: "MAIN",
        BranchName: "Main Branch",
        BranchPhone: "2234 5678",
        BranchEmail: "main@example.com",
        AddressLine1: "Street 1",
        AddressLine2: null,
        Locality: "Kuwait City",
        AdministrativeArea: "Capital",
        PostalCode: null,
        OwnerName: "Salon Owner",
        OwnerEmail: "owner@example.com",
        OwnerPhone: null,
        Password: "StrongPass!1",
        EnabledLanguageCodes: ["ar", "en"]);
}
