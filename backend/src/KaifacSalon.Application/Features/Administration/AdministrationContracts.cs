namespace KaifacSalon.Application.Features.Administration;

public static class AdministrationPermissionCodes
{
    public const string BranchesView = "branches.view";
    public const string BranchesManage = "branches.manage";
    public const string UsersView = "users.view";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string CurrencyManage = "settings.currency.manage";
    public const string TaxManage = "settings.tax.manage";
    public const string PaymentsManage = "settings.payments.manage";
    public const string LanguagesManage = "settings.languages.manage";
    public const string BranchSettingsManage = "settings.branch.manage";
}

public static class AdministrationScopeTypes
{
    public const string Salon = "SALON";
    public const string Branch = "BRANCH";
}

public sealed record AdministrationPermissionResult(
    Guid Id,
    string Code,
    string Name,
    string? ModuleCode,
    string? Description);

public sealed record AdministrationBranchResult(
    Guid Id,
    string Code,
    string Name,
    string? CoverImageUrl,
    string? GalleryImageUrlsJson,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? CountryCode,
    string TimeZoneId,
    bool IsActive,
    long VersionNumber);

public sealed record AdministrationRoleResult(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid> PermissionIds,
    bool IsSystemOwnerRole,
    bool IsActive,
    long VersionNumber);

public sealed record AdministrationUserBranchResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    bool IsDefault,
    bool IsActive);

public sealed record AdministrationUserRoleResult(
    Guid AssignmentId,
    Guid RoleId,
    string RoleCode,
    string RoleName,
    string ScopeType,
    Guid ScopeId,
    Guid? BranchId,
    string? BranchName,
    bool IsActive);

public sealed record AdministrationUserResult(
    Guid Id,
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    bool IsCurrentUser,
    bool IsActive,
    long VersionNumber,
    IReadOnlyCollection<AdministrationUserBranchResult> Branches,
    IReadOnlyCollection<AdministrationUserRoleResult> Roles);

public sealed record AdministrationLanguageResult(
    Guid Id,
    string Code,
    string Name,
    string NativeName,
    bool IsRightToLeft,
    bool IsEnabled,
    bool IsDefault,
    bool IsRequired);

public sealed record AdministrationPaymentMethodResult(
    Guid Id,
    string Code,
    string CatalogName,
    string DisplayName,
    int DisplayOrder,
    bool IsEnabled,
    string? ProviderCode,
    string? SecretReference,
    long VersionNumber);

public sealed record AdministrationSalonSettingsResult(
    string? LogoUrl,
    string CountryCode,
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    string DefaultLanguageCode,
    string DateFormat,
    string TimeFormat,
    int WeekStartDay,
    int FiscalYearStartMonth,
    int FiscalYearStartDay,
    string InvoiceRoundingMode,
    int InvoiceRoundingDecimalDigits,
    bool IsTaxEnabled,
    bool PricesIncludeTax,
    long VersionNumber);

public sealed record AdministrationOverviewResult(
    IReadOnlyCollection<AdministrationBranchResult> Branches,
    IReadOnlyCollection<AdministrationRoleResult> Roles,
    IReadOnlyCollection<AdministrationPermissionResult> Permissions,
    IReadOnlyCollection<AdministrationUserResult> Users,
    AdministrationSalonSettingsResult SalonSettings,
    IReadOnlyCollection<AdministrationLanguageResult> Languages,
    IReadOnlyCollection<AdministrationPaymentMethodResult> PaymentMethods);

public sealed record CreateAdministrationBranchCommand(
    string Code,
    string Name,
    string? CoverImageUrl,
    string? GalleryImageUrlsJson,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? TimeZoneId);

public sealed record UpdateAdministrationBranchCommand(
    Guid Id,
    string Code,
    string Name,
    string? CoverImageUrl,
    string? GalleryImageUrlsJson,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? TimeZoneId,
    long VersionNumber);

public sealed record ChangeAdministrationBranchStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateAdministrationRoleCommand(
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid> PermissionIds);

public sealed record UpdateAdministrationRoleCommand(
    Guid Id,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid> PermissionIds,
    long VersionNumber);

public sealed record ChangeAdministrationRoleStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record AdministrationUserBranchInput(
    Guid BranchId,
    bool IsDefault);

public sealed record AdministrationUserRoleInput(
    Guid RoleId,
    string ScopeType,
    Guid? BranchId);

public sealed record CreateAdministrationUserCommand(
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    string Password,
    IReadOnlyCollection<AdministrationUserBranchInput> Branches,
    IReadOnlyCollection<AdministrationUserRoleInput> Roles);

public sealed record UpdateAdministrationUserCommand(
    Guid Id,
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    string? NewPassword,
    IReadOnlyCollection<AdministrationUserBranchInput> Branches,
    IReadOnlyCollection<AdministrationUserRoleInput> Roles,
    long VersionNumber);

public sealed record ChangeAdministrationUserStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public sealed record UpdateAdministrationSalonSettingsCommand(
    string? LogoUrl,
    string CurrencyCode,
    string CurrencySymbol,
    int CurrencyDecimalDigits,
    string TimeZoneId,
    string DefaultLanguageCode,
    string DateFormat,
    string TimeFormat,
    int WeekStartDay,
    int FiscalYearStartMonth,
    int FiscalYearStartDay,
    string InvoiceRoundingMode,
    int InvoiceRoundingDecimalDigits,
    bool IsTaxEnabled,
    bool PricesIncludeTax,
    long VersionNumber);

public sealed record UpdateAdministrationLanguagesCommand(
    string DefaultLanguageCode,
    IReadOnlyCollection<string> EnabledLanguageCodes);

public sealed record AdministrationPaymentMethodInput(
    Guid PaymentMethodId,
    string DisplayName,
    int DisplayOrder,
    bool IsEnabled,
    string? ProviderCode,
    string? SecretReference,
    long VersionNumber);

public sealed record UpdateAdministrationPaymentMethodsCommand(
    IReadOnlyCollection<AdministrationPaymentMethodInput> PaymentMethods);

public interface IAdministrationManagementService
{
    Task<AdministrationOverviewResult> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<AdministrationBranchResult> CreateBranchAsync(CreateAdministrationBranchCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationBranchResult> UpdateBranchAsync(UpdateAdministrationBranchCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationBranchResult> ChangeBranchStatusAsync(ChangeAdministrationBranchStatusCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationRoleResult> CreateRoleAsync(CreateAdministrationRoleCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationRoleResult> UpdateRoleAsync(UpdateAdministrationRoleCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationRoleResult> ChangeRoleStatusAsync(ChangeAdministrationRoleStatusCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationUserResult> CreateUserAsync(CreateAdministrationUserCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationUserResult> UpdateUserAsync(UpdateAdministrationUserCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationUserResult> ChangeUserStatusAsync(ChangeAdministrationUserStatusCommand command, CancellationToken cancellationToken = default);
    Task<AdministrationSalonSettingsResult> UpdateSalonSettingsAsync(UpdateAdministrationSalonSettingsCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AdministrationLanguageResult>> UpdateLanguagesAsync(UpdateAdministrationLanguagesCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<AdministrationPaymentMethodResult>> UpdatePaymentMethodsAsync(UpdateAdministrationPaymentMethodsCommand command, CancellationToken cancellationToken = default);
}

public sealed class AdministrationValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Administration request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class AdministrationNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class AdministrationConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class AdministrationConcurrencyException()
    : InvalidOperationException("This administration record was changed by another user. Refresh and try again.")
{
}

public sealed class AdministrationAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}

public sealed class AdministrationAuthorizationException(string message)
    : UnauthorizedAccessException(message)
{
}
