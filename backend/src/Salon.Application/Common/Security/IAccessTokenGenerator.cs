namespace Salon.Application.Common.Security;

public interface IAccessTokenGenerator
{
    AccessTokenResult Generate(AccessTokenSubject subject);
}

public sealed record AccessTokenSubject(
    long UserId,
    long SalonId,
    long BranchId,
    string FullName,
    string UserType,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions,
    int AuthVersion = 1);

public sealed record AccessTokenResult(
    string Token,
    DateTime ExpiresAtUtc);
