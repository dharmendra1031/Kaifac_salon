using System.Data;
using System.Globalization;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static class PosEmployeeWorkPdf
{
    public static byte[] Render(PosEmployeeWorkResult source,
        IReadOnlyCollection<PosEmployeeWorkDetail> details, bool showDetails,
        ReportBrandingData branding)
    {
        using var stream = typeof(PosEmployeeWorkPdf).Assembly.GetManifestResourceStream(
            "Salon.Api.Reports.PosEmployeeWork.rdlc")
            ?? throw new InvalidOperationException("The employee report resource is missing.");
        using var report = new LocalReport();
        report.LoadReportDefinition(stream);
        // ReportViewer paints a transparent fallback logo black in PDFs.
        var reportBranding = branding.HasLogo ? branding : ReportBrandingData.Create(
            branding.SalonName,
            Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4//8/AAX+Av4N70a4AAAAAElFTkSuQmCC"),
            "image/png");
        reportBranding.AddTo(report);

        using var rows = new DataTable("PosEmployeeWorkRows");
        foreach (var name in new[] { "EmployeeCode", "EmployeeName", "Detail", "Notes", "CurrencyCode" })
            rows.Columns.Add(name, typeof(string));
        rows.Columns.Add("ServiceCount", typeof(int));
        rows.Columns.Add("NetSales", typeof(decimal));
        rows.Columns.Add("SecondaryValue", typeof(decimal));
        rows.Columns.Add("InvoiceNo", typeof(string));
        rows.Columns.Add("ServiceName", typeof(string));
        rows.Columns.Add("Quantity", typeof(decimal));
        rows.Columns.Add("Discount", typeof(decimal));
        rows.Columns.Add("InvoiceDateTime", typeof(string));
        var digits = Math.Clamp(source.CurrencyDecimalDigits, 0, 6);

        if (showDetails)
        {
            foreach (var item in details)
                rows.Rows.Add("", item.Employee, "", "", source.CurrencyCode, 1,
                    item.NetAmount, item.GrossAmount, item.InvoiceNumber, item.Service,
                    item.Quantity, item.Discount,
                    item.InvoiceLocalDateTime?.ToString("dd-MM-yyyy\nhh:mm tt", CultureInfo.InvariantCulture)
                        ?? item.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));
        }
        else
        {
            foreach (var item in source.Summary)
                rows.Rows.Add(item.EmployeeId.ToString(CultureInfo.InvariantCulture),
                    item.Employee, "", "", source.CurrencyCode, item.NumberOfServices,
                    item.NetAmount, item.GrossAmount, "", item.Service, item.Quantity, item.Discount, "");
        }

        report.DataSources.Add(new ReportDataSource("PosEmployeeWorkRows", rows));
        var parameters = new Dictionary<string, string>
        {
            ["ReportTitle"] = showDetails ? "Employee work - Details" : "Employee work - Summary",
            ["BranchLabel"] = "Scope",
            ["BranchValue"] = source.CanViewBranch ? "Current branch" : "Sales created by you",
            ["FromLabel"] = "From",
            ["FromValue"] = source.From.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture),
            ["ToLabel"] = "To",
            ["ToValue"] = source.To.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) + " (inclusive)",
            ["KeyHeading"] = showDetails ? "Date & Time" : "Employee ID",
            ["LabelHeading"] = "Employee / Service By",
            ["BranchHeading"] = "Branch",
            ["DetailHeading"] = "Invoice / Service / Qty / Discount",
            ["CountHeading"] = "No. of Services",
            ["ServiceCodeHeading"] = "Service code",
            ["ServiceHeading"] = "Service",
            ["QuantityHeading"] = "Quantity",
            ["InvoicesHeading"] = "Invoices",
            ["GrossHeading"] = "Gross Amount",
            ["DiscountHeading"] = "Discount",
            ["TaxHeading"] = "Tax",
            ["SecondaryValueHeading"] = "Gross Amount",
            ["ValueHeading"] = "Net Amount",
            ["CurrencyHeading"] = "Currency",
            ["CurrencyCode"] = source.CurrencyCode,
            ["CurrencyDecimalDigits"] = digits.ToString(CultureInfo.InvariantCulture),
            ["IsRtl"] = "False",
            ["Language"] = "en",
            ["ShowDetails"] = showDetails ? "True" : "False"
        };
        report.SetParameters(parameters.Select(item => new ReportParameter(item.Key, item.Value)));
        return report.Render("PDF");
    }
}
