namespace Salon.Application.Features.Reports;

public static class ReportPermissionCodes
{
    public const string View = "reports.view";
    public const string Export = "reports.export";
}

public sealed record ReportDefinitionResult(string Key, string Title, string Description, bool IsAvailable,
    string? SetupMessage = null, bool SupportsDetails = false);
public sealed record ReportCategoryResult(string Key, string Title, IReadOnlyCollection<ReportDefinitionResult> Reports);

public sealed record ReportValueResult(string Code, decimal Value, int Count);
public sealed record ReportPeriodResult(DateOnly Date, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales);
public sealed record BranchPerformanceRowResult(long BranchId, string BranchCode, string BranchName, string CurrencyCode, int CurrencyDecimalDigits, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales);
public sealed record BranchPerformanceResult(DateOnly From, DateOnly To, IReadOnlyCollection<BranchPerformanceRowResult> Rows);
public sealed record TaxSummaryRowResult(string ComponentCode, string ComponentNameEnglish, string ComponentNameArabic, decimal RatePercentage, decimal TaxableAmount, decimal TaxAmount, int LineCount);
public sealed record TaxSummaryResult(long BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal TaxableAmount, decimal TaxAmount, IReadOnlyCollection<TaxSummaryRowResult> Rows);
public sealed record DiscountPerformanceRowResult(string AdjustmentType, int InvoiceCount, int AdjustmentCount, decimal DiscountAmount);
public sealed record DiscountPerformanceResult(long BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal GrossSales, decimal DiscountAmount, decimal NetBeforeTax, IReadOnlyCollection<DiscountPerformanceRowResult> Rows);
public sealed record PaymentReconciliationRowResult(string MethodCode, string MethodName, int CollectionCount, decimal CollectedAmount, int RefundCount, decimal RefundedAmount, decimal NetCollected);
public sealed record PaymentReconciliationResult(long BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal CollectedAmount, decimal RefundedAmount, decimal NetCollected, IReadOnlyCollection<PaymentReconciliationRowResult> Rows);
public sealed record RefundReconciliationRowResult(DateOnly Date, int RefundCount, decimal RefundedAmount, int InvoiceCount);
public sealed record RefundReconciliationResult(long BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal RefundedAmount, int RefundCount, IReadOnlyCollection<RefundReconciliationRowResult> Rows);
public sealed record SalesPerformanceRowResult(string Type, string Code, string Name, decimal Quantity, decimal GrossSales, decimal Discounts, decimal NetSales);
public sealed record SalesPerformanceResult(long BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal NetSales, IReadOnlyCollection<SalesPerformanceRowResult> Rows);
public sealed record ReportBrandingResult(long SalonId, string SalonName, string? LogoUrl);

public sealed record PosEmployeeWorkRow(long EmployeeId, string Employee, long? ServiceId,
    string Service, int NumberOfServices, decimal Quantity, decimal GrossAmount,
    decimal Discount, decimal NetAmount);
public sealed record PosEmployeeWorkDetail(DateOnly Date, long InvoiceId, long InvoiceLineId, string InvoiceNumber,
    long EmployeeId, string Employee, long? ServiceId, string Service, decimal Quantity,
    decimal GrossAmount, decimal Discount, decimal NetAmount)
{
    public DateTime? InvoiceLocalDateTime { get; init; }
}
public sealed record PosEmployeeWorkResult(DateOnly From, DateOnly To, string CurrencyCode,
    int CurrencyDecimalDigits, bool CanViewBranch, bool CanExportBranch, int TotalDetails,
    IReadOnlyCollection<ReportFilterOption> Employees,
    IReadOnlyCollection<ReportFilterOption> Services,
    IReadOnlyCollection<PosEmployeeWorkRow> Summary,
    IReadOnlyCollection<PosEmployeeWorkDetail> Details);

public sealed record ReportFilterSelection(
    long? InvoiceId = null,
    long? ServiceId = null,
    long? EmployeeId = null,
    long? CustomerId = null,
    long? ProductId = null,
    string? PaymentMethodCode = null);

public sealed record ReportFilterOption(string Value, string Label);

public sealed record ReportFilterOptionsResult(
    IReadOnlyCollection<ReportFilterOption> Invoices,
    IReadOnlyCollection<ReportFilterOption> Services,
    IReadOnlyCollection<ReportFilterOption> Employees,
    IReadOnlyCollection<ReportFilterOption> Customers,
    IReadOnlyCollection<ReportFilterOption> Products,
    IReadOnlyCollection<ReportFilterOption> PaymentMethods);
// Explicit Dashboard / Management cells. Headings, values and summable numbers
// never have to be combined in the unrelated Sales Report fields.
public sealed record DashboardRowColumns(
    string[] HeadingsEnglish,
    string[] HeadingsArabic,
    string[] Cells,
    decimal?[] Totals)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? WeightedNumerator { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public decimal? WeightedDenominator { get; init; }
}

public sealed record TabularReportRowResult(string Key, string Label, string Detail, int Count, decimal Value, decimal SecondaryValue)
{
    public SalesDetailColumns? Sales { get; init; }
    // Do not add a null field to existing Sales/other report API responses.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DashboardRowColumns? Dashboard { get; init; }
}

// Structured sales fields keep customer, staff, invoice and item values separate for PDF and screen.
public sealed record SalesDetailColumns(
    string Date, string Invoice, string Customer, string Mobile,
    string Item, string Staff, string Quantity)
{
    public string Branch { get; init; } = "";
    public string Product { get; init; } = "";
    public string Reference { get; init; } = "";
    public string Reason { get; init; } = "";
    public string Category { get; init; } = "";
}
public sealed record TabularReportResult(string ReportKey, string ViewMode, long BranchId, DateOnly From, DateOnly To, DateTime AsOfUtc, string CurrencyCode, int CurrencyDecimalDigits, int Page, int PageSize, int TotalCount, IReadOnlyCollection<TabularReportRowResult> Rows, string? BranchDisplay = null);

public sealed record SalesPrintRowResult(string Date, string InvoiceNumber, string BranchCode, string BranchName, string CustomerName, string CustomerMobile, string ItemCode, string ItemName,
    decimal Quantity, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax,
    decimal Refunds, decimal NetSales, string CurrencyCode)
{
    // Invoice-level detail used only by Daily Sales Summary printing.
    public string CashierName { get; init; } = string.Empty;
    public string StaffName { get; init; } = string.Empty;
    public decimal InvoiceAmount { get; init; }
}

public sealed record SalesPrintReportResult(
    string ReportKey,
    string Title,
    DateOnly From,
    DateOnly To,
    string CurrencyCode,
    int CurrencyDecimalDigits,
    IReadOnlyCollection<SalesPrintRowResult> Rows,
    string? BranchDisplay = null);

public sealed record OperationalReportResult(long BranchId, string BranchCode, string BranchName,
    DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal GrossSales,
    decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales,
    int InvoiceCount, int AppointmentCount,
    IReadOnlyCollection<ReportValueResult> AppointmentStatuses,
    IReadOnlyCollection<ReportValueResult> PaymentMethods,
    IReadOnlyCollection<ReportPeriodResult> DailySales,
    IReadOnlyCollection<ReportValueResult> TopServices,
    IReadOnlyCollection<ReportValueResult> TopProducts,
    IReadOnlyCollection<ReportValueResult> TopEmployees,
    int LowStockProductCount);

public interface IReportService
{
    Task<PosEmployeeWorkResult> GetPosEmployeeWorkAsync(DateOnly from, DateOnly to,
        long? employeeId, long? serviceId, int page, CancellationToken token = default,
        int pageSize = 50);
    Task<DayClosingReportResult> GetDayClosingReportAsync(DateOnly date, long branchId,
        long? registerSessionId, CancellationToken token = default);
    Task<OperationalReportResult> GetOperationalAsync(DateOnly from, DateOnly to, CancellationToken token = default, long? requestedBranchId = null);
    Task<BranchPerformanceResult> GetBranchPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<TaxSummaryResult> GetTaxSummaryAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<DiscountPerformanceResult> GetDiscountPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<PaymentReconciliationResult> GetPaymentReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<RefundReconciliationResult> GetRefundReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<SalesPerformanceResult> GetSalesPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<ReportBrandingResult> GetReportBrandingAsync(CancellationToken token = default);
    Task<ReportFilterOptionsResult> GetReportFilterOptionsAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        long? branchFilterId = null,
        CancellationToken token = default);
    Task<TabularReportResult> GetTabularReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        int page,
        int pageSize,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null);
    Task<TabularReportResult> GetSalesDetailReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        int page,
        int pageSize,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null);

    Task<SalesPrintReportResult> GetSalesPrintReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        CancellationToken token = default,
        long? branchFilterId = null,
        ReportFilterSelection? filters = null);

}
