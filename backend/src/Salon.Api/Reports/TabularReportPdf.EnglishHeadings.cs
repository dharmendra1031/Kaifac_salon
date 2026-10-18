namespace Salon.Api.Reports;

public static partial class TabularReportPdf
{
    private static ReportHeadings GetEnglishHeadings(string reportKey)
    {
        return reportKey switch
        {
            "daily-sales" or "sales-summary" =>
                new("Date / ID", "Date / Invoice", "Employee / Details", "Invoices", "Net Sales", "Refunds"),
            "invoice-wise-sales" =>
                new("Invoice ID", "Invoice No.", "Date / Customer / Employee", "Invoices", "Net Sales", "Refunds"),
            "service-performance" =>
                new("Service Code", "Service", "Employee / Details", "Qty", "Net Sales", "Tax"),
            "customer-wise-sales" =>
                new("Customer ID", "Customer", "Mobile / Invoice Details", "Invoices", "Net Sales", "Refunds"),
            "branch-wise-activity" =>
                new("Branch ID", "Branch", "Latest Activity", "Events", "Active Users", "Action Types"),

            "branch-new-vs-existing-customers" =>
                new("Branch ID", "Branch", "Classification", "Total Customers", "New Customers", "Existing Customers"),

            "customer-retention-report" or "customer-retention" =>
                new("Customer Code", "Customer", "Mobile / Period", "Invoices", "Net Sales", "Average Invoice"),

            "customer-churn" =>
                new("Customer Code", "Customer", "Prior Period / No Return", "Prior Invoices", "Prior Net Sales", "Average Invoice"),

            "customer-reactivation-report" =>
                new("Customer Code", "Customer", "Return / Inactive Period", "Invoices", "Net Sales", "Average Invoice"),

            "existing-customer-report" =>
                new("Customer Code", "Customer", "Mobile", "Visits", "Net Sales", "Secondary"),

            "customer-visit-history" =>
                new("Invoice", "Customer", "Date / Mobile", "Visit", "Net Sales", "Refunds"),

            "customer-wise-service-history" =>
                new("Line", "Customer", "Date / Service / Invoice", "Quantity", "Amount", "Tax"),

            "customer-wise-product-purchase" =>
                new("Line", "Customer", "Date / Product / Invoice", "Quantity", "Amount", "Tax"),

            "customer-loyalty-points" =>
                new("Customer Code", "Customer", "Mobile", "Count", "Current Points", "Secondary"),

            "customer-membership-status" =>
                new("Membership", "Customer", "Plan / Period / Status", "Count", "Paid", "Price"),

            "customer-membership-expiry" =>
                new("Membership", "Customer", "Plan / Expiry", "Count", "Paid", "Price"),

            "customer-birthday-report" =>
                new("Customer Code", "Customer", "Birthday / Mobile", "Count", "Birth Year", "Secondary"),

            "customer-frequency-report" =>
                new("Customer", "Customer", "Mobile", "Visits", "Net Sales", "Average Bill"),

            "customer-lifetime-value" =>
                new("Customer", "Customer", "Mobile", "Invoices", "Lifetime Net Sales", "Average Bill"),

            "user-login-history" =>
                new("Log", "User", "Login Time / IP", "Count", "Value", "Secondary"),

            "user-activity-log" =>
                new("Log", "User", "Action / Entity", "Count", "Value", "Secondary"),

            "user-wise-activity" =>
                new("User", "User", "Last Activity", "Activities", "Value", "Secondary"),

            "customer-master-report" =>
                new("Customer Code", "Customer", "Mobile / Email", "Count", "Value", "Secondary"),

            "daily-closing-report" =>
                new("Session", "Date", "Cashier / Status", "Count", "Expected Cash", "Variance"),

            "cash-collection" or "knet-collection" or "card-collection" or "online-payment-collection" or "wamd-payment-collection" or "bank-transfer-collection" =>
                new("Payment", "Payment Method", "Date / Invoice", "Count", "Amount", "Secondary"),

            "staff-wise-daily-collection" =>
                new("Cashier / Payment", "Cashier / Payment", "Date / Transaction", "Transactions", "Net Collected", "Refunds"),

            "cashier-wise-collection" =>
                new("Cashier", "Cashier", "Collection", "Transactions", "Amount", "Invoices"),

            "staff-wise-collection" =>
                new("Employee", "Employee", "Service Collection Allocation", "Transactions", "Net Collection", "Refunds"),

            "cash-short-excess-report" =>
                new("Session", "Cashier", "Date / Cash", "Count", "Variance", "Absolute Variance"),

            "refund-report" =>
                new("Payment", "Invoice", "Date / Method / Reason", "Count", "Amount", "Return ID"),

            "branch-performance" =>
                new("Branch", "Branch", "Currency", "Invoices", "Net Sales", "Refunds"),

            "branch-collection-report" =>
                new("Branch", "Branch", "Collection", "Transactions", "Net Collected", "Refunds"),

            "branch-service-performance" =>
                new("Branch / Service", "Service", "Branch", "Quantity", "Net Sales", "Tax"),

            "branch-product-sales" =>
                new("Branch / Product", "Product", "Branch", "Quantity", "Sales", "Cost"),

            "new-customer-by-branch" =>
                new("Branch / First Invoice", "Branch / Invoice", "New Customer / First Sale", "New Customers", "First Sale Net", "Refunds"),

            "branch-customer-count" =>
                new("Branch", "Branch", "Customers", "Customers", "Net Sales", "Invoices"),

            "branch-staff-performance" =>
                new("Branch / Staff", "Staff", "Branch", "Services", "Sales", "Discount"),

            "branch-inventory" =>
                new("Branch / Product", "Product", "Branch / Code", "Stock", "Stock Value", "Reserved"),

            "branch-stock-movement" =>
                new("Movement", "Product", "Branch / Type", "Count", "Qty Change", "Balance"),

            "branch-stock-valuation" =>
                new("Branch", "Branch", "Products", "Products", "Stock Value", "Quantity"),

            "branch-wise-discount" =>
                new("Branch / Type", "Discount", "Branch", "Adjustments", "Discount", "Invoices"),

            "branch-wise-payment-method" =>
                new("Branch / Method", "Payment Method", "Branch", "Transactions", "Net", "Refunds"),

            "receivable-report" =>
                new("ID", "Invoice", "Date / Customer", "Count", "Outstanding", "Invoice Total"),

            "customer-outstanding" =>
                new("Customer", "Customer", "Mobile", "Invoices", "Outstanding", "Invoiced"),

            "refund-return-report" =>
                new("Return", "Invoice", "Date / Reason", "Lines", "Return Amount", "Tax"),

            "cancelled-invoice-report" =>
                new("Invoice", "Invoice", "Branch / Date / Customer / Items / Employee / Reason", "Invoices", "Invoice Amount", "Refunded"),

            "void-invoice-report" =>
                new("ID", "Invoice", "Customer / Reason", "Count", "Invoice Amount", "Refunded"),

            "net-sales-vs-gross-sales" =>
                new("Date", "Date", "Comparison", "Invoices", "Gross Sales", "Net Sales"),

            "daily-appointment-report" =>
                new("Appointment", "Customer", "Status / Source", "Services", "Value", "Secondary"),

            "upcoming-appointment-report" =>
                new("Appointment", "Customer", "Date / Time / Status", "Services", "Value", "Secondary"),

            "completed-appointment-report" =>
                new("Appointment", "Customer", "Date / Time", "Services", "Value", "Secondary"),

            "cancelled-appointment-report" =>
                new("Appointment", "Customer", "Date / Cancel Reason", "Services", "Value", "Secondary"),

            "no-show-report" =>
                new("Appointment", "Customer", "Date / No-show Reason", "Services", "Value", "Secondary"),

            "rescheduled-appointment-report" =>
                new("Audit", "Appointment", "Reschedule Detail", "Events", "Value", "Secondary"),

            "staff-wise-appointment" =>
                new("Employee", "Employee", "Employee Code", "Appointments", "Completed", "Secondary"),

            "branch-wise-appointment" =>
                new("Branch", "Branch", "Detail", "Appointments", "Completed", "Cancelled / No-show"),

            "service-wise-appointment" =>
                new("Service", "Service", "Service Code", "Quantity", "Booked Value", "Completed"),

            "appointment-conversion-report" =>
                new("Date", "Date", "Appointment to Invoice", "Appointments", "Converted", "Conversion %"),

            "peak-hours-report" =>
                new("Hour", "Hour", "Appointment Start Hour", "Appointments", "Completed", "No-show"),

            "online-vs-walk-in-appointment" =>
                new("Source", "Source", "Booking Source", "Appointments", "Value", "Secondary"),

            "appointment-register" =>
                new("Appointment", "Customer", "Status / Source", "Services", "Value", "Secondary"),

            "appointment-status" =>
                new("Status", "Status", "Details", "Appointments", "Value", "Secondary"),

            "appointment-source" =>
                new("Source", "Source", "Details", "Appointments", "Value", "Secondary"),

            "appointment-cancellations" =>
                new("Reason", "Reason", "Status", "Count", "Value", "Secondary"),

            "appointment-completion" =>
                new("Date", "Date", "Completed", "Completed", "Total", "Secondary"),

            "service-wise-quantity" =>
                new("Service Code", "Service", "Employee", "Transactions", "Quantity", "Net Sales"),

            "service-wise-revenue" =>
                new("Service Code", "Service", "Employee", "Quantity", "Revenue", "Tax"),

            "service-wise-discount" =>
                new("Service", "Service", "Employee", "Quantity", "Discount", "Net Sales"),

            "service-wise-tax" =>
                new("Service Code", "Service", "Employee", "Quantity", "Tax", "Taxable Amount"),

            "most-popular-services" or "least-popular-services" =>
                new("Service", "Service", "Popularity", "Quantity", "Net Sales", "Tax"),

            "average-service-value" =>
                new("Service", "Service", "Average Value", "Quantity", "Average Value", "Net Sales"),

            "service-usage-booking-trend" =>
                new("Date / Service", "Service", "Date / Code", "Booked Qty", "Booked Value", "Completed"),

            "service-category-performance" =>
                new("Category", "Category", "Details", "Quantity", "Net Sales", "Tax"),

            "active-packages" or "expired-packages" or "package-expiry-report" =>
                new("Package", "Customer", "Package / Expiry", "Services", "Purchased Price", "Remaining Qty"),

            "package-utilization" =>
                new("Package", "Package", "Utilization", "Transactions", "Consumed Qty", "Packages"),

            "package-balance" =>
                new("Package", "Customer", "Status / Expiry", "Services", "Remaining Qty", "Allowed Qty"),

            "customer-wise-package" =>
                new("Customer", "Customer", "Package Purchases", "Packages", "Purchased Amount", "Active Packages"),

            "branch-wise-package" =>
                new("Branch", "Branch", "Package Purchases", "Packages", "Purchased Amount", "Active Packages"),

            "package-redemption-report" =>
                new("Transaction", "Customer", "Package / Service / Time", "Redemptions", "Redeemed Qty", "Balance After"),

            "package-performance" =>
                new("Package", "Package", "Details", "Count", "Value", "Balance"),

            "new-customers" =>
                new("Customer", "Customer", "Details", "Count", "Value", "Secondary"),

            "returning-customers" or "customer-spending" =>
                new("Customer", "Customer", "Details", "Invoices", "Net Sales", "Refunds"),

            "active-membership" or "expired-membership" or "membership-expiry-upcoming" or "unused-membership-report" =>
                new("Membership", "Customer", "Plan / Expiry", "Count", "Paid", "Discount %"),

            "membership-renewal" =>
                new("Membership", "Customer", "Renewal Detail", "Renewals", "Paid", "Previous Subscription"),

            "membership-utilization" =>
                new("Membership", "Customer", "Plan", "Invoices", "Discount Amount", "Usages"),

            "membership-balance" =>
                new("Membership", "Customer", "Plan / Expiry", "Count", "Remaining Days", "Discount %"),

            "customer-wise-membership" =>
                new("Customer", "Customer", "Membership Purchases", "Memberships", "Paid", "Avg Discount %"),

            "branch-wise-membership" =>
                new("Branch", "Branch", "Membership Purchases", "Memberships", "Paid", "Avg Discount %"),

            "membership-discount-report" =>
                new("Plan", "Plan", "Membership Discount", "Adjustments", "Discount Amount", "Invoices"),

            "membership-performance" =>
                new("Membership", "Membership", "Details", "Count", "Value", "Secondary"),

            "loyalty-activity" =>
                new("Type", "Type", "Details", "Count", "Points", "Balance"),

            "staff-target-vs-achievement" =>
                new("Employee", "Employee", "Target / Achievement %", "Transactions", "Achievement", "Target"),

            "employee-sales" =>
                new("Employee", "Employee", "Details", "Quantity", "Net Sales", "Discount"),

            "commission-performance" =>
                new("Employee", "Employee", "Details", "Count", "Commission", "Secondary"),

            "attendance-summary" =>
                new("Employee", "Employee", "Details", "Days", "Hours", "Secondary"),

            "payroll-summary" =>
                new("Employee", "Employee", "Details", "Count", "Amount", "Secondary"),

            "brand-wise-sales" =>
                new("Brand", "Brand", "Product Sales", "Quantity", "Net Sales", "Cost"),

            "staff-product-sales" =>
                new("Employee", "Employee", "Product Sales", "Quantity", "Net Sales", "Discount"),

            "top-selling-products-report" =>
                new("Product Code", "Product", "Details", "Sold Qty", "Net Sales", "Cost"),

            "slow-moving-products" =>
                new("Product", "Product", "Product Code", "Sold Qty", "Net Sales", "Stock On Hand"),

            "product-profitability" =>
                new("Product", "Product", "Revenue / Cost", "Quantity", "Gross Profit", "Revenue"),

            "product-discount-report" =>
                new("Product", "Product", "Discount", "Quantity", "Discount", "Net Sales"),

            "product-return-report" =>
                new("Product", "Product", "Posted Returns", "Returned Qty", "Return Amount", "Tax"),

            "product-tax-report" =>
                new("Product", "Product", "Product Tax", "Quantity", "Tax", "Taxable Amount"),

            "product-performance" =>
                new("Product", "Product", "Details", "Quantity", "Net Sales", "Cost"),

            "current-stock-report" =>
                new("Product", "Product", "Code", "On Hand", "Stock Value", "Reserved"),

            "stock-in-report" =>
                new("Movement", "Product", "Date / Type / Transaction", "Count", "Quantity In", "Balance"),

            "stock-out-report" =>
                new("Movement", "Product", "Date / Type / Transaction", "Count", "Quantity Out", "Balance"),

            "stock-transfer-report" =>
                new("Transfer", "Transfer No.", "Date / Branches / Status", "Lines", "Shipped", "Received"),

            "stock-adjustment-report" =>
                new("Transaction", "Transaction No.", "Date / Reason", "Movements", "Qty Delta", "Cost Impact"),

            "purchase-receipt-report" =>
                new("Receipt", "Receipt No.", "Date / Supplier / Status", "Lines", "Total", "Tax"),

            "purchase-return-report-inventory" =>
                new("Transaction", "Return No.", "Date / Reference / Reason", "Movements", "Returned Qty", "Cost"),

            "purchase-register" =>
                new("Purchase Order", "Supplier", "Date / Status", "Lines", "Total", "Tax"),

            "branch-wise-purchase" =>
                new("Branch", "Branch", "Posted Receipts", "Receipts", "Total", "Tax"),

            "product-wise-purchase" =>
                new("Product Code", "Product", "Posted Receipt Lines", "Qty", "Total", "Tax"),

            "purchase-cost-report" =>
                new("Product Code", "Product", "Purchase Cost", "Qty", "Cost", "Avg. Unit Cost"),

            "purchase-tax-report" =>
                new("Receipt No.", "Supplier", "Receipt Date", "Lines", "Tax", "Subtotal"),

            "out-of-stock-report" =>
                new("Product", "Product", "Code", "On Hand", "Avg. Cost", "Reserved"),

            "product-consumption-report" =>
                new("Product", "Product", "Code", "Movements", "Consumed Qty", "Cost"),

            "wastage-report" =>
                new("Movement", "Product", "Date / Reason", "Count", "Wasted Qty", "Cost"),

            "stock-ledger" =>
                new("Movement", "Product", "Date / Transaction / Type", "Count", "Qty Delta", "Balance"),

            "stock-valuation" =>
                new("Product", "Product", "Details", "Quantity", "Value", "Avg. Cost"),

            "low-stock" =>
                new("Product", "Product", "Details", "Quantity", "On Hand", "Reorder Level"),

            "stock-movement" =>
                new("ID", "Product", "Movement", "Count", "Qty Change", "Balance"),

            "purchase-performance" =>
                new("Supplier", "Supplier", "Details", "Orders", "Amount", "Tax"),

            "tax-summary" =>
                new("Tax", "Tax", "Code", "Lines", "Tax", "Taxable"),

            "discount-performance" =>
                new("Type", "Type", "Discount source", "Count", "Discount", "Invoices"),

            "payment-reconciliation" =>
                new("Method", "Payment Method", "Details", "Transactions", "Net", "Refunds"),

            "refund-reconciliation" =>
                new("Date", "Date", "Refunds", "Transactions", "Amount", "Invoices"),

            "sales-performance" =>
                new("Item", "Item", "Type", "Quantity", "Net Sales", "Discount"),

            _ =>
                new("Key", "Name", "Details", "Count", "Value", "Secondary")
        };
    }
}
