namespace Salon.Application.Features.Reports;

/// <summary>
/// Master report catalog.
/// Keep user-facing report names here and map duplicate calculations through ReportKeys.
/// A report is marked ready only when its query/filter contract is implemented and safe to print.
/// </summary>
public static class ReportCatalog
{
    private static ReportDefinitionResult Ready(string key, string title) =>
        new(key, title, $"{title} with screen, export and PDF support.", true,
            SupportsDetails: ReportKeys.SupportsDetails(key));

    private static ReportDefinitionResult Setup(string key, string title, string? reason = null) =>
        new(
            key,
            title,
            $"{title} is part of the planned reporting scope.",
            false,
            reason ?? "Report query, filters and RDLC dataset are being completed against the available business data.");

    public static IReadOnlyCollection<ReportCategoryResult> All { get; } =
    [
        new(
            "dashboard-management",
            "Dashboard / Management Reports",
            [
                Ready("daily-sales-summary", "Daily Sales Summary"),
                Ready("monthly-sales-summary", "Monthly Sales Summary"),
                Ready("branch-wise-sales-comparison", "Branch-wise Sales Comparison"),
                Ready("branch-wise-profitability", "Branch-wise Profitability"),
                Ready("daily-collection-report", "Daily Collection Report"),
                Ready("cash-card-knet-online-summary", "Cash / Card / KNET / Online Payment Summary"),
                Ready("sales-target-vs-achievement", "Sales Target vs Achievement - Branch wise"),
                Ready("sales-target-vs-achievement-staff-wise", "Sales Target vs Achievement - Staff wise"),
                Ready("top-performing-branches", "Top Performing Branches"),
                Ready("top-performing-staff", "Top Performing Staff"),
                Ready("top-selling-services", "Top Selling Services"),
                Ready("top-selling-products", "Top Selling Products"),
                Ready("expense-summary", "Expense Summary"),
                // Posted invoices are constrained to zero BalanceDueAmount.
                // Do not advertise receivables until a genuine source is verified.
                Setup("outstanding-receivable-summary", "Outstanding / Receivable Summary",
                    "Credit / partial-payment invoicing is not supported yet. Posted invoices must be paid in full, so the current database has no valid receivable balance to report."),
                Ready("management-kpi-report", "Management KPI Report"),
            ]),

        new(
            "sales-reports",
            "Sales Reports",
            [
                Ready("daily-sales", "Daily Sales Report"),
                Ready("sales-summary", "Date-wise Sales Report"),
                Ready("invoice-wise-sales", "Invoice-wise Sales Report"),
                Ready("branch-performance", "Branch-wise Sales Report"),
                Ready("service-performance", "Service-wise Sales Report"),
                Ready("product-wise-sales", "Product-wise Sales Report"),
                Ready("staff-wise-sales", "Staff-wise Sales Report"),
                Ready("customer-wise-sales", "Customer-wise Sales Report"),
                Ready("discount-report", "Discount Report"),
                Ready("cancelled-invoice-report", "Cancelled Invoice Report"),
                Ready("refund-return-report", "Refund / Return Report"),
                Ready("void-invoice-report", "Void Invoice Report"),
                Ready("tax-vat-sales-report", "Tax/VAT Sales Report"),
                Ready("net-sales-vs-gross-sales", "Net Sales vs Gross Sales Report"),
            ]),

        new(
            "branch-reports",
            "Branch-wise Reports",
            [
                Ready("branch-sales-comparison", "Branch Sales Comparison"),
                Ready("branch-collection-report", "Branch Collection Report"),
                Setup("branch-expense-report", "Branch Expense Report"),
                Setup("branch-profit-loss", "Branch Profit & Loss"),
                Ready("branch-service-performance", "Branch Service Performance"),
                Ready("branch-product-sales", "Branch Product Sales"),
                Ready("branch-customer-count", "Branch Customer Count"),
                Ready("branch-new-vs-existing-customers", "Branch New vs Existing Customers"),
                Ready("branch-staff-performance", "Branch Staff Performance"),
                Ready("branch-inventory", "Branch Inventory"),
                Ready("branch-stock-movement", "Branch Stock Movement"),
                Ready("branch-stock-valuation", "Branch Stock Valuation"),
                Ready("branch-wise-discount", "Branch-wise Discount"),
                Ready("branch-wise-payment-method", "Branch-wise Payment Method"),
                Setup("branch-target-vs-achievement", "Branch Target vs Achievement"),
            ]),

        new(
            "staff-reports",
            "Staff / Employee Reports",
            [
                Ready("staff-sales-report", "Staff Sales Report"),
                Ready("staff-wise-service-sales", "Staff-wise Service Sales"),
                Ready("staff-wise-product-sales", "Staff-wise Product Sales"),
                Ready("staff-commission-report", "Staff Commission Report"),
                Ready("staff-incentive-report", "Staff Incentive Report"),
                Ready("staff-target-vs-achievement", "Staff Target vs Achievement"),
                Ready("staff-attendance-report", "Staff Attendance Report"),
                Ready("staff-working-hours", "Staff Working Hours"),
                Ready("staff-performance-ranking", "Staff Performance Ranking"),
                Ready("staff-customer-count", "Staff Customer Count"),
                Ready("staff-average-bill-value", "Staff Average Bill Value"),
                Ready("staff-discount-given", "Staff Discount Given"),
                Setup("staff-refund-cancel-transactions", "Staff Refund/Cancel Transactions"),
                Ready("staff-wise-daily-collection", "Staff-wise Daily Collection"),
            ]),

        new(
            "customer-reports",
            "Customer Reports",
            [
                Ready("customer-master-report", "Customer Master Report"),
                Ready("new-customers", "New Customer Report"),
                Ready("existing-customer-report", "Existing Customer Report"),
                Ready("customer-visit-history", "Customer Visit History"),
                Ready("customer-wise-sales-report", "Customer-wise Sales"),
                Ready("customer-wise-service-history", "Customer-wise Service History"),
                Ready("customer-wise-product-purchase", "Customer-wise Product Purchase"),
                Ready("customer-loyalty-points", "Customer Loyalty Points"),
                Ready("customer-membership-status", "Customer Membership Status"),
                Ready("customer-membership-expiry", "Customer Membership Expiry"),
                Ready("customer-outstanding", "Customer Outstanding"),
                Ready("customer-birthday-report", "Customer Birthday Report"),
                Setup("customer-anniversary-report", "Customer Anniversary Report"),
                Ready("inactive-customer-report", "Inactive Customer Report"),
                Ready("customer-retention-report", "Customer Retention Report"),
                Ready("customer-frequency-report", "Customer Frequency Report"),
                Setup("vip-customer-report", "VIP Customer Report"),
                Ready("customer-lifetime-value", "Customer Lifetime Value"),
            ]),

        new(
            "appointment-reports",
            "Appointment Reports",
            [
                Ready("daily-appointment-report", "Daily Appointment Report"),
                Ready("upcoming-appointment-report", "Upcoming Appointment Report"),
                Ready("completed-appointment-report", "Completed Appointment Report"),
                Ready("cancelled-appointment-report", "Cancelled Appointment Report"),
                Ready("no-show-report", "No-Show Report"),
                Ready("rescheduled-appointment-report", "Rescheduled Appointment Report"),
                Ready("staff-wise-appointment", "Staff-wise Appointment"),
                Ready("branch-wise-appointment", "Branch-wise Appointment"),
                Ready("service-wise-appointment", "Service-wise Appointment"),
                Ready("appointment-conversion-report", "Appointment Conversion Report"),
                Ready("online-vs-walk-in-appointment", "Online vs Walk-in Appointment"),
                Ready("peak-hours-report", "Peak Hours Report"),
            ]),

        new(
            "service-reports",
            "Service Reports",
            [
                Ready("service-sales-report", "Service Sales Report"),
                Ready("service-wise-quantity", "Service-wise Quantity"),
                Ready("service-wise-revenue", "Service-wise Revenue"),
                Ready("service-wise-discount", "Service-wise Discount"),
                Ready("service-wise-tax", "Service-wise Tax"),
                Ready("staff-wise-service-performance", "Staff-wise Service Performance"),
                Ready("branch-wise-service-performance", "Branch-wise Service Performance"),
                Ready("most-popular-services", "Most Popular Services"),
                Ready("least-popular-services", "Least Popular Services"),
                Setup("service-profitability", "Service Profitability"),
                Ready("service-category-wise-sales", "Service Category-wise Sales"),
                Ready("average-service-value", "Average Service Value"),
                Ready("service-usage-booking-trend", "Service Usage/Booking Trend"),
            ]),

        new(
            "product-retail-reports",
            "Product / Retail Sales Reports",
            [
                Ready("product-sales-report", "Product Sales Report"),
                Ready("product-sales", "Product-wise Sales"),
                Setup("category-wise-product-sales", "Category-wise Sales"),
                Ready("brand-wise-sales", "Brand-wise Sales"),
                Ready("staff-wise-product-sales-retail", "Staff-wise Product Sales"),
                Ready("branch-wise-product-sales", "Branch-wise Product Sales"),
                Ready("top-selling-products-report", "Top Selling Products"),
                Ready("slow-moving-products", "Slow Moving Products"),
                Ready("product-profitability", "Product Profitability"),
                Ready("product-discount-report", "Product Discount Report"),
                Ready("product-return-report", "Product Return Report"),
                Ready("product-tax-report", "Product Tax Report"),
            ]),

        new(
            "inventory-reports",
            "Inventory Reports",
            [
                Ready("current-stock-report", "Current Stock Report"),
                Ready("branch-wise-stock", "Branch-wise Stock"),
                Ready("stock-valuation-report", "Stock Valuation"),
                Ready("stock-movement-report", "Stock Movement"),
                Ready("stock-in-report", "Stock In Report"),
                Ready("stock-out-report", "Stock Out Report"),
                Ready("stock-transfer-report", "Stock Transfer Report"),
                Ready("stock-adjustment-report", "Stock Adjustment Report"),
                Ready("purchase-receipt-report", "Purchase Receipt Report"),
                Ready("purchase-return-report-inventory", "Purchase Return Report"),
                Ready("low-stock-report", "Low Stock Report"),
                Ready("out-of-stock-report", "Out of Stock Report"),
                Setup("expiry-report", "Expiry Report"),
                Setup("expired-product-report", "Expired Product Report"),
                Setup("batch-wise-stock", "Batch-wise Stock"),
                Ready("product-consumption-report", "Product Consumption Report"),
                Setup("service-wise-product-consumption", "Service-wise Product Consumption"),
                Ready("wastage-report", "Wastage Report"),
                Setup("damaged-stock-report", "Damaged Stock Report"),
                Setup("physical-stock-report", "Physical Stock Report"),
                Setup("physical-vs-system-stock", "Physical vs System Stock"),
                Ready("stock-ledger", "Stock Ledger"),
            ]),

        new(
            "purchase-reports",
            "Purchase Reports",
            [
                Ready("purchase-register", "Purchase Register"),
                Ready("purchase-invoice-report", "Purchase Invoice Report"),
                Ready("supplier-wise-purchase", "Supplier-wise Purchase"),
                Ready("branch-wise-purchase", "Branch-wise Purchase"),
                Ready("product-wise-purchase", "Product-wise Purchase"),
                Setup("category-wise-purchase", "Category-wise Purchase"),
                Ready("purchase-return", "Purchase Return"),
                Ready("purchase-cost-report", "Purchase Cost Report"),
                Setup("supplier-outstanding", "Supplier Outstanding"),
                Setup("supplier-payment-report", "Supplier Payment Report"),
                Ready("purchase-tax-report", "Purchase Tax Report"),
                Ready("purchase-summary", "Purchase Summary"),
            ]),

        new(
            "payment-collection-reports",
            "Payment / Collection Reports",
            [
                Ready("payment-collection-report", "Payment Collection Report"),
                Ready("cash-collection", "Cash Collection"),
                Ready("knet-collection", "KNET Collection"),
                Ready("card-collection", "Credit/Debit Card Collection"),
                Ready("online-payment-collection", "Online Payment Collection"),
                Ready("wamd-payment-collection", "WAMD Payment Collection"),
                Ready("bank-transfer-collection", "Bank Transfer Collection"),
                Ready("payment-method-summary", "Payment Method Summary"),
                Ready("cashier-wise-collection", "Cashier-wise Collection"),
                Ready("branch-wise-collection", "Branch-wise Collection"),
                Ready("staff-wise-collection", "Staff-wise Collection"),
                Ready("daily-closing-report", "Daily Closing Report"),
                Ready("cash-short-excess-report", "Cash Short/Excess Report"),
                Ready("refund-report", "Refund Report"),
                Ready("outstanding-collection-report", "Outstanding Collection Report"),
            ]),

        new(
            "membership-reports",
            "Membership Reports",
            [
                Ready("active-membership", "Active Membership"),
                Ready("expired-membership", "Expired Membership"),
                Ready("membership-sold", "Membership Sold"),
                Ready("membership-renewal", "Membership Renewal"),
                Ready("membership-utilization", "Membership Utilization"),
                Ready("membership-balance", "Membership Balance"),
                Ready("membership-revenue", "Membership Revenue"),
                Ready("customer-wise-membership", "Customer-wise Membership"),
                Ready("branch-wise-membership", "Branch-wise Membership"),
                Ready("membership-expiry-upcoming", "Membership Expiry Upcoming"),
                Ready("unused-membership-report", "Unused Membership Report"),
                Ready("membership-discount-report", "Membership Discount Report"),
            ]),

        new(
            "package-reports",
            "Package Reports",
            [
                Ready("package-sales", "Package Sales"),
                Ready("active-packages", "Active Packages"),
                Ready("expired-packages", "Expired Packages"),
                Ready("package-utilization", "Package Utilization"),
                Ready("package-balance", "Package Balance"),
                Ready("package-wise-revenue", "Package-wise Revenue"),
                Ready("customer-wise-package", "Customer-wise Package"),
                Ready("branch-wise-package", "Branch-wise Package"),
                Ready("package-expiry-report", "Package Expiry Report"),
                Ready("package-redemption-report", "Package Redemption Report"),
            ]),

        new(
            "voucher-coupon-reports",
            "Gift Voucher / Coupon Reports",
            [
                Setup("gift-voucher-sold", "Gift Voucher Sold"),
                Setup("gift-voucher-redeemed", "Gift Voucher Redeemed"),
                Setup("gift-voucher-balance", "Gift Voucher Balance"),
                Setup("expired-voucher", "Expired Voucher"),
                Setup("coupon-usage", "Coupon Usage"),
                Setup("coupon-wise-discount", "Coupon-wise Discount"),
                Setup("branch-wise-coupon-usage", "Branch-wise Coupon Usage"),
                Setup("customer-wise-voucher", "Customer-wise Voucher"),
            ]),

        new(
            "expense-reports",
            "Expense Reports",
            [
                Setup("daily-expense", "Daily Expense"),
                Setup("monthly-expense", "Monthly Expense"),
                Setup("branch-wise-expense", "Branch-wise Expense"),
                Setup("expense-category-wise", "Expense Category-wise"),
                Setup("expense-head-wise", "Expense Head-wise"),
                Setup("supplier-vendor-expense", "Supplier/Vendor Expense"),
                Setup("staff-expense", "Staff Expense"),
                Setup("petty-cash-report", "Petty Cash Report"),
                Setup("expense-approval-report", "Expense Approval Report"),
                Setup("expense-vs-budget", "Expense vs Budget"),
                Setup("recurring-expense-report", "Recurring Expense Report"),
            ]),

        new(
            "financial-reports",
            "Profit & Financial Reports",
            [
                Setup("daily-profit-report", "Daily Profit Report"),
                Setup("monthly-profit-report", "Monthly Profit Report"),
                Setup("branch-wise-profit", "Branch-wise Profit"),
                Setup("service-profitability-finance", "Service Profitability"),
                Ready("product-profitability-finance", "Product Profitability"),
                Setup("gross-profit-report", "Gross Profit Report"),
                Setup("net-profit-report", "Net Profit Report"),
                Setup("revenue-vs-expense", "Revenue vs Expense"),
                Setup("branch-wise-pl", "Branch-wise P&L"),
                Setup("consolidated-pl", "Consolidated P&L"),
                Setup("cash-flow-summary", "Cash Flow Summary"),
                Ready("receivable-report", "Receivable Report"),
                Setup("payable-report", "Payable Report"),
                Ready("tax-vat-summary", "Tax/VAT Summary"),
            ]),

        new(
            "marketing-reports",
            "Marketing / Customer Analysis",
            [
                Ready("customer-acquisition-report", "Customer Acquisition Report"),
                Ready("new-customer-by-branch", "New Customer by Branch"),
                Ready("repeat-customer-report", "Repeat Customer Report"),
                Ready("customer-retention", "Customer Retention"),
                Ready("customer-churn", "Customer Churn"),
                Setup("referral-report", "Referral Report"),
                Setup("campaign-performance", "Campaign Performance"),
                Setup("sms-whatsapp-campaign-report", "SMS/WhatsApp Campaign Report"),
                Setup("coupon-campaign-performance", "Coupon Campaign Performance"),
                Setup("birthday-campaign-report", "Birthday Campaign Report"),
                Ready("customer-reactivation-report", "Customer Reactivation Report"),
            ]),

        new(
            "audit-security-reports",
            "Audit / Security Reports",
            [
                Ready("user-login-history", "User Login History"),
                Ready("user-activity-log", "User Activity Log"),
                Setup("invoice-modification-log", "Invoice Modification Log"),
                Setup("invoice-cancellation-log", "Invoice Cancellation Log"),
                Setup("discount-approval-log", "Discount Approval Log"),
                Setup("refund-approval-log", "Refund Approval Log"),
                Setup("deleted-record-log", "Deleted Record Log"),
                Setup("price-change-log", "Price Change Log"),
                Ready("stock-adjustment-log", "Stock Adjustment Log"),
                Setup("stock-transfer-approval", "Stock Transfer Approval"),
                Ready("user-wise-activity", "User-wise Activity"),
                Ready("branch-wise-activity", "Branch-wise Activity"),
                Setup("login-logout-report", "Login/Logout Report"),
            ]),

    ];
}
