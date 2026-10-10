using System.Text.Json;

namespace Salon.Application.Features.Pos;

public static partial class PosHeldBillValidators
{
    private static bool TryGetObject(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors,
        out JsonElement value)
    {
        if (!parent.TryGetProperty(propertyName, out value) || value.ValueKind != JsonValueKind.Object)
        {
            errors[errorKey] = ["Value must be a JSON object."];
            return false;
        }
        return true;
    }

    private static void RequiredPositiveId(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetInt64(out var id) ||
            id <= 0)
        {
            errors[errorKey] = ["A positive identifier is required."];
        }
    }

    private static void RequiredPositiveNumber(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) ||
            value.ValueKind != JsonValueKind.Number ||
            !value.TryGetDecimal(out var number) ||
            number <= 0)
        {
            errors[errorKey] = ["A positive numeric value is required."];
        }
    }

    private static void RequiredEnumText(
        JsonElement parent,
        string propertyName,
        string errorKey,
        IReadOnlyCollection<string> allowed,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["A supported value is required."];
            return;
        }
        var text = value.GetString()?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(text) || !allowed.Contains(text))
            errors[errorKey] = ["A supported value is required."];
    }

    private static void RequiredJsonText(
        JsonElement parent,
        string propertyName,
        string errorKey,
        int maxLength,
        bool allowEmpty,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["Text value is required."];
            return;
        }
        var text = value.GetString() ?? string.Empty;
        if ((!allowEmpty && string.IsNullOrWhiteSpace(text)) || text.Length > maxLength)
            errors[errorKey] = [$"Text value must be {(allowEmpty ? "at most" : "between 1 and")} {maxLength} characters."];
    }

    private static string? ReadOptionalText(
        JsonElement parent,
        string propertyName,
        int maxLength,
        string errorKey,
        IDictionary<string, string[]> errors)
    {
        if (!parent.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.String)
        {
            errors[errorKey] = ["Value must be text."];
            return null;
        }

        var text = value.GetString()?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        if (text.Length > maxLength)
        {
            errors[errorKey] = [$"Value cannot exceed {maxLength} characters."];
            return null;
        }
        return text;
    }

    private static void RequiredText(
        string? value,
        string key,
        int maxLength,
        IDictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
            errors[key] = ["A value is required."];
        else if (value.Trim().Length > maxLength)
            errors[key] = [$"Value cannot exceed {maxLength} characters."];
    }

    private static Dictionary<string, string[]> NewErrors() =>
        new(StringComparer.OrdinalIgnoreCase);

    private static void Throw(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count > 0) throw new PosValidationException(errors);
    }
}
