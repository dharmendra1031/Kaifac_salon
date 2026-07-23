namespace KaifacSalon.Application.Features.Reports;

public static class ReportPermissionCodes
{
    public const string View = "reports.view";
    public const string Export = "reports.export";
}

public sealed record ReportValueResult(string Code, decimal Value, int Count);
public sealed record ReportPeriodResult(DateOnly Date, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales);

public sealed record OperationalReportResult(
    Guid BranchId,
    string BranchCode,
    string BranchName,
    DateOnly From,
    DateOnly To,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    decimal GrossSales,
    decimal Discounts,
    decimal Tax,
    decimal Refunds,
    decimal NetSales,
    int InvoiceCount,
    int AppointmentCount,
    IReadOnlyCollection<ReportValueResult> AppointmentStatuses,
    IReadOnlyCollection<ReportValueResult> PaymentMethods,
    IReadOnlyCollection<ReportPeriodResult> DailySales,
    IReadOnlyCollection<ReportValueResult> TopServices,
    IReadOnlyCollection<ReportValueResult> TopProducts,
    IReadOnlyCollection<ReportValueResult> TopEmployees,
    int LowStockProductCount);

public interface IReportService
{
    Task<OperationalReportResult> GetOperationalAsync(DateOnly from, DateOnly to, CancellationToken token = default);
}
