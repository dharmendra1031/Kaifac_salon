namespace KaifacSalon.Application.Features.Customers;

public static class CustomerPermissionCodes
{
    public const string View = "customers.view";
    public const string Manage = "customers.manage";
}

public static class CustomerGenderCodes
{
    public const string Male = "MALE";
    public const string Female = "FEMALE";
    public const string Other = "OTHER";
    public const string PreferNotToSay = "PREFER_NOT_TO_SAY";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(
        [Male, Female, Other, PreferNotToSay],
        StringComparer.OrdinalIgnoreCase);
}

public sealed record CustomerLanguageOptionResult(
    string Code,
    string Name,
    string NativeName,
    bool IsRightToLeft);

public sealed record CustomerOptionsResult(
    string CountryCode,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength,
    string TimeZoneId,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<CustomerLanguageOptionResult> Languages);

public sealed record CustomerSummaryResult(
    Guid Id,
    string Code,
    string FullName,
    string? PhotoUrl,
    string Mobile,
    string? Email,
    DateOnly? DateOfBirth,
    DateTime? LastVisitAtUtc,
    bool IsActive,
    long VersionNumber);

public sealed record CustomerResult(
    Guid Id,
    string Code,
    string FullName,
    string? PhotoUrl,
    string Mobile,
    string? WhatsApp,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string? Notes,
    DateTime? LastVisitAtUtc,
    bool IsActive,
    long VersionNumber);

public sealed record CustomerListResult(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<CustomerSummaryResult> Items);

public sealed record CreateCustomerCommand
{
    public CreateCustomerCommand(
        string fullName,
        string? photoUrl,
        string mobile,
        string? whatsApp,
        string? email,
        string? gender,
        DateOnly? dateOfBirth,
        string? preferredLanguageCode,
        string? addressLine1,
        string? addressLine2,
        string? locality,
        string? administrativeArea,
        string? postalCode,
        string? notes)
    {
        FullName = fullName;
        PhotoUrl = photoUrl;
        Mobile = CustomerPhoneText.CanonicalizeRequired(mobile, "mobile");
        WhatsApp = CustomerPhoneText.CanonicalizeOptional(whatsApp, "whatsApp");
        Email = email;
        Gender = gender;
        DateOfBirth = dateOfBirth;
        PreferredLanguageCode = preferredLanguageCode;
        AddressLine1 = addressLine1;
        AddressLine2 = addressLine2;
        Locality = locality;
        AdministrativeArea = administrativeArea;
        PostalCode = postalCode;
        Notes = notes;
    }

    public string FullName { get; }
    public string? PhotoUrl { get; }
    public string Mobile { get; }
    public string? WhatsApp { get; }
    public string? Email { get; }
    public string? Gender { get; }
    public DateOnly? DateOfBirth { get; }
    public string? PreferredLanguageCode { get; }
    public string? AddressLine1 { get; }
    public string? AddressLine2 { get; }
    public string? Locality { get; }
    public string? AdministrativeArea { get; }
    public string? PostalCode { get; }
    public string? Notes { get; }
}

public sealed record UpdateCustomerCommand
{
    public UpdateCustomerCommand(
        Guid id,
        string fullName,
        string? photoUrl,
        string mobile,
        string? whatsApp,
        string? email,
        string? gender,
        DateOnly? dateOfBirth,
        string? preferredLanguageCode,
        string? addressLine1,
        string? addressLine2,
        string? locality,
        string? administrativeArea,
        string? postalCode,
        string? notes,
        long versionNumber)
    {
        Id = id;
        FullName = fullName;
        PhotoUrl = photoUrl;
        Mobile = CustomerPhoneText.CanonicalizeRequired(mobile, "mobile");
        WhatsApp = CustomerPhoneText.CanonicalizeOptional(whatsApp, "whatsApp");
        Email = email;
        Gender = gender;
        DateOfBirth = dateOfBirth;
        PreferredLanguageCode = preferredLanguageCode;
        AddressLine1 = addressLine1;
        AddressLine2 = addressLine2;
        Locality = locality;
        AdministrativeArea = administrativeArea;
        PostalCode = postalCode;
        Notes = notes;
        VersionNumber = versionNumber;
    }

    public Guid Id { get; }
    public string FullName { get; }
    public string? PhotoUrl { get; }
    public string Mobile { get; }
    public string? WhatsApp { get; }
    public string? Email { get; }
    public string? Gender { get; }
    public DateOnly? DateOfBirth { get; }
    public string? PreferredLanguageCode { get; }
    public string? AddressLine1 { get; }
    public string? AddressLine2 { get; }
    public string? Locality { get; }
    public string? AdministrativeArea { get; }
    public string? PostalCode { get; }
    public string? Notes { get; }
    public long VersionNumber { get; }
}

public sealed record ChangeCustomerStatusCommand(
    Guid Id,
    bool IsActive,
    long VersionNumber);

public interface ICustomerManagementService
{
    Task<CustomerOptionsResult> GetOptionsAsync(
        CancellationToken cancellationToken = default);

    Task<CustomerListResult> GetCustomersAsync(
        int page,
        int pageSize,
        bool includeInactive,
        int? birthdayMonth,
        string? search,
        CancellationToken cancellationToken = default);

    Task<CustomerResult> GetCustomerAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<CustomerResult> CreateCustomerAsync(
        CreateCustomerCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerResult> UpdateCustomerAsync(
        UpdateCustomerCommand command,
        CancellationToken cancellationToken = default);

    Task<CustomerResult> ChangeCustomerStatusAsync(
        ChangeCustomerStatusCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerManagementValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Customer management request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class CustomerManagementNotFoundException(string message)
    : KeyNotFoundException(message)
{
}

public sealed class CustomerManagementConflictException(string message)
    : InvalidOperationException(message)
{
}

public sealed class CustomerManagementConcurrencyException()
    : InvalidOperationException("This customer was changed by another user. Refresh the page and try again.")
{
}

public sealed class CustomerManagementAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.")
{
}
