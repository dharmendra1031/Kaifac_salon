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
            "Salon.Api.Reports.EmployeeSales.rdlc")
            ?? throw new InvalidOperationException("The employee report resource is missing.");
        using var report = new LocalReport();
        report.LoadReportDefinition(stream);
        // ReportViewer paints a transparent fallback logo black in PDFs.
        var reportBranding = branding.HasLogo ? branding : ReportBrandingData.Create(
            branding.SalonName,
            Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGP4//8/AAX+Av4N70a4AAAAAElFTkSuQmCC"),
            "image/png");
        reportBranding.AddTo(report);

        using var rows = new DataTable("EmployeeSalesRows");
        foreach (var name in new[] { "EmployeeCode", "EmployeeName", "Detail", "Notes", "CurrencyCode" })
            rows.Columns.Add(name, typeof(string));
        rows.Columns.Add("ServiceCount", typeof(int));
        rows.Columns.Add("NetSales", typeof(decimal));
        rows.Columns.Add("SecondaryValue", typeof(decimal));
        var digits = Math.Clamp(source.CurrencyDecimalDigits, 0, 6);
        string Discount(decimal value) => $"Discount: {source.CurrencyCode} {value.ToString($"F{digits}", CultureInfo.InvariantCulture)}";

        if (showDetails)
        {
            foreach (var item in details)
                rows.Rows.Add(item.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    item.Employee, $"{item.InvoiceNumber} | {item.Service} | Qty: {item.Quantity:0.###} | {Discount(item.Discount)}",
                    "", source.CurrencyCode, 1, item.NetAmount, item.GrossAmount);
        }
        else
        {
            foreach (var item in source.Summary)
                rows.Rows.Add(item.EmployeeId.ToString(CultureInfo.InvariantCulture),
                    item.Employee, $"{item.Service} | Qty: {item.Quantity:0.###} | {Discount(item.Discount)}",
                    "", source.CurrencyCode, item.NumberOfServices, item.NetAmount, item.GrossAmount);
        }

        report.DataSources.Add(new ReportDataSource("EmployeeSalesRows", rows));
        var parameters = new Dictionary<string, string>
        {
            ["ReportTitle"] = showDetails ? "Employee work - Details" : "Employee work - Summary",
            ["BranchLabel"] = "Scope",
            ["BranchValue"] = source.CanViewBranch ? "Current branch" : "Sales created by you",
            ["FromLabel"] = "From",
            ["FromValue"] = source.From.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            ["ToLabel"] = "To",
            ["ToValue"] = source.To.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + " (inclusive)",
            ["KeyHeading"] = showDetails ? "Date" : "Employee ID",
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
            ["Language"] = "en"
        };
        report.SetParameters(parameters.Select(item => new ReportParameter(item.Key, item.Value)));
        return report.Render("PDF");
    }
}
