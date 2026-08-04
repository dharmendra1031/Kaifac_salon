namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record RequestCustomerPasswordResetCommand(string Login);
public sealed record RequestCustomerPasswordResetResult(Guid ChallengeId);
public sealed record VerifyCustomerPasswordResetCommand(Guid ChallengeId, string Code);
public sealed record VerifyCustomerPasswordResetResult(Guid ChallengeId, string ResetToken);
public sealed record CompleteCustomerPasswordResetCommand(
    Guid ChallengeId, string ResetToken, string NewPassword);
public sealed record ChangeCustomerPasswordCommand(string CurrentPassword, string NewPassword);
public sealed record DeactivateCustomerAccountCommand(string Password, string Reason);

public interface ICustomerAccountService
{
    Task<RequestCustomerPasswordResetResult> RequestPasswordResetAsync(
        RequestCustomerPasswordResetCommand command, CancellationToken cancellationToken = default);
    Task<VerifyCustomerPasswordResetResult> VerifyPasswordResetAsync(
        VerifyCustomerPasswordResetCommand command, CancellationToken cancellationToken = default);
    Task CompletePasswordResetAsync(
        CompleteCustomerPasswordResetCommand command, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(
        ChangeCustomerPasswordCommand command, CancellationToken cancellationToken = default);
    Task DeactivateAsync(
        DeactivateCustomerAccountCommand command, CancellationToken cancellationToken = default);
}

public static class CustomerAccountValidators
{
    public static void ValidatePassword(string password, string field = "newPassword")
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            errors[field] = ["Password must contain at least 8 characters."];
        else if (password.Length > 128)
            errors[field] = ["Password cannot exceed 128 characters."];
        if (errors.Count > 0) throw new CustomerBookingValidationException(errors);
    }
}

public sealed class CustomerAccountCredentialException()
    : UnauthorizedAccessException("The supplied account credential is invalid.");
