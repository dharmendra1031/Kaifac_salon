using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Salon.Api.Authentication;
using Salon.Infrastructure.Security;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DeveloperAuthenticationTests
{
    private const string BusinessIssuer = "test-business-issuer";
    private const string BusinessAudience = "test-business-audience";
    private static readonly string BusinessKey = new('B', 64);
    private static readonly string DeveloperKey = new('D', 64);
    private const string TestPassword = "test-only-developer-password";
    private static readonly Pbkdf2PasswordHasher Hasher = new();
    private static readonly string PasswordHash = Hasher.Hash(TestPassword);

    private static Dictionary<string, string?> Settings() => new()
    {
        ["DeveloperAuth:Enabled"] = "true",
        ["DeveloperAuth:Username"] = "test-developer",
        ["DeveloperAuth:PasswordHash"] = PasswordHash,
        ["DeveloperAuth:SigningKey"] = DeveloperKey,
        ["DeveloperAuth:SessionVersion"] = "1",
        ["DeveloperAuth:AccessTokenMinutes"] = "15"
    };

    private static DeveloperAuthentication? Create(Dictionary<string, string?> settings) =>
        DeveloperAuthentication.TryCreate(new ConfigurationBuilder().AddInMemoryCollection(settings).Build(),
            BusinessIssuer, BusinessAudience, BusinessKey);

    [Fact]
    public void DisabledOrMissingConfigurationDoesNotEnableLogin()
    {
        Assert.Null(Create(new()));
        var settings = Settings();
        settings["DeveloperAuth:Enabled"] = "false";
        Assert.Null(Create(settings));
    }

    [Theory]
    [InlineData("DeveloperAuth:SigningKey", "")]
    [InlineData("DeveloperAuth:PasswordHash", "plaintext")]
    [InlineData("DeveloperAuth:SessionVersion", "0")]
    [InlineData("DeveloperAuth:AccessTokenMinutes", "60")]
    [InlineData("DeveloperAuth:Username", "")]
    public void InvalidConfigurationFailsClosed(string name, string value)
    {
        var settings = Settings();
        settings[name] = value;
        Assert.Null(Create(settings));
    }

    [Fact]
    public void BusinessSigningKeyCannotBeReused()
    {
        var settings = Settings();
        settings["DeveloperAuth:SigningKey"] = BusinessKey;
        Assert.Null(Create(settings));
    }

    [Fact]
    public void IncorrectCredentialsDoNotIssueToken()
    {
        var authentication = Create(Settings())!;
        Assert.Null(authentication.Authenticate("unknown-developer", TestPassword, Hasher));
        Assert.Null(authentication.Authenticate("test-developer", "incorrect-password-long", Hasher));
        Assert.Null(authentication.Authenticate("test-developer", "short", Hasher));
    }

    [Fact]
    public void LogoutRevokesOnlyTheCurrentSessionAndRestartRevokesAllSessions()
    {
        var authentication = Create(Settings())!;
        var first = authentication.Authenticate("test-developer", TestPassword, Hasher)!;
        var second = authentication.Authenticate("test-developer", TestPassword, Hasher)!;
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var firstPrincipal = handler.ValidateToken(first.AccessToken, authentication.ValidationParameters(), out _);
        var secondPrincipal = handler.ValidateToken(second.AccessToken, authentication.ValidationParameters(), out _);
        Assert.True(authentication.IsCurrentPrincipal(firstPrincipal));
        Assert.True(authentication.IsCurrentPrincipal(secondPrincipal));
        authentication.RevokeSession(firstPrincipal);
        Assert.False(authentication.IsCurrentPrincipal(firstPrincipal));
        Assert.True(authentication.IsCurrentPrincipal(secondPrincipal));
        Assert.False(Create(Settings())!.IsCurrentPrincipal(secondPrincipal));
    }

    [Fact]
    public void DeveloperTokenIsIsolatedAndVersionRotationInvalidatesIt()
    {
        var authentication = Create(Settings())!;
        var login = authentication.Authenticate("test-developer", TestPassword, Hasher);
        Assert.NotNull(login);
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        var principal = handler.ValidateToken(login!.AccessToken, authentication.ValidationParameters(), out _);
        Assert.True(authentication.IsCurrentPrincipal(principal));
        Assert.Equal("test-developer", principal.FindFirst("sub")!.Value);
        Assert.InRange(login.ExpiresAtUtc, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));

        var settings = Settings();
        settings["DeveloperAuth:SessionVersion"] = "2";
        Assert.False(Create(settings)!.IsCurrentPrincipal(principal));

        var businessParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = BusinessIssuer,
            ValidateAudience = true, ValidAudience = BusinessAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(BusinessKey)),
            ValidateLifetime = true, RequireSignedTokens = true
        };
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(login.AccessToken, businessParameters, out _));

        var businessToken = handler.WriteToken(new JwtSecurityToken(BusinessIssuer, BusinessAudience,
            [new Claim("sub", "1"), new Claim("salon_id", "1"), new Claim("branch_id", "1")],
            DateTime.UtcNow, DateTime.UtcNow.AddMinutes(15),
            new SigningCredentials(businessParameters.IssuerSigningKey, SecurityAlgorithms.HmacSha256)));
        Assert.ThrowsAny<SecurityTokenException>(() =>
            handler.ValidateToken(businessToken, authentication.ValidationParameters(), out _));
    }
}
