using Salon.Application.Features.Administration;

namespace Salon.Api.Endpoints.Administration;

public sealed record UpdateCustomerSignupSettingsRequest(
    bool MobileOtpEnabled,
    bool ActivationCodeEnabled)
{
    public UpdateCustomerSignupSettingsCommand ToCommand() =>
        new(MobileOtpEnabled, ActivationCodeEnabled);
}

public sealed record UpdateBookingPolicySettingsRequest(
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
    bool LoyaltyEnabled)
{
    public UpdateBookingPolicySettingsCommand ToCommand(long branchId) => new(
        branchId,
        OnlineBookingEnabled,
        StaffSelectionMode,
        AllowAnyEmployee,
        PaymentMode,
        DepositType,
        DepositValue,
        ConfirmationMode,
        MinimumNoticeMinutes,
        MaximumAdvanceDays,
        CancellationNoticeMinutes,
        RescheduleNoticeMinutes,
        CouponsEnabled,
        LoyaltyEnabled);
}

public sealed record UpdateBranchSettingsOverrideRequest(
    string? CurrencyCode,
    string? CurrencySymbol,
    int? CurrencyDecimalDigits,
    string? TimeZoneId,
    string? DateFormat,
    string? TimeFormat,
    string? InvoiceRoundingMode,
    int? InvoiceRoundingDecimalDigits,
    bool? IsTaxEnabled,
    bool? PricesIncludeTax,
    long VersionNumber)
{
    public UpdateBranchSettingsOverrideCommand ToCommand(long branchId) => new(
        branchId,
        CurrencyCode,
        CurrencySymbol,
        CurrencyDecimalDigits,
        TimeZoneId,
        DateFormat,
        TimeFormat,
        InvoiceRoundingMode,
        InvoiceRoundingDecimalDigits,
        IsTaxEnabled,
        PricesIncludeTax,
        VersionNumber);
}

public sealed record CreateTaxSchemeRequest(
    string? Code,
    string? Name,
    bool PricesIncludeTax)
{
    public CreateTaxSchemeCommand ToCommand() => new(
        Code ?? string.Empty,
        Name ?? string.Empty,
        PricesIncludeTax);
}

public sealed record UpdateTaxSchemeRequest(
    string? Name,
    bool PricesIncludeTax,
    long VersionNumber)
{
    public UpdateTaxSchemeCommand ToCommand(long id) => new(
        id,
        Name ?? string.Empty,
        PricesIncludeTax,
        VersionNumber);
}

public sealed record CreateTaxComponentRequest(
    long TaxSchemeId,
    string? Code,
    string? Name,
    int CalculationOrder)
{
    public CreateTaxComponentCommand ToCommand() => new(
        TaxSchemeId,
        Code ?? string.Empty,
        Name ?? string.Empty,
        CalculationOrder);
}

public sealed record UpdateTaxComponentRequest(
    string? Name,
    int CalculationOrder,
    long VersionNumber)
{
    public UpdateTaxComponentCommand ToCommand(long id) => new(
        id,
        Name ?? string.Empty,
        CalculationOrder,
        VersionNumber);
}

public sealed record CreateTaxRateRequest(
    long TaxComponentId,
    string? ScopeType,
    long? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo)
{
    public CreateTaxRateCommand ToCommand() => new(
        TaxComponentId,
        ScopeType ?? string.Empty,
        BranchId,
        Percentage,
        FoundationSettingsRequestValidation.RequireDate(EffectiveFrom, nameof(EffectiveFrom)),
        EffectiveTo);
}

public sealed record UpdateTaxRateRequest(
    string? ScopeType,
    long? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsEnabled,
    long VersionNumber)
{
    public UpdateTaxRateCommand ToCommand(long id) => new(
        id,
        ScopeType ?? string.Empty,
        BranchId,
        Percentage,
        FoundationSettingsRequestValidation.RequireDate(EffectiveFrom, nameof(EffectiveFrom)),
        EffectiveTo,
        IsEnabled,
        VersionNumber);
}

public sealed record CreateNotificationTemplateRequest(
    string? ScopeType,
    long? BranchId,
    long LanguageId,
    string? Code,
    string? Channel,
    string? Subject,
    string? BannerImageUrl,
    string? Body)
{
    public CreateNotificationTemplateCommand ToCommand() => new(
        ScopeType ?? string.Empty,
        BranchId,
        LanguageId,
        Code ?? string.Empty,
        Channel ?? string.Empty,
        Subject,
        BannerImageUrl,
        Body ?? string.Empty);
}

public sealed record UpdateNotificationTemplateRequest(
    string? ScopeType,
    long? BranchId,
    long LanguageId,
    string? Code,
    string? Channel,
    string? Subject,
    string? BannerImageUrl,
    string? Body,
    long VersionNumber)
{
    public UpdateNotificationTemplateCommand ToCommand(long id) => new(
        id,
        ScopeType ?? string.Empty,
        BranchId,
        LanguageId,
        Code ?? string.Empty,
        Channel ?? string.Empty,
        Subject,
        BannerImageUrl,
        Body ?? string.Empty,
        VersionNumber);
}

internal static class FoundationSettingsRequestValidation
{
    public static DateOnly RequireDate(DateOnly value, string field)
    {
        if (value != default)
        {
            return value;
        }

        throw new FoundationSettingsValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [field] = ["A valid effective-from date is required."]
            });
    }
}

public sealed record UpdateBranchFeatureSettingsRequest(
    bool CashRegisterRequired,
    bool AppointmentsEnabled,
    bool EmployeeAvailabilityEnabled,
    bool EmployeeShiftsEnabled,
    IReadOnlyCollection<string> DiscountReasons)
{
    public UpdateBranchFeatureSettingsCommand ToCommand(long branchId) => new(
        branchId,
        CashRegisterRequired,
        AppointmentsEnabled,
        EmployeeAvailabilityEnabled,
        EmployeeShiftsEnabled,
        DiscountReasons);
}
