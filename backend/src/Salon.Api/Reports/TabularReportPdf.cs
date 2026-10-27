using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

/// <summary>
/// Renders the common paged report result into the shared RDLC layout.
/// Report-specific sales layouts remain in <see cref="SalesReportPdf"/>.
/// </summary>
public static partial class TabularReportPdf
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
        // Keep the dedicated 7-column Sales RDLC unchanged when it renders.
        // If that RDLC fails at runtime, retry only the Sales PDF using the
        // established A4 portrait template. Data, totals and filters remain
        // the same; no non-Sales report takes this fallback path.
        try
        {
            return RenderCore(report, rows, title, branding, language,
                generatedByText, selectedFiltersText, useSalesTemplate: true);
        }
        catch (Exception primaryError) when (
            report is not null &&
            (SalesReportKeys.Contains(report.ReportKey) ||
             SalesReportKeys.Contains(ReportKeys.Normalize(report.ReportKey))) &&
            primaryError is not ArgumentNullException &&
            primaryError is not OutOfMemoryException &&
            primaryError is not OperationCanceledException)
        {
            try
            {
                return RenderCore(report, rows, title, branding, language,
                    generatedByText, selectedFiltersText, useSalesTemplate: false);
            }
            catch (Exception fallbackError)
            {
                throw new InvalidOperationException(
                    $"Sales Summary PDF rendering failed for '{report.ReportKey}' with both RDLC layouts.",
                    new AggregateException(primaryError, fallbackError));
            }
        }
    }

    private static byte[] RenderCore(
        TabularReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        string title,
        ReportBrandingData branding,
        string? language,
        string generatedByText,
        string selectedFiltersText,
        bool useSalesTemplate)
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
        var isManagementPaymentReport = report.ReportKey is
            "daily-collection-report" or "cash-card-knet-online-summary";
        var isStaffReport = ReportCatalog.All
            .First(category => category.Key == "staff-reports")
            .Reports.Any(item => item.Key == report.ReportKey && item.IsAvailable);
        var staffBranchValue = GetBranchDisplay(report, false);
        if (isStaffReport)
        {
            if (string.Equals(staffBranchValue, "All Branches",
                StringComparison.OrdinalIgnoreCase))
                staffBranchValue += " / جميع الفروع";
            staffBranchValue += "\n" + (string.IsNullOrWhiteSpace(selectedFiltersText)
                ? "Employee / الموظف: All / الكل" : selectedFiltersText);
        }

        var useStandardPortraitLayout =
            string.Equals(
                report.ViewMode,
                "details",
                StringComparison.OrdinalIgnoreCase) ||
            StandardPortraitReportKeys.Contains(report.ReportKey) ||
            StandardPortraitReportKeys.Contains(normalizedReportKey) ||
            isStaffReport;

        // Sales category gets its own copy of the portrait template:
        // do not move any other report category's layout.
        var rdlc = isSalesReport && useSalesTemplate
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


        var isDetails = string.Equals(report.ViewMode, "details", StringComparison.OrdinalIgnoreCase);
        var englishViewLabel = isDetails ? "Details" : "Summary";
        var arabicViewLabel = isDetails ? "تفاصيل" : "ملخص";
        var viewLabel = isSalesReport
            ? $" - {englishViewLabel} / {arabicViewLabel}"
            : $" - {(isArabic ? arabicViewLabel : englishViewLabel)}";
        var isManagementSetupReport = report.ReportKey is
            "branch-wise-profitability" or "sales-target-vs-achievement" or
            "expense-summary" or "management-kpi-report";
        var headings = isManagementSetupReport
            ? GetBilingualManagementHeadings(report.ReportKey, isArabic)
            : isSalesReport
                ? GetBilingualSalesHeadings(normalizedReportKey, isArabic, isDetails)
                : isStaffReport
                    ? GetBilingualStaffHeadings(normalizedReportKey)
                    : GetHeadings(normalizedReportKey, isArabic);

        localReport.SetParameters(
        [
            new ReportParameter(
                "ReportTitle",
                isSalesReport
                    ? GetLocalizedTitle(report.ReportKey, title, false) +
                      " / " + GetLocalizedTitle(report.ReportKey, title, true) + viewLabel
                    : isManagementPaymentReport
                        ? GetLocalizedTitle(report.ReportKey, title, false) +
                          " / " + GetLocalizedTitle(report.ReportKey, title, true) +
                          " - " + englishViewLabel + " / " + arabicViewLabel
                        : isManagementSetupReport
                            ? GetLocalizedTitle(report.ReportKey, title, false) +
                              " / " + GetLocalizedTitle(report.ReportKey, title, true) +
                              " - " + englishViewLabel + " / " + arabicViewLabel
                            : isStaffReport
                                ? GetLocalizedTitle(report.ReportKey, title, false) +
                                  " - " + englishViewLabel + "\n" +
                                  GetLocalizedTitle(report.ReportKey, title, true) +
                                  " - " + arabicViewLabel
                                : GetLocalizedTitle(report.ReportKey, title, isArabic) + viewLabel),

            new ReportParameter(
                "BranchLabel",
                (isSalesReport || isManagementPaymentReport || isStaffReport) ? "Branch / الفرع" : (isArabic ? "الفرع" : "Branch")),

            new ReportParameter(
                "BranchValue",
                isStaffReport ? staffBranchValue : GetBranchDisplay(
                    report,
                    isArabic)),

            new ReportParameter(
                "FromLabel",
                (isSalesReport || isManagementPaymentReport || isStaffReport) ? "From / من تاريخ" : (isArabic ? "من تاريخ" : "From")),

            new ReportParameter(
                "FromValue",
                report.From.ToString(
                    "dd/MM/yyyy",
                    culture)),

            new ReportParameter(
                "ToLabel",
                (isSalesReport || isManagementPaymentReport || isStaffReport) ? "To / إلى تاريخ" : (isArabic ? "إلى تاريخ" : "To")),

            new ReportParameter(
                "ToValue",
                report.To.ToString(
                    "dd/MM/yyyy",
                    culture)),

            new ReportParameter(
                "KeyHeading",
                string.IsNullOrEmpty(headings.Key) ? " " : headings.Key),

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

        // The default tabular RDLC also requires this parameter for non-portrait
        // reports. Missing it causes "One or more parameters required" on PDF print.
        if (useStandardPortraitLayout || isSalesReport ||
            string.Equals(rdlc.ResourceName, DefaultResourceName, StringComparison.OrdinalIgnoreCase))
        {
            localReport.SetParameters(new ReportParameter("GeneratedByText",
                isSalesReport && !useSalesTemplate && !string.IsNullOrWhiteSpace(selectedFiltersText)
                    ? generatedByText + "   |   Filters: " + selectedFiltersText
                    : generatedByText));
        }
        if (isSalesReport && useSalesTemplate)
        {
            localReport.SetParameters(new ReportParameter("SelectedFiltersText",
                string.IsNullOrEmpty(selectedFiltersText) ? " " : selectedFiltersText));
        }

        return useStandardPortraitLayout || isSalesReport
            ? localReport.Render("PDF", CreatePdfDeviceInfo(rows.Count))
            : localReport.Render("PDF");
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
            var printedKey = row.Key;
            if (report.ReportKey is "daily-collection-report" or
                "cash-card-knet-online-summary")
            {
                var separator = printedKey.IndexOf(':');
                if (separator > 0 &&
                    long.TryParse(printedKey[..separator], NumberStyles.None,
                        CultureInfo.InvariantCulture, out _))
                    printedKey = printedKey[(separator + 1)..];
            }

            table.Rows.Add(
                printedKey,
                row.Label,
                culture.TwoLetterISOLanguageName == "ar"
                    ? GetLocalizedDetail(row.Detail)
                    : row.Detail,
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

    // Keep the shared Sales table aligned with each report's business fields.
    private static ReportHeadings GetBilingualSalesHeadings(
        string reportKey, bool isArabic, bool isDetails)
    {
        var english = GetSalesHeadings(reportKey, false, isDetails);
        var arabic = GetSalesHeadings(reportKey, true, isDetails);
        string Both(string en, string ar) =>
            isArabic ? ar + "\n" + en : en + "\n" + ar;
        return new ReportHeadings(
            "", Both(english.Label, arabic.Label), Both(english.Detail, arabic.Detail),
            Both(english.Count, arabic.Count), Both(english.Value, arabic.Value),
            Both(english.Secondary, arabic.Secondary));
    }

    private static ReportHeadings GetSalesHeadings(
        string key, bool arabic, bool details)
    {
        if (arabic)
            return key switch
            {
                "daily-sales" => new("", "التاريخ", "ملخص المبيعات", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "sales-summary" => new("", "التاريخ", details ? "العميل / الموظف" : "ملخص المبيعات", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "invoice-wise-sales" => new("", "رقم الفاتورة", "التاريخ / العميل / الموظف / الجوال", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "branch-performance" => new("", details ? "رقم الفاتورة" : "الفرع", details ? "الفرع / العميل / الموظف" : "معلومات الفرع", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "service-performance" => new("", "الخدمة", details ? "التاريخ / الفاتورة / العميل / الموظف" : "الموظف / التفاصيل", "الكمية", "صافي المبيعات", "الضريبة"),
                "product-performance" => new("", "المنتج", details ? "التاريخ / الفاتورة / التفاصيل" : "تفاصيل المنتج", "الكمية", "صافي المبيعات", "التكلفة"),
                "employee-sales" => new("", "الموظف", details ? "التاريخ / الفاتورة / الخدمة / العميل" : "تفاصيل الخدمات", "عدد الخدمات", "صافي المبيعات", "الخصم"),
                "customer-wise-sales" => new("", "العميل", details ? "التاريخ / الفاتورة / جوال العميل / الموظف" : "جوال العميل", "الفواتير", "صافي المبيعات", "المرتجعات"),
                "discount-performance" => new("", "نوع الخصم", "مصدر الخصم", "الخصومات", "قيمة الخصم", "الفواتير"),
                "cancelled-invoice-report" => new("", "رقم الفاتورة", "الفرع / التاريخ / العميل / الموظف / السبب", "الفواتير", "قيمة الفاتورة", "المرتجعات"),
                "refund-return-report" => new("", details ? "رقم المرتجع" : "رقم الفاتورة", "التاريخ / السبب", "الأسطر", "قيمة المرتجع", "الضريبة"),
                "void-invoice-report" => new("", "رقم الفاتورة", "التاريخ / العميل / الموظف / السبب", "الفواتير", "قيمة الفاتورة", "المرتجعات"),
                "tax-summary" => new("", "نوع الضريبة", "رمز الضريبة", "الأسطر", "قيمة الضريبة", "المبلغ الخاضع للضريبة"),
                "net-sales-vs-gross-sales" => new("", details ? "رقم الفاتورة" : "التاريخ", details ? "التاريخ / العميل / الموظف" : "مقارنة الإجمالي والصافي", "الفواتير", "إجمالي المبيعات", "صافي المبيعات"),
                _ => GetHeadings(key, true)
            };

        return key switch
        {
            "daily-sales" => new("", "Date", "Sales Summary", "Invoices", "Net Sales", "Refunds"),
            "sales-summary" => new("", "Date", details ? "Customer / Staff" : "Sales Summary", "Invoices", "Net Sales", "Refunds"),
            "invoice-wise-sales" => new("", "Invoice No.", "Date / Customer / Staff / Customer Mobile", "Invoices", "Net Sales", "Refunds"),
            "branch-performance" => new("", details ? "Invoice No." : "Branch", details ? "Branch / Customer / Staff" : "Branch Details", "Invoices", "Net Sales", "Refunds"),
            "service-performance" => new("", "Service", details ? "Date / Invoice / Customer / Staff" : "Staff / Details", "Qty", "Net Sales", "Tax"),
            "product-performance" => new("", "Product", details ? "Date / Invoice / Details" : "Product Details", "Qty", "Net Sales", "Cost"),
            "employee-sales" => new("", "Staff", details ? "Date / Invoice / Service / Customer" : "Service Details", "Services", "Net Sales", "Discount"),
            "customer-wise-sales" => new("", "Customer", details ? "Date / Invoice / Customer Mobile / Staff" : "Customer Mobile", "Invoices", "Net Sales", "Refunds"),
            "discount-performance" => new("", "Discount Type", "Discount Source", "Discounts", "Discount Amount", "Invoices"),
            "cancelled-invoice-report" => new("", "Invoice No.", "Branch / Date / Customer / Staff / Reason", "Invoices", "Invoice Amount", "Refunds"),
            "refund-return-report" => new("", details ? "Return No." : "Invoice No.", "Date / Reason", "Lines", "Return Amount", "Tax"),
            "void-invoice-report" => new("", "Invoice No.", "Date / Customer / Staff / Reason", "Invoices", "Invoice Amount", "Refunds"),
            "tax-summary" => new("", "Tax Type", "Tax Code", "Lines", "Tax Amount", "Taxable Amount"),
            "net-sales-vs-gross-sales" => new("", details ? "Invoice No." : "Date", details ? "Date / Customer / Staff" : "Gross vs Net Comparison", "Invoices", "Gross Sales", "Net Sales"),
            _ => GetHeadings(key, false)
        };
    }

    // Scoped to the four Dashboard / Management reports, never Sales reports.
    private static ReportHeadings GetBilingualManagementHeadings(string key, bool arabicFirst)
    {
        var en = key switch
        {
            "branch-wise-profitability" => new ReportHeadings("Code", "Branch / Date", "Known Costs / Limitations", "Invoices", "Net Sales", "Provisional Contribution"),
            "sales-target-vs-achievement" => new ReportHeadings("Code", "Staff / Branch", "Achievement / Target Period", "Service Lines", "Service Sales", "Staff Target"),
            "expense-summary" => new ReportHeadings("Code", "Branch / Cost Type", "Recorded Direct Costs Only", "Records", "Direct Cost", "Other"),
            _ => new ReportHeadings("Code", "Branch / Date", "Net Sales / Direct Costs / Avg", "Invoices", "Net Sales", "Refunds")
        };
        var ar = key switch
        {
            "branch-wise-profitability" => new ReportHeadings("الرمز", "الفرع / التاريخ", "التكاليف المعروفة والقيود", "الفواتير", "صافي المبيعات", "الهامش التقديري"),
            "sales-target-vs-achievement" => new ReportHeadings("الرمز", "الموظف / الفرع", "الإنجاز / فترة الهدف", "أسطر الخدمات", "مبيعات الخدمات", "هدف الموظف"),
            "expense-summary" => new ReportHeadings("الرمز", "الفرع / نوع التكلفة", "التكاليف المباشرة المسجلة فقط", "السجلات", "التكلفة المباشرة", "أخرى"),
            _ => new ReportHeadings("الرمز", "الفرع / التاريخ", "صافي المبيعات والتكاليف والمتوسط", "الفواتير", "صافي المبيعات", "المرتجعات")
        };
        string Both(string english, string arabic) =>
            arabicFirst ? arabic + "\n" + english : english + "\n" + arabic;
        return new ReportHeadings(Both(en.Key, ar.Key), Both(en.Label, ar.Label),
            Both(en.Detail, ar.Detail), Both(en.Count, ar.Count),
            Both(en.Value, ar.Value), Both(en.Secondary, ar.Secondary));
    }

    private static ReportHeadings GetBilingualStaffHeadings(string reportKey)
    {
        var en = GetEnglishHeadings(reportKey);
        var ar = GetArabicHeadings(reportKey);
        static string Both(string english, string arabic) =>
            string.Equals(english, arabic, StringComparison.OrdinalIgnoreCase)
                ? english : english + "\n" + arabic;
        return new ReportHeadings(
            Both(en.Key, ar.Key), Both(en.Label, ar.Label),
            Both(en.Detail, ar.Detail), Both(en.Count, ar.Count),
            Both(en.Value, ar.Value), Both(en.Secondary, ar.Secondary));
    }

    private static ReportHeadings GetHeadings(string reportKey, bool isArabic) =>
        isArabic ? GetArabicHeadings(reportKey) : GetEnglishHeadings(reportKey);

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
