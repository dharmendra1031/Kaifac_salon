using KaifacSalon.Application.Features.Authentication;

namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record IssueCustomerActivationCommand(Guid CustomerId);

public sealed record CustomerActivationIssueResult(
    Guid CustomerId,
    string CustomerName,
    string ActivationCode,
    DateTime ExpiresAtUtc);

public sealed record ActivateCustomerAccountCommand(
    string ActivationCode,
    string Password);

public interface ICustomerActivationService
{
    Task<CustomerActivationIssueResult> IssueAsync(
        IssueCustomerActivationCommand command,
        CancellationToken cancellationToken = default);

    Task<LoginResult> ActivateAsync(
        ActivateCustomerAccountCommand command,
        CancellationToken cancellationToken = default);
}

public sealed class CustomerActivationValidationException(
    IReadOnlyDictionary<string, string[]> errors)
    : ArgumentException("Customer activation request validation failed.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

public sealed class CustomerActivationNotFoundException(string message)
    : KeyNotFoundException(message);

public sealed class CustomerActivationConflictException(string message)
    : InvalidOperationException(message);

public sealed class CustomerActivationAuthenticationException()
    : UnauthorizedAccessException("A valid authenticated salon session is required.");
