using KaifacSalon.Application.Features.Authentication;

namespace KaifacSalon.Api.Endpoints.Authentication;

public sealed record LoginRequest(
    string Login,
    string Password)
{
    public LoginCommand ToCommand() => new(Login, Password);
}

public sealed record AuthenticatedUserResponse(
    Guid UserId,
    Guid SalonId,
    Guid DefaultBranchId,
    string FullName,
    string UserType,
    string? Email,
    string? Phone,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions)
{
    public static AuthenticatedUserResponse FromResult(AuthenticatedUserResult result) =>
        new(
            result.UserId,
            result.SalonId,
            result.DefaultBranchId,
            result.FullName,
            result.UserType,
            result.Email,
            result.Phone,
            result.Roles,
            result.Permissions);
}

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    AuthenticatedUserResponse User)
{
    public static LoginResponse FromResult(LoginResult result) =>
        new(
            result.AccessToken,
            result.TokenType,
            result.ExpiresAtUtc,
            AuthenticatedUserResponse.FromResult(result.User));
}
