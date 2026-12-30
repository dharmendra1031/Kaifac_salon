using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static partial class RdlcRenderVerifier
{
    private static void VerifyPosEmployeeWorkRenderer(ICollection<string> failures)
    {
        try
        {
            var date = new DateOnly(2026, 11, 5);
            var summary = new PosEmployeeWorkRow(1, "ahmad", 2, "Haircut", 1,
                1m, 1.500m, 0m, 1.500m);
            var detail = new PosEmployeeWorkDetail(date, 1, 1, "INV-1-B1-P1-00000003",
                1, "ahmad", 2, "Haircut", 1m, 1.500m, 0m, 1.500m)
            {
                InvoiceLocalDateTime = new DateTime(2026, 11, 5, 14, 35, 0)
            };
            var report = new PosEmployeeWorkResult(date, date, "KWD", 3,
                true, true, 1, [], [], [summary], [detail]);
            var branding = ReportBrandingData.Create("Synthetic Salon", null, null);

            foreach (var showDetails in new[] { false, true })
            {
                var pdf = PosEmployeeWorkPdf.Render(report, [detail], showDetails, branding);
                ValidatePdf($"Salon.Api.Reports.PosEmployeeWork.rdlc [{(showDetails ? "details" : "summary")}]",
                    true, pdf);
            }
        }
        catch (Exception exception)
        {
            failures.Add("POS Employee Work renderer: " + exception.GetBaseException().Message);
        }
    }
}
