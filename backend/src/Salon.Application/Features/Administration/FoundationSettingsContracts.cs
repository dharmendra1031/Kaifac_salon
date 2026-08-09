namespace Salon.Application.Features.Administration;

public static class FoundationSettingsPermissionCodes
{
    public const string BranchSettingsManage = "settings.branch.manage";
    public const string TaxManage = "settings.tax.manage";
    public const string NotificationTemplatesManage = "marketing.manage";
}

public static class FoundationSettingScopeTypes
{
    public const string Salon = "SALON";
    public const string Branch = "BRANCH";
}

public static class NotificationChannelCodes
{
    public const string WhatsApp = "WHATSAPP";
    public const string Sms = "SMS";
    public const string Push = "PUSH";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [WhatsApp, Sms, Push],
        StringComparer.OrdinalIgnoreCase);
}

public sealed record BranchSettingsOverrideResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    bool BranchIsActive,
    string SalonCurrencyCode,
    string SalonCurrencySymbol,
    int SalonCurrencyDecimalDigits,
    string SalonTimeZoneId,
    string SalonDateFormat,
    string SalonTimeFormat,
    string SalonInvoiceRoundingMode,
    int SalonInvoiceRoundingDecimalDigits,
    bool SalonIsTaxEnabled,
    bool SalonPricesIncludeTax,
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
    long VersionNumber);

public sealed record TaxRateResult(
    Guid Id,
    Guid TaxComponentId,
    Guid? BranchId,
    string ScopeType,
    Guid ScopeId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsEnabled,
    long VersionNumber);

public sealed record TaxComponentResult(
    Guid Id,
    Guid TaxSchemeId,
    string Code,
    string Name,
    int CalculationOrder,
    bool IsActive,
    long VersionNumber,
    IReadOnlyCollection<TaxRateResult> Rates);

public sealed record TaxSchemeResult(
    Guid Id,
    string Code,
    string Name,
    string CountryCode,
    bool PricesIncludeTax,
    bool IsActive,
    long VersionNumber,
    IReadOnlyCollection<TaxComponentResult> Components);

public sealed record NotificationTemplateResult(
    Guid Id,
    Guid? BranchId,
    string ScopeType,
    Guid ScopeId,
    Guid LanguageId,
    string LanguageCode,
    string LanguageName,
    string Code,
    string Channel,
    string? Subject,
    string? BannerImageUrl,
    string Body,
    bool IsActive,
    long VersionNumber);

public sealed record FoundationSettingsOverviewResult(
    IReadOnlyCollection<BranchSettingsOverrideResult> BranchSettings,
    IReadOnlyCollection<TaxSchemeResult> TaxSchemes,
    IReadOnlyCollection<NotificationTemplateResult> NotificationTemplates,
    IReadOnlyCollection<BookingPolicySettingsResult> BookingPolicies);

public sealed record BookingPolicySettingsResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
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

public sealed record UpdateBookingPolicySettingsCommand(
    Guid BranchId,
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

public sealed record CustomerSignupSettingsResult(
    bool MobileOtpEnabled,
    bool ActivationCodeEnabled);

public sealed record UpdateCustomerSignupSettingsCommand(
    bool MobileOtpEnabled,
    bool ActivationCodeEnabled);

public sealed record UpdateBranchSettingsOverrideCommand(
    Guid BranchId,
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
    long VersionNumber);

public sealed record CreateTaxSchemeCommand(
    string Code,
    string Name,
    bool PricesIncludeTax);

public sealed record UpdateTaxSchemeCommand(
    Guid Id,
    string Name,
    bool PricesIncludeTax,
    long VersionNumber);

public sealed record ChangeTaxSchemeStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateTaxComponentCommand(
    Guid TaxSchemeId,
    string Code,
    string Name,
    int CalculationOrder);

public sealed record UpdateTaxComponentCommand(
    Guid Id,
    string Name,
    int CalculationOrder,
    long VersionNumber);

public sealed record ChangeTaxComponentStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateTaxRateCommand(
    Guid TaxComponentId,
    string ScopeType,
    Guid? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record UpdateTaxRateCommand(
    Guid Id,
    string ScopeType,
    Guid? BranchId,
    decimal Percentage,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsEnabled,
    long VersionNumber);

public sealed record CreateNotificationTemplateCommand(
    string ScopeType,
    Guid? BranchId,
    Guid LanguageId,
    string Code,
    string Channel,
    string? Subject,
    string? BannerImageUrl,
    string Body);

public sealed record UpdateNotificationTemplateCommand(
    Guid Id,
    string ScopeType,
    Guid? BranchId,
    Guid LanguageId,
    string Code,
    string Channel,
    string? Subject,
    string? BannerImageUrl,
    string Body,
    long VersionNumber);

public sealed record ChangeNotificationTemplateStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public interface IFoundationSettingsManagementService
{
    Task<FoundationSettingsOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default);

    Task<BranchSettingsOverrideResult> UpdateBranchSettingsAsync(
        UpdateBranchSettingsOverrideCommand command,
        CancellationToken cancellationToken = default);

    Task<BookingPolicySettingsResult> UpdateBookingPolicyAsync(
        UpdateBookingPolicySettingsCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerSignupSettingsResult> GetCustomerSignupSettingsAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerSignupSettingsResult> UpdateCustomerSignupSettingsAsync(
        UpdateCustomerSignupSettingsCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxSchemeResult> CreateTaxSchemeAsync(
        CreateTaxSchemeCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxSchemeResult> UpdateTaxSchemeAsync(
        UpdateTaxSchemeCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxSchemeResult> ChangeTaxSchemeStatusAsync(
        ChangeTaxSchemeStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxComponentResult> CreateTaxComponentAsync(
        CreateTaxComponentCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxComponentResult> UpdateTaxComponentAsync(
        UpdateTaxComponentCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxComponentResult> ChangeTaxComponentStatusAsync(
        ChangeTaxComponentStatusCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxRateResult> CreateTaxRateAsync(
        CreateTaxRateCommand command,
        CancellationToken cancellationToken = default);

    Task<TaxRateResult> UpdateTaxRateAsync(
        UpdateTaxRateCommand command,
        CancellationToken cancellationToken = default);

    Task<NotificationTemplateResult> CreateNotificationTemplateAsync(
        CreateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default);

    Task<NotificationTemplateResult> UpdateNotificationTemplateAsync(
        UpdateNotificationTemplateCommand command,
        CancellationToken cancellationToken = default);

    Task<NotificationTemplateResult> ChangeNotificationTemplateStatusAsync(
        ChangeNotificationTemplateStatusCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class FoundationSettingsValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Foundation settings validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class FoundationSettingsNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class FoundationSettingsConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class FoundationSettingsConcurrencyException()
    : InvalidOperationException(
        "This settings record was changed by another user. Refresh and try again.")
{
}

public sealed class FoundationSettingsAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}

public sealed class FoundationSettingsAuthorizationException(string message)
    : UnauthorizedAccessException(message)
{
}
