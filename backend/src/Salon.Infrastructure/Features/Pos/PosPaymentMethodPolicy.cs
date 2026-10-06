using Salon.Application.Features.Pos;

namespace Salon.Infrastructure.Features.Pos;

internal static class PosPaymentMethodPolicy
{
    private static readonly HashSet<string> India =
        new(["CASH", "CARD", "UPI", "NET_BANKING", "WALLET"], StringComparer.Ordinal);

    private static readonly HashSet<string> Kuwait =
        new(["CASH", "CARD", "WAMD", "KNET", "VISA", "MASTERCARD", "APPLE_PAY"],
            StringComparer.Ordinal);

    internal static IReadOnlySet<string> AllowedCodes(string countryCode) => countryCode switch
    {
        "IN" => India,
        "KW" => Kuwait,
        _ => throw new PosConflictException($"Country '{countryCode}' is not supported by POS.")
    };
}
