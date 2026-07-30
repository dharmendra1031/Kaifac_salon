namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerProfileResult(
    Guid Id,
    string Code,
    string FullName,
    string? PhotoUrl,
    string Mobile,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    long VersionNumber);

public sealed record UpdateCustomerProfileCommand(
    string FullName,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    long VersionNumber);

public interface ICustomerProfileService
{
    Task<CustomerProfileResult> GetAsync(CancellationToken cancellationToken = default);
    Task<CustomerProfileResult> UpdateAsync(
        UpdateCustomerProfileCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerProfileUnavailableException(string message)
    : InvalidOperationException(message);

public sealed class CustomerProfileConflictException(string message)
    : InvalidOperationException(message);
