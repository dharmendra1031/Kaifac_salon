using System.Text.Json;
using Salon.Application.Features.Appointments;
using Salon.Application.Features.CustomerApp;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Infrastructure.Features.Appointments;

public sealed class AppointmentRuntimeResolver(SalonDbContext dbContext)
{
    private const string SlotIntervalKey = "appointments.slot_interval_minutes";
    private const string AllowWalkInKey = "appointments.allow_walk_in";
    private const string MaximumEmployeesKey = "services.max_employees_per_service";
    private const string ContributionMethodKey = "services.default_contribution_method";
    private const string OnlineBookingEnabledKey = "online_booking.enabled";
    private const string StaffSelectionModeKey = "online_booking.staff_selection_mode";
    private const string AllowAnyEmployeeKey = "online_booking.allow_any_employee";
    private const string PaymentModeKey = "online_booking.payment_mode";
    private const string DepositTypeKey = "online_booking.deposit_type";
    private const string DepositValueKey = "online_booking.deposit_value";
    private const string ConfirmationModeKey = "online_booking.confirmation_mode";
    private const string MinimumNoticeKey = "online_booking.minimum_notice_minutes";
    private const string MaximumAdvanceDaysKey = "online_booking.maximum_advance_days";
    private const string CancellationNoticeKey = "online_booking.cancellation_notice_minutes";
    private const string RescheduleNoticeKey = "online_booking.reschedule_notice_minutes";
    private const string CouponsEnabledKey = "online_booking.coupons_enabled";
    private const string LoyaltyEnabledKey = "online_booking.loyalty_enabled";

    private static readonly string[] RequiredSettingKeys =
    [
        SlotIntervalKey,
        AllowWalkInKey,
        MaximumEmployeesKey,
        ContributionMethodKey,
        OnlineBookingEnabledKey,
        StaffSelectionModeKey,
        AllowAnyEmployeeKey,
        PaymentModeKey,
        DepositTypeKey,
        DepositValueKey,
        ConfirmationModeKey,
        MinimumNoticeKey,
        MaximumAdvanceDaysKey,
        CancellationNoticeKey,
        RescheduleNoticeKey,
        CouponsEnabledKey,
        LoyaltyEnabledKey
    ];

    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<AppointmentBranchRuntime> ResolveBranchAsync(
        long salonId,
        long branchId,
        CancellationToken cancellationToken)
    {
        var branch = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.Id == branchId &&
                item.SalonId == salonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Salon.IsActive &&
                item.Salon.DeletedAtUtc == null)
            .Select(item => new BranchProjection(
                item.Id,
                item.Code,
                item.Name,
                item.TimeZoneId,
                item.Settings.TimeZoneId,
                item.Settings.CurrencyDecimalDigits,
                item.Salon.Settings.TimeZoneId,
                item.Salon.Settings.CurrencyDecimalDigits,
                item.Salon.CountryProfile.PhoneCountryCode,
                item.Salon.CountryProfile.PhoneMinLength,
                item.Salon.CountryProfile.PhoneMaxLength))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppointmentNotFoundException("Branch was not found.");

        var features = await BranchFeaturePolicyReader.ReadAsync(
            _dbContext, salonId, branchId, cancellationToken);
        if (!features.AppointmentsEnabled)
            throw new AppointmentConflictException("Appointments are disabled for this branch.");

        var definitions = await _dbContext.SettingDefinitions
            .AsNoTracking()
            .Where(item =>
                RequiredSettingKeys.Contains(item.Key) &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .Select(item => new SettingProjection(
                item.Id,
                item.Key,
                item.DefaultValueJson))
            .ToListAsync(cancellationToken);

        if (definitions.Count != RequiredSettingKeys.Length)
        {
            throw new AppointmentConflictException(
                "Appointment settings are incomplete. Run the foundation seed and try again.");
        }

        var definitionIds = definitions.Select(item => item.Id).ToArray();
        var salonValues = await _dbContext.SalonSettingValues
            .AsNoTracking()
            .Where(item =>
                item.SalonId == salonId &&
                definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(
                item => item.SettingDefinitionId,
                item => item.ValueJson,
                cancellationToken);
        var branchValues = await _dbContext.BranchSettingValues
            .AsNoTracking()
            .Where(item =>
                item.BranchId == branchId &&
                definitionIds.Contains(item.SettingDefinitionId))
            .ToDictionaryAsync(
                item => item.SettingDefinitionId,
                item => item.ValueJson,
                cancellationToken);

        string EffectiveJson(SettingProjection definition)
        {
            if (branchValues.TryGetValue(definition.Id, out var branchValue))
            {
                return branchValue;
            }
            if (salonValues.TryGetValue(definition.Id, out var salonValue))
            {
                return salonValue;
            }
            return definition.DefaultValueJson
                ?? throw new AppointmentConflictException(
                    $"Appointment setting '{definition.Key}' has no effective value.");
        }

        var definitionsByKey = definitions.ToDictionary(item => item.Key, StringComparer.Ordinal);
        var slotInterval = Deserialize<int>(
            EffectiveJson(definitionsByKey[SlotIntervalKey]),
            SlotIntervalKey);
        var allowWalkIn = Deserialize<bool>(
            EffectiveJson(definitionsByKey[AllowWalkInKey]),
            AllowWalkInKey);
        var maximumEmployees = Deserialize<int>(
            EffectiveJson(definitionsByKey[MaximumEmployeesKey]),
            MaximumEmployeesKey);
        var contributionMethod = Deserialize<string>(
            EffectiveJson(definitionsByKey[ContributionMethodKey]),
            ContributionMethodKey).Trim().ToUpperInvariant();
        var bookingPolicy = new CustomerBookingPolicyRuntime(
            Deserialize<bool>(EffectiveJson(definitionsByKey[OnlineBookingEnabledKey]), OnlineBookingEnabledKey),
            Deserialize<string>(EffectiveJson(definitionsByKey[StaffSelectionModeKey]), StaffSelectionModeKey).Trim().ToUpperInvariant(),
            Deserialize<bool>(EffectiveJson(definitionsByKey[AllowAnyEmployeeKey]), AllowAnyEmployeeKey),
            Deserialize<string>(EffectiveJson(definitionsByKey[PaymentModeKey]), PaymentModeKey).Trim().ToUpperInvariant(),
            Deserialize<string>(EffectiveJson(definitionsByKey[DepositTypeKey]), DepositTypeKey).Trim().ToUpperInvariant(),
            Deserialize<decimal>(EffectiveJson(definitionsByKey[DepositValueKey]), DepositValueKey),
            Deserialize<string>(EffectiveJson(definitionsByKey[ConfirmationModeKey]), ConfirmationModeKey).Trim().ToUpperInvariant(),
            Deserialize<int>(EffectiveJson(definitionsByKey[MinimumNoticeKey]), MinimumNoticeKey),
            Deserialize<int>(EffectiveJson(definitionsByKey[MaximumAdvanceDaysKey]), MaximumAdvanceDaysKey),
            Deserialize<int>(EffectiveJson(definitionsByKey[CancellationNoticeKey]), CancellationNoticeKey),
            Deserialize<int>(EffectiveJson(definitionsByKey[RescheduleNoticeKey]), RescheduleNoticeKey),
            Deserialize<bool>(EffectiveJson(definitionsByKey[CouponsEnabledKey]), CouponsEnabledKey),
            Deserialize<bool>(EffectiveJson(definitionsByKey[LoyaltyEnabledKey]), LoyaltyEnabledKey));

        if (slotInterval is < 5 or > 120 ||
            maximumEmployees is < 1 or > 20 ||
            !AppointmentContributionMethods.IsSupported(contributionMethod))
        {
            throw new AppointmentConflictException(
                "One or more effective appointment settings are invalid.");
        }
        if (bookingPolicy.StaffSelectionMode is not ("REQUIRED" or "OPTIONAL" or "HIDDEN") ||
            bookingPolicy.PaymentMode is not ("PAY_AT_SALON" or "ONLINE" or "BOTH") ||
            bookingPolicy.DepositType is not ("NONE" or "PERCENTAGE" or "FIXED") ||
            bookingPolicy.ConfirmationMode is not ("AUTOMATIC" or "APPROVAL_REQUIRED") ||
            bookingPolicy.MinimumNoticeMinutes is < 0 or > 43200 ||
            bookingPolicy.MaximumAdvanceDays is < 1 or > 730 ||
            bookingPolicy.CancellationNoticeMinutes is < 0 or > 43200 ||
            bookingPolicy.RescheduleNoticeMinutes is < 0 or > 43200 ||
            bookingPolicy.DepositValue < 0 ||
            (bookingPolicy.DepositType == "PERCENTAGE" && bookingPolicy.DepositValue > 100) ||
            (bookingPolicy.StaffSelectionMode == "HIDDEN" && !bookingPolicy.AllowAnyEmployee) ||
            (bookingPolicy.DepositType != "NONE" && bookingPolicy.DepositValue > 0 &&
             bookingPolicy.PaymentMode == "PAY_AT_SALON"))
        {
            throw new AppointmentConflictException(
                "One or more effective online-booking settings are invalid.");
        }

        var timeZoneId = FirstNotBlank(
            branch.BranchOverrideTimeZoneId,
            branch.BranchTimeZoneId,
            branch.SalonTimeZoneId)
            ?? throw new AppointmentConflictException(
                "Branch timezone is not configured.");
        var timeZone = ResolveTimeZone(timeZoneId);
        var currencyDecimalDigits =
            branch.BranchCurrencyDecimalDigits ?? branch.SalonCurrencyDecimalDigits;
        if (currencyDecimalDigits is < 0 or > 4)
        {
            throw new AppointmentConflictException(
                "Branch currency decimal digits must be between 0 and 4.");
        }

        if (string.IsNullOrWhiteSpace(branch.PhoneCountryCode) ||
            branch.PhoneMinimumLength is not int minimumPhoneLength ||
            branch.PhoneMaximumLength is not int maximumPhoneLength ||
            minimumPhoneLength < 1 ||
            maximumPhoneLength < minimumPhoneLength ||
            maximumPhoneLength > 30)
        {
            throw new AppointmentConflictException(
                "Salon phone normalization rules are not configured correctly.");
        }

        return new AppointmentBranchRuntime(
            branch.Id,
            branch.Code,
            branch.Name,
            timeZoneId,
            timeZone,
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone)),
            currencyDecimalDigits,
            slotInterval,
            allowWalkIn,
            maximumEmployees,
            contributionMethod,
            bookingPolicy,
            branch.PhoneCountryCode,
            minimumPhoneLength,
            maximumPhoneLength,
            features.EmployeeAvailabilityEnabled,
            features.EmployeeShiftsEnabled);
    }

    public DateTime ConvertLocalToUtc(
        AppointmentBranchRuntime runtime,
        DateOnly date,
        TimeOnly time,
        string fieldName)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        if (runtime.TimeZone.IsInvalidTime(local))
        {
            throw Validation(
                fieldName,
                "The selected local time does not exist in the branch timezone.");
        }
        if (runtime.TimeZone.IsAmbiguousTime(local))
        {
            throw Validation(
                fieldName,
                "The selected local time is ambiguous in the branch timezone. Select another time.");
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, runtime.TimeZone);
    }

    public static void EnsureCurrencyPrecision(
        decimal value,
        int decimalDigits,
        string fieldName)
    {
        var rounded = decimal.Round(value, decimalDigits, MidpointRounding.AwayFromZero);
        if (rounded != value)
        {
            throw Validation(
                fieldName,
                $"Amount supports a maximum of {decimalDigits} decimal places.");
        }
    }

    public static string? NormalizeGuestPhone(
        AppointmentBranchRuntime runtime,
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        if (!CustomerPhoneText.IsPhoneLikeSearch(value))
        {
            throw Validation(
                "guestMobile",
                "Guest mobile may contain digits, spaces, one leading +, -, parentheses, periods or slashes only.");
        }

        var digits = CustomerPhoneText.NormalizeSearchDigits(
            value,
            runtime.PhoneCountryCode,
            runtime.PhoneMaximumLength);
        if (digits.Length < runtime.PhoneMinimumLength ||
            digits.Length > runtime.PhoneMaximumLength)
        {
            var requirement = runtime.PhoneMinimumLength == runtime.PhoneMaximumLength
                ? $"exactly {runtime.PhoneMinimumLength} digits"
                : $"between {runtime.PhoneMinimumLength} and {runtime.PhoneMaximumLength} digits";
            throw Validation(
                "guestMobile",
                $"Guest mobile must contain {requirement} after the country code.");
        }

        return digits;
    }

    private static T Deserialize<T>(string json, string key)
    {
        try
        {
            var value = JsonSerializer.Deserialize<T>(json);
            if (value is null)
            {
                throw new AppointmentConflictException(
                    $"Appointment setting '{key}' has an empty value.");
            }
            return value;
        }
        catch (JsonException exception)
        {
            throw new AppointmentConflictException(
                $"Appointment setting '{key}' contains invalid JSON: {exception.Message}");
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            var convertedId = OperatingSystem.IsWindows()
                ? TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZoneId, out var windowsId)
                    ? windowsId
                    : null
                : TimeZoneInfo.TryConvertWindowsIdToIanaId(timeZoneId, out var ianaId)
                    ? ianaId
                    : null;
            if (convertedId is not null)
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(convertedId);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }
            throw new AppointmentConflictException(
                $"Branch timezone '{timeZoneId}' is not available on this server.");
        }
        catch (InvalidTimeZoneException)
        {
            throw new AppointmentConflictException(
                $"Branch timezone '{timeZoneId}' is invalid.");
        }
    }

    private static string? FirstNotBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim();

    private static AppointmentValidationException Validation(
        string field,
        string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });

    private sealed record BranchProjection(
        long Id,
        string Code,
        string Name,
        string BranchTimeZoneId,
        string? BranchOverrideTimeZoneId,
        int? BranchCurrencyDecimalDigits,
        string SalonTimeZoneId,
        int SalonCurrencyDecimalDigits,
        string PhoneCountryCode,
        int? PhoneMinimumLength,
        int? PhoneMaximumLength);

    private sealed record SettingProjection(
        long Id,
        string Key,
        string? DefaultValueJson);
}

public sealed record AppointmentBranchRuntime(
    long BranchId,
    string BranchCode,
    string BranchName,
    string TimeZoneId,
    TimeZoneInfo TimeZone,
    DateOnly TodayLocalDate,
    int CurrencyDecimalDigits,
    int SlotIntervalMinutes,
    bool AllowWalkIn,
    int MaximumEmployeesPerService,
    string DefaultContributionMethod,
    CustomerBookingPolicyRuntime CustomerBookingPolicy,
    string PhoneCountryCode,
    int PhoneMinimumLength,
    int PhoneMaximumLength,
    bool EmployeeAvailabilityEnabled,
    bool EmployeeShiftsEnabled);

public sealed record CustomerBookingPolicyRuntime(
    bool OnlineBookingEnabled,
    string StaffSelectionMode,
    bool AllowAnyEmployee,
    string PaymentMode,
    string DepositType,
    decimal DepositValue,
    string ConfirmationMode,
    int MinimumNoticeMinutes,
    int MaximumAdvanceDays,
    int CancellationNoticeMinutes,
    int RescheduleNoticeMinutes,
    bool CouponsEnabled,
    bool LoyaltyEnabled);
