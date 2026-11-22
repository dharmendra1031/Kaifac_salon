using Salon.Application.Features.InitialSetup;

namespace Salon.Api.Endpoints.Setup;

public sealed record InitializeSalonRequest(
    string CountryCode,
    string SalonCode,
    string SalonName,
    string? BusinessPhone,
    string? BusinessEmail,
    string BranchCode,
    string BranchName,
    string? BranchPhone,
    string? BranchEmail,
    string? AddressLine1,
    string? AddressLine2,
    string? Locality,
    string? AdministrativeArea,
    string? PostalCode,
    string OwnerName,
    string? OwnerEmail,
    string? OwnerPhone,
    string Password,
    IReadOnlyCollection<string>? EnabledLanguageCodes,
    // Deprecated request field retained for compatibility with older setup clients.
    // Initial setup now creates every standard role regardless of this value.
    bool CreateStarterRoles = true)
{
    public InitializeSalonCommand ToCommand() =>
        new(
            CountryCode,
            SalonCode,
            SalonName,
            BusinessPhone,
            BusinessEmail,
            BranchCode,
            BranchName,
            BranchPhone,
            BranchEmail,
            AddressLine1,
            AddressLine2,
            Locality,
            AdministrativeArea,
            PostalCode,
            OwnerName,
            OwnerEmail,
            OwnerPhone,
            Password,
            EnabledLanguageCodes,
            CreateStarterRoles);
}
