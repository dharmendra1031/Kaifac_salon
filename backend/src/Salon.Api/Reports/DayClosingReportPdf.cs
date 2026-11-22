using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static class DayClosingReportPdf
{
    public static byte[] Render(DayClosingReportResult report, ReportBrandingData branding,
        string? language = null, string format = "a4", string view = "all")
    {
        if (format is not ("a4" or "80mm"))
            throw new ArgumentException("Choose A4 or 80mm format.", nameof(format));
        if (view is not ("all" or "summary" or "details"))
            throw new ArgumentException("Choose Summary or Details.", nameof(view));
        var isArabic = string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase);
        var posThermal = format == "80mm" && view != "all";
        var resourceName = posThermal ? "DayClosingPos80mm.rdlc" :
            format == "80mm" ? "DayClosing80mm.rdlc" : "DayClosing.rdlc";
        using var stream = typeof(DayClosingReportPdf).Assembly
            .GetManifestResourceStream($"Salon.Api.Reports.{resourceName}")
            ?? throw new InvalidOperationException("Day Closing RDLC template is missing.");
        using var localReport = new LocalReport();
        localReport.LoadReportDefinition(stream);
        branding.AddTo(localReport);
        using var rows = CreateRows(report, isArabic, view, posThermal);
        localReport.DataSources.Add(new ReportDataSource("DayClosingRows", rows));

        var culture = CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW");
        var openingCash = report.CashReconciliation.First(item => item.Label == "Opening Cash").Amount;
        localReport.SetParameters([
            new ReportParameter("DateText", report.Date.ToString("dd-MM-yyyy", culture)),
            new ReportParameter("BranchText", report.BranchName),
            new ReportParameter("CashierText", Translate(report.Cashier, isArabic)),
            new ReportParameter("OpeningCashText", Money(openingCash, report, isArabic)),
            new ReportParameter("TitleText", Translate(view switch {
                "summary" => "POS Day Closing Summary",
                "details" => "POS Day Closing Details",
                _ => "Salon Day Closing Report"
            }, isArabic)),
            new ReportParameter("SubtitleText", Translate("Daily Sales, Collection & Cash Reconciliation", isArabic)),
            new ReportParameter("DateLabel", Translate("Date", isArabic)),
            new ReportParameter("BranchLabel", Translate("Branch", isArabic)),
            new ReportParameter("CashierLabel", Translate("Cashier", isArabic)),
            new ReportParameter("OpeningCashLabel", Translate("Opening Cash", isArabic)),
            new ReportParameter("ReportLanguage", isArabic ? "ar" : "en")
        ]);
        if (format == "a4") return localReport.Render("PDF");

        byte[] RenderAtHeight(decimal height)
        {
            var deviceInfo = $"<DeviceInfo><PageHeight>{height.ToString(CultureInfo.InvariantCulture)}cm</PageHeight></DeviceInfo>";
            return localReport.Render("PDF", deviceInfo);
        }
        static int PageCount(byte[] pdf) =>
            Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page\b").Count;

        var pageHeight = 8m + rows.Rows.Count * 0.8m;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var pageCount = PageCount(RenderAtHeight(pageHeight));
            if (pageCount == 1)
            {
                var lower = 5m;
                var upper = pageHeight;
                for (var step = 0; step < 7; step++)
                {
                    var middle = (lower + upper) / 2m;
                    if (PageCount(RenderAtHeight(middle)) == 1) upper = middle;
                    else lower = middle;
                }
                return RenderAtHeight(upper + 0.3m);
            }
            if (pageCount < 1) throw new InvalidOperationException("The 80mm report page count could not be verified.");
            pageHeight += 4m * pageCount;
        }
        throw new InvalidOperationException("The 80mm report could not fit on one page.");
    }

    private static DataTable CreateRows(DayClosingReportResult report, bool isArabic,
        string view, bool posThermal)
    {
        var rows = new DataTable("DayClosingRows") { Locale = CultureInfo.InvariantCulture };
        foreach (var name in new[] { "RowKind", "C1", "C2", "C3", "C4", "C5", "C6", "C7", "Layout" })
            rows.Columns.Add(name, typeof(string));

        void Add(string kind, string c1 = "", string c2 = "", string c3 = "",
            string c4 = "", string c5 = "", string c6 = "", string c7 = "", string layout = "Two") =>
            rows.Rows.Add(kind, c1, c2, c3, c4, c5, c6, c7, layout);
        void MoneyRows(string title, IEnumerable<DayClosingMoneyRow> source,
            string leftHeader = "Particulars", bool pendingCash = false, bool registerCash = false)
        {
            Add("Section", Translate(title, isArabic));
            Add("Header", Translate(leftHeader, isArabic), c4: Translate("Amount", isArabic));
            foreach (var item in source)
            {
                var pending = pendingCash && !report.CashReconciliationComplete &&
                    item.Label is "Expected Cash" or "Actual Cash Counted" or "Difference";
                Add(item.Label is "Total Collection" or "Difference" ? "Total" : "Data",
                    Translate(registerCash && item.Label == "Cash Sales" ? "Register Cash Sales" : item.Label,
                        isArabic), c4: pending
                        ? Translate(report.Sessions.Count == 0 ? "No register" : "Pending", isArabic)
                        : Money(item.Amount, report, isArabic));
            }
        }

        if (view == "details")
        {
            if (posThermal)
            {
                Add("Section", $"{Translate("Invoice / Item Details", isArabic)} ({report.CurrencyCode})");
                var invoices = (report.InvoiceDetails ?? [])
                    .GroupBy(item => item.InvoiceNumber).ToArray();
                var paymentsByInvoice = (report.PaymentDetails ?? [])
                    .GroupBy(item => item.InvoiceNumber)
                    .ToDictionary(group => group.Key, group => group.ToArray());
                var printedInvoices = new HashSet<string>(StringComparer.Ordinal);

                void AddInvoicePayments(string invoiceNumber)
                {
                    if (!paymentsByInvoice.TryGetValue(invoiceNumber, out var invoicePayments))
                        return;
                    Add("Header", Translate("Payment Received", isArabic));
                    Add("Header", Translate("Payment Mode", isArabic),
                        c4: Translate("Amount", isArabic));
                    foreach (var payment in invoicePayments)
                        Add("Data", payment.Direction == "REFUND"
                            ? $"{Translate("Refund", isArabic)} - {payment.Method}"
                            : payment.Method, c4: Money(payment.Amount, report, isArabic));
                    Add("Total", Translate("Total Received", isArabic),
                        c4: Money(invoicePayments.Sum(item => item.Amount), report, isArabic));
                }

                foreach (var invoiceGroup in invoices)
                {
                    printedInvoices.Add(invoiceGroup.Key);
                    Add("Header", Translate("Invoice", isArabic), c4: invoiceGroup.Key);
                    foreach (var item in invoiceGroup)
                    {
                        Add("Data", Translate("Service / Item", isArabic),
                            c4: isArabic ? item.ItemArabic : item.ItemEnglish);
                        Add("Data", Translate("Employee", isArabic), c4: Translate(item.EmployeeName, isArabic));
                        Add("Header", Translate("Qty", isArabic), Translate("Gross", isArabic),
                            Translate("Disc", isArabic), Translate("Net", isArabic), layout: "Four");
                        Add("Data", Quantity(item.Quantity, isArabic),
                            AmountOnly(item.GrossAmount, report, isArabic),
                            AmountOnly(item.Discount, report, isArabic),
                            AmountOnly(item.NetAmount, report, isArabic), layout: "Four");
                    }
                    AddInvoicePayments(invoiceGroup.Key);
                }
                foreach (var invoiceNumber in paymentsByInvoice.Keys)
                {
                    if (!printedInvoices.Add(invoiceNumber)) continue;
                    Add("Header", Translate("Invoice", isArabic), c4: invoiceNumber);
                    Add("Data", Translate("Previous invoice collection", isArabic));
                    AddInvoicePayments(invoiceNumber);
                }
                if (invoices.Length == 0 && paymentsByInvoice.Count == 0)
                    Add("Data", Translate("Data not found", isArabic));
                Add("Total", Translate("Total Item Qty", isArabic),
                    c4: Quantity((report.InvoiceDetails ?? []).Sum(item => item.Quantity), isArabic));
                Add("Total", Translate("Total Collection", isArabic),
                    c4: Money((report.PaymentDetails ?? []).Sum(item => item.Amount), report, isArabic));
                return rows;
            }
            Add("Section", Translate("Invoice / Item Details", isArabic));
            Add("Header", Translate("Invoice / Item", isArabic),
                c4: Translate("Net Amount", isArabic));
            foreach (var item in report.InvoiceDetails ?? [])
                Add("Data", $"{item.InvoiceNumber}\n{(isArabic ? item.ItemArabic : item.ItemEnglish)}" +
                    $" x{Quantity(item.Quantity, isArabic)}\n{Translate("Discount", isArabic)}: {Money(item.Discount, report, isArabic)}",
                    c4: Money(item.NetAmount, report, isArabic));
            if (report.InvoiceDetails is not { Count: > 0 }) Add("Data", Translate("Data not found", isArabic));

            Add("Section", Translate("Payment Details", isArabic));
            Add("Header", Translate("Invoice / Payment Mode", isArabic),
                c4: Translate("Amount", isArabic));
            foreach (var item in report.PaymentDetails ?? [])
                Add("Data", $"{item.InvoiceNumber}\n{item.Method}" +
                    (item.Direction == "REFUND" ? $" ({Translate("Refund", isArabic)})" : ""),
                    c4: Money(item.Amount, report, isArabic));
            if (report.PaymentDetails is not { Count: > 0 }) Add("Data", Translate("Data not found", isArabic));
            Add("Total", Translate("Total Collection", isArabic),
                c4: Money((report.PaymentDetails ?? []).Sum(item => item.Amount), report, isArabic));
            return rows;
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
        MoneyRows(posThermal ? "3. Register Cash Reconciliation" : "3. Cash Reconciliation",
            report.CashReconciliation.Where(row => row.Label != "Other Cash Received"),
            pendingCash: true, registerCash: posThermal);

        Add("Section", Translate("4. Employee-wise Service Summary", isArabic)
            + (posThermal ? $" ({report.CurrencyCode})" : ""));
        if (posThermal)
        {
            // POS receipt: one row per employee, never one block per employee/service.
            // The API report retains its service-level detail for other screens and exports.
            Add("Header", Translate("Employee", isArabic), Translate("Qty", isArabic),
                Translate("Gross", isArabic), Translate("Disc", isArabic),
                Translate("Net", isArabic), layout: "Five");
            foreach (var group in report.EmployeeServiceSummary
                         .GroupBy(item => item.Employee, StringComparer.OrdinalIgnoreCase)
                         .OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
            {
                Add("Data", group.Key,
                    Quantity(group.Sum(item => item.Quantity), isArabic),
                    AmountOnly(group.Sum(item => item.GrossAmount), report, isArabic),
                    AmountOnly(group.Sum(item => item.Discount), report, isArabic),
                    AmountOnly(group.Sum(item => item.NetAmount), report, isArabic),
                    layout: "Five");
            }
        }
        else
        {
            Add("Header", Translate("Employee / Service By", isArabic),
                Translate("Service Name", isArabic), Translate("No. of Services", isArabic),
                Translate("Qty", isArabic), Translate("Gross Amount", isArabic),
                Translate("Discount", isArabic), Translate("Net Amount", isArabic), layout: "Seven");
            foreach (var item in report.EmployeeServiceSummary)
                Add("Data", item.Employee, item.ServiceName,
                    item.NumberOfServices.ToString(CultureInfo.InvariantCulture),
                    Quantity(item.Quantity, isArabic), Money(item.GrossAmount, report, isArabic),
                    Money(item.Discount, report, isArabic), Money(item.NetAmount, report, isArabic), layout: "Seven");
        }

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

    private static string AmountOnly(decimal value, DayClosingReportResult report, bool isArabic) =>
        value.ToString($"N{Math.Clamp(report.CurrencyDecimalDigits, 0, 6)}",
            CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW"));

    private static string Quantity(decimal value, bool isArabic) =>
        value.ToString("0.###", CultureInfo.GetCultureInfo(isArabic ? "ar-KW" : "en-KW"));

    private static string Translate(string text, bool isArabic)
    {
        if (!isArabic) return text;
        return text switch
        {
            "Salon Day Closing Report" => "تقرير إغلاق اليوم للصالون",
            "POS Day Closing Summary" => "ملخص إغلاق اليوم لنقطة البيع",
            "POS Day Closing Details" => "تفاصيل إغلاق اليوم لنقطة البيع",
            "Daily Sales, Collection & Cash Reconciliation" => "المبيعات اليومية والتحصيل وتسوية النقد",
            "Date" => "التاريخ",
            "Branch" => "الفرع",
            "Cashier" => "أمين الصندوق",
            "All cashiers" => "جميع أمناء الصندوق",
            "Opening Cash" => "الرصيد النقدي الافتتاحي",
            "Particulars" => "البند",
            "Payment Mode" => "طريقة الدفع",
            "Invoice" => "الفاتورة",
            "Type" => "النوع",
            "Payment" => "الدفع",
            "Payment Received" => "المدفوعات المستلمة",
            "Total Received" => "إجمالي المبالغ المستلمة",
            "Previous invoice collection" => "تحصيل فاتورة سابقة",
            "Gross" => "الإجمالي",
            "Disc" => "خصم",
            "Net" => "الصافي",
            "Invoice / Item Details" => "تفاصيل الفواتير والأصناف",
            "Invoice / Item" => "الفاتورة / الصنف",
            "Payment Details" => "تفاصيل المدفوعات",
            "Invoice / Payment Mode" => "الفاتورة / طريقة الدفع",
            "Data not found" => "لا توجد بيانات",
            "Amount" => "المبلغ",
            "Qty" => "الكمية",
            "Count" => "العدد",
            "1. Sales Summary" => "١. ملخص المبيعات",
            "2. Payment Mode Summary" => "٢. ملخص طرق الدفع",
            "3. Cash Reconciliation" => "٣. تسوية النقد",
            "3. Register Cash Reconciliation" => "٣. تسوية النقد في الصندوق",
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
            "Register Cash Sales" => "المبيعات النقدية المسجلة بالصندوق",
            "Cash Refund" => "الاسترداد النقدي",
            "Other Cash Received" => "مبالغ نقدية أخرى مستلمة",
            "Expected Cash" => "النقد المتوقع",
            "Actual Cash Counted" => "النقد الفعلي المعدود",
            "Difference" => "الفرق",
            "Pending register close" => "بانتظار إغلاق الصندوق",
            "Pending" => "معلق",
            "No register" => "لا توجد جلسة",
            "Employee / Service By" => "الموظف / مقدم الخدمة",
            "Employee" => "الموظف",
            "Not assigned" => "غير محدد",
            "Total Item Qty" => "إجمالي كمية الأصناف",
            "Service Name" => "اسم الخدمة",
            "Service / Item" => "الخدمة / الصنف",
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

