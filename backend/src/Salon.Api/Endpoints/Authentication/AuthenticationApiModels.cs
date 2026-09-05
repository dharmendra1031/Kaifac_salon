using Salon.Application.Features.Authentication;

namespace Salon.Api.Endpoints.Authentication;

public sealed record LoginRequest(
    string Login,
    string Password)
{
    public LoginCommand ToCommand() => new(Login, Password);
}

public sealed record SwitchBranchRequest(long BranchId);

public sealed record AuthenticatedBranchResponse(
    long BranchId,
    string Code,
    string Name,
    int PosNo,
    string TimeZoneId,
    bool IsDefault)
{
    public static AuthenticatedBranchResponse FromResult(AuthenticatedBranchResult result) =>
        new(
            result.BranchId,
            result.Code,
            result.Name,
            result.PosNo,
            result.TimeZoneId,
            result.IsDefault);
}

public sealed record AuthenticatedUserResponse(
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
