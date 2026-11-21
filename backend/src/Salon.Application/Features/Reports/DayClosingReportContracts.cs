namespace Salon.Application.Features.Reports;

public sealed record DayClosingMoneyRow(string Label, decimal Amount);
public sealed record DayClosingSalesRow(string Label, decimal Quantity, decimal Amount);
public sealed record DayClosingEmployeeServiceRow(string Employee, string ServiceName,
    int NumberOfServices, decimal Quantity, decimal GrossAmount, decimal Discount, decimal NetAmount);
public sealed record DayClosingCategoryRow(string Category, decimal Quantity, decimal Amount);
public sealed record DayClosingInvoiceSummary(int TotalInvoices, int PaidInvoices,
    int CancelledInvoices, int RefundInvoices);
public sealed record DayClosingInvoiceDetail(string InvoiceNumber, string ItemEnglish,
    string ItemArabic, decimal Quantity, decimal Discount, decimal NetAmount,
    decimal GrossAmount = 0m, string EmployeeName = "Not assigned");
public sealed record DayClosingPaymentDetail(string InvoiceNumber, string Method,
    string Direction, decimal Amount);
public sealed record DayClosingSessionOption(long Id, string Cashier, DateTime OpenedAtUtc,
    DateTime? ClosedAtUtc);

public sealed record DayClosingReportResult(
    DateOnly Date, long BranchId, string BranchName, long? RegisterSessionId,
    string Cashier, string CurrencyCode, int CurrencyDecimalDigits,
    bool CashReconciliationComplete,
    IReadOnlyCollection<DayClosingSessionOption> Sessions,
    IReadOnlyCollection<DayClosingSalesRow> SalesSummary,
    IReadOnlyCollection<DayClosingMoneyRow> PaymentModes,
    IReadOnlyCollection<DayClosingMoneyRow> CashReconciliation,
    IReadOnlyCollection<DayClosingEmployeeServiceRow> EmployeeServiceSummary,
    IReadOnlyCollection<DayClosingCategoryRow> ServiceCategorySummary,
    DayClosingInvoiceSummary InvoiceSummary,
    IReadOnlyCollection<DayClosingMoneyRow> FinalClosing,
    IReadOnlyCollection<DayClosingInvoiceDetail>? InvoiceDetails = null,
    IReadOnlyCollection<DayClosingPaymentDetail>? PaymentDetails = null);

