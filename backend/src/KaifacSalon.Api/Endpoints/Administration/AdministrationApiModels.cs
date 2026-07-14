using KaifacSalon.Application.Features.Administration;

namespace KaifacSalon.Api.Endpoints.Administration;

public sealed record CreateAdministrationBranchRequest(
    string Code,
    string Name,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? TimeZoneId)
{
    public CreateAdministrationBranchCommand ToCommand() => new(
        Code, Name, Phone, Email, AddressLine1, AddressLine2, Locality,
        AdministrativeArea, PostalCode, TimeZoneId);
}

public sealed record UpdateAdministrationBranchRequest(
    string Code,
    string Name,
    string? Phone,
    string? Email,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? TimeZoneId,
    long VersionNumber)
{
    public UpdateAdministrationBranchCommand ToCommand(Guid id) => new(
        id, Code, Name, Phone, Email, AddressLine1, AddressLine2, Locality,
        AdministrativeArea, PostalCode, TimeZoneId, VersionNumber);
}

public sealed record ChangeAdministrationStatusRequest(bool IsActive, long VersionNumber);

public sealed record CreateAdministrationRoleRequest(
    string Code,
    string Name,
    string? Description,
    IReadOnlyCollection<Guid> PermissionIds)
{
    public CreateAdministrationRoleCommand ToCommand() => new(Code, Name, Description, PermissionIds);
}

public sealed record UpdateAdministrationRoleRequest(
    string Name,
    string? Description,
    IReadOnlyCollection<Guid> PermissionIds,
    long VersionNumber)
{
    public UpdateAdministrationRoleCommand ToCommand(Guid id) =>
        new(id, Name, Description, PermissionIds, VersionNumber);
}

public sealed record AdministrationUserBranchRequest(Guid BranchId, bool IsDefault)
{
    public AdministrationUserBranchInput ToInput() => new(BranchId, IsDefault);
}

public sealed record AdministrationUserRoleRequest(Guid RoleId, string ScopeType, Guid? BranchId)
{
    public AdministrationUserRoleInput ToInput() => new(RoleId, ScopeType, BranchId);
}

public sealed record CreateAdministrationUserRequest(
    string FullName,
    string? Email,
    string? Phone,
    string UserType,
    string Password,
    IReadOnlyCollection<AdministrationUserBranchRequest> Branches,
    IReadOnlyCollection<AdministrationUserRoleRequest> Roles)
{
    public CreateAdministrationUserCommand ToCommand() => new(
        FullName, Email, Phone, UserType, Password,
        Branches.Select(item => item.ToInput()).ToArray(),
        Roles.Select(item => item.ToInput()).ToArray());
}

public sealed record UpdateAdministrationUserRequest(
    string FullName,
    string? Email,
    string? Phone,
    string UserType,
    string? NewPassword,
    IReadOnlyCollection<AdministrationUserBranchRequest> Branches,
    IReadOnlyCollection<AdministrationUserRoleRequest> Roles,
    long VersionNumber)
{
    public UpdateAdministrationUserCommand ToCommand(Guid id) => new(
        id, FullName, Email, Phone, UserType, NewPassword,
        Branches.Select(item => item.ToInput()).ToArray(),
        Roles.Select(item => item.ToInput()).ToArray(), VersionNumber);
}

public sealed record UpdateAdministrationSalonSettingsRequest(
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
    long VersionNumber)
{
    public UpdateAdministrationSalonSettingsCommand ToCommand() => new(
        CurrencyCode, CurrencySymbol, CurrencyDecimalDigits, TimeZoneId,
        DefaultLanguageCode, DateFormat, TimeFormat, WeekStartDay,
        FiscalYearStartMonth, FiscalYearStartDay, InvoiceRoundingMode,
        InvoiceRoundingDecimalDigits, IsTaxEnabled, PricesIncludeTax, VersionNumber);
}

public sealed record UpdateAdministrationLanguagesRequest(
    string DefaultLanguageCode,
    IReadOnlyCollection<string> EnabledLanguageCodes)
{
    public UpdateAdministrationLanguagesCommand ToCommand() =>
        new(DefaultLanguageCode, EnabledLanguageCodes);
}

public sealed record AdministrationPaymentMethodRequest(
    Guid PaymentMethodId,
    string DisplayName,
    int DisplayOrder,
    bool IsEnabled,
    string? ProviderCode,
    string? SecretReference,
    long VersionNumber)
{
    public AdministrationPaymentMethodInput ToInput() => new(
        PaymentMethodId, DisplayName, DisplayOrder, IsEnabled,
        ProviderCode, SecretReference, VersionNumber);
}

public sealed record UpdateAdministrationPaymentMethodsRequest(
    IReadOnlyCollection<AdministrationPaymentMethodRequest> PaymentMethods)
{
    public UpdateAdministrationPaymentMethodsCommand ToCommand() =>
        new(PaymentMethods.Select(item => item.ToInput()).ToArray());
}
