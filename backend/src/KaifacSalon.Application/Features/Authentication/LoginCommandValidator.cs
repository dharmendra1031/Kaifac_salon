namespace KaifacSalon.Application.Features.Authentication;

public static class LoginCommandValidator
{
    public static void ValidateAndThrow(LoginCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(command.Login))
        {
            errors[nameof(command.Login)] = ["Email or phone is required."];
        }
        else if (command.Login.Trim().Length > 254)
        {
            errors[nameof(command.Login)] = ["Email or phone cannot exceed 254 characters."];
        }

        if (string.IsNullOrWhiteSpace(command.Password))
        {
            errors[nameof(command.Password)] = ["Password is required."];
        }
        else if (command.Password.Length > 128)
        {
            errors[nameof(command.Password)] = ["Password cannot exceed 128 characters."];
        }

        if (errors.Count > 0)
        {
            throw new AuthenticationValidationException(errors);
        }
    }
}
