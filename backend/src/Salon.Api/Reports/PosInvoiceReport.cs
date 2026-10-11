using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Pos;

namespace Salon.Api.Reports;

public static class PosInvoiceReport
{
    public static byte[] Render(
        PosInvoiceResult source,
        ReportBrandingData branding,
        string reportName = "PosInvoice.rdlc")
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(branding);
        if (reportName is not ("PosInvoice.rdlc" or "PosReceipt.rdlc"))
            throw new ArgumentException("Choose PosInvoice.rdlc or PosReceipt.rdlc.", nameof(reportName));
        var invoice = source.Invoice;
        var totals = source.Totals;
        var digits = Math.Clamp(totals.CurrencyDecimalDigits, 0, 6);
        string Number(decimal value) => value.ToString($"N{digits}", CultureInfo.InvariantCulture);
        string Money(decimal value) => $"{totals.CurrencyCode} {Number(value)}";

        using var lines = new DataTable("Lines");
        foreach (var name in new[] { "Number", "Description", "Quantity", "Price", "Total" })
            lines.Columns.Add(name, typeof(string));
        var index = 0;
        foreach (var line in source.Lines.OrderBy(item => item.DisplayOrder))
        {
            var description = line.NameEnglish;
            if (!string.IsNullOrWhiteSpace(line.NameArabic)) description += "\n" + line.NameArabic;
            if (line.DiscountAmount != 0 || line.TaxAmount != 0)
                description += $"\nDiscount / الخصم: {Number(line.DiscountAmount)} | Tax / الضريبة: {Number(line.TaxAmount)}";
            if (line.ReturnedQuantity > 0)
                description += "\nReturned qty / الكمية المرتجعة: " + line.ReturnedQuantity.ToString("0.###", CultureInfo.InvariantCulture);
            lines.Rows.Add((++index).ToString(CultureInfo.InvariantCulture), description,
                line.Quantity.ToString("0.###", CultureInfo.InvariantCulture), Number(line.UnitPrice), Number(line.TotalAmount));
        }
        var contact = string.Join("\n", new[] {
            invoice.BranchName,
            string.Join(", ", new[] { invoice.BranchAddressLine1, invoice.BranchAddressLine2,
                invoice.BranchLocality, invoice.BranchAdministrativeArea, invoice.BranchPostalCode }
                .Where(value => !string.IsNullOrWhiteSpace(value))),
            invoice.BranchPhone, invoice.BranchEmail
        }.Where(value => !string.IsNullOrWhiteSpace(value)));
        var details = $"Invoice No. / \u0631\u0642\u0645 \u0627\u0644\u0641\u0627\u062a\u0648\u0631\u0629: {invoice.InvoiceNumber}\n" +
            $"Date / \u0627\u0644\u062a\u0627\u0631\u064a\u062e: {invoice.LocalBusinessDate:dd/MM/yyyy}\n" +
            $"Customer / \u0627\u0644\u0639\u0645\u064a\u0644: {invoice.CustomerDisplayName}\n" +
            $"Cashier / أمين الصندوق: {invoice.CashierName}\nStatus / الحالة: {invoice.Status} / {invoice.SettlementStatus}";
        var totalText = $"Subtotal / \u0627\u0644\u0645\u062c\u0645\u0648\u0639 \u0627\u0644\u0641\u0631\u0639\u064a: {Money(totals.GrossAmount)}\n" +
            $"Discount / \u0627\u0644\u062e\u0635\u0645: {Money(totals.DiscountAmount)}\n" +
            $"Taxable amount / المبلغ الخاضع للضريبة: {Money(totals.TaxableAmount)}\n" +
            $"Tax / \u0627\u0644\u0636\u0631\u064a\u0628\u0629: {Money(totals.TaxAmount)}\n" +
            $"Rounding / التقريب: {Money(totals.RoundingAmount)}";
        var payments = "Payments / \u0627\u0644\u0645\u062f\u0641\u0648\u0639\u0627\u062a\n" + string.Join("\n", source.Payments.Select(payment =>
            $"{payment.MethodName}: {Money(payment.Amount)} (Status / الحالة: {payment.Status})" +
            (payment.CashTenderedAmount is decimal cash ? $" | Cash tendered / النقد المستلم: {Money(cash)}" : "") +
            (payment.CashChangeReturnedAmount is decimal change ? $" | Change / الباقي: {Money(change)}" : "") +
            (payment.RefundedAmount > 0 ? $" | Refunded / المبلغ المسترد: {Money(payment.RefundedAmount)}" : "")));
        using var definition = typeof(PosInvoiceReport).Assembly.GetManifestResourceStream($"Salon.Api.Reports.{reportName}")
            ?? throw new InvalidOperationException("The POS invoice report resource is missing.");
        using var report = new LocalReport();
        report.LoadReportDefinition(definition);
        branding.AddTo(report);
        report.DataSources.Add(new ReportDataSource("Lines", lines));
        var cashChange = source.Payments.Sum(
    payment => payment.CashChangeReturnedAmount ?? 0m);
        report.SetParameters(new[] {
            new ReportParameter("Contact", contact), new ReportParameter("Details", details),
            new ReportParameter("Totals", totalText), new ReportParameter("Payments", payments),
            new ReportParameter("Currency", totals.CurrencyCode),
            new ReportParameter("GrandTotal", "GRAND TOTAL / \u0627\u0644\u0625\u062c\u0645\u0627\u0644\u064a: " + Money(totals.GrandTotalAmount)),
            new ReportParameter("Refunded", "Change / الباقي: " + Money(cashChange)),
            new ReportParameter("InvoiceNumber", invoice.InvoiceNumber)
        });
        if (reportName == "PosReceipt.rdlc")
        {
            var pageHeightCm = 23.5m + Math.Max(0, source.Lines.Count - 1) * 1.1m;
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var deviceInfo = $"<DeviceInfo><PageHeight>{pageHeightCm.ToString(CultureInfo.InvariantCulture)}cm</PageHeight></DeviceInfo>";
                var pdf = report.Render("PDF", deviceInfo);
                var pageCount = Regex.Matches(Encoding.Latin1.GetString(pdf), @"/Type\s*/Page\b").Count;
                if (pageCount == 1) return pdf;
                if (pageCount < 1) throw new InvalidOperationException("The POS receipt page count could not be verified.");
                pageHeightCm += 2m * pageCount;
            }

            throw new InvalidOperationException("The POS receipt could not fit on one page.");
        }

        return report.Render("PDF");
    }
}
