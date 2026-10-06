using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class FoundationSettingsManagementService
{
    private async Task<IReadOnlyCollection<BranchFeatureSettingsResult>> GetBranchFeaturesAsync(
        long salonId,
        IReadOnlyCollection<Branch> branches,
        CancellationToken token)
    {
        var definitions = await LoadBranchFeatureDefinitionsAsync(token);
        var definitionIds = definitions.Values.Select(item => item.Id).ToArray();
        var branchIds = branches.Select(item => item.Id).ToArray();
        var salonValues = await _dbContext.SalonSettingValues.AsNoTracking()
            .Where(item => item.SalonId == salonId && definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, item => item.ValueJson, token);
        var branchValues = await _dbContext.BranchSettingValues.AsNoTracking()
            .Where(item => branchIds.Contains(item.BranchId) && definitionIds.Contains(item.SettingDefinitionId))
            .ToListAsync(token);

        return branches.Select(branch =>
        {
            bool Enabled(string key)
            {
                var definition = definitions[key];
                var json = branchValues.FirstOrDefault(item =>
                    item.BranchId == branch.Id && item.SettingDefinitionId == definition.Id)?.ValueJson
                    ?? salonValues.GetValueOrDefault(definition.Id)
                    ?? definition.DefaultValueJson
                    ?? "true";
                return JsonSerializer.Deserialize<bool>(json);
            }

            return new BranchFeatureSettingsResult(
                branch.Id,
                branch.Code,
                branch.Name,
                Enabled(BranchFeaturePolicyReader.CashRegisterRequiredKey),
                Enabled(BranchFeaturePolicyReader.AppointmentsEnabledKey),
                Enabled(BranchFeaturePolicyReader.EmployeeAvailabilityEnabledKey),
                Enabled(BranchFeaturePolicyReader.EmployeeShiftsEnabledKey),
                JsonSerializer.Deserialize<string[]>(
                    branchValues.FirstOrDefault(item => item.BranchId == branch.Id &&
                        item.SettingDefinitionId == definitions[DiscountReasonCatalog.Key].Id)?.ValueJson
                    ?? salonValues.GetValueOrDefault(definitions[DiscountReasonCatalog.Key].Id)
                    ?? definitions[DiscountReasonCatalog.Key].DefaultValueJson ?? "[]") ?? []);
        }).ToArray();
    }

    public async Task<BranchFeatureSettingsResult> UpdateBranchFeaturesAsync(
        UpdateBranchFeatureSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        var reasons = command.DiscountReasons?.Select(item => item?.Trim() ?? "").ToArray();
        if (reasons is null || reasons.Length > 20 ||
            reasons.Any(item => item.Length is < 1 or > 100) ||
            reasons.Distinct(StringComparer.OrdinalIgnoreCase).Count() != reasons.Length)
            throw new FoundationSettingsValidationException(
                new Dictionary<string, string[]> { ["discountReasons"] =
                    ["Enter up to 20 unique discount reasons, each 1–100 characters long."] });

        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.BranchSettingsManage,
            cancellationToken);
        var branch = await _dbContext.Branches.SingleOrDefaultAsync(item =>
            item.Id == command.BranchId && item.SalonId == scope.SalonId &&
            item.DeletedAtUtc == null, cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Branch was not found.");
        var definitions = await LoadBranchFeatureDefinitionsAsync(cancellationToken);
        var definitionIds = definitions.Values.Select(item => item.Id).ToArray();
        var existing = await _dbContext.BranchSettingValues
            .Where(item => item.BranchId == branch.Id && definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, cancellationToken);
        var values = new Dictionary<string, bool>
        {
            [BranchFeaturePolicyReader.CashRegisterRequiredKey] = command.CashRegisterRequired,
            [BranchFeaturePolicyReader.AppointmentsEnabledKey] = command.AppointmentsEnabled,
            [BranchFeaturePolicyReader.EmployeeAvailabilityEnabledKey] = command.EmployeeAvailabilityEnabled,
            [BranchFeaturePolicyReader.EmployeeShiftsEnabledKey] = command.EmployeeShiftsEnabled
        };

        foreach (var (key, value) in values)
        {
            var definitionId = definitions[key].Id;
            var json = JsonSerializer.Serialize(value);
            if (existing.TryGetValue(definitionId, out var setting))
            {
                setting.ValueJson = json;
                setting.UpdatedByUserId = scope.UserId;
            }
            else
            {
                _dbContext.BranchSettingValues.Add(new BranchSettingValue
                {
                    BranchId = branch.Id,
                    SettingDefinitionId = definitionId,
                    ValueJson = json,
                    CreatedByUserId = scope.UserId
                });
            }
        }

        var reasonsDefinitionId = definitions[DiscountReasonCatalog.Key].Id;
        var reasonsJson = JsonSerializer.Serialize(reasons);
        if (existing.TryGetValue(reasonsDefinitionId, out var reasonsSetting))
        {
            reasonsSetting.ValueJson = reasonsJson;
            reasonsSetting.UpdatedByUserId = scope.UserId;
        }
        else
        {
            _dbContext.BranchSettingValues.Add(new BranchSettingValue
            {
                BranchId = branch.Id,
                SettingDefinitionId = reasonsDefinitionId,
                ValueJson = reasonsJson,
                CreatedByUserId = scope.UserId
            });
        }

        AddAudit(scope, branch.Id, "BRANCH_FEATURES_UPDATED", nameof(BranchSettingValue),
            branch.Id, command);
        await SaveAsync(cancellationToken);
        return (await GetBranchFeaturesAsync(scope.SalonId, [branch], cancellationToken)).Single();
    }

    private async Task<Dictionary<string, SettingDefinition>> LoadBranchFeatureDefinitionsAsync(
        CancellationToken token)
    {
        var definitions = await _dbContext.SettingDefinitions.AsNoTracking()
            .Where(item => (BranchFeaturePolicyReader.Keys.Contains(item.Key) ||
                    item.Key == DiscountReasonCatalog.Key) &&
                item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Key, StringComparer.Ordinal, token);
        if (definitions.Count != BranchFeaturePolicyReader.Keys.Length + 1)
            throw new FoundationSettingsConflictException(
                "Branch feature settings are incomplete. Run the foundation seed and try again.");
        return definitions;
    }
}
