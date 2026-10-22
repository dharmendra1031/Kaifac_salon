namespace Salon.Application.Features.Administration;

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
    long Id,
    string Code,
    string Name,
    string? ModuleCode,
    string? Description,
    IReadOnlyCollection<string> RequiredPermissionCodes)
{
    // Keep stored role permissions visible even if their module was disabled later.
    public bool IsAvailable { get; init; } = true;
}

public sealed record AdministrationBranchResult(
    long Id,
    string Code,
    string Name,
    int PosNo,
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
    long VersionNumber,
    decimal? MonthlySalesTarget = null);

public sealed record AdministrationRoleResult(
    long Id,
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<long> PermissionIds,
    bool IsSystemOwnerRole,
    bool IsActive,
    long VersionNumber);

public sealed record AdministrationEmployeeOptionResult(
    long Id,
    string Code,
    string Name,
    string? Email,
    string? Phone,
    bool IsActive,
    IReadOnlyCollection<long> BranchIds,
    long? LinkedUserId);

public sealed record AdministrationUserBranchResult(
    long BranchId,
    string BranchCode,
    string BranchName,
    bool IsDefault,
    bool IsActive);

public sealed record AdministrationUserRoleResult(
    long AssignmentId,
    long RoleId,
    string RoleCode,
    string RoleName,
    string ScopeType,
    long ScopeId,
    long? BranchId,
    string? BranchName,
    bool IsActive);

public sealed record AdministrationUserResult(
    long Id,
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    long? EmployeeId,
    bool IsCurrentUser,
    bool IsActive,
    long VersionNumber,
    IReadOnlyCollection<AdministrationUserBranchResult> Branches,
    IReadOnlyCollection<AdministrationUserRoleResult> Roles);

public sealed record AdministrationLanguageResult(
    long Id,
    string Code,
    string Name,
    string NativeName,
    bool IsRightToLeft,
    bool IsEnabled,
    bool IsDefault,
    bool IsRequired);

public sealed record AdministrationPaymentMethodResult(
    long Id,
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
    IReadOnlyCollection<AdministrationPaymentMethodResult> PaymentMethods,
    IReadOnlyCollection<AdministrationEmployeeOptionResult> Employees);

public sealed record CreateAdministrationBranchCommand(
    string Code,
    string Name,
    int PosNo,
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
    decimal? MonthlySalesTarget = null);

public sealed record UpdateAdministrationBranchCommand(
    long Id,
    string Code,
    string Name,
    int PosNo,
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
    long VersionNumber,
    decimal? MonthlySalesTarget = null);

public sealed record ChangeAdministrationBranchStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public sealed record CreateAdministrationRoleCommand(
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<long> PermissionIds);

public sealed record UpdateAdministrationRoleCommand(
    long Id,
    string Name,
    string? Description,
    IReadOnlyCollection<long> PermissionIds,
    long VersionNumber);

public sealed record ChangeAdministrationRoleStatusCommand(
    long Id,
    bool IsActive,
    long VersionNumber);

public sealed record AdministrationUserBranchInput(
    long BranchId,
    bool IsDefault);

public sealed record AdministrationUserRoleInput(
    long RoleId,
    string ScopeType,
    long? BranchId);

public sealed record CreateAdministrationUserCommand(
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    string Password,
    IReadOnlyCollection<AdministrationUserBranchInput> Branches,
    IReadOnlyCollection<AdministrationUserRoleInput> Roles,
    long? EmployeeId = null);

public sealed record UpdateAdministrationUserCommand(
    long Id,
    string FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string UserType,
    string? NewPassword,
    IReadOnlyCollection<AdministrationUserBranchInput> Branches,
    IReadOnlyCollection<AdministrationUserRoleInput> Roles,
    long VersionNumber,
    long? EmployeeId = null);

public sealed record ChangeAdministrationUserStatusCommand(
    long Id,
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
    long PaymentMethodId,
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

public sealed class AdministrationConflictException : InvalidOperationException
{
    public AdministrationConflictException(string message)
        : base(message)
    {
    }

    public AdministrationConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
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
