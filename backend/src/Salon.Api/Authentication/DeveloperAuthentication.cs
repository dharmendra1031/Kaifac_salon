using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Salon.Api.Configuration;
using Salon.Application.Common.Security;

namespace Salon.Api.Authentication;

/// <summary>Optional deployment-provisioned technical identity, independent of salon users.</summary>
public sealed class DeveloperAuthentication
{
    public const string Scheme = "DeveloperBearer";
    public const string Policy = "DeveloperOnly";
    private const string Kind = "developer";
    private readonly string _username;
    private readonly string _passwordHash;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly SymmetricSecurityKey _key;
    private readonly int _sessionVersion;
    private readonly int _lifetimeMinutes;
    private const int MaximumActiveSessions = 128;
    private readonly object _sessionLock = new();
    private readonly Dictionary<string, DateTime> _activeSessions = new(StringComparer.Ordinal);

    private DeveloperAuthentication(string username, string passwordHash, string issuer,
        string audience, string key, int sessionVersion, int lifetimeMinutes)
    {
        _username = username;
        _passwordHash = passwordHash;
        _issuer = issuer;
        _audience = audience;
        _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        _sessionVersion = sessionVersion;
        _lifetimeMinutes = lifetimeMinutes;
    }

    public static DeveloperAuthentication? TryCreate(IConfiguration configuration,
        string businessIssuer, string businessAudience, string businessKey)
    {
        if (!bool.TryParse(configuration["DeveloperAuth:Enabled"], out var enabled) || !enabled)
            return null;

        var username = configuration["DeveloperAuth:Username"];
        var passwordHash = configuration["DeveloperAuth:PasswordHash"];
        var key = configuration["DeveloperAuth:SigningKey"];
        if (string.IsNullOrWhiteSpace(username) || username.Length > 80 ||
            username != username.Trim() || !IsSupportedPasswordHash(passwordHash) ||
            !SecretValueValidator.IsConfigured(key) ||
            string.Equals(key, businessKey, StringComparison.Ordinal) ||
            !int.TryParse(configuration["DeveloperAuth:SessionVersion"], NumberStyles.None,
                CultureInfo.InvariantCulture, out var version) || version <= 0 ||
            !int.TryParse(configuration["DeveloperAuth:AccessTokenMinutes"], NumberStyles.None,
                CultureInfo.InvariantCulture, out var minutes) || minutes is < 5 or > 30)
            return null;

        return new DeveloperAuthentication(username, passwordHash!,
            businessIssuer + "/developer", businessAudience + ".developer", key!, version, minutes);
    }

    private static bool IsSupportedPasswordHash(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var parts = value.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256" ||
            !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var iterations) ||
            iterations is < 210_000 or > 2_000_000)
            return false;
        try
        {
            return Convert.FromBase64String(parts[2]).Length == 16 &&
                   Convert.FromBase64String(parts[3]).Length == 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public TokenValidationParameters ValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = _key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateLifetime = true,
        RequireExpirationTime = true,
        RequireSignedTokens = true,
        NameClaimType = JwtRegisteredClaimNames.Sub,
        ClockSkew = TimeSpan.Zero
    };

    public bool IsCurrentPrincipal(ClaimsPrincipal principal) =>
        principal.FindFirstValue("token_kind") == Kind &&
        string.Equals(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), _username, StringComparison.Ordinal) &&
        principal.FindFirstValue("developer_session_version") == _sessionVersion.ToString(CultureInfo.InvariantCulture) &&
        !principal.HasClaim(claim => claim.Type is "salon_id" or "branch_id" or "role" or "permission") &&
        IsActiveSession(principal.FindFirstValue(JwtRegisteredClaimNames.Jti));

    private bool IsActiveSession(string? sessionId)
    {
        if (string.IsNullOrEmpty(sessionId)) return false;
        lock (_sessionLock)
        {
            return _activeSessions.TryGetValue(sessionId, out var expires) && expires > DateTime.UtcNow;
        }
    }

    public void RevokeSession(ClaimsPrincipal principal)
    {
        var sessionId = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (string.IsNullOrEmpty(sessionId)) return;
        lock (_sessionLock)
        {
            _activeSessions.Remove(sessionId);
        }
    }

    public DeveloperLoginResponse? Authenticate(string? username, string? password, IPasswordHasher hasher)
    {
        if (string.IsNullOrEmpty(username) || username.Length > 80 ||
            string.IsNullOrEmpty(password) || password.Length is < 16 or > 256)
            return null;

        // Verify the hash even for an unknown username to avoid a username-dependent shortcut.
        var validPassword = hasher.Verify(password, _passwordHash);
        if (!validPassword || !string.Equals(username, _username, StringComparison.OrdinalIgnoreCase))
            return null;

        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(_lifetimeMinutes);
        var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        lock (_sessionLock)
        {
            foreach (var expired in _activeSessions.Where(item => item.Value <= now).Select(item => item.Key).ToArray())
                _activeSessions.Remove(expired);

            // A bounded, fail-closed session registry for the single API process.
            // At capacity evict the earliest-expiring session, never accept unregistered tokens.
            if (_activeSessions.Count >= MaximumActiveSessions)
                _activeSessions.Remove(_activeSessions.MinBy(item => item.Value).Key);
            _activeSessions.Add(sessionId, expires);
        }

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, _username),
            new Claim(JwtRegisteredClaimNames.Jti, sessionId),
            new Claim("token_kind", Kind),
            new Claim("developer_session_version", _sessionVersion.ToString(CultureInfo.InvariantCulture))
        };
        var token = new JwtSecurityToken(_issuer, _audience, claims, now, expires,
            new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

        return new DeveloperLoginResponse(new JwtSecurityTokenHandler().WriteToken(token), expires);
    }

    public void Register(IServiceCollection services)
    {
        // Do not change the default business authentication scheme.
        services.AddAuthentication().AddJwtBearer(Scheme, options =>
        {
            options.MapInboundClaims = false;
            options.SaveToken = false;
            options.TokenValidationParameters = ValidationParameters();
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    if (context.Principal is null || !IsCurrentPrincipal(context.Principal))
                        context.Fail("The developer session is no longer active.");
                    return Task.CompletedTask;
                }
            };
        });
        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policy, policy => policy
                .AddAuthenticationSchemes(Scheme)
                .RequireAuthenticatedUser()
                .RequireClaim("token_kind", Kind));
        });
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/developer/auth").WithTags("Developer Authentication");
        group.MapPost("/login", (DeveloperLoginRequest request, HttpContext context,
            IPasswordHasher hasher, ILogger<DeveloperAuthentication> logger) =>
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Pragma"] = "no-cache";
            var result = Authenticate(request.Username, request.Password, hasher);
            if (result is null)
            {
                logger.LogWarning("Developer login rejected.");
                return (IResult)Results.Unauthorized();
            }
            logger.LogInformation("Developer login accepted for {DeveloperIdentity}.", _username);
            return Results.Ok(result);
        }).AllowAnonymous().RequireRateLimiting("developer-authentication");

        group.MapPost("/logout", (HttpContext context, ILogger<DeveloperAuthentication> logger) =>
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            RevokeSession(context.User);
            logger.LogInformation("Developer session revoked for {DeveloperIdentity}.", _username);
            return Results.NoContent();
        }).RequireAuthorization(Policy);

        group.MapGet("/me", (HttpContext context) =>
        {
            context.Response.Headers["Cache-Control"] = "no-store";
            return Results.Ok(new { username = context.User.FindFirstValue(JwtRegisteredClaimNames.Sub) });
        }).RequireAuthorization(Policy);
    }
}

public sealed record DeveloperLoginRequest(string? Username, string? Password);
public sealed record DeveloperLoginResponse(string AccessToken, DateTime ExpiresAtUtc);
