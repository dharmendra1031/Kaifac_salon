using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Configuration;

public sealed record BranchFeaturePolicy(
    bool CashRegisterRequired,
    bool AppointmentsEnabled,
    bool EmployeeAvailabilityEnabled,
    bool EmployeeShiftsEnabled);

internal static class BranchFeaturePolicyReader
{
    internal const string CashRegisterRequiredKey = "pos.cash_register_required";
    internal const string AppointmentsEnabledKey = "appointments.enabled";
    internal const string EmployeeAvailabilityEnabledKey = "employees.availability_enabled";
    internal const string EmployeeShiftsEnabledKey = "employees.shifts_enabled";

    internal static readonly string[] Keys =
    [
        CashRegisterRequiredKey,
        AppointmentsEnabledKey,
        EmployeeAvailabilityEnabledKey,
        EmployeeShiftsEnabledKey
    ];

    internal static async Task<BranchFeaturePolicy> ReadAsync(
        SalonDbContext db,
        long salonId,
        long branchId,
        CancellationToken token)
    {
        var definitions = await db.SettingDefinitions.AsNoTracking()
            .Where(item => Keys.Contains(item.Key) && item.IsActive && item.DeletedAtUtc == null)
            .Select(item => new { item.Id, item.Key, item.DefaultValueJson })
            .ToArrayAsync(token);
        var definitionIds = definitions.Select(item => item.Id).ToArray();
        var salonValues = await db.SalonSettingValues.AsNoTracking()
            .Where(item => item.SalonId == salonId && definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, item => item.ValueJson, token);
        var branchValues = await db.BranchSettingValues.AsNoTracking()
            .Where(item => item.BranchId == branchId && definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, item => item.ValueJson, token);

        bool Enabled(string key)
        {
            var definition = definitions.FirstOrDefault(item => item.Key == key);
            if (definition is null) return true;
            var json = branchValues.GetValueOrDefault(definition.Id)
                ?? salonValues.GetValueOrDefault(definition.Id)
                ?? definition.DefaultValueJson;
            return json is null || JsonSerializer.Deserialize<bool>(json);
        }

        return new BranchFeaturePolicy(
            Enabled(CashRegisterRequiredKey),
            Enabled(AppointmentsEnabledKey),
            Enabled(EmployeeAvailabilityEnabledKey),
            Enabled(EmployeeShiftsEnabledKey));
    }
}
