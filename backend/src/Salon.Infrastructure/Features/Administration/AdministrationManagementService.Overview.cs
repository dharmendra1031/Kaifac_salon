using Salon.Application.Features.Administration;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public async Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequireSalonPermissionAsync(scope, AdministrationPermissionCodes.UsersView, cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .Select(item => MapBranch(item))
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
                item.Id, item.Code, item.Name, item.ModuleCode, item.Description))
            .ToListAsync(cancellationToken);

        var users = await UserQuery(asTracking: false)
            .Where(item => item.SalonId == scope.SalonId && item.DeletedAtUtc == null)
            .OrderBy(item => item.FullName)
            .ToListAsync(cancellationToken);

        var salonSettings = await _dbContext.SalonSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.SalonId == scope.SalonId, cancellationToken)
            ?? throw new AdministrationConflictException("Salon settings are not configured.");
        var salonLogoUrl = await _dbContext.Salons.AsNoTracking()
            .Where(item => item.Id == scope.SalonId)
            .Select(item => item.LogoUrl)
            .SingleAsync(cancellationToken);

        var languages = await GetLanguagesAsync(scope.SalonId, cancellationToken);
        var paymentMethods = await GetPaymentMethodsAsync(scope.SalonId, cancellationToken);

        return new AdministrationOverviewResult(
            branches,
            roles.Select(MapRole).ToArray(),
            permissions,
            users.Select(item => MapUser(item, scope.UserId)).ToArray(),
            MapSalonSettings(salonSettings, salonLogoUrl),
            languages,
            paymentMethods);
    }
}
