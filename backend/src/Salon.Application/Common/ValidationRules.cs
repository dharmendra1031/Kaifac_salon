using System.Text.RegularExpressions;

namespace Salon.Application.Common;

public static partial class ValidationRules
{
    public static bool IsCode(string value) => CodePattern().IsMatch(value);

    public static void ValidateCode(string? value, IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
            errors["code"] = ["Code is required."];
        else if (normalized.Length > 50)
            errors["code"] = ["Code cannot exceed 50 characters."];
        else if (!IsCode(normalized))
            errors["code"] = ["Code can contain letters, numbers, hyphens and underscores only."];
    }

    public static void ValidateRequired(
        string? value,
        string fieldName,
        string label,
        int maximumLength,
        IDictionary<string, string[]> errors)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
            errors[fieldName] = [$"{label} is required."];
        else if (normalized.Length > maximumLength)
            errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
    }

    public static void ValidateOptional(
        string? value,
        string fieldName,
        string label,
        int maximumLength,
        IDictionary<string, string[]> errors)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Trim().Length > maximumLength)
            errors[fieldName] = [$"{label} cannot exceed {maximumLength} characters."];
    }

    public static void ValidateVersion(long versionNumber, IDictionary<string, string[]> errors)
    {
        if (versionNumber < 1)
            errors[nameof(versionNumber)] = ["A valid record version is required."];
    }

    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex CodePattern();
}
