using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Configuration;

public sealed class ModuleAccessResolver(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<HashSet<string>> GetEnabledModuleCodesAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken = default)
    {
        var modules = await _dbContext.ModuleCatalog
            .AsNoTracking()
            .Where(item => item.IsActive && item.DeletedAtUtc == null)
            .Select(item => new { item.Id, item.Code })
            .ToListAsync(cancellationToken);
        if (modules.Count == 0) return [];

        var moduleIds = modules.Select(item => item.Id).ToList();
        var settings = await _dbContext.SalonModuleSettings
            .AsNoTracking()
            .Where(item => item.SalonId == salonId && moduleIds.Contains(item.ModuleId))
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        var entitlements = await _dbContext.SalonModuleEntitlements
            .AsNoTracking()
            .Where(item => item.SalonId == salonId && moduleIds.Contains(item.ModuleId))
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        var overrides = await _dbContext.BranchModuleOverrides
            .AsNoTracking()
            .Where(item => item.BranchId == branchId && moduleIds.Contains(item.ModuleId))
            .ToDictionaryAsync(item => item.ModuleId, cancellationToken);
        var dependencies = await _dbContext.ModuleDependencies
            .AsNoTracking()
            .Where(item => moduleIds.Contains(item.ModuleId))
            .Select(item => new { item.ModuleId, item.DependsOnModuleId })
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var enabledIds = modules
            .Where(module =>
            {
                if (!settings.TryGetValue(module.Id, out var setting) ||
                    !entitlements.TryGetValue(module.Id, out var entitlement) ||
                    !IsEntitled(entitlement.IsAllowed, entitlement.StartsAtUtc, entitlement.EndsAtUtc, now))
                {
                    return false;
                }

                return overrides.TryGetValue(module.Id, out var branchOverride) &&
                       branchOverride.OverrideSalonSetting
                    ? branchOverride.IsEnabled
                    : setting.IsEnabled;
            })
            .Select(module => module.Id)
            .ToHashSet();

        bool changed;
        do
        {
            changed = false;
            foreach (var moduleId in enabledIds.ToArray())
            {
                if (dependencies.Any(item =>
                        item.ModuleId == moduleId && !enabledIds.Contains(item.DependsOnModuleId)))
                {
                    enabledIds.Remove(moduleId);
                    changed = true;
                }
            }
        } while (changed);

        return modules
            .Where(module => enabledIds.Contains(module.Id))
            .Select(module => module.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsEntitled(
        bool isAllowed,
        DateTime? startsAtUtc,
        DateTime? endsAtUtc,
        DateTime now) =>
        isAllowed &&
        (!startsAtUtc.HasValue || startsAtUtc.Value <= now) &&
        (!endsAtUtc.HasValue || endsAtUtc.Value >= now);
}
