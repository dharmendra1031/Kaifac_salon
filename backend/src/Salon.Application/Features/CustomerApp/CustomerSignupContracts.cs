using Salon.Application.Features.Authentication;

namespace Salon.Application.Features.CustomerApp;

public sealed record CustomerSignupOptionsResult(
    bool MobileOtpEnabled,
    bool ActivationCodeEnabled);

public sealed record RequestCustomerSignupOtpCommand(string SalonCode, string Mobile);
public sealed record RequestCustomerSignupOtpResult(
    long ChallengeId,
    DateTime ExpiresAtUtc,
    DateTime ResendAvailableAtUtc,
    string? TestCode);
public sealed record VerifyCustomerSignupOtpCommand(long ChallengeId, string Code);
public sealed record VerifyCustomerSignupOtpResult(long ChallengeId, string RegistrationToken);
public sealed record CompleteCustomerSignupCommand(
    long ChallengeId,
    string RegistrationToken,
    string Password,
    string? FullName,
    string? WhatsApp,
    string? Email,
    string? Gender,
    DateOnly? DateOfBirth,
    string? PreferredLanguageCode);

public interface ICustomerSignupService
{
    Task<CustomerSignupOptionsResult> GetOptionsAsync(string? salonCode, CancellationToken cancellationToken = default);
    Task<RequestCustomerSignupOtpResult> RequestOtpAsync(RequestCustomerSignupOtpCommand command, CancellationToken cancellationToken = default);
    Task<VerifyCustomerSignupOtpResult> VerifyOtpAsync(VerifyCustomerSignupOtpCommand command, CancellationToken cancellationToken = default);
    Task<LoginResult> CompleteAsync(CompleteCustomerSignupCommand command, CancellationToken cancellationToken = default);
}

public sealed class CustomerSignupValidationException(IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Customer signup request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class CustomerSignupUnavailableException(string message) : InvalidOperationException(message);
public sealed class CustomerSignupCredentialException() : UnauthorizedAccessException("The verification credential is invalid or expired.");
