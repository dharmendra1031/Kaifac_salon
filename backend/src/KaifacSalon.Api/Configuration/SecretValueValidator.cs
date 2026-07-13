namespace KaifacSalon.Api.Configuration;

public static class SecretValueValidator
{
    private const int MinimumSecretLength = 32;
    private const string PlaceholderPrefix = "replace_with_";

    public static bool IsConfigured(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Length >= MinimumSecretLength &&
        !value.StartsWith(PlaceholderPrefix, StringComparison.OrdinalIgnoreCase);
}
