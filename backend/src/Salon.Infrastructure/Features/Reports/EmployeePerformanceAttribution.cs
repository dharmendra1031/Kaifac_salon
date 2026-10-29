namespace Salon.Infrastructure.Features.Reports;

// Shares an invoice line across its recorded employees without duplicating
// the sold quantity or amount in employee performance totals.
public static class EmployeePerformanceAttribution
{
    public static decimal[] Allocate(decimal total, IReadOnlyList<decimal?> contributions,
        int digits)
    {
        if (contributions.Count == 0)
            return [];

        digits = Math.Clamp(digits, 0, 4);
        var weights = contributions.All(value => value.HasValue && value.Value >= 0m)
            ? contributions.Select(value => value!.Value).ToArray()
            : Enumerable.Repeat(1m, contributions.Count).ToArray();
        var sum = weights.Sum();
        if (sum <= 0m)
        {
            Array.Fill(weights, 1m);
            sum = weights.Length;
        }

        var portions = new decimal[weights.Length];
        var remaining = total;
        for (var i = 0; i < portions.Length - 1; i++)
        {
            portions[i] = decimal.Round(total * weights[i] / sum, digits,
                MidpointRounding.AwayFromZero);
            remaining -= portions[i];
        }
        portions[^1] = remaining;
        return portions;
    }
}
