namespace Salon.Application.Features.InitialSetup;

public sealed record InitialSetupStatusResult(bool IsSetupCompleted);

public sealed record InitializeSalonCommand(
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
    bool CreateStarterRoles = false);

public sealed record InitializeSalonResult(
    long SalonId,
    long BranchId,
    long OwnerUserId,
    string SalonCode,
    string BranchCode,
    string CountryCode,
    string DefaultLanguageCode);

public interface IInitialSetupService
{
    Task<InitialSetupStatusResult> GetStatusAsync(
        CancellationToken cancellationToken = default);

    Task<InitializeSalonResult> InitializeAsync(
        InitializeSalonCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class InitialSetupAlreadyCompletedException()
    : InvalidOperationException("Initial setup has already been completed. A second salon cannot be created.")
{
}

public sealed class InitialSetupConfigurationException(string message)
    : InvalidOperationException(message)
{
}

public sealed class InitialSetupValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Initial setup request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
