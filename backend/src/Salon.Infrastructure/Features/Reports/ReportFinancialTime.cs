using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Reports;

// Common financial-report time rules. A payment/refund affects a snapshot only
// after it succeeded; its local collection day is not its invoice's sale day.
public static class ReportFinancialTime
{
    public static IQueryable<InvoicePayment> SucceededAsOf(
        IQueryable<InvoicePayment> payments, DateTime asOfUtc) =>
        payments.Where(payment =>
            payment.Status == InvoicePaymentStatuses.Succeeded &&
            payment.SucceededAtUtc.HasValue &&
            payment.SucceededAtUtc.Value <= asOfUtc);

    public static DateOnly LocalDate(DateTime succeededAtUtc, TimeZoneInfo timeZone) =>
        DateOnly.FromDateTime(LocalDateTime(succeededAtUtc, timeZone));

    public static DateTime LocalDateTime(DateTime timestampUtc, TimeZoneInfo timeZone)
    {
        // SQL Server normally returns DateTimeKind.Unspecified for UTC columns.
        var utc = DateTime.SpecifyKind(timestampUtc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
    }

    public static (DateTime StartUtc, DateTime EndUtcExclusive) UtcBounds(
        DateOnly from, DateOnly to, TimeZoneInfo timeZone) =>
        (
            TimeZoneInfo.ConvertTimeToUtc(from.ToDateTime(TimeOnly.MinValue), timeZone),
            TimeZoneInfo.ConvertTimeToUtc(to.AddDays(1).ToDateTime(TimeOnly.MinValue), timeZone)
        );
}
