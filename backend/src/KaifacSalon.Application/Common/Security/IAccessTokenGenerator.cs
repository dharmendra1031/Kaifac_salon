namespace KaifacSalon.Application.Common.Security;

public interface IAccessTokenGenerator
{
    AccessTokenResult Generate(AccessTokenSubject subject);
}

public sealed record AccessTokenSubject(
    Guid UserId,
    Guid SalonId,
    Guid BranchId,
    string FullName,
    string UserType,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public sealed record AccessTokenResult(
    string Token,
    DateTime ExpiresAtUtc);
