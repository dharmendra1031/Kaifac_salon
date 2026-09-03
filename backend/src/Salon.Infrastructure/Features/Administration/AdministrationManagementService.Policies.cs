using System.Text.RegularExpressions;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private static readonly string[] RequiredConsolePermissions =
    [
        AdministrationPermissionCodes.UsersView,
        AdministrationPermissionCodes.UsersManage,
        AdministrationPermissionCodes.RolesManage,
        AdministrationPermissionCodes.BranchesView,
        AdministrationPermissionCodes.BranchesManage,
        AdministrationPermissionCodes.CurrencyManage,
        AdministrationPermissionCodes.TaxManage,
        AdministrationPermissionCodes.PaymentsManage,
        AdministrationPermissionCodes.LanguagesManage,
        AdministrationPermissionCodes.BranchSettingsManage,
        FoundationSettingsPermissionCodes.NotificationTemplatesManage
    ];

    private static readonly string[] RequiredSalonSettingsPermissions =
    [
        AdministrationPermissionCodes.CurrencyManage,
        AdministrationPermissionCodes.TaxManage,
        AdministrationPermissionCodes.LanguagesManage,
        AdministrationPermissionCodes.BranchSettingsManage
    ];

    private static readonly IReadOnlySet<string> RoundingModes = new HashSet<string>(
        ["HALF_UP", "HALF_EVEN", "DOWN", "UP"],
        StringComparer.OrdinalIgnoreCase);

    private async Task EnsureBranchCanBeDeactivatedAsync(
        AdministrationScope scope,
        long branchId,
        CancellationToken cancellationToken)
    {
        var branchExists = await _dbContext.Branches.AsNoTracking().AnyAsync(
            branch => branch.Id == branchId &&
                      branch.SalonId == scope.SalonId &&
                      branch.DeletedAtUtc == null,
            cancellationToken);
        if (!branchExists)
            throw new AdministrationNotFoundException("Branch was not found.");

        var hasActiveScopedRoles = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.SalonId == scope.SalonId &&
                          assignment.BranchId == branchId &&
                          assignment.ScopeType == AdministrationScopeTypes.Branch &&
                          assignment.IsActive,
            cancellationToken);
        if (hasActiveScopedRoles)
        {
            throw new AdministrationConflictException(
                "Remove active branch-scoped role assignments before deactivating this branch.");
        }

        var hasEnabledTaxRates = await _dbContext.TaxRates.AsNoTracking().AnyAsync(
            rate => rate.BranchId == branchId && rate.IsEnabled,
            cancellationToken);
        if (hasEnabledTaxRates)
        {
            throw new AdministrationConflictException(
                "Disable branch-scoped tax rates before deactivating this branch.");
        }

        var hasActiveNotificationTemplates = await _dbContext.NotificationTemplates.AsNoTracking().AnyAsync(
            template => template.SalonId == scope.SalonId &&
                        template.BranchId == branchId &&
                        template.IsActive &&
                        template.DeletedAtUtc == null,
            cancellationToken);
        if (hasActiveNotificationTemplates)
        {
            throw new AdministrationConflictException(
                "Deactivate branch-scoped notification templates before deactivating this branch.");
        }
    }

    private async Task EnsureRoleCanBeActivatedAsync(
        AdministrationScope scope,
        long roleId,
        CancellationToken cancellationToken)
    {
        var roleState = await _dbContext.Roles.AsNoTracking()
            .Where(role => role.Id == roleId &&
                           role.SalonId == scope.SalonId &&
                           role.DeletedAtUtc == null)
            .Select(role => new { HasPermissions = role.Permissions.Any() })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AdministrationNotFoundException("Role was not found.");

        if (!roleState.HasPermissions)
        {
            throw new AdministrationConflictException(
                "Assign at least one permission before activating this role.");
        }
    }

    private async Task EnsureRoleUpdateKeepsCurrentAdminAccessAsync(
        AdministrationScope scope,
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken)
    {
        var assignedToCurrentUser = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.UserId == scope.UserId &&
                          assignment.SalonId == scope.SalonId &&
                          assignment.RoleId == command.Id &&
                          assignment.IsActive &&
                          assignment.ScopeType == AdministrationScopeTypes.Salon &&
                          assignment.ScopeId == scope.SalonId,
            cancellationToken);
        if (!assignedToCurrentUser)
            return;

        var desiredPermissionCodes = await _dbContext.Permissions.AsNoTracking()
            .Where(permission => command.PermissionIds.Contains(permission.Id) &&
                                 permission.IsActive &&
                                 permission.DeletedAtUtc == null)
            .Select(permission => permission.Code)
            .ToListAsync(cancellationToken);

        var otherRolePermissionCodes = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.RoleId != command.Id &&
                  assignment.IsActive &&
                  assignment.ScopeType == AdministrationScopeTypes.Salon &&
                  assignment.ScopeId == scope.SalonId &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        var effectivePermissions = desiredPermissionCodes
            .Concat(otherRolePermissionCodes)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missingPermissions = RequiredConsolePermissions
            .Where(permission => !effectivePermissions.Contains(permission))
            .ToArray();
        if (missingPermissions.Length > 0)
        {
            throw new AdministrationConflictException(
                $"This role update would remove your own Administration Console access. Missing permissions: {string.Join(", ", missingPermissions)}.");
        }
    }

    private async Task EnsureSalonSettingsPermissionsAsync(
        AdministrationScope scope,
        CancellationToken cancellationToken)
    {
        var grantedPermissions = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking() on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking() on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking() on rolePermission.PermissionId equals permission.Id
            where assignment.UserId == scope.UserId &&
                  assignment.SalonId == scope.SalonId &&
                  assignment.IsActive &&
                  assignment.ScopeType == AdministrationScopeTypes.Salon &&
                  assignment.ScopeId == scope.SalonId &&
                  role.SalonId == scope.SalonId &&
                  role.IsActive &&
                  role.DeletedAtUtc == null &&
                  RequiredSalonSettingsPermissions.Contains(permission.Code) &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken);

        var missingPermissions = RequiredSalonSettingsPermissions
            .Except(grantedPermissions, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (missingPermissions.Length > 0)
        {
            throw new AdministrationAuthorizationException(
                $"Salon-level permissions are required: {string.Join(", ", missingPermissions)}.");
        }
    }

    private static void ValidateSalonSettingsIntegrity(UpdateAdministrationSalonSettingsCommand command)
    {
        if (!CurrencyCodePattern().IsMatch(command.CurrencyCode.Trim()))
            throw Validation("currencyCode", "Currency code must contain exactly three letters.");

        if (!RoundingModes.Contains(command.InvoiceRoundingMode.Trim()))
        {
            throw Validation(
                "invoiceRoundingMode",
                "Rounding mode must be HALF_UP, HALF_EVEN, DOWN or UP.");
        }

        if (command.FiscalYearStartMonth is >= 1 and <= 12)
        {
            var maximumDay = DateTime.DaysInMonth(2001, command.FiscalYearStartMonth);
            if (command.FiscalYearStartDay > maximumDay)
            {
                throw Validation(
                    "fiscalYearStartDay",
                    $"Fiscal start day cannot exceed {maximumDay} for the selected month.");
            }
        }
    }

    private async Task EnsureLanguagesCanBeUpdatedAsync(
        AdministrationScope scope,
        IReadOnlySet<string> enabledCodes,
        CancellationToken cancellationToken)
    {
        var requiredLanguages = await _dbContext.SalonLanguages.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.IsRequired)
            .Select(item => new
            {
                item.Language.Code,
                IsAvailable = item.Language.IsActive && item.Language.DeletedAtUtc == null
            })
            .ToListAsync(cancellationToken);

        var unavailableRequiredCodes = requiredLanguages
            .Where(item => !item.IsAvailable)
            .Select(item => item.Code)
            .OrderBy(item => item)
            .ToArray();
        if (unavailableRequiredCodes.Length > 0)
        {
            throw new AdministrationConflictException(
                $"Required language catalog entries are unavailable: {string.Join(", ", unavailableRequiredCodes)}.");
        }

        var disabledRequiredCodes = requiredLanguages
            .Where(item => !enabledCodes.Contains(item.Code))
            .Select(item => item.Code)
            .OrderBy(item => item)
            .ToArray();
        if (disabledRequiredCodes.Length > 0)
        {
            throw new AdministrationConflictException(
                $"Required salon languages cannot be disabled: {string.Join(", ", disabledRequiredCodes)}.");
        }

        var blockedLanguageCodes = await _dbContext.NotificationTemplates.AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId &&
                           item.IsActive &&
                           item.DeletedAtUtc == null &&
                           !enabledCodes.Contains(item.Language.Code))
            .Select(item => item.Language.Code)
            .Distinct()
            .OrderBy(item => item)
            .ToListAsync(cancellationToken);
        if (blockedLanguageCodes.Count > 0)
        {
            throw new AdministrationConflictException(
                $"Deactivate active notification templates before disabling these languages: {string.Join(", ", blockedLanguageCodes)}.");
        }
    }

    private async Task EnsureCurrentUserDefaultBranchAccessAsync(
        AdministrationScope scope,
        long? preferredBranchId,
        CancellationToken cancellationToken)
    {
        var accesses = await _dbContext.UserBranchAccess
            .Include(access => access.Branch)
            .Where(access => access.UserId == scope.UserId)
            .ToListAsync(cancellationToken);

        var activeAccesses = accesses
            .Where(access => access.IsActive &&
                             access.Branch.SalonId == scope.SalonId &&
                             access.Branch.IsActive &&
                             access.Branch.DeletedAtUtc == null)
            .OrderBy(access => access.Branch.Name)
            .ToList();

        if (activeAccesses.Count == 0)
        {
            var fallbackBranch = await _dbContext.Branches
                .Where(branch => branch.SalonId == scope.SalonId &&
                                 branch.IsActive &&
                                 branch.DeletedAtUtc == null)
                .OrderBy(branch => branch.Name)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AdministrationConflictException("The salon must keep at least one active branch.");

            var fallbackAccess = accesses.SingleOrDefault(access => access.BranchId == fallbackBranch.Id);
            if (fallbackAccess is null)
            {
                fallbackAccess = new UserBranchAccess
                {
                    UserId = scope.UserId,
                    BranchId = fallbackBranch.Id,
                    IsActive = true,
                    IsDefault = true
                };
                _dbContext.UserBranchAccess.Add(fallbackAccess);
                accesses.Add(fallbackAccess);
            }
            else
            {
                fallbackAccess.IsActive = true;
                fallbackAccess.IsDefault = true;
            }
            activeAccesses.Add(fallbackAccess);
        }

        var selectedDefault = activeAccesses.FirstOrDefault(access => access.IsDefault)
            ?? activeAccesses.FirstOrDefault(access => access.BranchId == preferredBranchId)
            ?? activeAccesses[0];
        foreach (var access in accesses)
            access.IsDefault = access == selectedDefault;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    [GeneratedRegex("^[A-Za-z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyCodePattern();
}
