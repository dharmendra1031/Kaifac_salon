using Salon.Application.Features.Reports;
using Salon.Api.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ReportDetailCatalogTests
{
    [Fact]
    public void AllEmbeddedRdlcReportsPassDatasetLayoutAndMergedTotalContracts()
    {
        // Guard all sales, stock, appointment, purchase, audit and POS PDFs.
        // Broken ColSpan cells must fail in CI, before the API starts.
        ReportContractValidator.ValidateEmbeddedContracts();
    }

    [Fact]
    public void ReadyTabularReportsRenderPdfWithSampleData_AllRdlcPageWidthsStayPrintable()
    {
        // Every embedded report (Sales, POS, appointments, stock, finance, etc.)
        // must remain inside its defined printable A4/receipt width.
        var assembly = typeof(SalesReportPdf).Assembly;
        var names = assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".rdlc", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.True(names.Length >= 80, "Expected the complete salon report catalogue.");

        System.Xml.Linq.XNamespace ns =
            "http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition";

        static decimal Cm(string raw)
        {
            var value = raw.Trim();
            var factor = value.EndsWith("in", StringComparison.OrdinalIgnoreCase)
                ? 2.54m : 1m;
            return decimal.Parse(value[..^2],
                System.Globalization.CultureInfo.InvariantCulture) * factor;
        }

        foreach (var name in names)
        {
            using var stream = assembly.GetManifestResourceStream(name);
            Assert.NotNull(stream);
            var document = System.Xml.Linq.XDocument.Load(stream!);

            foreach (var section in document.Descendants(ns + "ReportSection"))
            {
                var page = section.Element(ns + "Page");
                var body = section.Element(ns + "Body");
                Assert.NotNull(page);
                Assert.NotNull(body);
                var usableWidth = Cm(page!.Element(ns + "PageWidth")!.Value) -
                    Cm(page.Element(ns + "LeftMargin")?.Value ?? "0cm") -
                    Cm(page.Element(ns + "RightMargin")?.Value ?? "0cm");
                var bodyWidth = Cm(section.Element(ns + "Width")!.Value);
                Assert.True(bodyWidth <= usableWidth + 0.03m,
                    $"{name}: body {bodyWidth} cm exceeds printable width {usableWidth} cm.");

                // For the reports with an outer blue body border, a printable
                // width larger than the body leaves a visible white strip
                // between the final tablix cell and that border.
                // Reports without that border (including POS receipts) can
                // intentionally retain different printer margins.
                if (body.Element(ns + "Style")?.Element(ns + "Border") is not null)
                {
                    Assert.InRange(usableWidth - bodyWidth, 0m, 0.03m);
                }

                foreach (var tablix in body.Descendants(ns + "Tablix"))
                {
                    var tablixWidth = Cm(tablix.Element(ns + "Width")!.Value);
                    var columns = tablix.Descendants(ns + "TablixColumn")
                        .Select(col => Cm(col.Element(ns + "Width")!.Value))
                        .ToArray();
                    Assert.True(columns.Sum() <= tablixWidth + 0.03m,
                        $"{name}: tablix column widths exceed its width.");
                    Assert.True(tablixWidth <= usableWidth + 0.03m,
                        $"{name}: tablix exceeds printable page width.");
                }
            }
        }
    }

    [Theory]
    [InlineData("daily-sales-summary")]
    [InlineData("branch-wise-sales-comparison")]
    [InlineData("payment-method-summary")]
    [InlineData("staff-wise-sales")]
    public void SupportedAliasesAdvertiseDetailView(string key)
    {
        var report = ReportCatalog.All.SelectMany(group => group.Reports)
            .First(item => item.Key == key);

        Assert.True(report.SupportsDetails);
    }

    [Theory]
    [InlineData("top-performing-branches")]
    [InlineData("staff-performance-ranking")]
    [InlineData("staff-customer-count")]
    [InlineData("staff-average-bill-value")]
    [InlineData("staff-discount-given")]
    [InlineData("inactive-customer-report")]
    [InlineData("customer-acquisition-report")]
    [InlineData("repeat-customer-report")]
    [InlineData("product-profitability-finance")]
    [InlineData("stock-adjustment-log")]
    public void NewlyImplementedReportsAdvertiseAvailability(string reportKey)
    {
        var report = ReportCatalog.All.SelectMany(group => group.Reports)
            .Single(item => item.Key == reportKey);

        Assert.True(report.IsAvailable);
        Assert.Equal(ReportKeys.SupportsDetails(reportKey), report.SupportsDetails);
    }

    [Theory]
    [InlineData("staff-performance-ranking", "employee-sales")]
    [InlineData("customer-acquisition-report", "new-customers")]
    [InlineData("repeat-customer-report", "returning-customers")]
    [InlineData("product-profitability-finance", "product-profitability")]
    [InlineData("stock-adjustment-log", "stock-adjustment-report")]
    public void NewReportAliasesMatchTheirBusinessQueries(string reportKey, string canonicalKey)
    {
        Assert.Equal(canonicalKey, ReportKeys.Normalize(reportKey));
    }

    [Theory]
    [InlineData("top-performing-branches")]
    [InlineData("staff-performance-ranking")]
    [InlineData("staff-customer-count")]
    [InlineData("staff-average-bill-value")]
    [InlineData("staff-discount-given")]
    [InlineData("inactive-customer-report")]
    [InlineData("customer-acquisition-report")]
    [InlineData("repeat-customer-report")]
    [InlineData("product-profitability-finance")]
    [InlineData("stock-adjustment-log")]
    [InlineData("branch-wise-payment-method")]
    [InlineData("branch-collection-report")]
    [InlineData("service-wise-discount")]
    public void ReadyTabularReportsRenderPdfWithSampleData(string reportKey)
    {
        // Microsoft.Reporting.NETCore's PDF renderer uses Windows-native USP10.
        // Run this suite in the Windows RDLC CI job, not the Linux security job.
        if (!OperatingSystem.IsWindows()) return;

        var reportDefinition = ReportCatalog.All.SelectMany(group => group.Reports)
            .Single(item => item.Key == reportKey);
        Assert.True(reportDefinition.IsAvailable);

        var rows = new[]
        {
            new TabularReportRowResult("TEST-1", "Sample", "Sample row", 2, 10m, 1m)
        };
        var report = new TabularReportResult(
            reportKey, "summary", 1L,
            new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 12),
            new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc),
            "KWD", 3, 1, 50, rows.Length, rows, "Test branch");

        var pdf = TabularReportPdf.Render(
            report, rows, reportDefinition.Title,
            ReportBrandingData.Create("Test Salon", null, null),
            "en", "Generated by report test");

        Assert.True(pdf.Length > 1024);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void ReadyTabularReportsRenderPdfWithSampleData_DateWiseSalesSummary()
    {
        // Verify the production Date-wise Summary contract, not only the generic
        // report template. The PDF renderer itself needs Windows-native fonts.
        const string resourceName = "Salon.Api.Reports.DateWiseSales.rdlc";
        using var stream = typeof(SalesReportPdf).Assembly.GetManifestResourceStream(resourceName);
        Assert.NotNull(stream);

        var document = System.Xml.Linq.XDocument.Load(stream!);
        System.Xml.Linq.XNamespace ns =
            "http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition";
        var tablix = document.Descendants(ns + "Tablix")
            .Single(item => (string?)item.Attribute("Name") == "DateWiseSalesTable");

        Assert.Equal(5, tablix.Descendants(ns + "TablixColumn").Count());
        Assert.Equal(3, tablix.Descendants(ns + "TablixRow").Count());
        Assert.All(tablix.Descendants(ns + "TablixRow"),
            row => Assert.Equal(5, row.Descendants(ns + "TablixCell").Count()));

        var expressions = string.Join(" ",
            tablix.Descendants(ns + "Value").Select(value => value.Value));
        Assert.Contains("Sum(Fields!InvoiceCount.Value)", expressions);
        Assert.Contains("Sum(Fields!NetSales.Value)", expressions);
        Assert.Contains("Sum(Fields!Refunds.Value)", expressions);

        if (!OperatingSystem.IsWindows()) return;

        var rows = new[]
        {
            new SalesPrintRowResult("04/09/2026", "", "1004", "Branch 4",
                "", "", "", "", 0m, 5, 60m, 0m, 0m, 0m, 60m, "KWD"),
            new SalesPrintRowResult("05/09/2026", "", "1004", "Branch 4",
                "", "", "", "", 0m, 2, 20m, 0m, 0m, 0m, 20m, "KWD")
        };
        var report = new SalesPrintReportResult(
            "sales-summary", "Date-wise Sales Report",
            new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 13),
            "KWD", 3, rows, "1004 - Branch 4");

        var pdf = SalesReportPdf.Render(
            report, ReportBrandingData.Create("Keifac Salon", null, null),
            "en", "Generated by report test", "Service: Test Haircut");

        Assert.True(pdf.Length > 1024);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Theory]
    [InlineData("daily-closing-report")]
    [InlineData("current-stock-report")]
    public void ReportsWithoutDetailQueryDoNotAdvertiseDetailView(string key)
    {
        var report = ReportCatalog.All.SelectMany(group => group.Reports)
            .First(item => item.Key == key);

        Assert.False(report.SupportsDetails);
    }
    [Theory]
    [InlineData("daily-sales")]
    [InlineData("sales-summary")]
    [InlineData("invoice-wise-sales")]
    [InlineData("branch-performance")]
    [InlineData("service-performance")]
    [InlineData("product-wise-sales")]
    [InlineData("staff-wise-sales")]
    [InlineData("customer-wise-sales")]
    [InlineData("discount-report")]
    [InlineData("cancelled-invoice-report")]
    [InlineData("refund-return-report")]
    [InlineData("void-invoice-report")]
    [InlineData("tax-vat-sales-report")]
    [InlineData("net-sales-vs-gross-sales")]
    public void StructuredSalesDetailsRenderPdf(string reportKey)
    {
        if (!OperatingSystem.IsWindows()) return;

        var row = new TabularReportRowResult("internal-24", "Test", "Unformatted detail", 1, 2m, 0m)
        {
            Sales = new SalesDetailColumns(
                "13/10/2026", "INV-101-000001", "Walk-in Customer", "12345678",
                "Hair Cut", "Test Staff", "1")
        };
        var rows = new[] { row };
        var report = new TabularReportResult(
            reportKey, "details", 101,
            new DateOnly(2026, 10, 13), new DateOnly(2026, 10, 13),
            new DateTime(2026, 10, 13, 9, 0, 0, DateTimeKind.Utc),
            "KWD", 3, 1, 25, 1, rows, "Branch 101");

        var pdf = SalesStructuredDetailPdf.Render(
            report, rows, reportKey, ReportBrandingData.Create("Test Salon", null, null),
            "en", "Generated by test", "All / الكل");

        Assert.True(pdf.Length > 1024);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

}
