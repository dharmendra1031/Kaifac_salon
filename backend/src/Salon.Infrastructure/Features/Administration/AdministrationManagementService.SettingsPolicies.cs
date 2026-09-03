using System.Text.RegularExpressions;
using Salon.Application.Features.Administration;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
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

    private async Task EnsureSalonSettingsPermissionsAsync(
        AdministrationScope scope,
        CancellationToken cancellationToken)
    {
        var grantedPermissions = await (
            from assignment in _dbContext.UserRoleAssignments.AsNoTracking()
            join role in _dbContext.Roles.AsNoTracking()
                on assignment.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions.AsNoTracking()
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions.AsNoTracking()
                on rolePermission.PermissionId equals permission.Id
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

    private static void ValidateSalonSettingsIntegrity(
        UpdateAdministrationSalonSettingsCommand command)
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

    [GeneratedRegex("^[A-Za-z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyCodePattern();
}
