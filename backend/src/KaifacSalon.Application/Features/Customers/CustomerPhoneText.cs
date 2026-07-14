using System.Globalization;
using System.Text;

namespace KaifacSalon.Application.Features.Customers;

public static class CustomerPhoneText
{
    public static string CanonicalizeRequired(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value?.Trim() ?? string.Empty;
        }

        return Canonicalize(value, fieldName);
    }

    public static string? CanonicalizeOptional(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Canonicalize(value, fieldName);
    }

    public static string? NormalizeSearchDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            var decimalDigit = CharUnicodeInfo.GetDecimalDigitValue(character);
            builder.Append(decimalDigit >= 0
                ? (char)('0' + decimalDigit)
                : character);
        }

        return builder.ToString();
    }

    private static string Canonicalize(string value, string fieldName)
    {
        var builder = new StringBuilder(value.Length);
        var hasPlus = false;

        foreach (var character in value.Trim())
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.Format)
            {
                continue;
            }

            var decimalDigit = CharUnicodeInfo.GetDecimalDigitValue(character);
            if (decimalDigit >= 0)
            {
                builder.Append((char)('0' + decimalDigit));
                continue;
            }

            if (character == '+')
            {
                if (hasPlus || builder.Length > 0)
                {
                    ThrowInvalidPhone(fieldName);
                }

                hasPlus = true;
                builder.Append(character);
                continue;
            }

            if (IsAllowedFormattingCharacter(character))
            {
                builder.Append(character);
                continue;
            }

            ThrowInvalidPhone(fieldName);
        }

        return builder.ToString();
    }

    private static void ThrowInvalidPhone(string fieldName) =>
        throw new CustomerManagementValidationException(
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [fieldName] =
                [
                    "Phone numbers can contain decimal digits, spaces, one leading +, -, parentheses, periods or slashes only."
                ]
            });

    private static bool IsAllowedFormattingCharacter(char value) =>
        char.IsWhiteSpace(value) || value is '-' or '(' or ')' or '.' or '/';
}
