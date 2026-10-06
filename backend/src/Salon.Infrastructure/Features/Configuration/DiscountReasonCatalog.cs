using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Configuration;

internal static class DiscountReasonCatalog
{
    internal const string Key = "pos.discount_reasons";

    internal static async Task<string[]> ReadAsync(
        SalonDbContext db, long salonId, long branchId, CancellationToken token)
    {
        var definition = await db.SettingDefinitions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Key == Key && item.IsActive &&
                item.DeletedAtUtc == null, token);
        if (definition is null) return [];

        var branchJson = await db.BranchSettingValues.AsNoTracking()
            .Where(item => item.BranchId == branchId && item.SettingDefinitionId == definition.Id)
            .Select(item => item.ValueJson)
            .SingleOrDefaultAsync(token);
        var salonJson = await db.SalonSettingValues.AsNoTracking()
            .Where(item => item.SalonId == salonId && item.SettingDefinitionId == definition.Id)
            .Select(item => item.ValueJson)
            .SingleOrDefaultAsync(token);
        return JsonSerializer.Deserialize<string[]>(branchJson ?? salonJson ??
            definition.DefaultValueJson ?? "[]") ?? [];
    }
}
