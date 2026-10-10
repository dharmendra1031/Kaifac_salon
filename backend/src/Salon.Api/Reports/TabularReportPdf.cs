using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

/// <summary>
/// Renders the common paged report result into the shared RDLC layout.
/// Report-specific sales layouts remain in <see cref="SalesReportPdf"/>.
/// </summary>
public static class TabularReportPdf
{
    private const string DefaultResourceName =
        "Salon.Api.Reports.TabularReport.rdlc";

    private const string DefaultDataSourceName =
        "TabularReportRows";

    // Keep bilingual report titles limited to the 14 Sales reports only.
    private static readonly IReadOnlySet<string> SalesReportKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales", "sales-summary", "invoice-wise-sales", "branch-performance",
            "service-performance", "product-wise-sales", "staff-wise-sales",
            "customer-wise-sales", "discount-report", "cancelled-invoice-report",
            "refund-return-report", "void-invoice-report", "tax-vat-sales-report",
            "net-sales-vs-gross-sales"
        };

    private static readonly IReadOnlySet<string> StandardPortraitReportKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales", "sales-summary", "invoice-wise-sales", "branch-performance",
            "service-performance", "product-wise-sales", "staff-wise-sales", "customer-wise-sales",
            "discount-report", "cancelled-invoice-report", "refund-return-report",
            "void-invoice-report", "tax-vat-sales-report", "net-sales-vs-gross-sales",
            "branch-sales-comparison", "branch-collection-report", "branch-wise-payment-method",
            "staff-incentive-report", "staff-target-vs-achievement", "customer-birthday-report",
            "service-wise-quantity", "service-wise-revenue", "service-wise-discount", "service-wise-tax",
            "staff-wise-service-performance", "branch-wise-service-performance",
            "top-selling-products-report", "slow-moving-products", "payment-collection-report",
            "cash-collection", "knet-collection", "card-collection", "online-payment-collection",
            "wamd-payment-collection", "payment-method-summary", "cashier-wise-collection",
            "branch-wise-collection", "staff-wise-collection"
        };

    public static byte[] Render(
        TabularReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        string title,
        ReportBrandingData branding,
        string? language,
        string generatedByText,
        string selectedFiltersText = "")
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(branding);

        var isArabic = string.Equals(
            language,
            "ar",
            StringComparison.OrdinalIgnoreCase);

        var culture = CultureInfo.GetCultureInfo(
            isArabic ? "ar-KW" : "en-KW");

        var decimalDigits = Math.Clamp(
            report.CurrencyDecimalDigits,
            0,
            6);

        var normalizedReportKey = ReportKeys.Normalize(report.ReportKey);
        var isSalesReport = SalesReportKeys.Contains(report.ReportKey) ||
            SalesReportKeys.Contains(normalizedReportKey);

        var useStandardPortraitLayout =
            string.Equals(
                report.ViewMode,
                "details",
                StringComparison.OrdinalIgnoreCase) ||
            StandardPortraitReportKeys.Contains(report.ReportKey) ||
            StandardPortraitReportKeys.Contains(normalizedReportKey);

        // Sales category gets its own copy of the portrait template:
        // do not move any other report category's layout.
        var rdlc = isSalesReport
            ? DefaultDefinition() with
            {
                ResourceName = "Salon.Api.Reports.SalesTabularReport.rdlc"
            }
            : useStandardPortraitLayout
                ? DefaultDefinition()
                : GetRdlcDefinition(report.ReportKey);

        using var reportStream = typeof(TabularReportPdf)
            .Assembly
            .GetManifestResourceStream(rdlc.ResourceName);

        if (reportStream is null)
        {
            throw new InvalidOperationException(
                $"Embedded RDLC report '{rdlc.ResourceName}' was not found.");
        }

        using var localReport = new LocalReport();
        localReport.LoadReportDefinition(reportStream);
        branding.AddTo(localReport);

        var table = CreateTable(
            report,
            rows,
            culture,
            rdlc);

        localReport.DataSources.Add(
            new ReportDataSource(
                rdlc.DataSourceName,
                table));

        var viewLabel = string.Equals(report.ViewMode, "details", StringComparison.OrdinalIgnoreCase)
            ? " - Details / تفاصيل" : " - Summary / ملخص";
        var headings = isSalesReport
            ? GetBilingualSalesHeadings(normalizedReportKey, isArabic)
            : GetHeadings(normalizedReportKey, isArabic);

        localReport.SetParameters(
        [
            new ReportParameter(
                "ReportTitle",
                isSalesReport
                    ? GetLocalizedTitle(report.ReportKey, title, false) +
                      " / " + GetLocalizedTitle(report.ReportKey, title, true) + viewLabel
                    : GetLocalizedTitle(report.ReportKey, title, isArabic)),

            new ReportParameter(
                "BranchLabel",
                isSalesReport ? "Branch / الفرع" : (isArabic ? "الفرع" : "Branch")),

            new ReportParameter(
                "BranchValue",
                GetBranchDisplay(
                    report,
                    isArabic)),

            new ReportParameter(
                "FromLabel",
                isSalesReport ? "From / من تاريخ" : (isArabic ? "من تاريخ" : "From")),

            new ReportParameter(
                "FromValue",
                report.From.ToString(
                    "dd/MM/yyyy",
                    culture)),

            new ReportParameter(
                "ToLabel",
                isSalesReport ? "To / إلى تاريخ" : (isArabic ? "إلى تاريخ" : "To")),

            new ReportParameter(
                "ToValue",
                report.To.ToString(
                    "dd/MM/yyyy",
                    culture)),

            new ReportParameter(
                "KeyHeading",
                headings.Key),

            new ReportParameter(
                "LabelHeading",
                headings.Label),

            new ReportParameter(
                "BranchHeading",
                isArabic ? "الفرع" : "Branch"),

            new ReportParameter(
                "DetailHeading",
                headings.Detail),

            new ReportParameter(
                "ServiceCodeHeading",
                isArabic ? "رمز الخدمة" : "Service Code"),

            new ReportParameter(
                "ServiceHeading",
                isArabic ? "الخدمة" : "Service"),

            new ReportParameter(
                "QuantityHeading",
                isArabic ? "الكمية" : "Quantity"),

            new ReportParameter(
                "InvoicesHeading",
                isArabic ? "الفواتير" : "Invoices"),

            new ReportParameter(
                "GrossHeading",
                isArabic ? "الإجمالي" : "Gross"),

            new ReportParameter(
                "DiscountHeading",
                isArabic ? "الخصم" : "Discount"),

            new ReportParameter(
                "TaxHeading",
                isArabic ? "الضريبة" : "Tax"),

            new ReportParameter(
                "CountHeading",
                headings.Count),

            new ReportParameter(
                "ValueHeading",
                headings.Value),

            new ReportParameter(
                "SecondaryValueHeading",
                headings.Secondary),

            new ReportParameter(
                "CurrencyHeading",
                isArabic ? "العملة" : "Currency"),

            new ReportParameter(
                "CurrencyCode",
                report.CurrencyCode),

            new ReportParameter(
                "CurrencyDecimalDigits",
                decimalDigits.ToString(
                    CultureInfo.InvariantCulture)),

            new ReportParameter(
                "IsRtl",
                isArabic ? "True" : "False"),

            new ReportParameter(
                "Language",
                isArabic ? "ar" : "en")
        ]);

        // Only the shared portrait RDLC declares the audit field.
        if (useStandardPortraitLayout || isSalesReport)
        {
            localReport.SetParameters(new ReportParameter("GeneratedByText", generatedByText));
        }
        if (isSalesReport)
        {
            localReport.SetParameters(new ReportParameter("SelectedFiltersText", selectedFiltersText));
        }

        return localReport.Render(
            "PDF",
            CreatePdfDeviceInfo(rows.Count));
    }

    private static DataTable CreateTable(
        TabularReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        CultureInfo culture,
        TabularRdlcDefinition rdlc)
    {
        var table = new DataTable(rdlc.DataSourceName)
        {
            Locale = CultureInfo.InvariantCulture
        };

        table.Columns.Add(rdlc.Fields.Key, typeof(string));
        table.Columns.Add(rdlc.Fields.Label, typeof(string));
        table.Columns.Add(rdlc.Fields.Detail, typeof(string));
        table.Columns.Add(rdlc.Fields.Count, typeof(int));
        table.Columns.Add(rdlc.Fields.Auxiliary, typeof(string));
        table.Columns.Add(rdlc.Fields.Value, typeof(decimal));
        table.Columns.Add(rdlc.Fields.SecondaryValue, typeof(decimal));
        table.Columns.Add(rdlc.Fields.CurrencyCode, typeof(string));

        foreach (var row in rows)
        {
            table.Rows.Add(
                row.Key,
                row.Label,
                row.Detail,
                row.Count,
                string.Empty,
                row.Value,
                row.SecondaryValue,
                report.CurrencyCode);
        }

        return table;
    }

    private static TabularRdlcDefinition GetRdlcDefinition(
        string reportKey)
    {
        // These aliases intentionally keep their own print layout even though
        // their data query reuses an existing canonical report.
        if (string.Equals(
                reportKey,
                "daily-appointment-report",
                StringComparison.OrdinalIgnoreCase))
        {
            return Definition(
                "DailyAppointment",
                "DailyAppointmentRows",
                new(
                    "AppointmentNumber",
                    "CustomerName",
                    "StatusSource",
                    "ServiceCount",
                    "Notes",
                    "Amount",
                    "SecondaryAmount",
                    "CurrencyCode"));
        }

        if (string.Equals(
                reportKey,
                "online-vs-walk-in-appointment",
                StringComparison.OrdinalIgnoreCase))
        {
            return Definition(
                "OnlineVsWalkInAppointment",
                "OnlineVsWalkInAppointmentRows",
                new(
                    "SourceCode",
                    "SourceName",
                    "Detail",
                    "AppointmentCount",
                    "Notes",
                    "Value",
                    "SecondaryValue",
                    "CurrencyCode"));
        }

        var canonicalKey = ReportKeys.Normalize(reportKey);

        return canonicalKey switch
        {
            "upcoming-appointment-report" =>
                Definition("UpcomingAppointment", "UpcomingAppointmentRows",
                    new("AppointmentNumber", "CustomerName", "ScheduleStatus", "ServiceCount", "Notes", "Amount", "SecondaryAmount", "CurrencyCode")),

            "completed-appointment-report" =>
                Definition("CompletedAppointment", "CompletedAppointmentRows",
                    new("AppointmentNumber", "CustomerName", "CompletionDetail", "ServiceCount", "Notes", "Amount", "SecondaryAmount", "CurrencyCode")),

            "cancelled-appointment-report" =>
                Definition("CancelledAppointment", "CancelledAppointmentRows",
                    new("AppointmentNumber", "CustomerName", "CancellationDetail", "ServiceCount", "Notes", "Amount", "SecondaryAmount", "CurrencyCode")),

            "no-show-report" =>
                Definition("NoShowAppointment", "NoShowAppointmentRows",
                    new("AppointmentNumber", "CustomerName", "NoShowDetail", "ServiceCount", "Notes", "Amount", "SecondaryAmount", "CurrencyCode")),

            "rescheduled-appointment-report" =>
                Definition("RescheduledAppointment", "RescheduledAppointmentRows",
                    new("AuditId", "AppointmentReference", "RescheduleDetail", "EventCount", "Notes", "Amount", "SecondaryAmount", "CurrencyCode")),

            "staff-wise-appointment" =>
                Definition("StaffWiseAppointment", "StaffWiseAppointmentRows",
                    new("EmployeeId", "EmployeeName", "EmployeeCode", "AppointmentCount", "Notes", "CompletedCount", "SecondaryValue", "CurrencyCode")),

            "branch-wise-appointment" =>
                Definition("BranchWiseAppointment", "BranchWiseAppointmentRows",
                    new("BranchId", "BranchName", "Detail", "AppointmentCount", "Notes", "CompletedCount", "CancelledNoShowCount", "CurrencyCode")),

            "service-wise-appointment" =>
                Definition("ServiceWiseAppointment", "ServiceWiseAppointmentRows",
                    new("ServiceId", "ServiceName", "ServiceCode", "Quantity", "Notes", "BookedValue", "CompletedCount", "CurrencyCode")),

            "appointment-conversion-report" =>
                Definition("AppointmentConversion", "AppointmentConversionRows",
                    new("DateKey", "Date", "Detail", "AppointmentCount", "Notes", "ConvertedCount", "ConversionRate", "CurrencyCode")),

            "peak-hours-report" =>
                Definition("PeakHours", "PeakHoursRows",
                    new("HourKey", "HourLabel", "Detail", "AppointmentCount", "Notes", "CompletedCount", "NoShowCount", "CurrencyCode")),

            "service-wise-discount" =>
                Definition("ServiceDiscount", "ServiceDiscountRows",
                    new("ServiceCode", "ServiceName", "Detail", "Quantity", "Notes", "DiscountAmount", "NetSales", "CurrencyCode")),

            "most-popular-services" or "least-popular-services" =>
                Definition("ServicePopularity", "ServicePopularityRows",
                    new("ServiceCode", "ServiceName", "Detail", "Quantity", "Notes", "NetSales", "TaxAmount", "CurrencyCode")),

            "average-service-value" =>
                Definition("AverageServiceValue", "AverageServiceValueRows",
                    new("ServiceCode", "ServiceName", "Detail", "Quantity", "Notes", "AverageValue", "NetSales", "CurrencyCode")),

            "service-usage-booking-trend" =>
                Definition("ServiceBookingTrend", "ServiceBookingTrendRows",
                    new("DateServiceKey", "ServiceName", "DateServiceDetail", "BookedQuantity", "Notes", "BookedValue", "CompletedCount", "CurrencyCode")),

            "service-category-performance" =>
                Definition("ServiceCategoryPerformance", "ServiceCategoryPerformanceRows",
                    new("CategoryCode", "CategoryName", "Detail", "LineCount", "Notes", "NetSales", "TaxAmount", "CurrencyCode")),

            "brand-wise-sales" =>
                Definition("BrandWiseSales", "BrandWiseSalesRows",
                    new("BrandCode", "BrandName", "Detail", "Quantity", "Notes", "NetSales", "CostAmount", "CurrencyCode")),

            "staff-product-sales" =>
                Definition("StaffProductSales", "StaffProductSalesRows",
                    new("EmployeeCode", "EmployeeName", "Detail", "Quantity", "Notes", "NetSales", "DiscountAmount", "CurrencyCode")),

            "slow-moving-products" =>
                Definition("SlowMovingProducts", "SlowMovingProductsRows",
                    new("ProductId", "ProductName", "ProductCode", "SoldQuantity", "Notes", "NetSales", "StockOnHand", "CurrencyCode")),

            "product-profitability" =>
                Definition("ProductProfitability", "ProductProfitabilityRows",
                    new("ProductCode", "ProductName", "ProfitDetail", "Quantity", "Notes", "GrossProfit", "Revenue", "CurrencyCode")),

            "product-discount-report" =>
                Definition("ProductDiscount", "ProductDiscountRows",
                    new("ProductCode", "ProductName", "Detail", "Quantity", "Notes", "DiscountAmount", "NetSales", "CurrencyCode")),

            "product-return-report" =>
                Definition("ProductReturn", "ProductReturnRows",
                    new("ProductCode", "ProductName", "Detail", "ReturnedQuantity", "Notes", "ReturnAmount", "TaxAmount", "CurrencyCode")),

            "product-tax-report" =>
                Definition("ProductTax", "ProductTaxRows",
                    new("ProductCode", "ProductName", "Detail", "Quantity", "Notes", "TaxAmount", "TaxableAmount", "CurrencyCode")),

            "product-performance" or "top-selling-products-report" =>
                Definition("ProductPerformance", "ProductPerformanceRows",
                    new("ProductCode", "ProductName", "Detail", "Quantity", "Notes", "NetSales", "CostAmount", "CurrencyCode")),

            "stock-valuation" =>
                Definition("StockValuation", "StockValuationRows",
                    new("ProductId", "ProductName", "ProductCode", "QuantityOnHand", "Notes", "StockValue", "AverageUnitCost", "CurrencyCode")),

            "low-stock" =>
                Definition("LowStock", "LowStockRows",
                    new("ProductId", "ProductName", "ProductCode", "QuantityOnHand", "Notes", "AverageUnitCost", "SecondaryValue", "CurrencyCode")),

            "stock-movement" =>
                Definition("StockMovement", "StockMovementRows",
                    new("MovementId", "ProductName", "MovementType", "MovementCount", "Notes", "QuantityDelta", "QuantityAfter", "CurrencyCode")),

            "purchase-register" =>
                Definition("PurchaseRegister", "PurchaseRegisterRows",
                    new("PurchaseOrderNumber", "SupplierName", "OrderStatusDate", "LineCount", "Notes", "TotalAmount", "TaxAmount", "CurrencyCode")),

            "branch-wise-purchase" =>
                Definition("BranchPurchase", "BranchPurchaseRows",
                    new("BranchId", "BranchName", "Detail", "ReceiptCount", "Notes", "TotalAmount", "TaxAmount", "CurrencyCode")),

            "product-wise-purchase" =>
                Definition("ProductPurchase", "ProductPurchaseRows",
                    new("ProductCode", "ProductName", "Detail", "Quantity", "Notes", "TotalAmount", "TaxAmount", "CurrencyCode")),

            "purchase-cost-report" =>
                Definition("PurchaseCost", "PurchaseCostRows",
                    new("ProductCode", "ProductName", "Detail", "Quantity", "Notes", "CostAmount", "AverageUnitCost", "CurrencyCode")),

            "purchase-tax-report" =>
                Definition("PurchaseTax", "PurchaseTaxRows",
                    new("ReceiptNumber", "SupplierName", "ReceiptDate", "LineCount", "Notes", "TaxAmount", "SubtotalAmount", "CurrencyCode")),

            "purchase-performance" =>
                Definition("PurchasePerformance", "PurchasePerformanceRows",
                    new("SupplierCode", "SupplierName", "Detail", "OrderCount", "Notes", "TotalAmount", "TaxAmount", "CurrencyCode")),

            "employee-sales" =>
                Definition("EmployeeSales", "EmployeeSalesRows",
                    new("EmployeeCode", "EmployeeName", "Detail", "ServiceCount", "Notes", "NetSales", "SecondaryValue", "CurrencyCode")),

            "commission-performance" =>
                Definition("CommissionPerformance", "CommissionPerformanceRows",
                    new("EmployeeCode", "EmployeeName", "Detail", "CommissionCount", "Notes", "CommissionAmount", "BasisAmount", "CurrencyCode")),

            "attendance-summary" =>
                Definition("AttendanceSummary", "AttendanceSummaryRows",
                    new("EmployeeCode", "EmployeeName", "Detail", "AttendanceDays", "Notes", "WorkedMinutes", "OvertimeMinutes", "CurrencyCode")),

            "payroll-summary" =>
                Definition("PayrollSummary", "PayrollSummaryRows",
                    new("PayrollEntryId", "EmployeeName", "PayrollStatus", "AbsentDays", "Notes", "NetAmount", "CommissionAmount", "CurrencyCode")),

            "active-membership" or "expired-membership" or "membership-expiry-upcoming" or "unused-membership-report" =>
                Definition("MembershipStatus", "MembershipStatusRows",
                    new("SubscriptionId", "CustomerName", "MembershipDetail", "RecordCount", "Notes", "PaidAmount", "DiscountPercentage", "CurrencyCode")),

            "membership-renewal" =>
                Definition("MembershipRenewal", "MembershipRenewalRows",
                    new("SubscriptionId", "CustomerName", "RenewalDetail", "RenewalCount", "Notes", "PaidAmount", "PreviousSubscriptionId", "CurrencyCode")),

            "membership-utilization" =>
                Definition("MembershipUtilization", "MembershipUtilizationRows",
                    new("SubscriptionId", "CustomerName", "PlanName", "InvoiceCount", "Notes", "DiscountAmount", "AdjustmentCount", "CurrencyCode")),

            "membership-balance" =>
                Definition("MembershipBalance", "MembershipBalanceRows",
                    new("SubscriptionId", "CustomerName", "BalanceDetail", "RecordCount", "Notes", "RemainingDays", "DiscountPercentage", "CurrencyCode")),

            "customer-wise-membership" =>
                Definition("CustomerMembership", "CustomerMembershipRows",
                    new("CustomerCode", "CustomerName", "Detail", "MembershipCount", "Notes", "PaidAmount", "AverageDiscountPercentage", "CurrencyCode")),

            "branch-wise-membership" =>
                Definition("BranchMembership", "BranchMembershipRows",
                    new("BranchId", "BranchName", "Detail", "MembershipCount", "Notes", "PaidAmount", "AverageDiscountPercentage", "CurrencyCode")),

            "membership-discount-report" =>
                Definition("MembershipDiscount", "MembershipDiscountRows",
                    new("PlanCode", "PlanName", "Detail", "AdjustmentCount", "Notes", "DiscountAmount", "InvoiceCount", "CurrencyCode")),

            "membership-performance" =>
                Definition("MembershipPerformance", "MembershipPerformanceRows",
                    new("PlanCode", "PlanName", "Detail", "SoldCount", "Notes", "PaidAmount", "DiscountPercentageTotal", "CurrencyCode")),

            "loyalty-activity" =>
                Definition("LoyaltyActivity", "LoyaltyActivityRows",
                    new("TransactionType", "TransactionLabel", "Detail", "TransactionCount", "Notes", "PointsDelta", "SecondaryValue", "CurrencyCode")),

            "active-packages" or "expired-packages" or "package-expiry-report" =>
                Definition("PackageStatus", "PackageStatusRows",
                    new("PackageId", "CustomerName", "PackageDetail", "ServiceCount", "Notes", "PurchasedPrice", "RemainingQuantity", "CurrencyCode")),

            "package-utilization" =>
                Definition("PackageUtilization", "PackageUtilizationRows",
                    new("PackageCode", "PackageName", "Detail", "TransactionCount", "Notes", "ConsumedQuantity", "PackageCount", "CurrencyCode")),

            "package-balance" =>
                Definition("PackageBalance", "PackageBalanceRows",
                    new("PackageId", "CustomerName", "BalanceDetail", "ServiceCount", "Notes", "RemainingQuantity", "AllowedQuantity", "CurrencyCode")),

            "customer-wise-package" =>
                Definition("CustomerPackageReport", "CustomerPackageRows",
                    new("CustomerCode", "CustomerName", "Detail", "PackageCount", "Notes", "PurchasedAmount", "ActivePackageCount", "CurrencyCode")),

            "branch-wise-package" =>
                Definition("BranchPackage", "BranchPackageRows",
                    new("BranchId", "BranchName", "Detail", "PackageCount", "Notes", "PurchasedAmount", "ActivePackageCount", "CurrencyCode")),

            "package-redemption-report" =>
                Definition("PackageRedemption", "PackageRedemptionRows",
                    new("TransactionId", "CustomerName", "RedemptionDetail", "RedemptionCount", "Notes", "RedeemedQuantity", "BalanceAfter", "CurrencyCode")),

            "package-performance" =>
                Definition("PackagePerformance", "PackagePerformanceRows",
                    new("PackageCode", "PackageName", "Detail", "SaleCount", "Notes", "NetSales", "Quantity", "CurrencyCode")),

            "tax-summary" =>
                Definition("TaxSummary", "TaxSummaryRows",
                    new("TaxCode", "TaxName", "Detail", "LineCount", "Notes", "TaxAmount", "TaxableAmount", "CurrencyCode")),

            "discount-performance" =>
                Definition("DiscountPerformance", "DiscountPerformanceRows",
                    new("AdjustmentType", "AdjustmentLabel", "Detail", "AdjustmentCount", "Notes", "DiscountAmount", "InvoiceCount", "CurrencyCode")),

            "payment-reconciliation" =>
                Definition("PaymentReconciliation", "PaymentReconciliationRows",
                    new("MethodCode", "MethodName", "Detail", "TransactionCount", "Notes", "NetCollected", "RefundedAmount", "CurrencyCode")),

            "refund-reconciliation" =>
                Definition("RefundReconciliation", "RefundReconciliationRows",
                    new("DateKey", "Date", "Detail", "RefundCount", "Notes", "RefundedAmount", "InvoiceCount", "CurrencyCode")),

            "sales-performance" =>
                Definition("SalesPerformance", "SalesPerformanceRows",
                    new("ItemKey", "ItemName", "LineType", "Quantity", "Notes", "NetSales", "DiscountAmount", "CurrencyCode")),

            "current-stock-report" =>
                Definition("CurrentStock", "CurrentStockRows",
                    new("ProductId", "ProductName", "ProductCode", "QuantityOnHand", "Notes", "StockValue", "ReservedQuantity", "CurrencyCode")),

            "stock-in-report" =>
                Definition("StockIn", "StockInRows",
                    new("MovementId", "ProductName", "MovementDetail", "MovementCount", "Notes", "QuantityIn", "QuantityAfter", "CurrencyCode")),

            "stock-out-report" =>
                Definition("StockOut", "StockOutRows",
                    new("MovementId", "ProductName", "MovementDetail", "MovementCount", "Notes", "QuantityOut", "QuantityAfter", "CurrencyCode")),

            "stock-transfer-report" =>
                Definition("StockTransfer", "StockTransferRows",
                    new("TransferId", "TransferNumber", "TransferDetail", "LineCount", "Notes", "ShippedQuantity", "ReceivedQuantity", "CurrencyCode")),

            "stock-adjustment-report" =>
                Definition("StockAdjustment", "StockAdjustmentRows",
                    new("TransactionId", "TransactionNumber", "AdjustmentDetail", "MovementCount", "Notes", "QuantityDelta", "CostImpact", "CurrencyCode")),

            "purchase-receipt-report" =>
                Definition("PurchaseReceipt", "PurchaseReceiptRows",
                    new("ReceiptId", "ReceiptNumber", "ReceiptDetail", "LineCount", "Notes", "TotalAmount", "TaxAmount", "CurrencyCode")),

            "purchase-return-report-inventory" =>
                Definition("PurchaseReturn", "PurchaseReturnRows",
                    new("TransactionId", "TransactionNumber", "ReturnDetail", "MovementCount", "Notes", "ReturnedQuantity", "CostAmount", "CurrencyCode")),

            "out-of-stock-report" =>
                Definition("OutOfStock", "OutOfStockRows",
                    new("ProductId", "ProductName", "ProductCode", "QuantityOnHand", "Notes", "AverageUnitCost", "ReservedQuantity", "CurrencyCode")),

            "product-consumption-report" =>
                Definition("ProductConsumption", "ProductConsumptionRows",
                    new("ProductId", "ProductName", "ProductCode", "MovementCount", "Notes", "ConsumedQuantity", "CostAmount", "CurrencyCode")),

            "wastage-report" =>
                Definition("Wastage", "WastageRows",
                    new("MovementId", "ProductName", "WastageDetail", "MovementCount", "Notes", "WastedQuantity", "CostAmount", "CurrencyCode")),

            "stock-ledger" =>
                Definition("StockLedger", "StockLedgerRows",
                    new("MovementId", "ProductName", "LedgerDetail", "MovementCount", "Notes", "QuantityDelta", "QuantityAfter", "CurrencyCode")),

            _ => DefaultDefinition()
        };
    }

    private static TabularRdlcDefinition DefaultDefinition() =>
        new(
            DefaultResourceName,
            DefaultDataSourceName,
            new(
                "KeyText",
                "LabelText",
                "DetailText",
                "CountText",
                "AuxiliaryText",
                "Value",
                "SecondaryValue",
                "CurrencyCode"));

    private static TabularRdlcDefinition Definition(
        string resourceFile,
        string dataSourceName,
        TabularFieldNames fields) =>
        new(
            $"Salon.Api.Reports.{resourceFile}.rdlc",
            dataSourceName,
            fields);

    // Use both existing translations for sales columns; no data/API changes.
    private static ReportHeadings GetBilingualSalesHeadings(
        string reportKey,
        bool isArabic)
    {
        var english = GetHeadings(reportKey, false);
        var arabic = GetHeadings(reportKey, true);

        string Both(string en, string ar) =>
            isArabic ? ar + "\n" + en : en + "\n" + ar;

        return new ReportHeadings(
            Both(english.Key, arabic.Key),
            Both(english.Label, arabic.Label),
            Both(english.Detail, arabic.Detail),
            Both(english.Count, arabic.Count),
            Both(english.Value, arabic.Value),
            Both(english.Secondary, arabic.Secondary));
    }

    private static ReportHeadings GetHeadings(
        string reportKey,
        bool isArabic)
    {
        if (isArabic)
        {
            return reportKey switch
            {
                // Sales Summary and Details use clear report-specific headings.
                "daily-sales" or "sales-summary" =>
                    new("التاريخ / الرقم", "التاريخ / الفاتورة", "الموظف / التفاصيل", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "invoice-wise-sales" =>
                    new("رقم الفاتورة", "الفاتورة", "التاريخ / العميل / الموظف", "الفواتير", "الصافي", "المرتجعات"),
                "service-performance" =>
                    new("رمز الخدمة", "الخدمة", "الموظف / التفاصيل", "الكمية", "صافي المبيعات", "الضريبة"),
                "customer-wise-sales" =>
                    new("رمز العميل", "العميل", "الجوال / تفاصيل الفاتورة", "الفواتير", "الصافي", "المرتجعات"),
                "existing-customer-report" =>
                    new("رمز العميل", "العميل", "الجوال", "الزيارات", "صافي المبيعات", "إضافي"),

                "customer-visit-history" =>
                    new("الفاتورة", "العميل", "التاريخ / الجوال", "الزيارة", "صافي المبيعات", "المرتجعات"),

                "customer-wise-service-history" =>
                    new("السطر", "العميل", "التاريخ / الخدمة / الفاتورة", "الكمية", "المبلغ", "الضريبة"),

                "customer-wise-product-purchase" =>
                    new("السطر", "العميل", "التاريخ / المنتج / الفاتورة", "الكمية", "المبلغ", "الضريبة"),

                "customer-loyalty-points" =>
                    new("رمز العميل", "العميل", "الجوال", "العدد", "النقاط الحالية", "إضافي"),

                "customer-membership-status" =>
                    new("العضوية", "العميل", "الخطة / الفترة / الحالة", "العدد", "المدفوع", "السعر"),

                "customer-membership-expiry" =>
                    new("العضوية", "العميل", "الخطة / الانتهاء", "العدد", "المدفوع", "السعر"),

                "customer-birthday-report" =>
                    new("رمز العميل", "العميل", "تاريخ الميلاد / الجوال", "العدد", "سنة الميلاد", "إضافي"),

                "customer-frequency-report" =>
                    new("العميل", "العميل", "الجوال", "الزيارات", "صافي المبيعات", "متوسط الفاتورة"),

                "customer-lifetime-value" =>
                    new("العميل", "العميل", "الجوال", "الفواتير", "صافي مبيعات مدى الحياة", "متوسط الفاتورة"),

                "user-login-history" =>
                    new("السجل", "المستخدم", "وقت الدخول / IP", "العدد", "القيمة", "إضافي"),

                "user-activity-log" =>
                    new("السجل", "المستخدم", "النشاط / الكيان", "العدد", "القيمة", "إضافي"),

                "user-wise-activity" =>
                    new("المستخدم", "المستخدم", "آخر نشاط", "الأنشطة", "القيمة", "إضافي"),

                "customer-master-report" =>
                    new("رمز العميل", "العميل", "الجوال / البريد", "العدد", "القيمة", "إضافي"),

                "daily-closing-report" =>
                    new("الجلسة", "التاريخ", "الكاشير / الحالة", "العدد", "النقد المتوقع", "الفرق"),

                "cash-collection" or "knet-collection" or "card-collection" or "online-payment-collection" or "wamd-payment-collection" =>
                    new("الدفع", "طريقة الدفع", "التاريخ / الفاتورة", "العدد", "المبلغ", "إضافي"),

                "cashier-wise-collection" =>
                    new("الكاشير", "الكاشير", "التحصيل", "الحركات", "المبلغ", "الفواتير"),

                "staff-wise-collection" =>
                    new("الموظف", "الموظف", "توزيع تحصيل الخدمات", "الحركات", "صافي التحصيل", "المرتجعات"),

                "cash-short-excess-report" =>
                    new("الجلسة", "الكاشير", "التاريخ / النقد", "العدد", "الفرق", "القيمة المطلقة"),

                "refund-report" =>
                    new("الدفعة", "الفاتورة", "التاريخ / الطريقة / السبب", "العدد", "المبلغ", "رقم المرتجع"),

                "branch-performance" =>
                    new("الفرع", "الفرع", "العملة", "الفواتير", "صافي المبيعات", "المرتجعات"),

                "branch-collection-report" =>
                    new("الفرع", "الفرع", "التحصيل", "الحركات", "صافي التحصيل", "المرتجعات"),

                "branch-service-performance" =>
                    new("الفرع / الخدمة", "الخدمة", "الفرع", "الكمية", "صافي المبيعات", "الضريبة"),

                "branch-product-sales" =>
                    new("الفرع / المنتج", "المنتج", "الفرع", "الكمية", "المبيعات", "التكلفة"),

                "branch-customer-count" =>
                    new("الفرع", "الفرع", "العملاء", "العملاء", "صافي المبيعات", "الفواتير"),

                "branch-staff-performance" =>
                    new("الفرع / الموظف", "الموظف", "الفرع", "الخدمات", "المبيعات", "الخصم"),

                "branch-inventory" =>
                    new("الفرع / المنتج", "المنتج", "الفرع / الرمز", "المخزون", "قيمة المخزون", "المحجوز"),

                "branch-stock-movement" =>
                    new("الحركة", "المنتج", "الفرع / النوع", "العدد", "تغير الكمية", "الرصيد"),

                "branch-stock-valuation" =>
                    new("الفرع", "الفرع", "المنتجات", "المنتجات", "قيمة المخزون", "الكمية"),

                "branch-wise-discount" =>
                    new("الفرع / النوع", "الخصم", "الفرع", "الخصومات", "قيمة الخصم", "الفواتير"),

                "branch-wise-payment-method" =>
                    new("الفرع / الطريقة", "طريقة الدفع", "الفرع", "الحركات", "الصافي", "المرتجعات"),

                "receivable-report" =>
                    new("الرقم", "الفاتورة", "التاريخ / العميل", "العدد", "المستحق", "إجمالي الفاتورة"),

                "customer-outstanding" =>
                    new("العميل", "العميل", "الجوال", "الفواتير", "المستحق", "إجمالي الفواتير"),

                "refund-return-report" =>
                    new("المرتجع", "الفاتورة", "التاريخ / السبب", "الأسطر", "قيمة المرتجع", "الضريبة"),

                "cancelled-invoice-report" =>
                    new("الفاتورة", "الفاتورة", "الفرع / التاريخ / العميل / الخدمات / الموظف / السبب", "الفواتير", "قيمة الفاتورة", "المرتجع"),

                "void-invoice-report" =>
                    new("الرقم", "الفاتورة", "العميل / السبب", "العدد", "قيمة الفاتورة", "المرتجع"),

                "net-sales-vs-gross-sales" =>
                    new("التاريخ", "التاريخ", "المقارنة", "الفواتير", "إجمالي المبيعات", "صافي المبيعات"),

                "daily-appointment-report" =>
                    new("الموعد", "العميل", "الحالة / المصدر", "الخدمات", "القيمة", "إضافي"),

                "upcoming-appointment-report" =>
                    new("الموعد", "العميل", "التاريخ / الوقت / الحالة", "الخدمات", "القيمة", "إضافي"),

                "completed-appointment-report" =>
                    new("الموعد", "العميل", "التاريخ / الوقت", "الخدمات", "القيمة", "إضافي"),

                "cancelled-appointment-report" =>
                    new("الموعد", "العميل", "التاريخ / سبب الإلغاء", "الخدمات", "القيمة", "إضافي"),

                "no-show-report" =>
                    new("الموعد", "العميل", "التاريخ / سبب عدم الحضور", "الخدمات", "القيمة", "إضافي"),

                "rescheduled-appointment-report" =>
                    new("السجل", "الموعد", "تفاصيل إعادة الجدولة", "الأحداث", "القيمة", "إضافي"),

                "staff-wise-appointment" =>
                    new("الموظف", "الموظف", "رمز الموظف", "المواعيد", "المكتملة", "إضافي"),

                "branch-wise-appointment" =>
                    new("الفرع", "الفرع", "التفاصيل", "المواعيد", "المكتملة", "ملغاة / لم يحضر"),

                "service-wise-appointment" =>
                    new("الخدمة", "الخدمة", "رمز الخدمة", "الكمية", "قيمة الحجز", "المكتملة"),

                "appointment-conversion-report" =>
                    new("التاريخ", "التاريخ", "التحويل إلى فاتورة", "المواعيد", "المحوّلة", "نسبة التحويل"),

                "peak-hours-report" =>
                    new("الساعة", "الساعة", "وقت بدء الموعد", "المواعيد", "المكتملة", "لم يحضر"),

                "online-vs-walk-in-appointment" =>
                    new("المصدر", "المصدر", "نوع الحجز", "المواعيد", "القيمة", "إضافي"),

                "appointment-register" =>
                    new("الموعد", "العميل", "الحالة / المصدر", "الخدمات", "القيمة", "إضافي"),

                "appointment-status" =>
                    new("الحالة", "الحالة", "التفاصيل", "المواعيد", "القيمة", "إضافي"),

                "appointment-source" =>
                    new("المصدر", "المصدر", "التفاصيل", "المواعيد", "القيمة", "إضافي"),

                "appointment-cancellations" =>
                    new("السبب", "السبب", "الحالة", "العدد", "القيمة", "إضافي"),

                "appointment-completion" =>
                    new("التاريخ", "التاريخ", "المكتملة", "المكتملة", "الإجمالي", "إضافي"),

                "service-wise-quantity" =>
                    new("رمز الخدمة", "الخدمة", "الموظف", "الحركات", "الكمية", "صافي المبيعات"),

                "service-wise-revenue" =>
                    new("رمز الخدمة", "الخدمة", "الموظف", "الكمية", "الإيراد", "الضريبة"),

                "service-wise-discount" =>
                    new("الخدمة", "الخدمة", "الموظف", "الكمية", "الخصم", "صافي المبيعات"),

                "service-wise-tax" =>
                    new("رمز الخدمة", "الخدمة", "الموظف", "الكمية", "الضريبة", "الخاضع للضريبة"),

                "most-popular-services" or "least-popular-services" =>
                    new("الخدمة", "الخدمة", "الشعبية", "الكمية", "صافي المبيعات", "الضريبة"),

                "average-service-value" =>
                    new("الخدمة", "الخدمة", "متوسط القيمة", "الكمية", "متوسط القيمة", "صافي المبيعات"),

                "service-usage-booking-trend" =>
                    new("التاريخ / الخدمة", "الخدمة", "التاريخ / الرمز", "الكمية المحجوزة", "قيمة الحجز", "المكتملة"),

                "service-category-performance" =>
                    new("الفئة", "الفئة", "التفاصيل", "الكمية", "صافي المبيعات", "الضريبة"),

                "active-packages" or "expired-packages" or "package-expiry-report" =>
                    new("الباقة", "العميل", "الباقة / الانتهاء", "الخدمات", "السعر", "الكمية المتبقية"),

                "package-utilization" =>
                    new("الباقة", "الباقة", "الاستخدام", "الحركات", "الكمية المستخدمة", "عدد الباقات"),

                "package-balance" =>
                    new("الباقة", "العميل", "الحالة / الانتهاء", "الخدمات", "الكمية المتبقية", "الكمية المسموحة"),

                "customer-wise-package" =>
                    new("العميل", "العميل", "مشتريات الباقات", "الباقات", "المبلغ", "الباقات النشطة"),

                "branch-wise-package" =>
                    new("الفرع", "الفرع", "مشتريات الباقات", "الباقات", "المبلغ", "الباقات النشطة"),

                "package-redemption-report" =>
                    new("الحركة", "العميل", "الباقة / الخدمة / الوقت", "الاسترداد", "الكمية المستخدمة", "الرصيد بعد الاستخدام"),

                "package-performance" =>
                    new("الباقة", "الباقة", "التفاصيل", "العدد", "القيمة", "الرصيد"),

                "new-customers" =>
                    new("العميل", "العميل", "التفاصيل", "العدد", "القيمة", "إضافي"),

                "returning-customers" or "customer-spending" =>
                    new("العميل", "العميل", "التفاصيل", "الفواتير", "صافي المبيعات", "المرتجعات"),

                "active-membership" or "expired-membership" or "membership-expiry-upcoming" or "unused-membership-report" =>
                    new("العضوية", "العميل", "الخطة / الانتهاء", "العدد", "المدفوع", "نسبة الخصم"),

                "membership-renewal" =>
                    new("العضوية", "العميل", "تفاصيل التجديد", "التجديدات", "المدفوع", "العضوية السابقة"),

                "membership-utilization" =>
                    new("العضوية", "العميل", "الخطة", "الفواتير", "قيمة الخصم", "مرات الاستخدام"),

                "membership-balance" =>
                    new("العضوية", "العميل", "الخطة / الانتهاء", "العدد", "الأيام المتبقية", "نسبة الخصم"),

                "customer-wise-membership" =>
                    new("العميل", "العميل", "مشتريات العضوية", "العضويات", "المدفوع", "متوسط الخصم"),

                "branch-wise-membership" =>
                    new("الفرع", "الفرع", "مشتريات العضوية", "العضويات", "المدفوع", "متوسط الخصم"),

                "membership-discount-report" =>
                    new("الخطة", "الخطة", "خصم العضوية", "الخصومات", "قيمة الخصم", "الفواتير"),

                "membership-performance" =>
                    new("العضوية", "العضوية", "التفاصيل", "العدد", "القيمة", "إضافي"),

                "loyalty-activity" =>
                    new("النوع", "النوع", "التفاصيل", "العدد", "النقاط", "الرصيد"),

                "staff-target-vs-achievement" =>
                    new("الموظف", "الموظف", "الهدف / نسبة الإنجاز", "الحركات", "الإنجاز", "الهدف"),

                "employee-sales" =>
                    new("الموظف", "الموظف", "التفاصيل", "الكمية", "صافي المبيعات", "الخصم"),

                "commission-performance" =>
                    new("الموظف", "الموظف", "التفاصيل", "العدد", "العمولة", "إضافي"),

                "attendance-summary" =>
                    new("الموظف", "الموظف", "التفاصيل", "الأيام", "الساعات", "إضافي"),

                "payroll-summary" =>
                    new("الموظف", "الموظف", "التفاصيل", "العدد", "المبلغ", "إضافي"),

                "brand-wise-sales" =>
                    new("العلامة", "العلامة", "مبيعات المنتجات", "الكمية", "صافي المبيعات", "التكلفة"),

                "staff-product-sales" =>
                    new("الموظف", "الموظف", "مبيعات المنتجات", "الكمية", "صافي المبيعات", "الخصم"),

                "top-selling-products-report" =>
                    new("رمز المنتج", "المنتج", "التفاصيل", "الكمية المباعة", "صافي المبيعات", "التكلفة"),

                "slow-moving-products" =>
                    new("المنتج", "المنتج", "رمز المنتج", "الكمية المباعة", "صافي المبيعات", "المخزون"),

                "product-profitability" =>
                    new("المنتج", "المنتج", "الإيراد / التكلفة", "الكمية", "إجمالي الربح", "الإيراد"),

                "product-discount-report" =>
                    new("المنتج", "المنتج", "الخصم", "الكمية", "الخصم", "صافي المبيعات"),

                "product-return-report" =>
                    new("المنتج", "المنتج", "المرتجعات", "الكمية المرتجعة", "قيمة المرتجع", "الضريبة"),

                "product-tax-report" =>
                    new("المنتج", "المنتج", "ضريبة المنتج", "الكمية", "الضريبة", "المبلغ الخاضع"),

                "product-performance" =>
                    new("المنتج", "المنتج", "التفاصيل", "الكمية", "صافي المبيعات", "التكلفة"),

                "current-stock-report" =>
                    new("المنتج", "المنتج", "الرمز", "المتوفر", "قيمة المخزون", "المحجوز"),

                "stock-in-report" =>
                    new("الحركة", "المنتج", "التاريخ / النوع / العملية", "العدد", "الكمية الداخلة", "الرصيد"),

                "stock-out-report" =>
                    new("الحركة", "المنتج", "التاريخ / النوع / العملية", "العدد", "الكمية الخارجة", "الرصيد"),

                "stock-transfer-report" =>
                    new("التحويل", "رقم التحويل", "التاريخ / الفروع / الحالة", "الأسطر", "المشحون", "المستلم"),

                "stock-adjustment-report" =>
                    new("العملية", "رقم العملية", "التاريخ / السبب", "الحركات", "تغير الكمية", "أثر التكلفة"),

                "purchase-receipt-report" =>
                    new("الاستلام", "رقم الاستلام", "التاريخ / المورد / الحالة", "الأسطر", "الإجمالي", "الضريبة"),

                "purchase-return-report-inventory" =>
                    new("العملية", "رقم المرتجع", "التاريخ / المرجع / السبب", "الحركات", "الكمية المرتجعة", "التكلفة"),

                "out-of-stock-report" =>
                    new("المنتج", "المنتج", "الرمز", "المتوفر", "متوسط التكلفة", "المحجوز"),

                "product-consumption-report" =>
                    new("المنتج", "المنتج", "الرمز", "الحركات", "الكمية المستهلكة", "التكلفة"),

                "wastage-report" =>
                    new("الحركة", "المنتج", "التاريخ / السبب", "العدد", "الكمية التالفة", "التكلفة"),

                "stock-ledger" =>
                    new("الحركة", "المنتج", "التاريخ / العملية / النوع", "العدد", "تغير الكمية", "الرصيد"),

                "stock-valuation" =>
                    new("المنتج", "المنتج", "التفاصيل", "الكمية", "القيمة", "متوسط التكلفة"),

                "low-stock" =>
                    new("المنتج", "المنتج", "التفاصيل", "الكمية", "المتوفر", "حد الطلب"),

                "stock-movement" =>
                    new("الرقم", "المنتج", "الحركة", "العدد", "تغير الكمية", "الرصيد"),

                "purchase-performance" =>
                    new("المورد", "المورد", "التفاصيل", "الطلبات", "المبلغ", "الضريبة"),

                "tax-summary" =>
                    new("الضريبة", "الضريبة", "الرمز", "الأسطر", "الضريبة", "الخاضع للضريبة"),

                "discount-performance" =>
                    new("النوع", "النوع", "مصدر الخصم", "العدد", "الخصم", "الفواتير"),

                "payment-reconciliation" =>
                    new("الطريقة", "طريقة الدفع", "التفاصيل", "الحركات", "الصافي", "المرتجعات"),

                "refund-reconciliation" =>
                    new("التاريخ", "التاريخ", "المرتجعات", "الحركات", "المبلغ", "الفواتير"),

                "sales-performance" =>
                    new("الصنف", "الصنف", "النوع", "الكمية", "صافي المبيعات", "الخصم"),

                _ =>
                    new("المفتاح", "الاسم", "التفاصيل", "العدد", "القيمة", "القيمة الإضافية")
            };
        }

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

            "cash-collection" or "knet-collection" or "card-collection" or "online-payment-collection" or "wamd-payment-collection" =>
                new("Payment", "Payment Method", "Date / Invoice", "Count", "Amount", "Secondary"),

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

    private static string CreatePdfDeviceInfo(
        int rowCount)
    {
        _ = rowCount;

        return
            "<DeviceInfo>" +
            "<PageWidth>8.27in</PageWidth>" +
            "<PageHeight>11.69in</PageHeight>" +
            "<MarginTop>0.24in</MarginTop>" +
            "<MarginBottom>0.24in</MarginBottom>" +
            "<MarginLeft>0.24in</MarginLeft>" +
            "<MarginRight>0.24in</MarginRight>" +
            "</DeviceInfo>";
    }

    private static string GetBranchDisplay(
        TabularReportResult report,
        bool isArabic)
    {
        if (!string.IsNullOrWhiteSpace(report.BranchDisplay))
        {
            return isArabic &&
                string.Equals(
                    report.BranchDisplay,
                    "All Branches",
                    StringComparison.OrdinalIgnoreCase)
                ? "جميع الفروع"
                : report.BranchDisplay;
        }

        return report.BranchId > 0
            ? report.BranchId.ToString(CultureInfo.InvariantCulture)
            : isArabic
                ? "جميع الفروع"
                : "All Branches";
    }

    private static string GetLocalizedTitle(
        string reportKey,
        string fallbackTitle,
        bool isArabic)
    {
        if (!isArabic)
        {
            return fallbackTitle;
        }

        return reportKey switch
        {
            "daily-sales" => "تقرير المبيعات اليومية",
            "sales-summary" => "تقرير المبيعات حسب التاريخ",
            "invoice-wise-sales" => "تقرير المبيعات حسب الفاتورة",
            "service-performance" => "تقرير المبيعات حسب الخدمة",
            "staff-wise-sales" => "تقرير المبيعات حسب الموظف",
            "customer-wise-sales" => "تقرير المبيعات حسب العميل",
            "branch-wise-payment-method" => "طريقة الدفع حسب الفرع",
            "branch-sales-comparison" or "branch-performance" => "مقارنة مبيعات الفروع",
            "branch-collection-report" or "branch-wise-collection" => "تقرير تحصيل الفروع",
            "service-wise-discount" => "الخصم حسب الخدمة",
            "branch-wise-service-performance" or "branch-service-performance" => "أداء الخدمات حسب الفرع",
            "slow-moving-products" => "المنتجات بطيئة الحركة",
            "payment-collection-report" => "تقرير تحصيل المدفوعات",
            "cash-collection" => "التحصيل النقدي",
            "knet-collection" => "تحصيل كي نت",
            "card-collection" => "تحصيل بطاقات الائتمان / الخصم",
            "online-payment-collection" => "تحصيل المدفوعات الإلكترونية",
            "payment-method-summary" => "ملخص طرق الدفع",
            "cashier-wise-collection" => "التحصيل حسب الكاشير",
            "service-wise-quantity" => "كمية الخدمات حسب الخدمة",
            "service-wise-revenue" => "إيراد الخدمات حسب الخدمة",
            "service-wise-tax" => "ضريبة الخدمات حسب الخدمة",
            "staff-wise-service-performance" => "أداء الخدمات حسب الموظف",
            "top-selling-products-report" => "المنتجات الأكثر مبيعاً",
            "wamd-payment-collection" => "تحصيل WAMD",
            "staff-incentive-report" => "تقرير حوافز الموظفين",
            "staff-target-vs-achievement" => "هدف الموظف مقابل الإنجاز",
            "customer-birthday-report" => "تقرير أعياد ميلاد العملاء",
            "staff-wise-collection" => "التحصيل حسب الموظف",
            "cancelled-invoice-report" => "تقرير الفواتير الملغاة",
            "discount-report" => "تقرير الخصومات",
            "refund-return-report" => "تقرير الاسترداد / المرتجعات",
            "void-invoice-report" => "تقرير الفواتير المبطلّة",
            "tax-vat-sales-report" => "تقرير ضريبة / ضريبة القيمة المضافة للمبيعات",
            "net-sales-vs-gross-sales" => "صافي المبيعات مقابل إجمالي المبيعات",
            "product-wise-sales" => "تقرير المبيعات حسب المنتج",
            _ => fallbackTitle
        };
    }

    private sealed record TabularRdlcDefinition(
        string ResourceName,
        string DataSourceName,
        TabularFieldNames Fields);

    private sealed record TabularFieldNames(
        string Key,
        string Label,
        string Detail,
        string Count,
        string Auxiliary,
        string Value,
        string SecondaryValue,
        string CurrencyCode);

    private sealed record ReportHeadings(
        string Key,
        string Label,
        string Detail,
        string Count,
        string Value,
        string Secondary);
}
