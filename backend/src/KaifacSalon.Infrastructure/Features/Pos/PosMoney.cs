using KaifacSalon.Application.Features.Pos;

namespace KaifacSalon.Infrastructure.Features.Pos;

internal static class PosMoney
{
    public static decimal Currency(decimal value, PosBranchRuntime runtime) =>
        Round(value, runtime.CurrencyDecimalDigits, "HALF_UP");

    public static decimal Invoice(decimal value, PosBranchRuntime runtime) =>
        Round(value, runtime.InvoiceRoundingDecimalDigits, runtime.InvoiceRoundingMode);

    public static decimal Round(decimal value, int digits, string mode)
    {
        if (digits is < 0 or > 4)
            throw new PosConflictException("POS rounding digits must be between 0 and 4.");

        return mode switch
        {
            "HALF_UP" => decimal.Round(value, digits, MidpointRounding.AwayFromZero),
            "HALF_EVEN" => decimal.Round(value, digits, MidpointRounding.ToEven),
            "DOWN" => Truncate(value, digits),
            "UP" => RoundAwayFromZero(value, digits),
            _ => throw new PosConflictException($"POS rounding mode '{mode}' is not supported.")
        };
    }

    private static decimal Truncate(decimal value, int digits)
    {
        var scale = PowerOfTen(digits);
        return decimal.Truncate(value * scale) / scale;
    }

    private static decimal RoundAwayFromZero(decimal value, int digits)
    {
        var scale = PowerOfTen(digits);
        return value >= 0
            ? decimal.Ceiling(value * scale) / scale
            : decimal.Floor(value * scale) / scale;
    }

    private static decimal PowerOfTen(int digits) => digits switch
    {
        0 => 1m,
        1 => 10m,
        2 => 100m,
        3 => 1000m,
        4 => 10000m,
        _ => throw new ArgumentOutOfRangeException(nameof(digits))
    };
}
