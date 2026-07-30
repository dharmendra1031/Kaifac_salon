using KaifacSalon.Application.Features.Customers;

namespace KaifacSalon.Api.Endpoints.Customers;

public sealed record CreateCustomerRequest(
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
    string? Notes)
{
    public CreateCustomerCommand ToCommand() =>
        new(
            FullName,
            PhotoUrl,
            Mobile,
            WhatsApp,
            Email,
            Gender,
            DateOfBirth,
            PreferredLanguageCode,
            AddressLine1,
            AddressLine2,
            Locality,
            AdministrativeArea,
            PostalCode,
            Notes);
}

public sealed record UpdateCustomerRequest(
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
    long VersionNumber)
{
    public UpdateCustomerCommand ToCommand(Guid id) =>
        new(
            id,
            FullName,
            PhotoUrl,
            Mobile,
            WhatsApp,
            Email,
            Gender,
            DateOfBirth,
            PreferredLanguageCode,
            AddressLine1,
            AddressLine2,
            Locality,
            AdministrativeArea,
            PostalCode,
            Notes,
            VersionNumber);
}

public sealed record ChangeCustomerStatusRequest(
    bool IsActive,
    long VersionNumber);

public sealed record CustomerAppActivationResponse(
    Guid CustomerId,
    string CustomerName,
    string ActivationCode,
    DateTime ExpiresAtUtc);

public sealed record CustomerLanguageOptionResponse(
    string Code,
    string Name,
    string NativeName,
    bool IsRightToLeft)
{
    public static CustomerLanguageOptionResponse FromResult(
        CustomerLanguageOptionResult result) =>
        new(result.Code, result.Name, result.NativeName, result.IsRightToLeft);
}

public sealed record CustomerOptionsResponse(
    string CountryCode,
    string PhoneCountryCode,
    int? PhoneMinLength,
    int? PhoneMaxLength,
    string TimeZoneId,
    DateOnly TodayLocalDate,
    IReadOnlyCollection<CustomerLanguageOptionResponse> Languages)
{
    public static CustomerOptionsResponse FromResult(CustomerOptionsResult result) =>
        new(
            result.CountryCode,
            result.PhoneCountryCode,
            result.PhoneMinLength,
            result.PhoneMaxLength,
            result.TimeZoneId,
            result.TodayLocalDate,
            result.Languages.Select(CustomerLanguageOptionResponse.FromResult).ToArray());
}

public sealed record CustomerSummaryResponse(
    Guid Id,
    string Code,
    string FullName,
    string? PhotoUrl,
    string Mobile,
    string? Email,
    DateOnly? DateOfBirth,
    DateTime? LastVisitAtUtc,
    bool IsActive,
    long VersionNumber)
{
    public static CustomerSummaryResponse FromResult(CustomerSummaryResult result) =>
        new(
            result.Id,
            result.Code,
            result.FullName,
            result.PhotoUrl,
            result.Mobile,
            result.Email,
            result.DateOfBirth,
            result.LastVisitAtUtc,
            result.IsActive,
            result.VersionNumber);
}

public sealed record CustomerResponse(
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
    long VersionNumber)
{
    public static CustomerResponse FromResult(CustomerResult result) =>
        new(
            result.Id,
            result.Code,
            result.FullName,
            result.PhotoUrl,
            result.Mobile,
            result.WhatsApp,
            result.Email,
            result.Gender,
            result.DateOfBirth,
            result.PreferredLanguageCode,
            result.AddressLine1,
            result.AddressLine2,
            result.Locality,
            result.AdministrativeArea,
            result.PostalCode,
            result.Notes,
            result.LastVisitAtUtc,
            result.IsActive,
            result.VersionNumber);
}

public sealed record CustomerListResponse(
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    IReadOnlyCollection<CustomerSummaryResponse> Items)
{
    public static CustomerListResponse FromResult(CustomerListResult result) =>
        new(
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.Items.Select(CustomerSummaryResponse.FromResult).ToArray());
}
