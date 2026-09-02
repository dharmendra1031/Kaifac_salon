using Salon.Application.Features.Pos;
using Xunit;

namespace Salon.Application.Tests;

public sealed class PosValidatorsTests
{
    [Fact]
    public void Sale_requires_at_least_one_line()
    {
        var command = new CompletePosSaleCommand(
            new PosSaleInput(Random.Shared.NextInt64(1, long.MaxValue), null, "Walk-in", null, null, null, null, [], null),
            [],
            "sale-key");

        var exception = Assert.Throws<PosValidationException>(() => PosValidators.ValidateAndThrow(command));

        Assert.Contains("lines", exception.Errors.Keys);
    }

    [Fact]
    public void Invoice_search_rejects_reversed_date_range()
    {
        var query = new PosInvoiceListQuery(null, new DateOnly(2026, 7, 25), new DateOnly(2026, 7, 1), null, 1, 25);

        var exception = Assert.Throws<PosValidationException>(() => PosValidators.ValidateAndThrow(query));

        Assert.Contains("to", exception.Errors.Keys);
    }

    [Fact]
    public void Return_rejects_duplicate_invoice_lines()
    {
        var lineId = Random.Shared.NextInt64(1, long.MaxValue);
        var lines = new[]
        {
            new PosReturnLineInput(lineId, 1, 1, "RESTOCK", null),
            new PosReturnLineInput(lineId, 1, 1, "RESTOCK", null),
        };
        var refunds = new[]
        {
            new PosRefundInput(Random.Shared.NextInt64(1, long.MaxValue), Random.Shared.NextInt64(1, long.MaxValue), 10, null, null),
        };
        var command = new CreatePosReturnCommand(Random.Shared.NextInt64(1, long.MaxValue), "Duplicate scan", lines, refunds, "return-key");

        var exception = Assert.Throws<PosValidationException>(() => PosValidators.ValidateAndThrow(command));

        Assert.Contains("lines", exception.Errors.Keys);
    }
}
