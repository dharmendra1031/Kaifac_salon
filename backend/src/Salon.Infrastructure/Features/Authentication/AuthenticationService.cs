using System.Text.Json;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Authentication;

public sealed class AuthenticationService(
    SalonDbContext dbContext,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator accessTokenGenerator,
    ModuleAccessResolver moduleAccessResolver)
    : IAuthenticationService
{
    private const string InvalidCredentialHash =
        "PBKDF2-SHA256$210000$S2FpZmFjU2Fsb25BdXRoIQ==$lDAG6qwkOiJcNLhmOaTqsEuEuGm6VWUmTQzP6dbsRrk=";

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IAccessTokenGenerator _accessTokenGenerator = accessTokenGenerator;
    private readonly ModuleAccessResolver _moduleAccessResolver = moduleAccessResolver;

    public async Task<LoginResult> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        LoginCommandValidator.ValidateAndThrow(command);

        if (!await _dbContext.Salons.AsNoTracking().AnyAsync(cancellationToken))
        {
            throw new AuthenticationSetupRequiredException();
        }

        var user = await FindUserAsync(command.Login, cancellationToken);
        if (user is null)
        {
            _passwordHasher.Verify(command.Password, InvalidCredentialHash);
            throw new InvalidCredentialsException();
        }

        if (!_passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        await EnsureAccountIsActiveAsync(user, cancellationToken);

        var session = await BuildSessionAsync(
            user,
            preferredBranchId: null,
            cancellationToken);
        var result = CreateLoginResult(session, user.AuthVersion);

        user.LastLoginAtUtc = DateTime.UtcNow;

        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = session.SalonId,
            BranchId = session.CurrentBranchId,
            UserId = session.UserId,
            Action = "USER_LOGIN_SUCCEEDED",
            EntityName = nameof(AppUser),
            EntityId = session.UserId.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                session.UserType,
                session.Roles
            })
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<AuthenticatedUserResult> GetCurrentUserAsync(
        long userId,
        long? branchId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.AppUsers
            .AsNoTracking()
            .Include(item => item.Salon)
            .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken)
            ?? throw new AuthenticationAccountUnavailableException(
                "The authenticated user no longer exists.");
        await EnsureAccountIsActiveAsync(user, cancellationToken);

        return await BuildSessionAsync(user, branchId, cancellationToken);
    }

    public async Task<LoginResult> SwitchBranchAsync(
        long userId,
        long branchId,
        CancellationToken cancellationToken = default)
    {
        if (branchId == 0)
        {
            throw new AuthenticationValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["branchId"] = ["A valid branch ID is required."]
                });
        }

        var user = await _dbContext.AppUsers
            .Include(item => item.Salon)
            .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken)
            ?? throw new AuthenticationAccountUnavailableException(
                "The authenticated user no longer exists.");
        await EnsureAccountIsActiveAsync(user, cancellationToken);

        var session = await BuildSessionAsync(user, branchId, cancellationToken);
        var result = CreateLoginResult(session, user.AuthVersion);
        var currentBranch = session.Branches.Single(item => item.BranchId == session.CurrentBranchId);

        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = session.SalonId,
            BranchId = session.CurrentBranchId,
            UserId = session.UserId,
            Action = "USER_BRANCH_CONTEXT_CHANGED",
            EntityName = nameof(Branch),
            EntityId = session.CurrentBranchId.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                currentBranch.Code,
                currentBranch.Name
            })
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        return result;
    }

    private LoginResult CreateLoginResult(AuthenticatedUserResult session, int authVersion)
    {
        var token = _accessTokenGenerator.Generate(
            new AccessTokenSubject(
                UserId: session.UserId,
                SalonId: session.SalonId,
                BranchId: session.CurrentBranchId,
                FullName: session.FullName,
                UserType: session.UserType,
                Roles: session.Roles,
                Permissions: session.Permissions,
                AuthVersion: authVersion));

        return new LoginResult(
            AccessToken: token.Token,
            TokenType: "Bearer",
            ExpiresAtUtc: token.ExpiresAtUtc,
            User: session);
    }

    private async Task<AppUser?> FindUserAsync(
        string login,
        CancellationToken cancellationToken)
    {
        var normalizedLogin = login.Trim();
        IQueryable<AppUser> query = _dbContext.AppUsers.Include(item => item.Salon);

        if (normalizedLogin.Contains('@'))
        {
            var normalizedEmail = normalizedLogin.ToLowerInvariant();
            query = query.Where(item => item.EmailNormalized == normalizedEmail);
        }
        else
        {
            var normalizedPhone = await NormalizePhoneLoginAsync(
                normalizedLogin,
                cancellationToken);

            query = query.Where(item => item.PhoneNormalized == normalizedPhone);
        }

        var matches = await query.OrderBy(item => item.Id).Take(2).ToListAsync(cancellationToken);
        if (matches.Count > 1)
        {
            throw new AuthenticationConfigurationException(
                "More than one user matches the supplied login. Review single-salon user data integrity.");
        }

        return matches.SingleOrDefault();
    }

    private async Task<string> NormalizePhoneLoginAsync(
        string login,
        CancellationToken cancellationToken)
    {
        if (!CustomerPhoneText.IsPhoneLikeSearch(login))
        {
            return string.Empty;
        }

        var digits = CustomerPhoneText.ExtractAsciiDigits(login);
        if (digits.Length == 0)
        {
            return string.Empty;
        }

        var rules = await _dbContext.Salons
            .AsNoTracking()
            .OrderBy(item => item.Id)
            .Select(item => new PhoneRules(
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMaxLength))
            .Take(2)
            .ToListAsync(cancellationToken);

        if (rules.Count != 1)
        {
            throw new AuthenticationConfigurationException(
                "Owner login requires exactly one configured salon.");
        }

        var maximumLocalLength = rules[0].PhoneMaxLength ?? 30;
        if (CustomerPhoneText.ExtractAsciiDigits(rules[0].PhoneCountryCode).Length == 0 ||
            maximumLocalLength is < 1 or > 30)
        {
            throw new AuthenticationConfigurationException(
                "The configured salon phone country prefix or phone length is invalid.");
        }

        return CustomerPhoneText.NormalizeSearchDigits(
            login,
            rules[0].PhoneCountryCode,
            maximumLocalLength);
    }

    private async Task<AuthenticatedUserResult> BuildSessionAsync(
        AppUser user,
        long? preferredBranchId,
        CancellationToken cancellationToken)
    {
        List<long>? employeeBranchIds = null;
        if (user.EmployeeId is long employeeId)
        {
            employeeBranchIds = await _dbContext.EmployeeBranchAssignments
                .AsNoTracking()
                .Where(item =>
                    item.SalonId == user.SalonId &&
                    item.EmployeeId == employeeId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null &&
                    item.Branch.IsActive &&
                    item.Branch.DeletedAtUtc == null)
                .Select(item => item.BranchId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        var branchQuery = _dbContext.UserBranchAccess
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.IsActive &&
                item.Branch.SalonId == user.SalonId &&
                item.Branch.IsActive &&
                item.Branch.DeletedAtUtc == null);
        if (employeeBranchIds is not null)
            branchQuery = branchQuery.Where(item => employeeBranchIds.Contains(item.BranchId));

        var branches = await branchQuery
            .OrderByDescending(item => item.IsDefault)
            .ThenBy(item => item.Branch.Code)
            .Select(item => new AuthenticatedBranchResult(
                item.BranchId,
                item.Branch.Code,
                item.Branch.Name,
                item.Branch.PosNo,
                item.Branch.TimeZoneId,
                item.IsDefault))
            .ToListAsync(cancellationToken);

        AuthenticatedBranchResult? branch;
        if (preferredBranchId is not null)
        {
            branch = branches.SingleOrDefault(item => item.BranchId == preferredBranchId.Value);
        }
        else
        {
            branch = branches.FirstOrDefault();
        }

        if (branch is null)
        {
            throw new AuthenticationAccountUnavailableException(
                "The user does not have access to the selected active branch in this salon.");
        }

        var defaultBranch = branches.FirstOrDefault(item => item.IsDefault) ?? branches[0];

        var roleRows = await _dbContext.UserRoleAssignments
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.SalonId == user.SalonId &&
                item.IsActive &&
                item.Role.SalonId == user.SalonId &&
                item.Role.IsActive &&
                item.Role.DeletedAtUtc == null &&
                ((item.ScopeType == "SALON" && item.ScopeId == user.SalonId) ||
                 (item.ScopeType == "BRANCH" && item.ScopeId == branch.BranchId)))
            .Select(item => new RoleGrant(item.RoleId, item.Role.Code))
            .ToListAsync(cancellationToken);

        var roleGrants = roleRows
            .DistinctBy(item => item.RoleId)
            .OrderBy(item => item.Code, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (roleGrants.Length == 0)
        {
            throw new AuthenticationAccountUnavailableException(
                "The user does not have an active role assignment for the selected branch.");
        }

        // Keep this as a List so Contains binds to List<T>.Contains. With newer
        // compilers, long[].Contains can bind to a ReadOnlySpan<long> overload,
        // which EF Core 8 cannot evaluate while extracting query parameters.
        var roleIds = roleGrants.Select(item => item.RoleId).ToList();
        var enabledModuleCodes = (await _moduleAccessResolver.GetEnabledModuleCodesAsync(
            user.SalonId,
            branch.BranchId,
            cancellationToken)).ToList();
        var permissions = await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(item =>
                roleIds.Contains(item.RoleId) &&
                item.Role.SalonId == user.SalonId &&
                item.Permission.IsActive &&
                item.Permission.DeletedAtUtc == null &&
                (item.Permission.ModuleCode == null ||
                 enabledModuleCodes.Contains(item.Permission.ModuleCode)))
            .Select(item => item.Permission.Code)
            .Distinct()
            .OrderBy(code => code)
            .ToArrayAsync(cancellationToken);

        return new AuthenticatedUserResult(
            UserId: user.Id,
            SalonId: user.SalonId,
            DefaultBranchId: defaultBranch.BranchId,
            CurrentBranchId: branch.BranchId,
            FullName: user.FullName,
            UserType: user.UserType,
            Email: user.EmailNormalized,
            Phone: user.PhoneNormalized,
            Roles: roleGrants.Select(item => item.Code).ToArray(),
            Permissions: permissions.Where(code => !DeveloperPermissionBoundary.IsReserved(code)).ToArray(),
            Branches: branches);
    }

    private async Task EnsureAccountIsActiveAsync(
        AppUser user,
        CancellationToken cancellationToken)
    {
        if (!user.IsActive || user.DeletedAtUtc is not null)
        {
            throw new AuthenticationAccountUnavailableException(
                "The user account is inactive.");
        }

        if (!user.Salon.IsActive || user.Salon.DeletedAtUtc is not null)
        {
            throw new AuthenticationAccountUnavailableException(
                "The salon account is inactive.");
        }

        if (user.EmployeeId is long employeeId &&
            !await _dbContext.Employees.AsNoTracking().AnyAsync(item =>
                item.Id == employeeId &&
                item.SalonId == user.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null,
                cancellationToken))
        {
            throw new AuthenticationAccountUnavailableException(
                "The linked employee account is inactive.");
        }

        if (string.Equals(user.UserType, "CUSTOMER", StringComparison.OrdinalIgnoreCase))
        {
            if (user.CustomerId is not long customerId ||
                !await _dbContext.Customers.AsNoTracking().AnyAsync(item =>
                    item.Id == customerId &&
                    item.SalonId == user.SalonId &&
                    item.IsActive &&
                    item.DeletedAtUtc == null,
                    cancellationToken))
                throw new AuthenticationAccountUnavailableException(
                    "The linked customer account is inactive.");
        }
    }

    private sealed record PhoneRules(
        string PhoneCountryCode,
        int? PhoneMaxLength);

    private sealed record RoleGrant(
        long RoleId,
        string Code);
}
