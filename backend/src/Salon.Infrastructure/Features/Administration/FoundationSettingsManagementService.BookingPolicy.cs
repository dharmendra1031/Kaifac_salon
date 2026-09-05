using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Administration;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class FoundationSettingsManagementService
{
    private static readonly string[] BookingPolicyKeys =
    [
        "online_booking.enabled",
        "online_booking.staff_selection_mode",
        "online_booking.allow_any_employee",
        "online_booking.payment_mode",
        "online_booking.deposit_type",
        "online_booking.deposit_value",
        "online_booking.confirmation_mode",
        "online_booking.minimum_notice_minutes",
        "online_booking.maximum_advance_days",
        "online_booking.cancellation_notice_minutes",
        "online_booking.reschedule_notice_minutes",
        "online_booking.coupons_enabled",
        "online_booking.loyalty_enabled"
    ];

    private async Task<IReadOnlyCollection<BookingPolicySettingsResult>> GetBookingPoliciesAsync(
        long salonId,
        IReadOnlyCollection<Branch> branches,
        CancellationToken cancellationToken)
    {
        var definitions = await LoadBookingDefinitionsAsync(cancellationToken);
        var definitionIds = definitions.Values.Select(item => item.Id).ToArray();
        var salonValues = await _dbContext.SalonSettingValues.AsNoTracking()
            .Where(item => item.SalonId == salonId && definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, item => item.ValueJson, cancellationToken);
        var branchIds = branches.Select(item => item.Id).ToArray();
        var branchValues = await _dbContext.BranchSettingValues.AsNoTracking()
            .Where(item => branchIds.Contains(item.BranchId) && definitionIds.Contains(item.SettingDefinitionId))
            .ToListAsync(cancellationToken);

        return branches.Select(branch =>
        {
            string Effective(string key)
            {
                var definition = definitions[key];
                return branchValues.FirstOrDefault(item =>
                           item.BranchId == branch.Id &&
                           item.SettingDefinitionId == definition.Id)?.ValueJson
                       ?? (salonValues.TryGetValue(definition.Id, out var salonValue)
                           ? salonValue
                           : definition.DefaultValueJson!);
            }

            return new BookingPolicySettingsResult(
                branch.Id,
                branch.Code,
                branch.Name,
                Read<bool>(Effective("online_booking.enabled")),
                Read<string>(Effective("online_booking.staff_selection_mode")),
                Read<bool>(Effective("online_booking.allow_any_employee")),
                Read<string>(Effective("online_booking.payment_mode")),
                Read<string>(Effective("online_booking.deposit_type")),
                Read<decimal>(Effective("online_booking.deposit_value")),
                Read<string>(Effective("online_booking.confirmation_mode")),
                Read<int>(Effective("online_booking.minimum_notice_minutes")),
                Read<int>(Effective("online_booking.maximum_advance_days")),
                Read<int>(Effective("online_booking.cancellation_notice_minutes")),
                Read<int>(Effective("online_booking.reschedule_notice_minutes")),
                Read<bool>(Effective("online_booking.coupons_enabled")),
                Read<bool>(Effective("online_booking.loyalty_enabled")));
        }).ToArray();
    }

    public async Task<BookingPolicySettingsResult> UpdateBookingPolicyAsync(
        UpdateBookingPolicySettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        ValidateBookingPolicy(command);
        var scope = GetScope();
        await RequirePermissionAsync(
            scope, FoundationSettingsPermissionCodes.BranchSettingsManage, cancellationToken);
        var branch = await _dbContext.Branches
            .SingleOrDefaultAsync(item =>
                item.Id == command.BranchId &&
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null, cancellationToken)
            ?? throw new FoundationSettingsNotFoundException("Branch was not found.");
        var definitions = await LoadBookingDefinitionsAsync(cancellationToken);
        var existing = await _dbContext.BranchSettingValues
            .Where(item => item.BranchId == branch.Id &&
                definitions.Values.Select(definition => definition.Id)
                    .Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(item => item.SettingDefinitionId, cancellationToken);

        var values = new Dictionary<string, object>
        {
            ["online_booking.enabled"] = command.OnlineBookingEnabled,
            ["online_booking.staff_selection_mode"] = NormalizeChoice(command.StaffSelectionMode),
            ["online_booking.allow_any_employee"] = command.AllowAnyEmployee,
            ["online_booking.payment_mode"] = NormalizeChoice(command.PaymentMode),
            ["online_booking.deposit_type"] = NormalizeChoice(command.DepositType),
            ["online_booking.deposit_value"] = command.DepositValue,
            ["online_booking.confirmation_mode"] = NormalizeChoice(command.ConfirmationMode),
            ["online_booking.minimum_notice_minutes"] = command.MinimumNoticeMinutes,
            ["online_booking.maximum_advance_days"] = command.MaximumAdvanceDays,
            ["online_booking.cancellation_notice_minutes"] = command.CancellationNoticeMinutes,
            ["online_booking.reschedule_notice_minutes"] = command.RescheduleNoticeMinutes,
            ["online_booking.coupons_enabled"] = command.CouponsEnabled,
            ["online_booking.loyalty_enabled"] = command.LoyaltyEnabled
        };

        foreach (var (key, value) in values)
        {
            var definition = definitions[key];
            var valueJson = JsonSerializer.Serialize(value, value.GetType());
            if (existing.TryGetValue(definition.Id, out var setting))
            {
                setting.ValueJson = valueJson;
                setting.UpdatedByUserId = scope.UserId;
            }
            else
            {
                _dbContext.BranchSettingValues.Add(new BranchSettingValue
                {
                    BranchId = branch.Id,
                    SettingDefinitionId = definition.Id,
                    ValueJson = valueJson,
                    CreatedByUserId = scope.UserId
                });
            }
        }

        AddAudit(scope, branch.Id, "BOOKING_POLICY_UPDATED", nameof(BranchSettingValue),
            branch.Id, command);
        await SaveAsync(cancellationToken);
        return (await GetBookingPoliciesAsync(scope.SalonId, [branch], cancellationToken)).Single();
    }

    private async Task<Dictionary<string, SettingDefinition>> LoadBookingDefinitionsAsync(
        CancellationToken cancellationToken)
    {
        var definitions = await _dbContext.SettingDefinitions.AsNoTracking()
            .Where(item => BookingPolicyKeys.Contains(item.Key) && item.IsActive && item.DeletedAtUtc == null)
            .ToDictionaryAsync(item => item.Key, StringComparer.Ordinal, cancellationToken);
        if (definitions.Count != BookingPolicyKeys.Length)
            throw new FoundationSettingsConflictException(
                "Online-booking settings are incomplete. Run the foundation seed and try again.");
        return definitions;
    }

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json)!;

    private static void ValidateBookingPolicy(UpdateBookingPolicySettingsCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var staffSelectionMode = NormalizeChoice(command.StaffSelectionMode);
        var paymentMode = NormalizeChoice(command.PaymentMode);
        var depositType = NormalizeChoice(command.DepositType);
        var confirmationMode = NormalizeChoice(command.ConfirmationMode);
        if (staffSelectionMode is not ("REQUIRED" or "OPTIONAL" or "HIDDEN"))
            errors["staffSelectionMode"] = ["Staff selection mode is invalid."];
        if (paymentMode is not ("PAY_AT_SALON" or "ONLINE" or "BOTH"))
            errors["paymentMode"] = ["Payment mode is invalid."];
        if (depositType is not ("NONE" or "PERCENTAGE" or "FIXED"))
            errors["depositType"] = ["Deposit type is invalid."];
        if (confirmationMode is not ("AUTOMATIC" or "APPROVAL_REQUIRED"))
            errors["confirmationMode"] = ["Confirmation mode is invalid."];
        if (command.MinimumNoticeMinutes is < 0 or > 43200)
            errors["minimumNoticeMinutes"] = ["Minimum notice must be between 0 and 43200 minutes."];
        if (command.MaximumAdvanceDays is < 1 or > 730)
            errors["maximumAdvanceDays"] = ["Maximum advance days must be between 1 and 730."];
        if (command.CancellationNoticeMinutes is < 0 or > 43200)
            errors["cancellationNoticeMinutes"] = ["Cancellation notice must be between 0 and 43200 minutes."];
        if (command.RescheduleNoticeMinutes is < 0 or > 43200)
            errors["rescheduleNoticeMinutes"] = ["Reschedule notice must be between 0 and 43200 minutes."];
        if (command.DepositValue < 0 ||
            (depositType == "PERCENTAGE" && command.DepositValue > 100))
            errors["depositValue"] = ["Deposit value is invalid for the selected type."];
        if (staffSelectionMode == "HIDDEN" && !command.AllowAnyEmployee)
            errors["allowAnyEmployee"] = ["Any available employee must be allowed when staff selection is hidden."];
        if (depositType != "NONE" && command.DepositValue > 0 && paymentMode == "PAY_AT_SALON")
            errors["paymentMode"] = ["Online payment must be enabled when a deposit is required."];
        if (errors.Count > 0) throw new FoundationSettingsValidationException(errors);
    }

    private static string NormalizeChoice(string? value) =>
        value?.Trim().ToUpperInvariant() ?? string.Empty;
}
