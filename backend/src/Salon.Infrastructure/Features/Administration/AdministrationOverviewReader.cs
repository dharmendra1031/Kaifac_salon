using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Features.Configuration;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed class AdministrationOverviewReader(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    ModuleAccessResolver moduleAccessResolver)
{
    private static readonly string[] ConsolePermissions =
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

    private static readonly string[] SettingsPermissions =
    [
        AdministrationPermissionCodes.CurrencyManage,
        AdministrationPermissionCodes.TaxManage,
        AdministrationPermissionCodes.PaymentsManage,
        AdministrationPermissionCodes.LanguagesManage,
        AdministrationPermissionCodes.BranchSettingsManage,
        FoundationSettingsPermissionCodes.NotificationTemplatesManage
    ];

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly ModuleAccessResolver _moduleAccessResolver = moduleAccessResolver;

    public async Task<AdministrationOverviewResult> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        var grantedPermissions = await GetSalonPermissionCodesAsync(scope, cancellationToken);
        if (!grantedPermissions.Overlaps(ConsolePermissions))
        {
            throw new AdministrationAuthorizationException(
                "A salon-level Administration Console permission is required.");
        }

        var canViewUsers = grantedPermissions.Contains(AdministrationPermissionCodes.UsersView);
        var canManageRoles = grantedPermissions.Contains(AdministrationPermissionCodes.RolesManage);
        var canViewBranches =
            grantedPermissions.Contains(AdministrationPermissionCodes.BranchesView) ||
            grantedPermissions.Contains(AdministrationPermissionCodes.BranchesManage) ||
            canViewUsers;
        var canViewSettings = grantedPermissions.Overlaps(SettingsPermissions);

        IReadOnlyCollection<AdministrationBranchResult> branches = canViewBranches
            ? await _dbContext.Branches
                .AsNoTracking()
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                //.OrderBy(item => item.Name)
                .OrderBy(item => item.Id)
                .Select(item => new AdministrationBranchResult(
                    item.Id,
                    item.Code,
                    item.Name,
                    item.PosNo,
                    item.CoverImageUrl,
                    item.GalleryImageUrlsJson,
                    item.Phone,
                    item.Email,
                    item.AddressLine1,
                    item.AddressLine2,
                    item.Locality,
                    item.AdministrativeArea,
                    item.PostalCode,
                    item.CountryCode,
                    item.TimeZoneId,
                    item.IsActive,
                    item.VersionNumber))
                .ToListAsync(cancellationToken)
            : Array.Empty<AdministrationBranchResult>();

        IReadOnlyCollection<Role> roles = canManageRoles || canViewUsers
            ? await _dbContext.Roles
                .AsNoTracking()
                .Include(item => item.Permissions)
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                .OrderBy(item => item.Name)
                .ToListAsync(cancellationToken)
            : Array.Empty<Role>();

        IReadOnlyCollection<AdministrationPermissionResult> permissions =
            Array.Empty<AdministrationPermissionResult>();
        if (canManageRoles)
        {
            var roleEditorBranchId = _currentUserContext.BranchId ?? await _dbContext.Branches
                .AsNoTracking()
                .Where(branch => branch.SalonId == scope.SalonId &&
                                 branch.IsActive && branch.DeletedAtUtc == null)
                .Select(branch => branch.Id)
                .FirstOrDefaultAsync(cancellationToken);
            var availableModules = await _moduleAccessResolver.GetEnabledModuleCodesAsync(
                scope.SalonId, roleEditorBranchId, cancellationToken);

            var permissionRows = await _dbContext.Permissions
                .AsNoTracking()
                .Where(item => item.IsActive && item.DeletedAtUtc == null)
                .OrderBy(item => item.ModuleCode)
                .ThenBy(item => item.Code)
                .Select(item => new
                {
                    item.Id,
                    item.Code,
                    item.Name,
                    item.ModuleCode,
                    item.Description
                })
                .ToListAsync(cancellationToken);

            permissions = permissionRows
                .Where(item => !DeveloperPermissionBoundary.IsReserved(item.Code))
                .Select(item => new AdministrationPermissionResult(
                    item.Id,
                    item.Code,
                    item.Name,
                    item.ModuleCode,
                    item.Description,
                    AdministrationPermissionPrerequisites.GetRequired(item.Code))
                {
                    IsAvailable = item.ModuleCode is null || availableModules.Contains(item.ModuleCode)
                })
                .ToArray();
        }

        IReadOnlyCollection<AppUser> users = canViewUsers
            ? await _dbContext.AppUsers
                .AsNoTracking()
                .Include(item => item.BranchAccess)
                    .ThenInclude(item => item.Branch)
                .Include(item => item.RoleAssignments)
                    .ThenInclude(item => item.Role)
                .Include(item => item.RoleAssignments)
                    .ThenInclude(item => item.Branch)
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                .OrderBy(item => item.FullName)
                .ToListAsync(cancellationToken)
            : Array.Empty<AppUser>();

        IReadOnlyCollection<EmployeeProfile> employees = canViewUsers
            ? await _dbContext.Employees
                .AsNoTracking()
                .Include(item => item.BranchAssignments.Where(assignment =>
                    assignment.IsActive && assignment.DeletedAtUtc == null))
                .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
                .OrderBy(item => item.NameEnglish)
                .ThenBy(item => item.Code)
                .ToListAsync(cancellationToken)
            : Array.Empty<EmployeeProfile>();

        var salonSettings = await _dbContext.SalonSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");

        IReadOnlyCollection<AdministrationLanguageResult> languages = canViewSettings
            ? await _dbContext.Languages
                .AsNoTracking()
                .Where(item => item.IsActive && item.DeletedAtUtc == null)
                .GroupJoin(
                    _dbContext.SalonLanguages.AsNoTracking()
                        .Where(item => item.SalonId == scope.SalonId),
                    language => language.Id,
                    salonLanguage => salonLanguage.LanguageId,
                    (language, selections) => new
                    {
                        Language = language,
                        Selection = selections.FirstOrDefault()
                    })
                .OrderBy(item => item.Language.Name)
                .Select(item => new AdministrationLanguageResult(
                    item.Language.Id,
                    item.Language.Code,
                    item.Language.Name,
                    item.Language.NativeName,
                    item.Language.IsRightToLeft,
                    item.Selection != null && item.Selection.IsEnabled,
                    item.Selection != null && item.Selection.IsDefault,
                    item.Selection != null && item.Selection.IsRequired))
                .ToListAsync(cancellationToken)
            : Array.Empty<AdministrationLanguageResult>();

        IReadOnlyCollection<AdministrationPaymentMethodResult> paymentMethods = canViewSettings
            ? await _dbContext.SalonPaymentMethods
                .AsNoTracking()
                .Where(item => item.SalonId == scope.SalonId)
                .OrderBy(item => item.DisplayOrder)
                .ThenBy(item => item.DisplayName)
                .Select(item => new AdministrationPaymentMethodResult(
                    item.PaymentMethodId,
                    item.PaymentMethod.Code,
                    item.PaymentMethod.Name,
                    item.DisplayName,
                    item.DisplayOrder,
                    item.IsEnabled,
                    item.ProviderCode,
                    item.SecretReference,
                    item.VersionNumber))
                .ToListAsync(cancellationToken)
            : Array.Empty<AdministrationPaymentMethodResult>();

        var linkedUsers = users
            .Where(item => item.EmployeeId.HasValue)
            .ToDictionary(item => item.EmployeeId!.Value, item => item.Id);
        var employeeOptions = employees
            .Select(item => new AdministrationEmployeeOptionResult(
                item.Id,
                item.Code,
                item.NameEnglish,
                item.EmailNormalized,
                item.MobileNormalized,
                item.IsActive,
                item.BranchAssignments
                    .Select(assignment => assignment.BranchId)
                    .Distinct()
                    .Order()
                    .ToArray(),
                linkedUsers.TryGetValue(item.Id, out var linkedUserId) ? linkedUserId : null))
            .ToArray();

        return new AdministrationOverviewResult(
            branches,
            roles.Select(MapRole).ToArray(),
            permissions,
            users.Select(item => MapUser(item, scope.UserId)).ToArray(),
            MapSalonSettings(salonSettings),
            languages,
            paymentMethods,
            employeeOptions);
    }

    private async Task<HashSet<string>> GetSalonPermissionCodesAsync(
        AdministrationScope scope,
        CancellationToken cancellationToken) =>
        (await (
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
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Code)
            .Distinct()
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private AdministrationScope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new AdministrationAuthenticationException();
        }

        return new AdministrationScope(userId, salonId);
    }

    private static AdministrationRoleResult MapRole(Role item) => new(
        item.Id,
        item.Code,
        item.Name,
        item.Description,
        item.Permissions
            .Select(value => value.PermissionId)
            .Order()
            .ToArray(),
        string.Equals(item.Code, "OWNER", StringComparison.OrdinalIgnoreCase),
        item.IsActive,
        item.VersionNumber);

    private static AdministrationUserResult MapUser(AppUser item, long currentUserId) => new(
        item.Id,
        item.FullName,
        item.AvatarUrl,
        item.EmailNormalized,
        item.PhoneNormalized,
        item.UserType,
        item.EmployeeId,
        item.Id == currentUserId,
        item.IsActive,
        item.VersionNumber,
        item.BranchAccess
            .OrderByDescending(value => value.IsDefault)
            .ThenBy(value => value.Branch.Name)
            .Select(value => new AdministrationUserBranchResult(
                value.BranchId,
                value.Branch.Code,
                value.Branch.Name,
                value.IsDefault,
                value.IsActive))
            .ToArray(),
        item.RoleAssignments
            .OrderBy(value => value.Role.Name)
            .Select(value => new AdministrationUserRoleResult(
                value.Id,
                value.RoleId,
                value.Role.Code,
                value.Role.Name,
                value.ScopeType,
                value.ScopeId,
                value.BranchId,
                value.Branch?.Name,
                value.IsActive))
            .ToArray());

    private static AdministrationSalonSettingsResult MapSalonSettings(SalonSettings item) => new(
        null,
        item.CountryCode,
        item.CurrencyCode,
        item.CurrencySymbol,
        item.CurrencyDecimalDigits,
        item.TimeZoneId,
        item.DefaultLanguageCode,
        item.DateFormat,
        item.TimeFormat,
        item.WeekStartDay,
        item.FiscalYearStartMonth,
        item.FiscalYearStartDay,
        item.InvoiceRoundingMode,
        item.InvoiceRoundingDecimalDigits,
        item.IsTaxEnabled,
        item.PricesIncludeTax,
        item.VersionNumber);

    private sealed record AdministrationScope(long UserId, long SalonId);
}
