using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

// Dedicated Sales Details columns. Summary reports and unrelated modules use their existing RDLCs.
public static class SalesStructuredDetailPdf
{
    private static readonly HashSet<string> ReportKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "service-performance", "staff-wise-sales", "customer-wise-sales", "net-sales-vs-gross-sales"
    };

    public static bool Supports(string key) => ReportKeys.Contains(key);

    public static byte[] Render(
        TabularReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows,
        string title,
        ReportBrandingData branding,
        string? language,
        string printedBy,
        string filtersText)
    {
        var isArabic = string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase);
        var culture = CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW");
        var isInvoiceLevel = report.ReportKey is "customer-wise-sales" or "net-sales-vs-gross-sales";
        var resource = isInvoiceLevel
            ? "Salon.Api.Reports.SalesInvoiceDetails.rdlc"
            : "Salon.Api.Reports.SalesStructuredDetails.rdlc";
        using var stream = typeof(SalesStructuredDetailPdf).Assembly
            .GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Sales details RDLC was not embedded.");
        using var local = new LocalReport();
        local.LoadReportDefinition(stream);
        branding.AddTo(local);

        var table = new DataTable("SalesStructuredRows") { Locale = CultureInfo.InvariantCulture };
        table.Columns.Add("DateText", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("SecondaryText", typeof(string));
        table.Columns.Add("MobileText", typeof(string));
        table.Columns.Add("PrimaryText", typeof(string));
        table.Columns.Add("EmployeeNames", typeof(string));
        table.Columns.Add("QuantityText", typeof(string));
        table.Columns.Add("Value", typeof(decimal));
        table.Columns.Add("SecondaryValue", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));

        foreach (var row in rows)
        {
            var fields = row.Sales;
            // Never put a raw database key or mixed "Details" string into a named column.
            table.Rows.Add(
                fields?.Date ?? "",
                fields?.Invoice ?? "",
                fields?.Customer ?? "",
                fields?.Mobile ?? "",
                fields?.Item ?? "",
                fields?.Staff ?? "",
                fields?.Quantity ?? "",
                row.Value,
                row.SecondaryValue,
                report.CurrencyCode);
        }
        local.DataSources.Add(new ReportDataSource("SalesStructuredRows", table));

        string Both(string english, string arabic) =>
            isArabic ? arabic + Environment.NewLine + english : english + Environment.NewLine + arabic;
        var reportTitleArabic = report.ReportKey switch
        {
            "service-performance" => "تقرير المبيعات حسب الخدمة",
            "staff-wise-sales" => "تقرير المبيعات حسب الموظف",
            "customer-wise-sales" => "تقرير المبيعات حسب العميل",
            "net-sales-vs-gross-sales" => "تقرير مقارنة صافي وإجمالي المبيعات",
            _ => ""
        };
        var itemHeading = Both("Service / Item", "الخدمة / الصنف");
        var valueHeading = report.ReportKey switch
        {
            "net-sales-vs-gross-sales" => Both("Gross Sales", "إجمالي المبيعات"),
            "service-performance" => Both("Amount", "المبلغ"),
            _ => Both("Net Sales", "صافي المبيعات")
        };
        var secondaryHeading = report.ReportKey switch
        {
            "net-sales-vs-gross-sales" => Both("Net Sales", "صافي المبيعات"),
            "service-performance" => Both("Tax", "الضريبة"),
            "staff-wise-sales" => Both("Discount", "الخصم"),
            _ => Both("Refunds", "المرتجعات")
        };

        local.SetParameters(new[]
        {
            new ReportParameter("ReportTitle", title + " / " + reportTitleArabic + " - Details / تفاصيل"),
            new ReportParameter("BranchLabel", Both("Branch", "الفرع")),
            new ReportParameter("BranchValue", report.BranchDisplay ?? (report.BranchId == 0 ? Both("All Branches", "جميع الفروع") : report.BranchId.ToString(CultureInfo.InvariantCulture))),
            new ReportParameter("FromLabel", Both("From", "من تاريخ")),
            new ReportParameter("FromValue", report.From.ToString("dd/MM/yyyy", culture)),
            new ReportParameter("ToLabel", Both("To", "إلى تاريخ")),
            new ReportParameter("ToValue", report.To.ToString("dd/MM/yyyy", culture)),
            new ReportParameter("DateHeading", Both("Date", "التاريخ")),
            new ReportParameter("InvoiceHeading", Both("Invoice No.", "رقم الفاتورة")),
            new ReportParameter("BranchHeading", Both("Branch", "الفرع")),
            new ReportParameter("CustomerHeading", Both("Customer Name", "اسم العميل")),
            new ReportParameter("MobileHeading", Both("Customer Mobile", "جوال العميل")),
            new ReportParameter("ServiceCodeHeading", Both("Service Code", "رمز الخدمة")),
            new ReportParameter("ServiceHeading", itemHeading),
            new ReportParameter("StaffHeading", Both("Staff Name", "اسم الموظف")),
            new ReportParameter("QuantityHeading", Both("Qty", "الكمية")),
            new ReportParameter("InvoicesHeading", Both("Invoices", "الفواتير")),
            new ReportParameter("GrossHeading", Both("Gross Sales", "إجمالي المبيعات")),
            new ReportParameter("DiscountHeading", Both("Discount", "الخصم")),
            new ReportParameter("TaxHeading", Both("Tax", "الضريبة")),
            new ReportParameter("RefundHeading", secondaryHeading),
            new ReportParameter("NetHeading", valueHeading),
            new ReportParameter("CurrencyHeading", Both("Currency", "العملة")),
            new ReportParameter("CurrencyCode", report.CurrencyCode),
            new ReportParameter("CurrencyDecimalDigits", Math.Clamp(report.CurrencyDecimalDigits, 0, 6).ToString(CultureInfo.InvariantCulture)),
            new ReportParameter("IsRtl", isArabic ? "True" : "False"),
            new ReportParameter("Language", isArabic ? "ar" : "en"),
            new ReportParameter("GeneratedByText", printedBy),
            new ReportParameter("SelectedFiltersText", filtersText)
        });

        return local.Render("PDF",
            "<DeviceInfo>" +
            (isInvoiceLevel
                ? "<PageWidth>8.27in</PageWidth><PageHeight>11.69in</PageHeight>"
                : "<PageWidth>11.69in</PageWidth><PageHeight>8.27in</PageHeight>") +
            "<MarginTop>0.24in</MarginTop><MarginBottom>0.24in</MarginBottom>" +
            "<MarginLeft>0.39in</MarginLeft><MarginRight>0.39in</MarginRight></DeviceInfo>");
    }
}
