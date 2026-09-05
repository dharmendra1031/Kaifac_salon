namespace Salon.Application.Features.Authentication;

public sealed record LoginCommand(
    string Login,
    string Password);

public sealed record AuthenticatedBranchResult(
    long BranchId,
    string Code,
    string Name,
    int PosNo,
    string TimeZoneId,
    bool IsDefault);

public sealed record AuthenticatedUserResult(
    long UserId,
    long SalonId,
    long DefaultBranchId,
    long CurrentBranchId,
    string FullName,
    string UserType,
    string? Email,
    string? Phone,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    IReadOnlyCollection<AuthenticatedBranchResult> Branches);

public sealed record LoginResult(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    AuthenticatedUserResult User);

public interface IAuthenticationService
{
    Task<LoginResult> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUserResult> GetCurrentUserAsync(
        long userId,
        long? branchId,
        CancellationToken cancellationToken = default);

    Task<LoginResult> SwitchBranchAsync(
        long userId,
        long branchId,
        CancellationToken cancellationToken = default);
}

public sealed class AuthenticationValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Authentication request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class InvalidCredentialsException()
    : UnauthorizedAccessException("The login details are invalid.")
{
}

public sealed class AuthenticationAccountUnavailableException(string message)
    : InvalidOperationException(message)
{
}

public sealed class AuthenticationSetupRequiredException()
    : InvalidOperationException("Initial salon setup must be completed before login.")
{
}

public sealed class AuthenticationConfigurationException(string message)
    : InvalidOperationException(message)
{
}
