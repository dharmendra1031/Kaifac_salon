using Salon.Application.Features.Pos;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private static string NormalizeRequired(string value) =>
        value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PosValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message]
        });
}
