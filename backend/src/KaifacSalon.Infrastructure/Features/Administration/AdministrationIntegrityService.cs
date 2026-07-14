using System.Text.RegularExpressions;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Administration;

public sealed partial class AdministrationIntegrityService(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    BranchLifecycleAdministrationService innerService)
    : IAdministrationManagementService
{
    private static readonly IReadOnlySet<string> RoundingModes = new HashSet<string>(
        ["HALF_UP", "HALF_EVEN", "DOWN", "UP"],
        StringComparer.OrdinalIgnoreCase);

    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly BranchLifecycleAdministrationService _innerService = innerService;

    public Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default) =>
        _innerService.GetOverviewAsync(cancellationToken);

    public Task<AdministrationBranchResult> CreateBranchAsync(
        CreateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateBranchAsync(command, cancellationToken);

    public Task<AdministrationBranchResult> UpdateBranchAsync(
        UpdateAdministrationBranchCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateBranchAsync(command, cancellationToken);

    public async Task<AdministrationBranchResult> ChangeBranchStatusAsync(
        ChangeAdministrationBranchStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        if (command.IsActive)
        {
            return await _innerService.ChangeBranchStatusAsync(command, cancellationToken);
        }

        var scope = GetScope();
        await RequireSalonPermissionAsync(
            scope,
            AdministrationPermissionCodes.BranchesManage,
            cancellationToken);

        var branchExists = await _dbContext.Branches.AsNoTracking().AnyAsync(
            branch => branch.Id == command.Id &&
                      branch.SalonId == scope.SalonId &&
                      branch.DeletedAtUtc == null,
            cancellationToken);
        if (!branchExists)
        {
            throw new AdministrationNotFoundException("Branch was not found.");
        }

        var hasActiveScopedRoles = await _dbContext.UserRoleAssignments.AsNoTracking().AnyAsync(
            assignment => assignment.SalonId == scope.SalonId &&
                          assignment.BranchId == command.Id &&
                          assignment.ScopeType == AdministrationScopeTypes.Branch &&
                          assignment.IsActive,
            cancellationToken);
        if (hasActiveScopedRoles)
        {
            throw new AdministrationConflictException(
                "Remove active branch-scoped role assignments before deactivating this branch.");
        }

        var hasEnabledTaxRates = await _dbContext.TaxRates.AsNoTracking().AnyAsync(
            rate => rate.BranchId == command.Id && rate.IsEnabled,
            cancellationToken);
        if (hasEnabledTaxRates)
        {
            throw new AdministrationConflictException(
                "Disable branch-scoped tax rates before deactivating this branch.");
        }

        var hasActiveNotificationTemplates = await _dbContext.NotificationTemplates.AsNoTracking().AnyAsync(
            template => template.SalonId == scope.SalonId &&
                        template.BranchId == command.Id &&
                        template.IsActive &&
                        template.DeletedAtUtc == null,
            cancellationToken);
        if (hasActiveNotificationTemplates)
        {
            throw new AdministrationConflictException(
                "Deactivate branch-scoped notification templates before deactivating this branch.");
        }

        return await _innerService.ChangeBranchStatusAsync(command, cancellationToken);
    }

    public Task<AdministrationRoleResult> CreateRoleAsync(
        CreateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateRoleAsync(command, cancellationToken);

    public Task<AdministrationRoleResult> UpdateRoleAsync(
        UpdateAdministrationRoleCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateRoleAsync(command, cancellationToken);

    public async Task<AdministrationRoleResult> ChangeRoleStatusAsync(
        ChangeAdministrationRoleStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        if (command.IsActive)
        {
            var scope = GetScope();
            await RequireSalonPermissionAsync(
                scope,
                AdministrationPermissionCodes.RolesManage,
                cancellationToken);

            var roleState = await _dbContext.Roles.AsNoTracking()
                .Where(role => role.Id == command.Id &&
                               role.SalonId == scope.SalonId &&
                               role.DeletedAtUtc == null)
                .Select(role => new
                {
                    HasPermissions = role.Permissions.Any()
                })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new AdministrationNotFoundException("Role was not found.");

            if (!roleState.HasPermissions)
            {
                throw new AdministrationConflictException(
                    "Assign at least one permission before activating this role.");
            }
        }

        return await _innerService.ChangeRoleStatusAsync(command, cancellationToken);
    }

    public Task<AdministrationUserResult> CreateUserAsync(
        CreateAdministrationUserCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.CreateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> UpdateUserAsync(
        UpdateAdministrationUserCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdateUserAsync(command, cancellationToken);

    public Task<AdministrationUserResult> ChangeUserStatusAsync(
        ChangeAdministrationUserStatusCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.ChangeUserStatusAsync(command, cancellationToken);

    public Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(
        UpdateAdministrationSalonSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);

        if (!CurrencyCodePattern().IsMatch(command.CurrencyCode.Trim()))
        {
            throw Validation("currencyCode", "Currency code must contain exactly three letters.");
        }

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

        return _innerService.UpdateSalonSettingsAsync(command, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(
        UpdateAdministrationLanguagesCommand command,
        CancellationToken cancellationToken = default)
    {
        AdministrationValidators.ValidateAndThrow(command);
        var scope = GetScope();
        await RequireSalonPermissionAsync(
            scope,
            AdministrationPermissionCodes.LanguagesManage,
            cancellationToken);

        var enabledCodes = command.EnabledLanguageCodes
            .Select(item => item.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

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

        var blockedLanguageCodes = await _dbContext.NotificationTemplates
            .AsNoTracking()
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

        return await _innerService.UpdateLanguagesAsync(command, cancellationToken);
    }

    public Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(
        UpdateAdministrationPaymentMethodsCommand command,
        CancellationToken cancellationToken = default) =>
        _innerService.UpdatePaymentMethodsAsync(command, cancellationToken);

    private async Task RequireSalonPermissionAsync(
        AdministrationScope scope,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        var allowed = await (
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
                  permission.Code == permissionCode &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Id)
            .AnyAsync(cancellationToken);

        if (!allowed)
        {
            throw new AdministrationAuthorizationException(
                $"Salon-level permission '{permissionCode}' is required.");
        }
    }

    private AdministrationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not Guid userId ||
            _currentUserContext.SalonId is not Guid salonId)
        {
            throw new AdministrationAuthenticationException();
        }

        return new AdministrationScope(userId, salonId);
    }

    private static AdministrationValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    [GeneratedRegex("^[A-Za-z]{3}$", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyCodePattern();

    private sealed record AdministrationScope(Guid UserId, Guid SalonId);
}
