using Salon.Application.Features.Reports;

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
                [new DayClosingMoneyRow("Total Collection", 10m)]);
            var pdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null));
            ValidatePdf("Salon.Api.Reports.DayClosing.rdlc", true, pdf);
            var arabicPdf = DayClosingReportPdf.Render(report,
                ReportBrandingData.Create("Synthetic Salon", null, null), "ar");
            ValidatePdf("Salon.Api.Reports.DayClosing.rdlc [ar]", true, arabicPdf);
        }
        catch (Exception exception)
        {
            failures.Add("Day Closing renderer [sample-data]: " +
                exception.GetBaseException().Message);
        }
    }
}
