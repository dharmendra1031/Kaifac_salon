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

    public static bool IsPhoneLikeSearch(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var hasDigit = false;
        var hasPlus = false;
        var hasVisibleCharacter = false;

        foreach (var character in value.Trim())
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.Format)
            {
                continue;
            }

            if (CharUnicodeInfo.GetDecimalDigitValue(character) >= 0)
            {
                hasDigit = true;
                hasVisibleCharacter = true;
                continue;
            }

            if (character == '+')
            {
                if (hasPlus || hasVisibleCharacter)
                {
                    return false;
                }

                hasPlus = true;
                hasVisibleCharacter = true;
                continue;
            }

            if (!IsAllowedFormattingCharacter(character))
            {
                return false;
            }

            if (!char.IsWhiteSpace(character))
            {
                hasVisibleCharacter = true;
            }
        }

        return hasDigit;
    }

    public static string ExtractAsciiDigits(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            var decimalDigit = CharUnicodeInfo.GetDecimalDigitValue(character);
            if (decimalDigit >= 0)
            {
                builder.Append((char)('0' + decimalDigit));
            }
        }

        return builder.ToString();
    }

    public static string NormalizeSearchDigits(
        string value,
        string phoneCountryCode,
        int maximumLocalLength)
    {
        var digits = ExtractAsciiDigits(value);
        var countryPrefix = ExtractAsciiDigits(phoneCountryCode);

        if (digits.Length == 0 ||
            countryPrefix.Length == 0 ||
            maximumLocalLength < 1 ||
            digits.Length <= maximumLocalLength)
        {
            return digits;
        }

        var internationalPrefix = $"00{countryPrefix}";
        if (digits.StartsWith(internationalPrefix, StringComparison.Ordinal))
        {
            return digits[internationalPrefix.Length..];
        }

        return digits.StartsWith(countryPrefix, StringComparison.Ordinal)
            ? digits[countryPrefix.Length..]
            : digits;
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
