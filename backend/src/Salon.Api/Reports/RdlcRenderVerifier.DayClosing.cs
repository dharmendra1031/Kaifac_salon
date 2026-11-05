using Salon.Application.Features.Reports;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Salon.Api.Reports;

public static partial class RdlcRenderVerifier
{
    public static void VerifyDayClosing()
    {
        var failures = new List<string>();
        VerifyDayClosingRenderer(failures);
        if (failures.Count > 0)
            throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
    }

    private static void VerifyDayClosingRenderer(ICollection<string> failures)
    {
        try
        {
            var report = new DayClosingReportResult(
                new DateOnly(2026, 10, 10), 1, "Synthetic Branch", null,
                "All cashiers", "KWD", 3, true,
                [],
                [new DayClosingSalesRow("Service Sales", 1, 10m)],
                [new DayClosingMoneyRow("Cash", 10m)],
                [new DayClosingMoneyRow("Opening Cash", 2m)],
                [new DayClosingEmployeeServiceRow("Synthetic Stylist", "Hair Cut", 1,
                    1m, 10m, 0m, 10m)],
                [new DayClosingCategoryRow("Hair", 1m, 10m)],
                new DayClosingInvoiceSummary(1, 1, 0, 0),
                [new DayClosingMoneyRow("Total Collection", 10m)],
                [new DayClosingInvoiceDetail("BR1-1", "Hair Cut", "قص الشعر", 1m, 1m, 9m, 10m, "Synthetic Stylist"),
                 new DayClosingInvoiceDetail("BR1-2", "Hair Trim", "قص الشعر", 1m, 0m, 5m, 5m, "Second Stylist")],
                [new DayClosingPaymentDetail("BR1-1", "Cash", "PAYMENT", 5m),
                 new DayClosingPaymentDetail("BR1-1", "WAMD", "PAYMENT", 4m),
                 new DayClosingPaymentDetail("BR1-2", "Cash", "REFUND", -1m),
                 new DayClosingPaymentDetail("BR1-OLD", "Cash", "PAYMENT", 2m)]);
            var pdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null));
            ValidatePdf("Salon.Api.Reports.DayClosing.rdlc", true, pdf);
            var arabicPdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null), "ar");
            ValidatePdf("Salon.Api.Reports.DayClosing.rdlc [ar]", true, arabicPdf);
            var thermalPdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null), format: "80mm");
            ValidatePdf("Salon.Api.Reports.DayClosing80mm.rdlc", true, thermalPdf);
            ValidateThermalPage(thermalPdf);
            var arabicThermalPdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null), "ar", "80mm");
            ValidatePdf("Salon.Api.Reports.DayClosing80mm.rdlc [ar]", true, arabicThermalPdf);
            ValidateThermalPage(arabicThermalPdf);
            foreach (var view in new[] { "summary", "details" })
            {
                foreach (var language in new[] { "en", "ar" })
                {
                    var posPdf = DayClosingReportPdf.Render(report,
                        ReportBrandingData.Create("Synthetic Salon", null, null),
                        language, "80mm", view);
                    ValidatePdf($"Salon.Api.Reports.DayClosingPos80mm.rdlc [{view}/{language}]", true, posPdf);
                    ValidateThermalPage(posPdf);
                }
            }
        }
        catch (Exception exception)
        {
            failures.Add("Day Closing renderer [sample-data]: " +
                exception.GetBaseException().Message);
        }
    }

    private static void ValidateThermalPage(byte[] pdf)
    {
        var content = Encoding.Latin1.GetString(pdf);
        if (Regex.Matches(content, @"/Type\s*/Page\b").Count != 1)
            throw new InvalidOperationException("The 80mm report must render on one page.");

        var mediaBox = Regex.Match(content,
            @"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)\s+([\d.]+)\s*\]");
        if (!mediaBox.Success ||
            !double.TryParse(mediaBox.Groups[1].Value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var width) ||
            !double.TryParse(mediaBox.Groups[2].Value, NumberStyles.Float,
                CultureInfo.InvariantCulture, out var height) ||
            width < 225 || width > 228 || height > 600)
            throw new InvalidOperationException("The 80mm report PDF has invalid page dimensions.");
    }
}

