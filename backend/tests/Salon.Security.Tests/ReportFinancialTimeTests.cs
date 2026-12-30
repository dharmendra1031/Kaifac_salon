using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ReportFinancialTimeTests
{
    private static InvoicePayment Payment(string number, string direction,
        decimal amount, DateTime? succeededAtUtc,
        string status = InvoicePaymentStatuses.Succeeded) => new()
    {
        PaymentNumber = number,
        MethodCodeSnapshot = "CASH",
        MethodNameSnapshot = "Cash",
        Direction = direction,
        Status = status,
        Amount = amount,
        CurrencyCodeSnapshot = "KWD",
        IdempotencyKey = number,
        RequestHash = "test",
        SucceededAtUtc = succeededAtUtc
    };

    [Fact]
    public void CollectionUsesSuccessfulTransactionDayInBranchTimeZone()
    {
        var kuwait = TimeZoneInfo.CreateCustomTimeZone(
            "Test +03", TimeSpan.FromHours(3), "Test +03", "Test +03");
        // A refund after midnight locally belongs to the new day, even if
        // the original invoice was issued on the previous business date.
        var completed = new DateTime(2026, 10, 20, 22, 30, 0, DateTimeKind.Utc);
        Assert.Equal(new DateOnly(2026, 10, 21),
            ReportFinancialTime.LocalDate(completed, kuwait));
        Assert.Equal(new DateTime(2026, 10, 21, 1, 30, 0),
            ReportFinancialTime.LocalDateTime(DateTime.SpecifyKind(completed, DateTimeKind.Unspecified), kuwait));

        var (start, end) = ReportFinancialTime.UtcBounds(
            new DateOnly(2026, 10, 21), new DateOnly(2026, 10, 21), kuwait);
        Assert.Equal(new DateTime(2026, 10, 20, 21, 0, 0, DateTimeKind.Utc), start);
        Assert.Equal(new DateTime(2026, 10, 21, 21, 0, 0, DateTimeKind.Utc), end);
        Assert.InRange(completed, start, end.AddTicks(-1));
    }

    [Fact]
    public void FutureRefundDoesNotChangeOlderAsOfManagementTotals()
    {
        var before = new DateTime(2026, 10, 20, 15, 0, 0, DateTimeKind.Utc);
        var after = new DateTime(2026, 10, 21, 11, 0, 0, DateTimeKind.Utc);
        var events = new[]
        {
            Payment("refund-now", InvoicePaymentDirections.Refund, 10m, before),
            Payment("refund-tomorrow", InvoicePaymentDirections.Refund, 20m, after),
            Payment("failed-refund", InvoicePaymentDirections.Refund, 30m, before,
                InvoicePaymentStatuses.Failed),
            Payment("undated-refund", InvoicePaymentDirections.Refund, 40m, null),
            Payment("sale-payment", InvoicePaymentDirections.Payment, 100m, before)
        }.AsQueryable();

        var snapshot = ReportFinancialTime.SucceededAsOf(events, before)
            .Where(payment => payment.Direction == InvoicePaymentDirections.Refund)
            .Sum(payment => payment.Amount);
        var laterSnapshot = ReportFinancialTime.SucceededAsOf(events, after)
            .Where(payment => payment.Direction == InvoicePaymentDirections.Refund)
            .Sum(payment => payment.Amount);

        Assert.Equal(10m, snapshot);
        Assert.Equal(30m, laterSnapshot);
        Assert.Equal(90m, 100m - snapshot);
        Assert.Equal(70m, 100m - laterSnapshot);
    }
}
