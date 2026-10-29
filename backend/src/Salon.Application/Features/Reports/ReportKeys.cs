namespace Salon.Application.Features.Reports;

/// <summary>
/// Keeps report aliases mapped to one canonical query.
/// Only reports with the same business calculation should share a canonical key.
/// </summary>
public static class ReportKeys
{
    private static readonly IReadOnlySet<string> DetailKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "daily-sales", "sales-summary", "customer-wise-sales", "net-sales-vs-gross-sales",
        "invoice-wise-sales", "service-performance", "service-wise-quantity",
        "service-wise-revenue", "service-wise-discount", "service-wise-tax",
        "employee-sales", "product-performance", "top-selling-products-report",
        "slow-moving-products", "discount-performance", "refund-return-report",
        "cancelled-invoice-report", "void-invoice-report", "tax-summary",
        "payment-reconciliation", "cash-collection", "knet-collection", "card-collection",
        "online-payment-collection", "wamd-payment-collection", "bank-transfer-collection", "cashier-wise-collection",
        "branch-collection-report", "branch-wise-payment-method", "staff-wise-collection",
        "commission-performance", "staff-target-vs-achievement",
        "staff-average-bill-value", "staff-discount-given", "staff-customer-count",
        "customer-birthday-report", "branch-service-performance", "branch-performance",
        "new-customer-by-branch", "staff-wise-daily-collection",
        // Dashboard / Management only; Sales report contracts are unchanged.
        "branch-wise-profitability", "sales-target-vs-achievement",
        "sales-target-vs-achievement-staff-wise",
        "expense-summary", "management-kpi-report"
    };

    public static bool SupportsDetails(string reportKey) => DetailKeys.Contains(Normalize(reportKey));

    private static readonly IReadOnlyDictionary<string, string> Aliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Dashboard / management aliases.
            ["daily-sales-summary"] = "daily-sales",
            ["monthly-sales-summary"] = "sales-summary",
            ["branch-wise-sales-comparison"] = "branch-performance",
            ["branch-sales-comparison"] = "branch-performance",
            ["daily-collection-report"] = "payment-reconciliation",
            ["cash-card-knet-online-summary"] = "payment-reconciliation",
            ["top-performing-staff"] = "employee-sales",
            ["staff-performance-ranking"] = "employee-sales",
            ["customer-acquisition-report"] = "new-customers",
            ["repeat-customer-report"] = "returning-customers",
            ["product-profitability-finance"] = "product-profitability",
            ["stock-adjustment-log"] = "stock-adjustment-report",
            ["top-selling-services"] = "service-performance",
            ["top-selling-products"] = "top-selling-products-report",
            ["outstanding-receivable-summary"] = "receivable-report",

            // Sales aliases.
            ["product-wise-sales"] = "product-performance",
            ["staff-wise-sales"] = "employee-sales",
            ["discount-report"] = "discount-performance",
            ["tax-vat-sales-report"] = "tax-summary",

            // Customer aliases.
            ["customer-wise-sales-report"] = "customer-wise-sales",

            // Staff aliases.
            ["staff-sales-report"] = "employee-sales",
            ["staff-wise-service-sales"] = "employee-sales",
            ["staff-wise-product-sales"] = "staff-product-sales",
            ["staff-wise-product-sales-retail"] = "staff-product-sales",
            ["staff-commission-report"] = "commission-performance",
            ["staff-incentive-report"] = "commission-performance",
            ["staff-attendance-report"] = "attendance-summary",
            ["staff-working-hours"] = "attendance-summary",

            // Appointment aliases.
            ["daily-appointment-report"] = "appointment-register",
            ["online-vs-walk-in-appointment"] = "appointment-source",

            // Service aliases.
            ["service-sales-report"] = "service-performance",
            ["service-category-wise-sales"] = "service-category-performance",
            ["staff-wise-service-performance"] = "employee-sales",
            ["branch-wise-service-performance"] = "branch-service-performance",

            // Product aliases.
            ["product-sales-report"] = "product-performance",
            ["product-sales"] = "product-performance",
            ["branch-wise-product-sales"] = "branch-product-sales",
            ["staff-wise-product-sales"] = "staff-product-sales",
            ["staff-wise-product-sales-retail"] = "staff-product-sales",

            // Inventory aliases.
            ["stock-valuation-report"] = "stock-valuation",
            ["stock-movement-report"] = "stock-movement",
            ["low-stock-report"] = "low-stock",
            ["branch-wise-stock"] = "branch-inventory",

            // Purchase aliases.
            ["supplier-wise-purchase"] = "purchase-performance",
            ["purchase-summary"] = "purchase-performance",
            ["purchase-invoice-report"] = "purchase-receipt-report",
            ["purchase-return"] = "purchase-return-report-inventory",

            // Payment aliases.
            ["payment-collection-report"] = "payment-reconciliation",
            ["payment-method-summary"] = "payment-reconciliation",
            ["branch-wise-collection"] = "branch-collection-report",
            ["outstanding-collection-report"] = "receivable-report",

            // Membership / package aliases.
            ["membership-sold"] = "membership-performance",
            ["membership-revenue"] = "membership-performance",
            ["package-sales"] = "package-performance",
            ["package-wise-revenue"] = "package-performance",

            // Financial aliases.
            ["tax-vat-summary"] = "tax-summary"
        };

    public static string Normalize(string reportKey)
    {
        if (string.IsNullOrWhiteSpace(reportKey))
        {
            return reportKey;
        }

        return Aliases.TryGetValue(reportKey, out var canonical)
            ? canonical
            : reportKey;
    }
}
