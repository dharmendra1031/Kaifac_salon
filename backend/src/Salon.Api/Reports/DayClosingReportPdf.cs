using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static class DayClosingReportPdf
{
    public static byte[] Render(DayClosingReportResult report, ReportBrandingData branding)
    {
        using var stream = typeof(DayClosingReportPdf).Assembly
            .GetManifestResourceStream("Salon.Api.Reports.DayClosing.rdlc")
            ?? throw new InvalidOperationException("Day Closing RDLC template is missing.");
        using var localReport = new LocalReport();
        localReport.LoadReportDefinition(stream);
        branding.AddTo(localReport);
        using var rows = CreateRows(report);
        localReport.DataSources.Add(new ReportDataSource("DayClosingRows", rows));

        var culture = CultureInfo.GetCultureInfo("en-KW");
        var openingCash = report.CashReconciliation.First(item => item.Label == "Opening Cash").Amount;
        localReport.SetParameters([
            new ReportParameter("DateText", report.Date.ToString("dd-MM-yyyy", culture)),
            new ReportParameter("BranchText", report.BranchName),
            new ReportParameter("CashierText", report.Cashier),
            new ReportParameter("OpeningCashText", Money(openingCash, report))
        ]);
        return localReport.Render("PDF");
    }

    private static DataTable CreateRows(DayClosingReportResult report)
    {
        var rows = new DataTable("DayClosingRows") { Locale = CultureInfo.InvariantCulture };
        foreach (var name in new[] { "RowKind", "C1", "C2", "C3", "C4", "C5", "C6", "C7" })
            rows.Columns.Add(name, typeof(string));

        void Add(string kind, string c1 = "", string c2 = "", string c3 = "",
            string c4 = "", string c5 = "", string c6 = "", string c7 = "") =>
            rows.Rows.Add(kind, c1, c2, c3, c4, c5, c6, c7);
        void MoneyRows(string title, IEnumerable<DayClosingMoneyRow> source, bool pendingCash = false)
        {
            Add("Section", title);
            Add("Header", "Particulars", c7: "Amount");
            foreach (var item in source)
            {
                var pending = pendingCash && !report.CashReconciliationComplete &&
                    item.Label is "Expected Cash" or "Actual Cash Counted" or "Difference";
                Add(item.Label is "Total Collection" or "Difference" ? "Total" : "Data",
                    item.Label, c7: pending ? "Pending register close" : Money(item.Amount, report));
            }
        }

        Add("Section", "1. Sales Summary");
        Add("Header", "Particulars", c4: "Qty", c7: "Amount");
        foreach (var item in report.SalesSummary)
            Add(item.Label is "Net Sales" or "Net Collection" ? "Total" : "Data",
                item.Label, c4: item.Quantity == 0 ? "" : Quantity(item.Quantity),
                c7: Money(item.Amount, report));
        MoneyRows("2. Payment Mode Summary", report.PaymentModes);
        MoneyRows("3. Cash Reconciliation", report.CashReconciliation, pendingCash: true);

        Add("Section", "4. Employee-wise Service Summary");
        Add("Header", "Employee / Service By", "Service Name", "No. of Services", "Qty",
            "Gross Amount", "Discount", "Net Amount");
        foreach (var item in report.EmployeeServiceSummary)
            Add("Data", item.Employee, item.ServiceName,
                item.NumberOfServices.ToString(CultureInfo.InvariantCulture),
                Quantity(item.Quantity), Money(item.GrossAmount, report),
                Money(item.Discount, report), Money(item.NetAmount, report));

        Add("Section", "5. Service Category Summary");
        Add("Header", "Category", c4: "Qty", c7: "Amount");
        foreach (var item in report.ServiceCategorySummary)
            Add("Data", item.Category, c4: Quantity(item.Quantity), c7: Money(item.Amount, report));
        Add("Total", "Total", c4: Quantity(report.ServiceCategorySummary.Sum(item => item.Quantity)),
            c7: Money(report.ServiceCategorySummary.Sum(item => item.Amount), report));

        Add("Section", "6. Invoice Summary");
        Add("Header", "Particulars", c7: "Count");
        var invoice = report.InvoiceSummary;
        Add("Data", "Total Invoices", c7: invoice.TotalInvoices.ToString());
        Add("Data", "Paid Invoices", c7: invoice.PaidInvoices.ToString());
        Add("Data", "Credit / Due Invoices", c7: invoice.CreditDueInvoices.ToString());
        Add("Data", "Cancelled Invoices", c7: invoice.CancelledInvoices.ToString());
        Add("Data", "Refund Invoices", c7: invoice.RefundInvoices.ToString());

        MoneyRows("7. Final Closing", report.FinalClosing);
        Add("Signature", "Prepared By: __________", "Checked By: __________",
            "Manager / Cashier Signature: __________");
        return rows;
    }

    private static string Money(decimal value, DayClosingReportResult report) =>
        value.ToString($"N{Math.Clamp(report.CurrencyDecimalDigits, 0, 6)}",
            CultureInfo.GetCultureInfo("en-KW")) + " " + report.CurrencyCode;

    private static string Quantity(decimal value) =>
        value.ToString("0.###", CultureInfo.InvariantCulture);
}
