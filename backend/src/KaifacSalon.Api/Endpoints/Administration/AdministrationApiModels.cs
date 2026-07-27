using KaifacSalon.Application.Features.Administration;

namespace KaifacSalon.Api.Endpoints.Administration;

public sealed record CreateAdministrationBranchRequest(
    string? Code,
    string? Name,
    string? CoverImageUrl,
    string? GalleryImageUrlsJson,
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
        Code ?? string.Empty,
        Name ?? string.Empty,
        CoverImageUrl,
        GalleryImageUrlsJson,
        Phone,
        Email,
        AddressLine1,
        AddressLine2,
        Locality,
        AdministrativeArea,
        PostalCode,
        TimeZoneId);
}

public sealed record UpdateAdministrationBranchRequest(
    string? Code,
    string? Name,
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
    long VersionNumber)
{
    public UpdateAdministrationBranchCommand ToCommand(Guid id) => new(
        id,
        Code ?? string.Empty,
        Name ?? string.Empty,
        CoverImageUrl,
        GalleryImageUrlsJson,
        Phone,
        Email,
        AddressLine1,
        AddressLine2,
        Locality,
        AdministrativeArea,
        PostalCode,
        TimeZoneId,
        VersionNumber);
}

public sealed record ChangeAdministrationStatusRequest(bool IsActive, long VersionNumber);

public sealed record CreateAdministrationRoleRequest(
    string? Code,
    string? Name,
    string? Description,
    IReadOnlyCollection<Guid>? PermissionIds)
{
    public CreateAdministrationRoleCommand ToCommand() => new(
        Code ?? string.Empty,
        Name ?? string.Empty,
        Description,
        PermissionIds ?? Array.Empty<Guid>());
}

public sealed record UpdateAdministrationRoleRequest(
    string? Name,
    string? Description,
    IReadOnlyCollection<Guid>? PermissionIds,
    long VersionNumber)
{
    public UpdateAdministrationRoleCommand ToCommand(Guid id) => new(
        id,
        Name ?? string.Empty,
        Description,
        PermissionIds ?? Array.Empty<Guid>(),
        VersionNumber);
}

public sealed record AdministrationUserBranchRequest(Guid BranchId, bool IsDefault)
{
    public AdministrationUserBranchInput ToInput() => new(BranchId, IsDefault);
}

public sealed record AdministrationUserRoleRequest(Guid RoleId, string? ScopeType, Guid? BranchId)
{
    public AdministrationUserRoleInput ToInput() => new(
        RoleId,
        ScopeType ?? string.Empty,
        BranchId);
}

public sealed record CreateAdministrationUserRequest(
    string? FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string? UserType,
    string? Password,
    IReadOnlyCollection<AdministrationUserBranchRequest?>? Branches,
    IReadOnlyCollection<AdministrationUserRoleRequest?>? Roles)
{
    public CreateAdministrationUserCommand ToCommand() => new(
        FullName ?? string.Empty,
        AvatarUrl,
        Email,
        Phone,
        UserType ?? string.Empty,
        Password ?? string.Empty,
        (Branches ?? Array.Empty<AdministrationUserBranchRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationUserBranchInput(Guid.Empty, false))
            .ToArray(),
        (Roles ?? Array.Empty<AdministrationUserRoleRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationUserRoleInput(Guid.Empty, string.Empty, null))
            .ToArray());
}

public sealed record UpdateAdministrationUserRequest(
    string? FullName,
    string? AvatarUrl,
    string? Email,
    string? Phone,
    string? UserType,
    string? NewPassword,
    IReadOnlyCollection<AdministrationUserBranchRequest?>? Branches,
    IReadOnlyCollection<AdministrationUserRoleRequest?>? Roles,
    long VersionNumber)
{
    public UpdateAdministrationUserCommand ToCommand(Guid id) => new(
        id,
        FullName ?? string.Empty,
        AvatarUrl,
        Email,
        Phone,
        UserType ?? string.Empty,
        NewPassword,
        (Branches ?? Array.Empty<AdministrationUserBranchRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationUserBranchInput(Guid.Empty, false))
            .ToArray(),
        (Roles ?? Array.Empty<AdministrationUserRoleRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationUserRoleInput(Guid.Empty, string.Empty, null))
            .ToArray(),
        VersionNumber);
}

public sealed record UpdateAdministrationSalonSettingsRequest(
    string? LogoUrl,
    string? CurrencyCode,
    string? CurrencySymbol,
    int CurrencyDecimalDigits,
    string? TimeZoneId,
    string? DefaultLanguageCode,
    string? DateFormat,
    string? TimeFormat,
    int WeekStartDay,
    int FiscalYearStartMonth,
    int FiscalYearStartDay,
    string? InvoiceRoundingMode,
    int InvoiceRoundingDecimalDigits,
    bool IsTaxEnabled,
    bool PricesIncludeTax,
    long VersionNumber)
{
    public UpdateAdministrationSalonSettingsCommand ToCommand() => new(
        LogoUrl,
        CurrencyCode ?? string.Empty,
        CurrencySymbol ?? string.Empty,
        CurrencyDecimalDigits,
        TimeZoneId ?? string.Empty,
        DefaultLanguageCode ?? string.Empty,
        DateFormat ?? string.Empty,
        TimeFormat ?? string.Empty,
        WeekStartDay,
        FiscalYearStartMonth,
        FiscalYearStartDay,
        InvoiceRoundingMode ?? string.Empty,
        InvoiceRoundingDecimalDigits,
        IsTaxEnabled,
        PricesIncludeTax,
        VersionNumber);
}

public sealed record UpdateAdministrationLanguagesRequest(
    string? DefaultLanguageCode,
    IReadOnlyCollection<string?>? EnabledLanguageCodes)
{
    public UpdateAdministrationLanguagesCommand ToCommand() => new(
        DefaultLanguageCode ?? string.Empty,
        (EnabledLanguageCodes ?? Array.Empty<string?>())
            .Select(item => item ?? string.Empty)
            .ToArray());
}

public sealed record AdministrationPaymentMethodRequest(
    Guid PaymentMethodId,
    string? DisplayName,
    int DisplayOrder,
    bool IsEnabled,
    string? ProviderCode,
    string? SecretReference,
    long VersionNumber)
{
    public AdministrationPaymentMethodInput ToInput() => new(
        PaymentMethodId,
        DisplayName ?? string.Empty,
        DisplayOrder,
        IsEnabled,
        ProviderCode,
        SecretReference,
        VersionNumber);
}

public sealed record UpdateAdministrationPaymentMethodsRequest(
    IReadOnlyCollection<AdministrationPaymentMethodRequest?>? PaymentMethods)
{
    public UpdateAdministrationPaymentMethodsCommand ToCommand() => new(
        (PaymentMethods ?? Array.Empty<AdministrationPaymentMethodRequest?>())
            .Select(item => item?.ToInput() ?? new AdministrationPaymentMethodInput(
                Guid.Empty,
                string.Empty,
                0,
                false,
                null,
                null,
                0))
            .ToArray());
}
