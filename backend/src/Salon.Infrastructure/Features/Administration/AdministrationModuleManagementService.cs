using Salon.Application.Abstractions;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed class AdministrationModuleManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IAdministrationModuleManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;

    public async Task<IReadOnlyCollection<AdministrationModuleResult>> GetModulesAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequireManagePermissionAsync(scope, cancellationToken);
        return await ReadModuleSnapshotAsync(_dbContext, scope.SalonId, DateTime.UtcNow, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AdministrationModuleResult>> UpdateModulesAsync(
        UpdateAdministrationModulesCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequireManagePermissionAsync(scope, cancellationToken);

        if (command.Modules.Count == 0)
            throw Validation("modules", "Module settings are required.");

        if (command.Modules.Any(item => item.ModuleId <= 0 || item.VersionNumber <= 0) ||
            command.Modules.Select(item => item.ModuleId).Distinct().Count() != command.Modules.Count)
        {
            throw Validation("modules", "Module settings must contain unique valid identifiers and versions.");
        }

        var now = DateTime.UtcNow;
        var modules = await _dbContext.ModuleCatalog
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
        if (modules.Count != command.Modules.Count ||
            command.Modules.Any(input => modules.All(module => module.Id != input.ModuleId)))
        {
            throw Validation("modules", "Submit the complete active module catalog.");
        }

        var settings = await _dbContext.SalonModuleSettings
            .Where(item => item.SalonId == scope.SalonId)
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        var entitlements = await _dbContext.SalonModuleEntitlements
            .AsNoTracking()
            .Where(item => item.SalonId == scope.SalonId)
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        EnsureConfiguration(modules, settings, entitlements);

        var moduleIds = modules.Select(module => module.Id).ToList();
        var dependencies = await _dbContext.ModuleDependencies
            .AsNoTracking()
            .Where(item => moduleIds.Contains(item.ModuleId) && moduleIds.Contains(item.DependsOnModuleId))
            .Select(item => new { item.ModuleId, item.DependsOnModuleId })
            .ToListAsync(cancellationToken);

        var desired = command.Modules.ToDictionary(item => item.ModuleId, item => item.IsEnabled);
        var modulesById = modules.ToDictionary(item => item.Id);

        foreach (var module in modules)
        {
            if (module.IsCore && !desired[module.Id])
                throw Validation("modules", $"Core module '{module.Name}' cannot be disabled.");

            if (desired[module.Id] && !IsEntitled(entitlements[module.Id], now))
                throw Validation("modules", $"Module '{module.Name}' is not currently entitled.");
        }

        foreach (var dependency in dependencies)
        {
            if (desired[dependency.ModuleId] && !desired.GetValueOrDefault(dependency.DependsOnModuleId))
            {
                var module = modulesById[dependency.ModuleId];
                var required = modulesById.GetValueOrDefault(dependency.DependsOnModuleId);
                throw Validation(
                    "modules",
                    $"Module '{module.Name}' requires '{required?.Name ?? "an unavailable module"}'.");
            }
        }

        var changedCodes = new List<string>();
        foreach (var input in command.Modules)
        {
            var setting = settings[input.ModuleId];
            if (setting.IsEnabled == input.IsEnabled) continue;

            if (setting.VersionNumber != input.VersionNumber)
                throw new AdministrationConcurrencyException();

            _dbContext.Entry(setting).Property(item => item.VersionNumber).OriginalValue = input.VersionNumber;
            setting.IsEnabled = input.IsEnabled;
            setting.UpdatedByUserId = scope.UserId;
            changedCodes.Add(modulesById[input.ModuleId].Code);
        }

        if (changedCodes.Count > 0)
        {
            _dbContext.AuditLogs.Add(new AuditLog
            {
                SalonId = scope.SalonId,
                BranchId = _currentUserContext.BranchId,
                UserId = scope.UserId,
                Action = "SALON_MODULES_UPDATED",
                EntityName = nameof(SalonModuleSetting),
                EntityId = scope.SalonId.ToString(),
                MetadataJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    Modules = changedCodes.Order(StringComparer.OrdinalIgnoreCase).ToArray()
                })
            });

            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new AdministrationConcurrencyException();
            }
        }

        return await ReadModuleSnapshotAsync(_dbContext, scope.SalonId, now, cancellationToken);
    }

    public static async Task<IReadOnlyCollection<AdministrationModuleResult>> ReadModuleSnapshotAsync(
        SalonDbContext dbContext,
        long salonId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var modules = await dbContext.ModuleCatalog
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);
        var settings = await dbContext.SalonModuleSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        var entitlements = await dbContext.SalonModuleEntitlements
            .AsNoTracking()
            .Where(item => item.SalonId == salonId)
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        EnsureConfiguration(modules, settings, entitlements);

        var moduleIds = modules.Select(item => item.Id).ToList();
        var moduleCodes = modules.ToDictionary(item => item.Id, item => item.Code);
        var dependencies = await dbContext.ModuleDependencies
            .AsNoTracking()
            .Where(item => moduleIds.Contains(item.ModuleId) && moduleIds.Contains(item.DependsOnModuleId))
            .ToListAsync(cancellationToken);
        var requiredCodes = dependencies
            .GroupBy(item => item.ModuleId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyCollection<string>)group
                    .Select(item => moduleCodes[item.DependsOnModuleId])
                    .Order(StringComparer.OrdinalIgnoreCase)
                    .ToArray());

        return modules.Select(module =>
        {
            var setting = settings[module.Id];
            return new AdministrationModuleResult(
                module.Id,
                module.Code,
                module.Name,
                module.Description,
                module.IsCore,
                IsEntitled(entitlements[module.Id], now),
                setting.IsEnabled,
                requiredCodes.GetValueOrDefault(module.Id) ?? Array.Empty<string>(),
                setting.VersionNumber);
        }).ToArray();
    }

    private async Task RequireManagePermissionAsync(
        Scope scope,
        CancellationToken cancellationToken)
    {
        var allowed = await (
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
                  permission.Code == AdministrationModulePermissionCodes.Manage &&
                  permission.IsActive &&
                  permission.DeletedAtUtc == null
            select permission.Id).AnyAsync(cancellationToken);

        if (!allowed)
        {
            throw new AdministrationAuthorizationException(
                $"Salon-level permission '{AdministrationModulePermissionCodes.Manage}' is required.");
        }
    }

    private static void EnsureConfiguration(
        IReadOnlyCollection<ModuleCatalog> modules,
        IReadOnlyDictionary<long, SalonModuleSetting> settings,
        IReadOnlyDictionary<long, SalonModuleEntitlement> entitlements)
    {
        if (modules.Any(module => !settings.ContainsKey(module.Id) || !entitlements.ContainsKey(module.Id)))
        {
            throw new AdministrationConflictException(
                "Salon module configuration is incomplete. Run foundation setup repair before changing modules.");
        }
    }

    private static bool IsEntitled(SalonModuleEntitlement entitlement, DateTime now) =>
        entitlement.IsAllowed &&
        (!entitlement.StartsAtUtc.HasValue || entitlement.StartsAtUtc.Value <= now) &&
        (!entitlement.EndsAtUtc.HasValue || entitlement.EndsAtUtc.Value >= now);

    private Scope GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
        {
            throw new AdministrationAuthenticationException();
        }

        return new Scope(userId, salonId);
    }

    private static AdministrationValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private sealed record Scope(long UserId, long SalonId);
}
