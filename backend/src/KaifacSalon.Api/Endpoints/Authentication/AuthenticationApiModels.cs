using KaifacSalon.Application.Features.Authentication;

namespace KaifacSalon.Api.Endpoints.Authentication;

public sealed record LoginRequest(
    string Login,
    string Password)
{
    public LoginCommand ToCommand() => new(Login, Password);
}

public sealed record SwitchBranchRequest(Guid BranchId);

public sealed record AuthenticatedBranchResponse(
    Guid BranchId,
    string Code,
    string Name,
    string TimeZoneId,
    bool IsDefault)
{
    public static AuthenticatedBranchResponse FromResult(AuthenticatedBranchResult result) =>
        new(
            result.BranchId,
            result.Code,
            result.Name,
            result.TimeZoneId,
            result.IsDefault);
}

public sealed record AuthenticatedUserResponse(
    Guid UserId,
    Guid SalonId,
    Guid DefaultBranchId,
    Guid CurrentBranchId,
    string FullName,
    string UserType,
    string? Email,
    string? Phone,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    IReadOnlyCollection<AuthenticatedBranchResponse> Branches)
{
    public static AuthenticatedUserResponse FromResult(AuthenticatedUserResult result) =>
        new(
            result.UserId,
            result.SalonId,
            result.DefaultBranchId,
            result.CurrentBranchId,
            result.FullName,
            result.UserType,
            result.Email,
            result.Phone,
            result.Roles,
            result.Permissions,
            result.Branches.Select(AuthenticatedBranchResponse.FromResult).ToArray());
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
