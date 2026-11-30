using System.Globalization;
using System.Security.Claims;
using Salon.Application.Common.Security;
using Salon.Infrastructure.Features.Configuration;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Api.Authentication;

public sealed class JwtSessionValidator(
    SalonDbContext dbContext,
    ModuleAccessResolver moduleAccessResolver)
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ModuleAccessResolver _moduleAccessResolver = moduleAccessResolver;

    public async Task<bool> IsValidAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetPositiveLongClaim(principal, "sub", out var userId) ||
            !TryGetPositiveLongClaim(principal, "salon_id", out var salonId) ||
            !TryGetPositiveLongClaim(principal, "branch_id", out var branchId) ||
            !TryGetPositiveIntClaim(principal, "auth_version", out var authVersion))
        {
            return false;
        }

        var activeUser = await _dbContext.AppUsers
            .AsNoTracking()
            .Where(user =>
                user.Id == userId &&
                user.SalonId == salonId &&
                user.AuthVersion == authVersion &&
                user.IsActive &&
                user.DeletedAtUtc == null &&
                user.Salon.IsActive &&
                user.Salon.DeletedAtUtc == null &&
                (user.EmployeeId == null ||
                 _dbContext.Employees.Any(employee =>
                     employee.Id == user.EmployeeId &&
                     employee.SalonId == user.SalonId &&
                     employee.IsActive &&
                     employee.DeletedAtUtc == null)) &&
                (user.UserType != "CUSTOMER" ||
                 (user.CustomerId != null &&
                  _dbContext.Customers.Any(customer =>
                      customer.Id == user.CustomerId &&
                      customer.SalonId == user.SalonId &&
                      customer.IsActive &&
                      customer.DeletedAtUtc == null))))
            .Select(user => new { user.EmployeeId })
            .SingleOrDefaultAsync(cancellationToken);

        if (activeUser is null)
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

        if (activeUser.EmployeeId is long employeeId)
        {
            var employeeBranchIsAccessible = await _dbContext.EmployeeBranchAssignments
                .AsNoTracking()
                .AnyAsync(assignment =>
                    assignment.SalonId == salonId &&
                    assignment.EmployeeId == employeeId &&
                    assignment.BranchId == branchId &&
                    assignment.IsActive &&
                    assignment.DeletedAtUtc == null &&
                    assignment.Branch.IsActive &&
                    assignment.Branch.DeletedAtUtc == null,
                    cancellationToken);
            if (!employeeBranchIsAccessible)
            {
                return false;
            }
        }

        var roleIds = await _dbContext.UserRoleAssignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.UserId == userId &&
                assignment.SalonId == salonId &&
                assignment.IsActive &&
                assignment.Role.SalonId == salonId &&
                assignment.Role.IsActive &&
                assignment.Role.DeletedAtUtc == null &&
                ((assignment.ScopeType == "SALON" && assignment.ScopeId == salonId) ||
                 (assignment.ScopeType == "BRANCH" && assignment.ScopeId == branchId)))
            .Select(assignment => assignment.RoleId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (roleIds.Count == 0)
        {
            return false;
        }

        var enabledModuleCodes = (await _moduleAccessResolver.GetEnabledModuleCodesAsync(
            salonId,
            branchId,
            cancellationToken)).ToList();
        var currentPermissions = await _dbContext.RolePermissions
            .AsNoTracking()
            .Where(assignment =>
                roleIds.Contains(assignment.RoleId) &&
                assignment.Permission.IsActive &&
                assignment.Permission.DeletedAtUtc == null &&
                (assignment.Permission.ModuleCode == null ||
                 enabledModuleCodes.Contains(assignment.Permission.ModuleCode)))
            .Select(assignment => assignment.Permission.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var tokenPermissions = principal.FindAll("permission")
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToHashSet(StringComparer.Ordinal);

        return tokenPermissions.SetEquals(
            currentPermissions.Where(code => !DeveloperPermissionBoundary.IsReserved(code)));
    }

    private static bool TryGetPositiveLongClaim(
        ClaimsPrincipal principal,
        string claimType,
        out long value)
    {
        var claimValue = principal.FindFirstValue(claimType);
        return long.TryParse(
                   claimValue,
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out value) &&
               value > 0;
    }

    private static bool TryGetPositiveIntClaim(
        ClaimsPrincipal principal,
        string claimType,
        out int value)
    {
        var claimValue = principal.FindFirstValue(claimType);
        return int.TryParse(
                   claimValue,
                   NumberStyles.None,
                   CultureInfo.InvariantCulture,
                   out value) &&
               value > 0;
    }
}
