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
        "daily-sales", "sales-summary", "invoice-wise-sales", "branch-performance",
        "service-performance", "product-wise-sales", "staff-wise-sales", "customer-wise-sales",
        "discount-report", "cancelled-invoice-report", "refund-return-report",
        "void-invoice-report", "tax-vat-sales-report", "net-sales-vs-gross-sales"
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
        var isInvoiceLevel = report.ReportKey == "net-sales-vs-gross-sales";
        var isFinancial = report.ReportKey is "discount-report" or "refund-return-report"
            or "cancelled-invoice-report" or "void-invoice-report" or "tax-vat-sales-report";
        var showProductColumn =
            (report.ReportKey is "sales-summary" or "invoice-wise-sales"
                or "customer-wise-sales" or "branch-performance") &&
            rows.Any(row => !string.IsNullOrWhiteSpace(row.Sales?.Product));
        var resource = showProductColumn
                ? "Salon.Api.Reports.DateWiseSalesDetails.rdlc"
            : isInvoiceLevel
                ? "Salon.Api.Reports.SalesInvoiceDetails.rdlc"
                : isFinancial
                    ? "Salon.Api.Reports.SalesFinancialDetails.rdlc"
                    : "Salon.Api.Reports.SalesStructuredDetails.rdlc";
        using var stream = typeof(SalesStructuredDetailPdf).Assembly
            .GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException("Sales details RDLC was not embedded.");
        using var local = new LocalReport();
        local.LoadReportDefinition(stream);
        branding.AddTo(local);

        var table = new DataTable(
            isInvoiceLevel ? "SalesStructuredRows" : isFinancial ? "SalesFinancialRows" : "SalesStructuredRows")
        { Locale = CultureInfo.InvariantCulture };
        table.Columns.Add("DateText", typeof(string));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("SecondaryText", typeof(string));
        // SalesStructuredRows is shared by structured and invoice-level layouts.
        // Include BranchText in both so the table matches the RDLC/XSD contract.
        if (!isFinancial) table.Columns.Add("BranchText", typeof(string));
        table.Columns.Add("MobileText", typeof(string));
        table.Columns.Add("PrimaryText", typeof(string));
        // The XSD contract includes ProductText for every SalesStructuredRows
        // layout, even when the chosen RDLC does not display a product column.
        if (!isFinancial)
            table.Columns.Add("ProductText", typeof(string));
        table.Columns.Add("EmployeeNames", typeof(string));
        table.Columns.Add("QuantityText", typeof(string));
        if (isFinancial) table.Columns.Add("ReasonText", typeof(string));
        table.Columns.Add("Value", typeof(decimal));
        table.Columns.Add("SecondaryValue", typeof(decimal));
        table.Columns.Add("CurrencyCode", typeof(string));

        foreach (var row in rows)
        {
            var f = row.Sales ?? throw new InvalidOperationException(
                $"Structured fields are missing for {report.ReportKey}.");
            var mobile = report.ReportKey switch
            {
                "refund-return-report" or "tax-vat-sales-report" => f.Reference,
                "discount-report" => f.Category,
                _ => f.Mobile
            };
            // A missing saved customer phone must be unmistakable, never a
            // fabricated value or text from another report field.
            if (!isFinancial && string.IsNullOrWhiteSpace(mobile))
                mobile = "—";
            var item = report.ReportKey == "net-sales-vs-gross-sales" ? f.Branch : f.Item;
            var reason = report.ReportKey == "tax-vat-sales-report" ? f.Category : f.Reason;
            var values = new List<object> { f.Date, f.Invoice, f.Customer };
            if (!isFinancial)
            {
                // For a selected branch the report header identifies the exact
                // branch even when an older source row has no branch snapshot.
                // Never guess a branch when All Branches is selected.
                var branchText = string.IsNullOrWhiteSpace(f.Branch) && report.BranchId != 0
                    ? report.BranchDisplay ?? string.Empty
                    : f.Branch;
                values.Add(branchText);
            }
            values.AddRange(new object[] { mobile, item });
            if (!isFinancial) values.Add(f.Product);
            values.AddRange(new object[] { f.Staff, f.Quantity });
            if (isFinancial) values.Add(reason);
            values.Add(row.Value);
            values.Add(row.SecondaryValue);
            values.Add(report.CurrencyCode);
            table.Rows.Add(values.ToArray());
        }
        local.DataSources.Add(new ReportDataSource(table.TableName, table));

        string Both(string english, string arabic) =>
            isArabic ? arabic + Environment.NewLine + english : english + Environment.NewLine + arabic;
        // Dashboard Monthly Sales Details share invoice rows with date-wise sales,
        // but must keep their own management report title and Arabic translation.
        var reportTitleArabic = string.Equals(
            title, "Monthly Sales Summary", StringComparison.OrdinalIgnoreCase)
            ? "ملخص المبيعات الشهرية"
            : report.ReportKey switch
        {
            "daily-sales" => "تقرير المبيعات اليومية",
            "sales-summary" => "تقرير المبيعات حسب التاريخ",
            "invoice-wise-sales" => "تقرير المبيعات حسب الفاتورة",
            "branch-performance" => "تقرير المبيعات حسب الفرع",
            "service-performance" => "تقرير المبيعات حسب الخدمة",
            "product-wise-sales" => "تقرير المبيعات حسب المنتج",
            "staff-wise-sales" => "تقرير المبيعات حسب الموظف",
            "customer-wise-sales" => "تقرير المبيعات حسب العميل",
            "discount-report" => "تقرير الخصومات",
            "cancelled-invoice-report" => "تقرير الفواتير الملغاة",
            "refund-return-report" => "تقرير المرتجعات",
            "void-invoice-report" => "تقرير الفواتير المبطلة",
            "tax-vat-sales-report" => "تقرير ضريبة المبيعات",
            "net-sales-vs-gross-sales" => "تقرير مقارنة صافي وإجمالي المبيعات",
            _ => ""
        };
        var itemHeading = report.ReportKey switch
        {
            "branch-performance" or "customer-wise-sales" => Both("Service Name", "اسم الخدمة"),
            "daily-sales" or "service-performance" or "staff-wise-sales" => Both("Service Name", "اسم الخدمة"),
            "sales-summary" => Both("Service Name", "اسم الخدمة"),
            "net-sales-vs-gross-sales" => Both("Branch", "الفرع"),
            "discount-report" => Both("Discount Type", "نوع الخصم"),
            "invoice-wise-sales" when showProductColumn => Both("Service Name", "اسم الخدمة"),
            "invoice-wise-sales" or "cancelled-invoice-report" => Both("Invoice Items", "بنود الفاتورة"),
            "product-wise-sales" => Both("Product", "المنتج"),
            "refund-return-report" => Both("Returned Item", "الصنف المرتجع"),
            "void-invoice-report" => Both("Invoice Status", "حالة الفاتورة"),
            _ => Both("Service / Item", "الخدمة / الصنف")
        };
        var mobileHeading = report.ReportKey switch
        {
            "discount-report" => Both("Scope", "النطاق"),
            "refund-return-report" => Both("Return No.", "رقم المرتجع"),
            "tax-vat-sales-report" => Both("Tax Rate", "نسبة الضريبة"),
            _ => Both("Customer Mobile", "جوال العميل")
        };
        var quantityHeading = report.ReportKey switch
        {
            "invoice-wise-sales" or "branch-performance" or "customer-wise-sales" => Both("Total Qty", "إجمالي الكمية"),
            "daily-sales" or "service-performance" or "staff-wise-sales" => Both("Service Qty", "كمية الخدمة"),
            "sales-summary" => Both("Qty", "الكمية"),
            "refund-return-report" => Both("Returned Qty", "الكمية المرتجعة"),
            "discount-report" => Both("Discounts", "الخصومات"),
            "tax-vat-sales-report" => Both("Tax Lines", "بنود الضريبة"),
            "cancelled-invoice-report" or "void-invoice-report" => Both("Invoices", "الفواتير"),
            _ => Both("Qty", "الكمية")
        };
        var valueHeading = report.ReportKey switch
        {
            "net-sales-vs-gross-sales" => Both("Gross Sales", "إجمالي المبيعات"),
            "sales-summary" => Both("Gross Amount", "المبلغ الإجمالي"),
            "refund-return-report" => Both("Return Amount", "قيمة المرتجع"),
            "tax-vat-sales-report" => Both("Tax Amount", "قيمة الضريبة"),
            "discount-report" => Both("Discount Amount", "مبلغ الخصم"),
            "cancelled-invoice-report" or "void-invoice-report" => Both("Invoice Amount", "مبلغ الفاتورة"),
            _ => Both("Net Sales", "صافي المبيعات")
        };
        var secondaryHeading = report.ReportKey switch
        {
            "net-sales-vs-gross-sales" => Both("Net Sales", "صافي المبيعات"),
            "service-performance" or "refund-return-report" => Both("Tax", "الضريبة"),
            "staff-wise-sales" => Both("Discount", "الخصم"),
            "daily-sales" or "sales-summary" => Both("Unit Price", "سعر الوحدة"),
            "product-wise-sales" => Both("Cost", "التكلفة"),
            "tax-vat-sales-report" => Both("Taxable Amount", "المبلغ الخاضع للضريبة"),
            "discount-report" => Both("Requested Value", "القيمة المطلوبة"),
            _ => Both("Refunds", "المرتجعات")
        };

        local.SetParameters(new[]
        {
            new ReportParameter("ReportTitle", title + " / " + reportTitleArabic + " - Details / تفاصيل"),
            new ReportParameter("BranchLabel", Both("Branch", "الفرع")),
            new ReportParameter("BranchValue", report.BranchDisplay ?? (report.BranchId == 0 ? Both("All Branches", "جميع الفروع") : report.BranchId.ToString(CultureInfo.InvariantCulture))),
            new ReportParameter("FromLabel", Both("From", "من")),
            new ReportParameter("FromValue", report.From.ToString("dd/MM/yyyy", culture)),
            new ReportParameter("ToLabel", Both("To", "إلى")),
            new ReportParameter("ToValue", report.To.ToString("dd/MM/yyyy", culture)),
            new ReportParameter("DateHeading", Both("Date", "التاريخ")),
            new ReportParameter("InvoiceHeading", Both("Invoice No.", "رقم الفاتورة")),
            new ReportParameter("BranchHeading", Both("Branch", "الفرع")),
            new ReportParameter("CustomerHeading", Both("Customer Name", "اسم العميل")),
            new ReportParameter("MobileHeading", mobileHeading),
            new ReportParameter("ServiceCodeHeading", Both("Service Code", "رمز الخدمة")),
            new ReportParameter("ServiceHeading", itemHeading),
            new ReportParameter("QuantityHeading", quantityHeading),
            new ReportParameter("StaffHeading", Both("Staff Name", "اسم الموظف")),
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
            new ReportParameter("ShowSecondaryTotal",
                report.ReportKey is "daily-sales" or "sales-summary" or "discount-report" ? "False" : "True"),
            new ReportParameter("SelectedFiltersText", filtersText)
        });
        if (!isInvoiceLevel && !isFinancial)
        {
            local.SetParameters(new ReportParameter(
                "IsDailySalesDetail", report.ReportKey is "daily-sales" or "sales-summary" ? "True" : "False"));
            local.SetParameters(new ReportParameter(
                "ShowBranchColumn", report.BranchId == 0 ? "True" : "False"));
            local.SetParameters(new ReportParameter(
                "ShowQuantityTotal", report.ReportKey is
                    ("daily-sales" or "sales-summary" or "invoice-wise-sales"
                      or "branch-performance" or "customer-wise-sales"
                      or "service-performance" or "staff-wise-sales" or "product-wise-sales")
                        ? "True" : "False"));
        }
        if (isFinancial)
            local.SetParameters(new ReportParameter(
                "ReasonHeading", report.ReportKey == "tax-vat-sales-report"
                    ? Both("Tax Type", "نوع الضريبة") : Both("Reason", "السبب")));

        return local.Render("PDF",
            "<DeviceInfo>" +
            (isInvoiceLevel
                ? "<PageWidth>8.27in</PageWidth><PageHeight>11.69in</PageHeight>"
                : "<PageWidth>11.69in</PageWidth><PageHeight>8.27in</PageHeight>") +
            "<MarginTop>0.5cm</MarginTop><MarginBottom>0.5cm</MarginBottom>" +
            (isInvoiceLevel
                ? "<MarginLeft>1.09cm</MarginLeft><MarginRight>1.09cm</MarginRight>"
                : "<MarginLeft>1.24cm</MarginLeft><MarginRight>1.24cm</MarginRight>") +
            "</DeviceInfo>");
    }
}
