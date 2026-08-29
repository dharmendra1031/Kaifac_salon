using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class FoundationSettingsManagementService
{
    private const string MobileSignupEnabledKey = "customer_signup.mobile_otp_enabled";
    private const string ActivationSignupEnabledKey = "customer_signup.activation_code_enabled";

    public async Task<CustomerSignupSettingsResult> GetCustomerSignupSettingsAsync(
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.BranchSettingsManage, cancellationToken);
        return await LoadCustomerSignupSettingsAsync(scope.SalonId, cancellationToken);
    }

    public async Task<CustomerSignupSettingsResult> UpdateCustomerSignupSettingsAsync(
        UpdateCustomerSignupSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!command.MobileOtpEnabled && !command.ActivationCodeEnabled)
            throw Validation("signupMethods", "At least one customer signup method must remain enabled.");
        var scope = GetScope();
        await RequirePermissionAsync(scope, FoundationSettingsPermissionCodes.BranchSettingsManage, cancellationToken);
        var definitions = await LoadCustomerSignupDefinitionsAsync(cancellationToken);
        var existing = await _dbContext.SalonSettingValues.Where(item => item.SalonId == scope.SalonId &&
            definitions.Values.Select(definition => definition.Id).Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, cancellationToken);
        foreach (var (key, value) in new Dictionary<string, bool>
        {
            [MobileSignupEnabledKey] = command.MobileOtpEnabled,
            [ActivationSignupEnabledKey] = command.ActivationCodeEnabled
        })
        {
            var definition = definitions[key];
            var json = JsonSerializer.Serialize(value);
            if (existing.TryGetValue(definition.Id, out var setting))
            {
                setting.ValueJson = json;
                setting.UpdatedByUserId = scope.UserId;
            }
            else _dbContext.SalonSettingValues.Add(new SalonSettingValue
            {
                SalonId = scope.SalonId,
                SettingDefinitionId = definition.Id,
                ValueJson = json,
                CreatedByUserId = scope.UserId
            });
        }
        AddAudit(scope, null, "CUSTOMER_SIGNUP_SETTINGS_UPDATED", nameof(SalonSettingValue),
            scope.SalonId, command);
        await SaveAsync(cancellationToken);
        return await LoadCustomerSignupSettingsAsync(scope.SalonId, cancellationToken);
    }

    private async Task<CustomerSignupSettingsResult> LoadCustomerSignupSettingsAsync(
        Guid salonId, CancellationToken cancellationToken)
    {
        var definitions = await LoadCustomerSignupDefinitionsAsync(cancellationToken);
        var ids = definitions.Values.Select(item => item.Id).ToArray();
        var values = await _dbContext.SalonSettingValues.AsNoTracking()
            .Where(item => item.SalonId == salonId && ids.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, item => item.ValueJson, cancellationToken);
        bool Read(string key)
        {
            var definition = definitions[key];
            return JsonSerializer.Deserialize<bool>(values.GetValueOrDefault(definition.Id) ?? definition.DefaultValueJson ?? "true");
        }
        return new(Read(MobileSignupEnabledKey), Read(ActivationSignupEnabledKey));
    }

    private async Task<Dictionary<string, SettingDefinition>> LoadCustomerSignupDefinitionsAsync(
        CancellationToken cancellationToken)
    {
        var definitions = await _dbContext.SettingDefinitions.AsNoTracking()
            .Where(item => (item.Key == MobileSignupEnabledKey || item.Key == ActivationSignupEnabledKey) &&
                item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Key, cancellationToken);
        if (definitions.Count != 2) throw new FoundationSettingsConflictException(
            "Customer signup settings are incomplete. Run the foundation seed and try again.");
        return definitions;
    }
}
