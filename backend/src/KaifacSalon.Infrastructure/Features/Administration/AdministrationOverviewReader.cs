using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Domain.Entities;
using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Features.Administration;

public sealed class AdministrationOverviewReader(
    KaifacSalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
{
    private readonly KaifacSalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<AdministrationOverviewResult> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequireSalonPermissionAsync(
            scope,
            AdministrationPermissionCodes.UsersView,
            cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .Select(item => new AdministrationBranchResult(
                item.Id,
                item.Code,
                item.Name,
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
            .ToListAsync(cancellationToken);

        var roles = await _dbContext.Roles
            .AsNoTracking()
            .Include(item => item.Permissions)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);

        var permissions = await _dbContext.Permissions
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.ModuleCode)
            .ThenBy(item => item.Code)
            .Select(item => new AdministrationPermissionResult(
                item.Id,
                item.Code,
                item.Name,
                item.ModuleCode,
                item.Description))
            .ToListAsync(cancellationToken);

        var users = await _dbContext.AppUsers
            .AsNoTracking()
            .Include(item => item.BranchAccess)
                .ThenInclude(item => item.Branch)
            .Include(item => item.RoleAssignments)
                .ThenInclude(item => item.Role)
            .Include(item => item.RoleAssignments)
                .ThenInclude(item => item.Branch)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.FullName)
            .ToListAsync(cancellationToken);

        var salonSettings = await _dbContext.SalonSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");

        var languages = await _dbContext.Languages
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
            .ToListAsync(cancellationToken);

        var paymentMethods = await _dbContext.SalonPaymentMethods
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
            .ToListAsync(cancellationToken);

        return new AdministrationOverviewResult(
            branches,
            roles.Select(MapRole).ToArray(),
            permissions,
            users.Select(item => MapUser(item, scope.UserId)).ToArray(),
            MapSalonSettings(salonSettings),
            languages,
            paymentMethods);
    }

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

    private static AdministrationUserResult MapUser(AppUser item, Guid currentUserId) => new(
        item.Id,
        item.FullName,
        item.AvatarUrl,
        item.EmailNormalized,
        item.PhoneNormalized,
        item.UserType,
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

    private sealed record AdministrationScope(Guid UserId, Guid SalonId);
}
