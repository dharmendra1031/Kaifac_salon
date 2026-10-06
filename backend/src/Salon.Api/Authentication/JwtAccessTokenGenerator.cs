using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Salon.Api.Configuration;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Salon.Api.Authentication;

public sealed class JwtAccessTokenGenerator(IOptions<JwtOptions> options)
    : IAccessTokenGenerator
{
    private readonly JwtOptions _options = options.Value;

    public AccessTokenResult Generate(AccessTokenSubject subject)
    {
        if (string.IsNullOrWhiteSpace(_options.Issuer) ||
            string.IsNullOrWhiteSpace(_options.Audience) ||
            !SecretValueValidator.IsConfigured(_options.Key) ||
            _options.AccessTokenMinutes is < 5 or > 21_600)
        {
            throw new AuthenticationConfigurationException(
                "JWT configuration is invalid. Configure issuer, audience, a non-placeholder key, and an access-token lifetime between 5 and 21600 minutes.");
        }

        var issuedAtUtc = DateTime.UtcNow;
        var expiresAtUtc = issuedAtUtc.AddMinutes(_options.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Convert.ToHexString(RandomNumberGenerator.GetBytes(16))),
            new("name", subject.FullName),
            new("salon_id", subject.SalonId.ToString()),
            new("branch_id", subject.BranchId.ToString()),
            new("user_type", subject.UserType),
            new("auth_version", subject.AuthVersion.ToString(CultureInfo.InvariantCulture))
        };

        claims.AddRange(
            subject.Roles
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(role => role)
                .Select(role => new Claim("role", role)));

        claims.AddRange(
            subject.Permissions
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(permission => permission)
                .Select(permission => new Claim("permission", permission)));

        var signingKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_options.Key));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAtUtc,
            expires: expiresAtUtc,
            signingCredentials: new SigningCredentials(
                signingKey,
                SecurityAlgorithms.HmacSha256));

        return new AccessTokenResult(
            Token: new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAtUtc: expiresAtUtc);
    }
}
