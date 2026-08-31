namespace Salon.Application.Features.Reports;

public static class ReportPermissionCodes
{
    public const string View = "reports.view";
    public const string Export = "reports.export";
}

public sealed record ReportDefinitionResult(string Key, string Title, string Description, bool IsAvailable, string? SetupMessage = null);
public sealed record ReportCategoryResult(string Key, string Title, IReadOnlyCollection<ReportDefinitionResult> Reports);

public static class ReportCatalog
{
    private static ReportDefinitionResult Ready(string key, string title, string description) => new(key, title, description, true);
    public static IReadOnlyCollection<ReportCategoryResult> All { get; } =
    [
        new("sales", "Sales & Finance",
        [
            Ready("sales-summary", "Sales Summary", "Posted invoices and reconciled sales grouped by business date."),
            Ready("branch-performance", "Branch Performance", "Compare authorized branch revenue, invoices and refunds."),
            Ready("tax-summary", "Tax Summary", "Taxable sales and tax component reconciliation."),
            Ready("discount-performance", "Discount Performance", "Manual, membership, loyalty and package adjustment impact."),
            Ready("refund-reconciliation", "Refund Reconciliation", "Refund activity and net sales impact by business date."),
            Ready("payment-reconciliation", "Payment Reconciliation", "Succeeded collections and refunds grouped by payment method."),
            Ready("sales-performance", "Sales Performance", "Top services, products and primary employees.")
        ]),
        new("appointments", "Appointments",
        [
            Ready("appointment-register", "Appointment Register", "Appointment activity with customer, source, status and assigned employee."),
            Ready("appointment-status", "Status Performance", "Bookings, completions, cancellations and no-shows."),
            Ready("appointment-source", "Source Performance", "Admin, walk-in, customer-app and online booking mix."),
            Ready("appointment-cancellations", "Cancellation & No-show Analysis", "Cancellation reasons and no-show patterns."),
            Ready("appointment-completion", "Completion Performance", "Booking-to-service completion timing.")
        ]),
        new("services", "Services & Packages",
        [Ready("service-performance", "Service Performance", "Service quantity, sales and tax performance."), Ready("service-category-performance", "Category Performance", "Service category revenue mix."), Ready("package-performance", "Package Performance", "Package sales, usage and remaining balances.")]),
        new("customers", "Customers & Benefits",
        [Ready("new-customers", "New Customers", "New customer registrations."), Ready("returning-customers", "Returning Customers", "Repeat customer activity."), Ready("customer-spending", "Customer Spending", "Customer invoice and net-spend ranking."), Ready("membership-performance", "Membership Performance", "Membership sales, renewals and discounts."), Ready("loyalty-activity", "Loyalty Activity", "Points earned, redeemed, expired and adjusted.")]),
        new("employees", "Employees",
        [Ready("employee-sales", "Employee Service Sales", "Primary employee service contribution."), Ready("commission-performance", "Commission Performance", "Calculated and approved commission."), Ready("attendance-summary", "Attendance Summary", "Attendance and time-off performance."), Ready("payroll-summary", "Payroll Summary", "Payroll preparation, approval and payment.")]),
        new("inventory", "Inventory & Purchase",
        [Ready("product-performance", "Product Performance", "Product quantity and net sales."), Ready("stock-valuation", "Stock Valuation", "Quantity and average-cost stock valuation."), Ready("low-stock", "Low-stock Report", "Products at or below reorder level."), Ready("stock-movement", "Stock Movement", "Audited stock movement activity."), Ready("purchase-performance", "Purchase & Supplier Performance", "Purchase orders, receipts and supplier totals.")])
    ];
}

public sealed record ReportValueResult(string Code, decimal Value, int Count);
public sealed record ReportPeriodResult(DateOnly Date, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales);
public sealed record BranchPerformanceRowResult(Guid BranchId, string BranchCode, string BranchName, string CurrencyCode, int CurrencyDecimalDigits, int InvoiceCount, decimal GrossSales, decimal Discounts, decimal Tax, decimal Refunds, decimal NetSales);
public sealed record BranchPerformanceResult(DateOnly From, DateOnly To, IReadOnlyCollection<BranchPerformanceRowResult> Rows);
public sealed record TaxSummaryRowResult(string ComponentCode, string ComponentNameEnglish, string ComponentNameArabic, decimal RatePercentage, decimal TaxableAmount, decimal TaxAmount, int LineCount);
public sealed record TaxSummaryResult(Guid BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal TaxableAmount, decimal TaxAmount, IReadOnlyCollection<TaxSummaryRowResult> Rows);
public sealed record DiscountPerformanceRowResult(string AdjustmentType, int InvoiceCount, int AdjustmentCount, decimal DiscountAmount);
public sealed record DiscountPerformanceResult(Guid BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal GrossSales, decimal DiscountAmount, decimal NetBeforeTax, IReadOnlyCollection<DiscountPerformanceRowResult> Rows);
public sealed record PaymentReconciliationRowResult(string MethodCode, string MethodName, int CollectionCount, decimal CollectedAmount, int RefundCount, decimal RefundedAmount, decimal NetCollected);
public sealed record PaymentReconciliationResult(Guid BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal CollectedAmount, decimal RefundedAmount, decimal NetCollected, IReadOnlyCollection<PaymentReconciliationRowResult> Rows);
public sealed record RefundReconciliationRowResult(DateOnly Date, int RefundCount, decimal RefundedAmount, int InvoiceCount);
public sealed record RefundReconciliationResult(Guid BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal RefundedAmount, int RefundCount, IReadOnlyCollection<RefundReconciliationRowResult> Rows);
public sealed record SalesPerformanceRowResult(string Type, string Code, string Name, decimal Quantity, decimal GrossSales, decimal Discounts, decimal NetSales);
public sealed record SalesPerformanceResult(Guid BranchId, DateOnly From, DateOnly To, string CurrencyCode, int CurrencyDecimalDigits, decimal NetSales, IReadOnlyCollection<SalesPerformanceRowResult> Rows);
public sealed record TabularReportRowResult(string Key, string Label, string Detail, int Count, decimal Value, decimal SecondaryValue);
public sealed record TabularReportResult(string ReportKey, Guid BranchId, DateOnly From, DateOnly To, DateTime AsOfUtc, string CurrencyCode, int CurrencyDecimalDigits, int Page, int PageSize, int TotalCount, IReadOnlyCollection<TabularReportRowResult> Rows);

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
    Task<BranchPerformanceResult> GetBranchPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<TaxSummaryResult> GetTaxSummaryAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<DiscountPerformanceResult> GetDiscountPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<PaymentReconciliationResult> GetPaymentReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<RefundReconciliationResult> GetRefundReconciliationAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<SalesPerformanceResult> GetSalesPerformanceAsync(DateOnly from, DateOnly to, CancellationToken token = default);
    Task<TabularReportResult> GetTabularReportAsync(string reportKey, DateOnly from, DateOnly to, DateTime asOfUtc, int page, int pageSize, CancellationToken token = default);
}
