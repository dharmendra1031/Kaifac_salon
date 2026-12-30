using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static class SalesReportPdf
{
    private const string DailySalesResource =
        "Salon.Api.Reports.DailySales.rdlc";

    private const string DateWiseSalesResource =
        "Salon.Api.Reports.DateWiseSales.rdlc";

    private const string InvoiceWiseSalesResource =
        "Salon.Api.Reports.InvoiceWiseSales.rdlc";

    private const string BranchWiseSalesResource =
        "Salon.Api.Reports.BranchWiseSales.rdlc";

    private const string ServiceWiseSalesResource =
        "Salon.Api.Reports.ServiceWiseSales.rdlc";

    private const string CustomerWiseSalesResource =
        "Salon.Api.Reports.CustomerWiseSales.rdlc";

    private const string StaffWiseSalesResource =
        "Salon.Api.Reports.StaffWiseSales.rdlc";

    private const string SalesDetailsResource =
        "Salon.Api.Reports.SalesDetails.rdlc";
    private const string DailySalesDetailsResource =
        "Salon.Api.Reports.DailySalesDetails.rdlc";

    private const string InvoiceWiseDetailsResource =
        "Salon.Api.Reports.InvoiceWiseDetails.rdlc";

    private static readonly IReadOnlySet<string> SupportedReportKeys =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales",
            "sales-summary",
            "invoice-wise-sales",
            "branch-performance",
            "service-performance",
            "customer-wise-sales",
            "staff-wise-sales"
        };

    public static bool Supports(string reportKey) =>
        SupportedReportKeys.Contains(reportKey);

    public static byte[] Render(
        SalesPrintReportResult report,
        ReportBrandingData branding,
        string? language,
        string generatedByText,
        string selectedFiltersText = "")
    {
        ArgumentNullException.ThrowIfNull(report);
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

        var definition = GetReportDefinition(
            report.ReportKey);

        using var reportStream = typeof(SalesReportPdf)
            .Assembly
            .GetManifestResourceStream(
                definition.ResourceName);

        if (reportStream is null)
        {
            throw new InvalidOperationException(
                $"Embedded RDLC report '{definition.ResourceName}' was not found.");
        }

        using var localReport = new LocalReport();

        localReport.LoadReportDefinition(
            reportStream);

        var isStaffWiseSummary = string.Equals(
            report.ReportKey,
            "staff-wise-sales",
            StringComparison.OrdinalIgnoreCase);

        branding.AddTo(localReport);

        var dataTable = isStaffWiseSummary
            ? CreateStaffWiseSalesTable(
                report,
                definition.DataSourceName)
            : CreateSalesTable(
                report,
                definition.DataSourceName);

        localReport.DataSources.Add(
            new ReportDataSource(
                definition.DataSourceName,
                dataTable));

        var parameters = CreateParameters(
            report,
            definition,
            isArabic,
            culture,
            decimalDigits);
        var summaryTitle =
            (string.IsNullOrWhiteSpace(report.Title) ? definition.EnglishTitle : report.Title) +
            " / " + definition.ArabicTitle + " - Summary / ملخص";

        localReport.SetParameters(parameters);
        localReport.SetParameters(new ReportParameter("ReportTitle", summaryTitle));
        localReport.SetParameters(new ReportParameter("GeneratedByText", generatedByText));
        localReport.SetParameters(new ReportParameter("SelectedFiltersText", selectedFiltersText));

        // Invoice-wise Summary has eleven bilingual columns; render it on A4
        // landscape so dates, invoice numbers and monetary headers remain complete.
        var deviceInfo = CreatePdfDeviceInfo(
            report, landscape: report.ReportKey is
                "invoice-wise-sales" or "service-performance" or "staff-wise-sales");
        return localReport.Render("PDF", deviceInfo);
    }

    public static byte[] RenderDetails(
        SalesPrintReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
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

        var baseDefinition = GetReportDefinition(report.ReportKey);
        var isInvoiceWiseDetails = string.Equals(
            report.ReportKey,
            "invoice-wise-sales",
            StringComparison.OrdinalIgnoreCase);
        var isDailySalesDetails = string.Equals(
            report.ReportKey,
            "daily-sales",
            StringComparison.OrdinalIgnoreCase);

        var definition = new ReportDefinition(
            isInvoiceWiseDetails
                ? InvoiceWiseDetailsResource
                : isDailySalesDetails ? DailySalesDetailsResource : SalesDetailsResource,
            isInvoiceWiseDetails ? "InvoiceWiseDetailRows" :
                isDailySalesDetails ? "DailySalesDetailRows" : "SalesDetailRows",
            $"{baseDefinition.EnglishTitle} - Details",
            $"{baseDefinition.ArabicTitle} - تفاصيل");

        using var reportStream = typeof(SalesReportPdf)
            .Assembly
            .GetManifestResourceStream(definition.ResourceName);

        if (reportStream is null)
        {
            throw new InvalidOperationException(
                $"Embedded RDLC report '{definition.ResourceName}' was not found.");
        }

        using var localReport = new LocalReport();
        localReport.LoadReportDefinition(reportStream);
        branding.AddTo(localReport);

        var dataTable = isInvoiceWiseDetails
            ? CreateInvoiceWiseDetailTable(
                report,
                rows,
                definition.DataSourceName)
            : isDailySalesDetails
                ? CreateDailySalesDetailTable(rows, definition.DataSourceName)
                : CreateDetailTable(
                    report,
                    rows,
                    definition.DataSourceName);

        localReport.DataSources.Add(
            new ReportDataSource(
                definition.DataSourceName,
                dataTable));

        localReport.SetParameters(
            CreateRangeSalesParameters(
                report,
                definition,
                isArabic,
                culture,
                decimalDigits));

        localReport.SetParameters(new ReportParameter(
            "ReportTitle", definition.EnglishTitle + " / " + definition.ArabicTitle));
        localReport.SetParameters(new ReportParameter("GeneratedByText", generatedByText));
        localReport.SetParameters(new ReportParameter("SelectedFiltersText", selectedFiltersText));

        if (isInvoiceWiseDetails)
        {
            localReport.SetParameters(
            [
                new ReportParameter(
                    "ServiceHeading",
                    isArabic ? "الخدمة / الصنف" : "Item / Service"),
                new ReportParameter(
                    "CustomerHeading",
                    isArabic ? "العميل" : "Customer"),
                new ReportParameter(
                    "MobileHeading",
                    isArabic ? "الجوال" : "Mobile"),
                new ReportParameter(
                    "NetHeading",
                    isArabic ? "إجمالي السطر" : "Line Total"),
                new ReportParameter(
                    "RefundHeading",
                    isArabic ? "الضريبة" : "Tax")
            ]);
        }
        else
        {
            var headings = GetBilingualDetailHeadings(
                report.ReportKey,
                isArabic);

            localReport.SetParameters(
            [
                new ReportParameter("CustomerHeading", headings.Label),
                new ReportParameter("MobileHeading", headings.Detail),
                new ReportParameter("NetHeading", headings.Value),
                new ReportParameter("RefundHeading", headings.Secondary)
            ]);
        }

        return localReport.Render(
            "PDF",
            CreatePdfDeviceInfo(report, rows.Count, isInvoiceWiseDetails));
    }

    private static DataTable CreateDailySalesDetailTable(
        IReadOnlyCollection<TabularReportRowResult> rows,
        string tableName)
    {
        var table = new DataTable(tableName) { Locale = CultureInfo.InvariantCulture };
        table.Columns.Add("DateText", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("CustomerName", typeof(string));
        table.Columns.Add("CustomerMobile", typeof(string));
        table.Columns.Add("ServiceName", typeof(string));
        table.Columns.Add("EmployeeNames", typeof(string));
        table.Columns.Add("UnitPrice", typeof(decimal));
        table.Columns.Add("LineTotal", typeof(decimal));

        foreach (var row in rows)
        {
            // One invoice service line = one monetary row, irrespective of
            // how many employees are assigned to provide that service.
            var fields = row.Detail.Split(" | ", 5, StringSplitOptions.None);
            table.Rows.Add(
                fields.ElementAtOrDefault(0) ?? string.Empty,
                row.Label,
                fields.ElementAtOrDefault(1) ?? string.Empty,
                fields.ElementAtOrDefault(2) ?? string.Empty,
                fields.ElementAtOrDefault(3) ?? string.Empty,
                fields.ElementAtOrDefault(4) ?? string.Empty,
                row.SecondaryValue,
                row.Value);
        }

        return table;
    }

    private static DataTable CreateDetailTable(
        SalesPrintReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        string tableName)
    {
        var table = new DataTable(tableName)
        {
            Locale = CultureInfo.InvariantCulture
        };

        table.Columns.Add("DateText", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("PrimaryText", typeof(string));
        table.Columns.Add("SecondaryText", typeof(string));
        table.Columns.Add("MobileText", typeof(string));
        table.Columns.Add("Value", typeof(decimal));
        table.Columns.Add("SecondaryValue", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));

        foreach (var row in rows)
        {
            var parts = row.Detail
                .Split(" · ", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

            var dateText = string.Empty;
            var invoiceNumber = string.Empty;
            var primaryText = string.Empty;
            var secondaryText = string.Empty;

            switch (report.ReportKey)
            {
                case "daily-sales":
                    dateText = report.From.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
                    invoiceNumber = row.Label;
                    primaryText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    // Mobile and already-resolved employee names come from the
                    // existing report detail; do not change its query or contract.
                    secondaryText = string.Join(
                        Environment.NewLine,
                        parts.Skip(1).Select(part => part.StartsWith(
                                "Employee:", StringComparison.OrdinalIgnoreCase)
                            ? "Employee / الموظف:" + part["Employee:".Length..]
                            : part));
                    break;

                case "customer-wise-sales":
                    dateText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    invoiceNumber = RemovePrefix(
                        parts.ElementAtOrDefault(1),
                        "Invoice ");
                    primaryText = row.Label;
                    secondaryText = string.Join(
                        " · ",
                        parts.Skip(2));
                    break;

                case "branch-performance":
                    primaryText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    dateText = parts.ElementAtOrDefault(1) ?? string.Empty;
                    invoiceNumber = row.Label;
                    secondaryText = string.Join(
                        " · ",
                        parts.Skip(2));
                    break;

                case "service-performance":
                    dateText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    invoiceNumber = RemovePrefix(
                        parts.ElementAtOrDefault(1),
                        "Invoice ");
                    primaryText = row.Label;

                    var employee = parts.ElementAtOrDefault(2) ?? string.Empty;
                    var customer = parts.ElementAtOrDefault(3) ?? string.Empty;
                    var quantity = RemovePrefix(
                        parts.ElementAtOrDefault(4),
                        "Qty ");

                    var serviceContext = string.Join(
                        " · ",
                        new[] { employee, customer }
                            .Where(value =>
                                !string.IsNullOrWhiteSpace(value)));

                    secondaryText = string.IsNullOrWhiteSpace(quantity)
                        ? serviceContext
                        : $"{serviceContext} (Qty {quantity})";
                    break;

                case "staff-wise-sales":
                    dateText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    primaryText = row.Label;

                    var staffService = parts.ElementAtOrDefault(1) ?? string.Empty;
                    invoiceNumber = RemovePrefix(
                        parts.ElementAtOrDefault(2),
                        "Invoice ");
                    var staffCustomer = parts.ElementAtOrDefault(3) ?? string.Empty;
                    var staffQuantity = RemovePrefix(
                        parts.ElementAtOrDefault(4),
                        "Service Qty ");

                    var staffContext = string.IsNullOrWhiteSpace(staffCustomer)
                        ? staffService
                        : $"{staffService} · {staffCustomer}";

                    secondaryText = string.IsNullOrWhiteSpace(staffQuantity)
                        ? staffContext
                        : $"{staffContext} (Service Qty: {staffQuantity})";
                    break;

                default:
                    dateText = parts.ElementAtOrDefault(0) ?? string.Empty;
                    invoiceNumber = row.Label;
                    primaryText = parts.ElementAtOrDefault(1) ?? string.Empty;
                    secondaryText = parts.ElementAtOrDefault(2) ?? string.Empty;
                    break;
            }

            table.Rows.Add(
                FormatReportDateText(dateText),
                invoiceNumber,
                primaryText,
                secondaryText,
                string.Empty,
                row.Value,
                row.SecondaryValue,
                report.CurrencyCode);
        }

        return table;
    }

    private static DataTable CreateInvoiceWiseDetailTable(
        SalesPrintReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        string tableName)
    {
        var table = new DataTable(tableName)
        {
            Locale = CultureInfo.InvariantCulture
        };

        table.Columns.Add("DateText", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("PrimaryText", typeof(string));
        table.Columns.Add("SecondaryText", typeof(string));
        table.Columns.Add("MobileText", typeof(string));
        table.Columns.Add("EmployeeNames", typeof(string));
        table.Columns.Add("Value", typeof(decimal));
        table.Columns.Add("SecondaryValue", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));

        foreach (var row in rows)
        {
            // Invoice-wise details remain one row per invoice. The service
            // field lists the actual invoice items; customer and mobile are
            // independent invoice snapshots, not positional guesses.
            const string itemsMarker = " · Items: ";
            var itemsStart = row.Detail.IndexOf(itemsMarker, StringComparison.Ordinal);
            var customerHeader = itemsStart >= 0
                ? row.Detail[..itemsStart]
                : row.Detail;
            var rawItems = itemsStart >= 0
                ? row.Detail[(itemsStart + itemsMarker.Length)..]
                : string.Empty;
            // Each invoice line already carries its assigned employees.
            // Show invoice items and staff separately, preserving line order.
            var invoiceLineDescriptions = rawItems.Split(
                "; ", StringSplitOptions.TrimEntries |
                StringSplitOptions.RemoveEmptyEntries);
            var itemNames = new List<string>();
            var staffNames = new List<string>();
            foreach (var entry in invoiceLineDescriptions)
            {
                const string staffMarker = " · Employee: ";
                var staffStart = entry.IndexOf(staffMarker, StringComparison.Ordinal);
                var itemLabel = staffStart >= 0 ? entry[..staffStart] : entry;
                var assignedName = staffStart >= 0
                    ? entry[(staffStart + staffMarker.Length)..] : string.Empty;
                itemNames.Add(itemLabel);
                if (!string.IsNullOrWhiteSpace(assignedName) && assignedName != "—")
                    staffNames.Add(itemLabel + ": " + assignedName);
            }
            var invoiceItems = string.Join(Environment.NewLine, itemNames);
            var invoiceStaff = string.Join(Environment.NewLine, staffNames);
            var headerFields = customerHeader.Split(
                " · ", StringSplitOptions.None);
            var customerText = headerFields.ElementAtOrDefault(1) ?? string.Empty;
            var mobileText = headerFields.ElementAtOrDefault(2) ?? string.Empty;

            table.Rows.Add(
                FormatReportDateText(headerFields.ElementAtOrDefault(0)),
                row.Label,
                invoiceItems,
                customerText,
                mobileText,
                invoiceStaff,
                row.Value,
                row.SecondaryValue,
                report.CurrencyCode);
        }

        return table;
    }

    private static string RemovePrefix(
        string? value,
        string prefix)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.StartsWith(
            prefix,
            StringComparison.OrdinalIgnoreCase)
            ? value[prefix.Length..].Trim()
            : value.Trim();
    }

    private static (string Label, string Detail, string Value, string Secondary) GetBilingualDetailHeadings(
        string reportKey,
        bool isArabic)
    {
        var english = GetDetailHeadings(reportKey, false);
        var arabic = GetDetailHeadings(reportKey, true);

        string Both(string en, string ar) =>
            isArabic ? ar + "\n" + en : en + "\n" + ar;

        return (
            Both(english.Label, arabic.Label),
            Both(english.Detail, arabic.Detail),
            Both(english.Value, arabic.Value),
            Both(english.Secondary, arabic.Secondary));
    }

    private static (string Label, string Detail, string Value, string Secondary) GetDetailHeadings(
        string reportKey,
        bool isArabic)
    {
        if (isArabic)
        {
            return reportKey switch
            {
                "service-performance" => ("الخدمة / الكمية", "العميل / الموظف", "المبلغ", "الضريبة"),
                "staff-wise-sales" => ("الموظف", "الخدمة / العميل", "المبلغ", "الضريبة"),
                "branch-performance" => ("الفرع", "العميل / الموظف", "صافي المبيعات", "المرتجعات"),
                "daily-sales" => ("العميل", "الجوال / الموظف", "صافي المبيعات", "المرتجعات"),
                _ => ("العميل", "الجوال", "صافي المبيعات", "المرتجعات")
            };
        }

        return reportKey switch
        {
            "service-performance" => ("Service / Qty", "Customer", "Amount", "Tax"),
            "staff-wise-sales" => ("Staff", "Service / Customer", "Amount", "Tax"),
            "branch-performance" => ("Branch", "Customer / Employee", "Net Sales", "Refunds"),
            "daily-sales" => ("Customer", "Mobile / Employee", "Net Sales", "Refunds"),
            _ => ("Customer", "Mobile", "Net Sales", "Refunds")
        };
    }

    private static ReportDefinition GetReportDefinition(
        string reportKey)
    {
        return reportKey switch
        {
            "daily-sales" => new ReportDefinition(
                DailySalesResource,
                "DailySalesRows",
                "Daily Sales Report",
                "تقرير المبيعات اليومية"),

            "sales-summary" => new ReportDefinition(
                DateWiseSalesResource,
                "DateWiseSalesRows",
                "Date-wise Sales Report",
                "تقرير المبيعات حسب التاريخ"),

            "invoice-wise-sales" => new ReportDefinition(
                InvoiceWiseSalesResource,
                "InvoiceWiseSalesRows",
                "Invoice-wise Sales Report",
                "تقرير المبيعات حسب الفاتورة"),

            "branch-performance" => new ReportDefinition(
                BranchWiseSalesResource,
                "BranchWiseSalesRows",
                "Branch-wise Sales Report",
                "تقرير المبيعات حسب الفرع"),

            "service-performance" => new ReportDefinition(
                ServiceWiseSalesResource,
                "ServiceWiseSalesRows",
                "Service-wise Sales Report",
                "تقرير المبيعات حسب الخدمة"),

            "customer-wise-sales" => new ReportDefinition(
                CustomerWiseSalesResource,
                "CustomerWiseSalesRows",
                "Customer-wise Sales Report",
                "تقرير المبيعات حسب العميل"),

            "staff-wise-sales" => new ReportDefinition(
                StaffWiseSalesResource,
                "StaffWiseSalesRows",
                "Staff-wise Sales Report",
                "تقرير المبيعات حسب الموظف"),

            _ => throw new KeyNotFoundException(
                $"Print report '{reportKey}' was not found.")
        };
    }

    private static DataTable CreateStaffWiseSalesTable(
        SalesPrintReportResult report,
        string tableName)
    {
        var table = new DataTable(tableName)
        {
            Locale = CultureInfo.InvariantCulture
        };

        table.Columns.Add("StaffCode", typeof(string));
        table.Columns.Add("StaffName", typeof(string));
        table.Columns.Add("BranchText", typeof(string));
        table.Columns.Add("ServiceQuantity", typeof(decimal));
        table.Columns.Add("GrossSales", typeof(decimal));
        table.Columns.Add("Discounts", typeof(decimal));
        table.Columns.Add("Tax", typeof(decimal));
        table.Columns.Add("NetSales", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));

        foreach (var row in report.Rows)
        {
            table.Rows.Add(
                row.ItemCode,
                row.ItemName,
                BuildBranchValue(row.BranchCode, row.BranchName),
                row.Quantity,
                row.GrossSales,
                row.Discounts,
                row.Tax,
                row.NetSales,
                row.CurrencyCode);
        }

        return table;
    }


    private static DataTable CreateSalesTable(
        SalesPrintReportResult report,
        string tableName)
    {
        var table = new DataTable(tableName)
        {
            Locale = CultureInfo.InvariantCulture
        };

        table.Columns.Add("Date", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("BranchCode", typeof(string));
        table.Columns.Add("BranchName", typeof(string));
        table.Columns.Add("CustomerName", typeof(string));
        table.Columns.Add("CustomerMobile", typeof(string));
        table.Columns.Add("ItemCode", typeof(string));
        table.Columns.Add("ItemName", typeof(string));
        table.Columns.Add("BranchText", typeof(string));
        table.Columns.Add("Quantity", typeof(decimal));
        table.Columns.Add("InvoiceCount", typeof(int));
        table.Columns.Add("GrossSales", typeof(decimal));
        table.Columns.Add("Discounts", typeof(decimal));
        table.Columns.Add("Tax", typeof(decimal));
        table.Columns.Add("Refunds", typeof(decimal));
        table.Columns.Add("NetSales", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));
        table.Columns.Add("CashierName", typeof(string));
        table.Columns.Add("InvoiceAmount", typeof(decimal));
        table.Columns.Add("StaffName", typeof(string));

        foreach (var row in report.Rows)
        {
            table.Rows.Add(
                FormatReportDateText(row.Date),
                row.InvoiceNumber,
                row.BranchCode,
                row.BranchName,
                row.CustomerName,
                row.CustomerMobile,
                row.ItemCode,
                row.ItemName,
                BuildBranchValue(row.BranchCode, row.BranchName),
                row.Quantity,
                row.InvoiceCount,
                row.GrossSales,
                row.Discounts,
                row.Tax,
                row.Refunds,
                row.NetSales,
                row.CurrencyCode,
                row.CashierName,
                row.InvoiceAmount,
                row.StaffName);
        }

        return table;
    }

    //private static ReportParameter[] CreateParameters(
    //    SalesPrintReportResult report,
    //    ReportDefinition definition,
    //    bool isArabic,
    //    CultureInfo culture,
    //    int decimalDigits)
    //{
    //    return string.Equals(
    //        report.ReportKey,
    //        "daily-sales",
    //        StringComparison.OrdinalIgnoreCase)
    //        ? CreateDailySalesParameters(
    //            report,
    //            definition,
    //            isArabic,
    //            culture,
    //            decimalDigits)
    //        : CreateRangeSalesParameters(
    //            report,
    //            definition,
    //            isArabic,
    //            culture,
    //            decimalDigits);
    //}

    private static ReportParameter[] CreateParameters(
    SalesPrintReportResult report,
    ReportDefinition definition,
    bool isArabic,
    CultureInfo culture,
    int decimalDigits)
    {
        if (string.Equals(
            report.ReportKey,
            "daily-sales",
            StringComparison.OrdinalIgnoreCase))
        {
            return CreateDailySalesParameters(
                report,
                definition,
                isArabic,
                culture,
                decimalDigits);
        }

        return CreateRangeSalesParameters(
            report,
            definition,
            isArabic,
            culture,
            decimalDigits);
    }

    //private static ReportParameter[] CreateDailySalesParameters(
    //    SalesPrintReportResult report,
    //    ReportDefinition definition,
    //    bool isArabic,
    //    CultureInfo culture,
    //    int decimalDigits)
    //{
    //    var firstRow = report.Rows.FirstOrDefault();

    //    var branchValue = firstRow is null
    //        ? string.Empty
    //        : BuildBranchValue(
    //            firstRow.BranchCode,
    //            firstRow.BranchName);

    //    var dateValue = report.From.ToString(
    //        "dd/MM/yyyy",
    //        culture);

    //    return
    //    [
    //        new ReportParameter(
    //            "ReportTitle",
    //            isArabic
    //                ? definition.ArabicTitle
    //                : definition.EnglishTitle),

    //        new ReportParameter(
    //            "BranchLabel",
    //            isArabic ? "الفرع" : "Branch"),

    //        new ReportParameter(
    //            "BranchValue",
    //            branchValue),

    //        new ReportParameter(
    //            "DateLabel",
    //            isArabic ? "التاريخ" : "Date"),

    //        new ReportParameter(
    //            "DateValue",
    //            dateValue),

    //        new ReportParameter(
    //            "DateHeading",
    //            isArabic ? "التاريخ" : "Date"),

    //        new ReportParameter(
    //            "BranchHeading",
    //            isArabic ? "الفرع" : "Branch"),

    //        new ReportParameter(
    //            "InvoicesHeading",
    //            isArabic ? "الفواتير" : "Invoices"),

    //        new ReportParameter(
    //            "GrossHeading",
    //            isArabic ? "إجمالي المبيعات" : "Gross Sales"),

    //        new ReportParameter(
    //            "DiscountHeading",
    //            isArabic ? "الخصومات" : "Discounts"),

    //        new ReportParameter(
    //            "TaxHeading",
    //            isArabic ? "الضريبة" : "Tax"),

    //        new ReportParameter(
    //            "RefundHeading",
    //            isArabic ? "المرتجعات" : "Refunds"),

    //        new ReportParameter(
    //            "NetHeading",
    //            isArabic ? "صافي المبيعات" : "Net Sales"),

    //        new ReportParameter(
    //            "CurrencyHeading",
    //            isArabic ? "العملة" : "Currency"),

    //        new ReportParameter(
    //            "IsRtl",
    //            isArabic ? "True" : "False"),

    //        new ReportParameter(
    //            "Language",
    //            isArabic ? "ar" : "en"),

    //        new ReportParameter(
    //            "CurrencyDecimalDigits",
    //            decimalDigits.ToString(
    //                CultureInfo.InvariantCulture))
    //    ];
    //}

    private static ReportParameter[] CreateDailySalesParameters(
       SalesPrintReportResult report,
       ReportDefinition definition,
       bool isArabic,
       CultureInfo culture,
       int decimalDigits)
    {
        var firstRow = report.Rows.FirstOrDefault();

        var branchValue = !string.IsNullOrWhiteSpace(report.BranchDisplay)
            ? LocalizeBranchDisplay(report.BranchDisplay, isArabic)
            : firstRow is null
                ? string.Empty
                : BuildBranchValue(
                    firstRow.BranchCode,
                    firstRow.BranchName);

        var dateValue = report.From.ToString(
            "dd-MM-yyyy",
            culture);

        return
        [
            new ReportParameter(
                "ReportTitle",
                (string.IsNullOrWhiteSpace(report.Title)
                    ? definition.EnglishTitle
                    : report.Title) + " / " + definition.ArabicTitle),
            


            new ReportParameter(
                "BranchLabel",
                "Branch / الفرع"),

            new ReportParameter(
                "BranchValue",
                branchValue),

            new ReportParameter(
                "DateLabel",
                "Date / التاريخ"),

            new ReportParameter(
                "DateValue",
                dateValue),

            new ReportParameter(
                "DateHeading",
                isArabic ? "التاريخ" : "Date"),

            new ReportParameter(
                "BranchHeading",
                isArabic ? "الفرع" : "Branch"),

            new ReportParameter(
                "InvoicesHeading",
                isArabic ? "الفواتير" : "Invoices"),

            new ReportParameter(
                "GrossHeading",
                isArabic ? "إجمالي المبيعات" : "Gross Sales"),

            new ReportParameter(
                "DiscountHeading",
                isArabic ? "الخصومات" : "Discounts"),

            new ReportParameter(
                "TaxHeading",
                isArabic ? "الضريبة" : "Tax"),

            new ReportParameter(
                "RefundHeading",
                isArabic ? "المرتجعات" : "Refunds"),

            new ReportParameter(
                "NetHeading",
                isArabic ? "صافي المبيعات" : "Net Sales"),

            new ReportParameter(
                "CurrencyHeading",
                isArabic ? "العملة" : "Currency"),

            new ReportParameter(
                "IsRtl",
                isArabic ? "True" : "False"),

            new ReportParameter(
                "Language",
                isArabic ? "ar" : "en"),

            new ReportParameter(
                "CurrencyDecimalDigits",
                decimalDigits.ToString(
                    CultureInfo.InvariantCulture))
        ];
    }


    private static ReportParameter[] CreateRangeSalesParameters(
        SalesPrintReportResult report,
        ReportDefinition definition,
        bool isArabic,
        CultureInfo culture,
        int decimalDigits)
    {
        var firstRow = report.Rows.FirstOrDefault();
        var isStaffWise = string.Equals(
            report.ReportKey,
            "staff-wise-sales",
            StringComparison.OrdinalIgnoreCase);

        var branchValue = !string.IsNullOrWhiteSpace(report.BranchDisplay)
            ? LocalizeBranchDisplay(report.BranchDisplay, isArabic)
            : string.Equals(
                report.ReportKey,
                "branch-performance",
                StringComparison.OrdinalIgnoreCase)
                ? isArabic
                    ? "جميع الفروع المصرح بها"
                    : "All authorized branches"
                : firstRow is null
                    ? string.Empty
                    : BuildBranchValue(
                        firstRow.BranchCode,
                        firstRow.BranchName);

        var fromValue = report.From.ToString(
            "dd-MM-yyyy",
            culture);

        var toValue = report.To.ToString(
            "dd-MM-yyyy",
            culture);

        return
        [
            new ReportParameter(
                "ReportTitle",
                (string.IsNullOrWhiteSpace(report.Title)
                    ? definition.EnglishTitle
                    : report.Title) + " / " + definition.ArabicTitle),
            


            new ReportParameter(
                "BranchLabel",
                isArabic ? "الفرع" : "Branch"),

            new ReportParameter(
                "BranchValue",
                branchValue),

            new ReportParameter(
                "FromLabel",
                report.ReportKey == "sales-summary" ? "From / من" : "From / من تاريخ"),

            new ReportParameter(
                "FromValue",
                fromValue),

            new ReportParameter(
                "ToLabel",
                report.ReportKey == "sales-summary" ? "To / إلى" : "To / إلى تاريخ"),

            new ReportParameter(
                "ToValue",
                toValue),

            new ReportParameter(
                "DateHeading",
                isArabic ? "التاريخ" : "Date"),

            new ReportParameter(
                "InvoiceHeading",
                isArabic ? "رقم الفاتورة" : "Invoice No."),

            new ReportParameter(
                "BranchHeading",
                isArabic ? "الفرع" : "Branch"),

            new ReportParameter(
                "CustomerHeading",
                string.Equals(report.ReportKey, "invoice-wise-sales", StringComparison.OrdinalIgnoreCase)
                    ? (isArabic ? "العميل / الموظف" : "Customer / Staff")
                    : (isArabic ? "العميل" : "Customer")),

            new ReportParameter(
                "MobileHeading",
                isArabic ? "الجوال" : "Mobile"),

            new ReportParameter(
                "ServiceCodeHeading",
                isStaffWise
                    ? (isArabic ? "رمز الموظف" : "Staff Code")
                    : (isArabic ? "رمز الخدمة" : "Service Code")),

            new ReportParameter(
                "ServiceHeading",
                isStaffWise
                    ? (isArabic ? "الموظف" : "Staff Name")
                    : (isArabic ? "الخدمة" : "Service")),

            new ReportParameter(
                "QuantityHeading",
                isStaffWise
                    ? (isArabic ? "عدد الخدمات" : "Service Qty")
                    : (isArabic ? "الكمية" : "Quantity")),

            new ReportParameter(
                "InvoicesHeading",
                isArabic ? "الفواتير" : "Invoices"),

            new ReportParameter(
                "GrossHeading",
                isArabic ? "إجمالي المبيعات" : "Gross Sales"),

            new ReportParameter(
                "DiscountHeading",
                isArabic ? "الخصومات" : "Discounts"),

            new ReportParameter(
                "TaxHeading",
                isArabic ? "الضريبة" : "Tax"),

            new ReportParameter(
                "RefundHeading",
                isArabic ? "المرتجعات" : "Refunds"),

            new ReportParameter(
                "NetHeading",
                isArabic ? "صافي المبيعات" : "Net Sales"),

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
        ];
    }

    private static string LocalizeBranchDisplay(
        string branchDisplay,
        bool isArabic)
    {
        return isArabic &&
            string.Equals(
                branchDisplay,
                "All Branches",
                StringComparison.OrdinalIgnoreCase)
            ? "جميع الفروع"
            : branchDisplay;
    }

    private static string CreatePdfDeviceInfo(
        SalesPrintReportResult report,
        int? rowCountOverride = null,
        bool landscape = false)
    {
        _ = report;
        _ = rowCountOverride;

        return
            "<DeviceInfo>" +
            (landscape
                ? "<PageWidth>11.69in</PageWidth><PageHeight>8.27in</PageHeight>"
                : "<PageWidth>8.27in</PageWidth><PageHeight>11.69in</PageHeight>") +
            "<MarginTop>0.5cm</MarginTop>" +
            "<MarginBottom>0.5cm</MarginBottom>" +
            (landscape
                ? "<MarginLeft>1.24cm</MarginLeft><MarginRight>1.24cm</MarginRight>"
                : "<MarginLeft>1.09cm</MarginLeft><MarginRight>1.09cm</MarginRight>") +
            "</DeviceInfo>";
    }

    private static string FormatReportDateText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value ?? string.Empty;
        }

        var normalized = Regex.Replace(
            value,
            @"\b(?<year>\d{4})-(?<month>\d{2})-(?<day>\d{2})\b",
            "${day}-${month}-${year}",
            RegexOptions.CultureInvariant);
        return Regex.Replace(normalized, @"\b(?<day>\d{2})/(?<month>\d{2})/(?<year>\d{4})\b",
            "${day}-${month}-${year}", RegexOptions.CultureInvariant);
    }

    private static string BuildBranchValue(
        string? branchCode,
        string? branchName)
    {
        var code = branchCode?.Trim() ?? string.Empty;
        var name = branchName?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(code))
        {
            return name;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return code;
        }

        return $"{code} - {name}";
    }

    private sealed record ReportDefinition(
        string ResourceName,
        string DataSourceName,
        string EnglishTitle,
        string ArabicTitle);
}
