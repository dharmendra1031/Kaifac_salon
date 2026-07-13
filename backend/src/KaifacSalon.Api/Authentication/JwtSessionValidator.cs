using System.Security.Claims;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Api.Authentication;

public sealed class JwtSessionValidator(KaifacSalonDbContext dbContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;

    public async Task<bool> IsValidAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetGuidClaim(principal, "sub", out var userId) ||
            !TryGetGuidClaim(principal, "salon_id", out var salonId) ||
            !TryGetGuidClaim(principal, "branch_id", out var branchId))
        {
            return false;
        }

        var userIsActive = await _dbContext.AppUsers
            .AsNoTracking()
            .AnyAsync(user =>
                user.Id == userId &&
                user.SalonId == salonId &&
                user.IsActive &&
                user.DeletedAtUtc == null &&
                user.Salon.IsActive &&
                user.Salon.DeletedAtUtc == null,
                cancellationToken);

        if (!userIsActive)
        {
            return false;
        }

        var branchIsAccessible = await _dbContext.UserBranchAccess
            .AsNoTracking()
            .AnyAsync(access =>
                access.UserId == userId &&
                access.BranchId == branchId &&
                access.IsActive &&
                access.Branch.SalonId == salonId &&
                access.Branch.IsActive &&
                access.Branch.DeletedAtUtc == null,
                cancellationToken);

        if (!branchIsAccessible)
        {
            return false;
        }

        var roleGrants = await _dbContext.UserRoleAssignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.UserId == userId &&
                assignment.SalonId == salonId &&
                assignment.IsActive &&
                assignment.Role.IsActive &&
                assignment.Role.DeletedAtUtc == null &&
                ((assignment.ScopeType == "SALON" && assignment.ScopeId == salonId) ||
                 (assignment.ScopeType == "BRANCH" && assignment.ScopeId == branchId)))
            .Select(assignment => new
            {
                assignment.RoleId,
                assignment.Role.Code
            })
            .Distinct()
            .ToListAsync(cancellationToken);

        if (roleGrants.Count == 0)
        {
            return false;
        }

        var roleIds = roleGrants.Select(role => role.RoleId).ToArray();
        var currentPermissions = await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(assignment =>
                roleIds.Contains(assignment.RoleId) &&
                assignment.Permission.IsActive &&
                assignment.Permission.DeletedAtUtc == null)
            .Select(assignment => assignment.Permission.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var tokenPermissions = principal.FindAll("permission")
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToHashSet(StringComparer.Ordinal);

        if (!tokenPermissions.SetEquals(currentPermissions))
        {
            return false;
        }

        var tokenRoles = principal.FindAll("role")
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var currentRoles = roleGrants
            .Select(role => role.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return tokenRoles.SetEquals(currentRoles);
    }

    private static bool TryGetGuidClaim(
        ClaimsPrincipal principal,
        string claimType,
        out Guid value)
    {
        var claimValue = principal.FindFirstValue(claimType);
        return Guid.TryParse(claimValue, out value);
    }
}
