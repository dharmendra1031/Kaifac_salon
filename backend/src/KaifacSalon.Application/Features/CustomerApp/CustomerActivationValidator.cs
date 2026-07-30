namespace KaifacSalon.Application.Features.CustomerApp;

public static class CustomerActivationValidator
{
    public static void ValidateAndThrow(ActivateCustomerAccountCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(command.ActivationCode) ||
            command.ActivationCode.Trim().Length != 48)
            errors[nameof(command.ActivationCode)] =
                ["Enter the 48-character activation code."];

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
            errors[nameof(command.Password)] =
                ["Password must contain at least 8 characters."];
        else if (command.Password.Length > 128)
            errors[nameof(command.Password)] =
                ["Password cannot exceed 128 characters."];

        if (errors.Count > 0)
            throw new CustomerActivationValidationException(errors);
    }
}
