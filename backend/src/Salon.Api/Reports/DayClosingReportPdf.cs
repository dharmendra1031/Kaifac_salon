using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static class DayClosingReportPdf
{
    public static byte[] Render(DayClosingReportResult report, ReportBrandingData branding,
        string? language = null)
    {
        var isArabic = string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase);
        using var stream = typeof(DayClosingReportPdf).Assembly
            .GetManifestResourceStream("Salon.Api.Reports.DayClosing.rdlc")
            ?? throw new InvalidOperationException("Day Closing RDLC template is missing.");
        using var localReport = new LocalReport();
        localReport.LoadReportDefinition(stream);
        branding.AddTo(localReport);
        using var rows = CreateRows(report, isArabic);
        localReport.DataSources.Add(new ReportDataSource("DayClosingRows", rows));

        var culture = CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW");
        var openingCash = report.CashReconciliation.First(item => item.Label == "Opening Cash").Amount;
        localReport.SetParameters([
            new ReportParameter("DateText", report.Date.ToString("dd-MM-yyyy", culture)),
            new ReportParameter("BranchText", report.BranchName),
            new ReportParameter("CashierText", Translate(report.Cashier, isArabic)),
            new ReportParameter("OpeningCashText", Money(openingCash, report, isArabic)),
            new ReportParameter("TitleText", Translate("Salon Day Closing Report", isArabic)),
            new ReportParameter("SubtitleText", Translate("Daily Sales, Collection & Cash Reconciliation", isArabic)),
            new ReportParameter("DateLabel", Translate("Date", isArabic)),
            new ReportParameter("BranchLabel", Translate("Branch", isArabic)),
            new ReportParameter("CashierLabel", Translate("Cashier", isArabic)),
            new ReportParameter("OpeningCashLabel", Translate("Opening Cash", isArabic)),
            new ReportParameter("ReportLanguage", isArabic ? "ar" : "en")
        ]);
        return localReport.Render("PDF");
    }

    private static DataTable CreateRows(DayClosingReportResult report, bool isArabic)
    {
        var rows = new DataTable("DayClosingRows") { Locale = CultureInfo.InvariantCulture };
        foreach (var name in new[] { "RowKind", "C1", "C2", "C3", "C4", "C5", "C6", "C7", "Layout", "SectionGroup" })
            rows.Columns.Add(name, typeof(string));

        // Report-only pagination marker. No business totals or data values change.
        var sectionGroup = 0;
        void Add(string kind, string c1 = "", string c2 = "", string c3 = "",
            string c4 = "", string c5 = "", string c6 = "", string c7 = "", string layout = "Two")
        {
            if (kind == "Section")
                sectionGroup++;

            rows.Rows.Add(kind, c1, c2, c3, c4, c5, c6, c7, layout,
                sectionGroup.ToString(CultureInfo.InvariantCulture));
        }
        void MoneyRows(string title, IEnumerable<DayClosingMoneyRow> source,
            string leftHeader = "Particulars", bool pendingCash = false)
        {
            Add("Section", Translate(title, isArabic));
            Add("Header", Translate(leftHeader, isArabic), c4: Translate("Amount", isArabic));
            foreach (var item in source)
            {
                var pending = pendingCash && !report.CashReconciliationComplete &&
                    item.Label is "Expected Cash" or "Actual Cash Counted" or "Difference";
                Add(item.Label is "Total Collection" or "Difference" ? "Total" : "Data",
                    Translate(item.Label, isArabic), c4: pending
                        ? Translate("Pending register close", isArabic)
                        : Money(item.Amount, report, isArabic));
            }
        }

        Add("Section", Translate("1. Sales Summary", isArabic));
        Add("Header", Translate("Particulars", isArabic),
            c2: Translate("Qty", isArabic), c5: Translate("Amount", isArabic), layout: "Three");
        foreach (var item in report.SalesSummary)
            Add(item.Label is "Net Sales" or "Net Collection" ? "Total" : "Data",
                Translate(item.Label, isArabic),
                c2: item.Quantity == 0 ? "" : Quantity(item.Quantity, isArabic),
                c5: Money(item.Amount, report, isArabic), layout: "Three");
        MoneyRows("2. Payment Mode Summary", report.PaymentModes, leftHeader: "Payment Mode");
        // Hide this display-only row without changing cash reconciliation calculations.
        MoneyRows("3. Cash Reconciliation",
            report.CashReconciliation.Where(row => row.Label != "Other Cash Received"),
            pendingCash: true);

        Add("Section", Translate("4. Employee-wise Service Summary", isArabic));
        Add("Header", Translate("Employee / Service By", isArabic),
            Translate("Service Name", isArabic), Translate("No. of Services", isArabic),
            Translate("Qty", isArabic), Translate("Gross Amount", isArabic),
            Translate("Discount", isArabic), Translate("Net Amount", isArabic), layout: "Seven");
        foreach (var item in report.EmployeeServiceSummary)
            Add("Data", item.Employee, item.ServiceName,
                item.NumberOfServices.ToString(CultureInfo.InvariantCulture),
                Quantity(item.Quantity, isArabic), Money(item.GrossAmount, report, isArabic),
                Money(item.Discount, report, isArabic), Money(item.NetAmount, report, isArabic), layout: "Seven");

        Add("Section", Translate("5. Service Category Summary", isArabic));
        Add("Header", Translate("Category", isArabic),
            c2: Translate("Qty", isArabic), c5: Translate("Amount", isArabic), layout: "Three");
        foreach (var item in report.ServiceCategorySummary)
            Add("Data", item.Category, c2: Quantity(item.Quantity, isArabic),
                c5: Money(item.Amount, report, isArabic), layout: "Three");
        Add("Total", Translate("Total", isArabic),
            c2: Quantity(report.ServiceCategorySummary.Sum(item => item.Quantity), isArabic),
            c5: Money(report.ServiceCategorySummary.Sum(item => item.Amount), report, isArabic), layout: "Three");

        Add("Section", Translate("6. Invoice Summary", isArabic));
        Add("Header", Translate("Particulars", isArabic), c4: Translate("Count", isArabic));
        var invoice = report.InvoiceSummary;
        Add("Data", Translate("Total Invoices", isArabic), c4: invoice.TotalInvoices.ToString());
        Add("Data", Translate("Paid Invoices", isArabic), c4: invoice.PaidInvoices.ToString());
        Add("Data", Translate("Cancelled Invoices", isArabic), c4: invoice.CancelledInvoices.ToString());
        Add("Data", Translate("Refund Invoices", isArabic), c4: invoice.RefundInvoices.ToString());

        MoneyRows("7. Final Closing", report.FinalClosing);
        // The RDLC renders the three bordered signature boxes as its static footer.
        return rows;
    }

    private static string Money(decimal value, DayClosingReportResult report, bool isArabic) =>
        value.ToString($"N{Math.Clamp(report.CurrencyDecimalDigits, 0, 6)}",
            CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW")) + " " + report.CurrencyCode;

    private static string Quantity(decimal value, bool isArabic) =>
        value.ToString("0.###", CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW"));

    private static string Translate(string text, bool isArabic)
    {
        if (!isArabic) return text;
        return text switch
        {
            "Salon Day Closing Report" => "تقرير إغلاق اليوم للصالون",
            "Daily Sales, Collection & Cash Reconciliation" => "المبيعات اليومية والتحصيل وتسوية النقد",
            "Date" => "التاريخ",
            "Branch" => "الفرع",
            "Cashier" => "أمين الصندوق",
            "All cashiers" => "جميع أمناء الصندوق",
            "Opening Cash" => "الرصيد النقدي الافتتاحي",
            "Particulars" => "البند",
            "Payment Mode" => "طريقة الدفع",
            "Amount" => "المبلغ",
            "Qty" => "الكمية",
            "Count" => "العدد",
            "1. Sales Summary" => "١. ملخص المبيعات",
            "2. Payment Mode Summary" => "٢. ملخص طرق الدفع",
            "3. Cash Reconciliation" => "٣. تسوية النقد",
            "4. Employee-wise Service Summary" => "٤. ملخص الخدمات حسب الموظف",
            "5. Service Category Summary" => "٥. ملخص فئات الخدمات",
            "6. Invoice Summary" => "٦. ملخص الفواتير",
            "7. Final Closing" => "٧. الإغلاق النهائي",
            "Service Sales" => "مبيعات الخدمات",
            "Product Sales" => "مبيعات المنتجات",
            "Gross Sales" => "إجمالي المبيعات",
            "Discount" => "الخصم",
            "Net Sales" => "صافي المبيعات",
            "Refund / Return" => "الاسترداد / المرتجعات",
            "Net Collection" => "صافي التحصيل",
            "Cash" => "نقداً",
            "Cash Sales" => "المبيعات النقدية",
            "Cash Refund" => "الاسترداد النقدي",
            "Other Cash Received" => "مبالغ نقدية أخرى مستلمة",
            "Expected Cash" => "النقد المتوقع",
            "Actual Cash Counted" => "النقد الفعلي المعدود",
            "Difference" => "الفرق",
            "Pending register close" => "بانتظار إغلاق الصندوق",
            "Employee / Service By" => "الموظف / مقدم الخدمة",
            "Service Name" => "اسم الخدمة",
            "No. of Services" => "عدد الخدمات",
            "Gross Amount" => "المبلغ الإجمالي",
            "Net Amount" => "صافي المبلغ",
            "Category" => "الفئة",
            "Total" => "الإجمالي",
            "Total Invoices" => "إجمالي الفواتير",
            "Paid Invoices" => "الفواتير المدفوعة",
            "Cancelled Invoices" => "الفواتير الملغاة",
            "Refund Invoices" => "فواتير الاسترداد",
            "Total Discount" => "إجمالي الخصم",
            "Refund" => "الاسترداد",
            "Total Collection" => "إجمالي التحصيل",
            "Unavailable methods" => "طرق دفع غير متاحة حالياً",
            "Prepared By" => "أعده",
            "Checked By" => "راجعه",
            "Manager / Cashier Signature" => "توقيع المدير / أمين الصندوق",
            _ => text
        };
    }
}
