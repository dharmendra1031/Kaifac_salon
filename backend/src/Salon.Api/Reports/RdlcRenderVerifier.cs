using System.Data;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;

namespace Salon.Api.Reports;

public sealed record RdlcRenderVerificationResult(
    int ReportCount,
    int RenderCount);

public static partial class RdlcRenderVerifier
{
    private const int MinimumPdfSize = 1024;

    public static RdlcRenderVerificationResult VerifyAll()
    {
        var assembly = typeof(RdlcRenderVerifier).Assembly;
        var resources = assembly
            .GetManifestResourceNames()
            .Where(name => name.EndsWith(".rdlc", StringComparison.OrdinalIgnoreCase))
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (resources.Length == 0)
            throw new InvalidOperationException("No embedded RDLC reports were found.");

        var failures = new List<string>();

        foreach (var resourceName in resources)
        {
            VerifyScenario(assembly, resourceName, false, failures);
            VerifyScenario(assembly, resourceName, true, failures);
        }

        VerifyPosEmployeeWorkRenderer(failures);

        if (failures.Count > 0)
        {
            throw new InvalidOperationException(
                "RDLC render verification failed:" +
                Environment.NewLine +
                string.Join(
                    Environment.NewLine,
                    failures.Select(item => $" - {item}")));
        }

        return new RdlcRenderVerificationResult(
            resources.Length,
            resources.Length * 2);
    }

    private static void VerifyScenario(
        Assembly assembly,
        string resourceName,
        bool includeSampleRow,
        ICollection<string> failures)
    {
        try
        {
            RenderResource(
                assembly,
                resourceName,
                includeSampleRow);
        }
        catch (Exception exception)
        {
            var scenario = includeSampleRow
                ? "sample-data"
                : "zero-data";

            failures.Add(
                $"{resourceName} [{scenario}]: " +
                exception.GetBaseException().Message);
        }
    }

    private static void RenderResource(
        Assembly assembly,
        string resourceName,
        bool includeSampleRow)
    {
        var definition = ReadResource(
            assembly,
            resourceName);

        using var documentStream =
            new MemoryStream(definition, writable: false);

        var document = XDocument.Load(documentStream);

        using var reportStream =
            new MemoryStream(definition, writable: false);

        using var report = new LocalReport();
        report.LoadReportDefinition(reportStream);

        var tables = AddDataSources(
            report,
            document,
            includeSampleRow);

        try
        {
            var parameters = CreateParameters(document);
            if (parameters.Count > 0)
                report.SetParameters(parameters);

            var pdf = report.Render("PDF");
            ValidatePdf(
                resourceName,
                includeSampleRow,
                pdf);
        }
        finally
        {
            foreach (var table in tables)
                table.Dispose();
        }
    }

    private static byte[] ReadResource(
        Assembly assembly,
        string resourceName)
    {
        using var stream =
            assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded RDLC '{resourceName}' was not found.");

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    private static List<DataTable> AddDataSources(
        LocalReport report,
        XDocument document,
        bool includeSampleRow)
    {
        var tables = new List<DataTable>();
        var dataSets = document
            .Descendants()
            .Where(element => IsElement(element, "DataSet"))
            .ToArray();

        if (dataSets.Length == 0)
            throw new InvalidOperationException("RDLC does not define a dataset.");

        foreach (var dataSet in dataSets)
        {
            var dataSetName =
                (string?)dataSet.Attribute("Name");

            if (string.IsNullOrWhiteSpace(dataSetName))
                throw new InvalidOperationException("RDLC contains an unnamed dataset.");

            if (string.Equals(
                    dataSetName,
                    ReportBrandingData.DataSourceName,
                    StringComparison.OrdinalIgnoreCase))
            {
                ReportBrandingData
                    .Create("RDLC Render Verification", null, null)
                    .AddTo(report);

                continue;
            }

            var table = CreateDataTable(
                dataSet,
                dataSetName,
                includeSampleRow);

            tables.Add(table);
            report.DataSources.Add(
                new ReportDataSource(
                    dataSetName,
                    table));
        }

        return tables;
    }

    private static DataTable CreateDataTable(
        XElement dataSet,
        string dataSetName,
        bool includeSampleRow)
    {
        var table = new DataTable(dataSetName)
        {
            Locale = System.Globalization.CultureInfo.InvariantCulture
        };

        var fields = dataSet
            .Elements()
            .FirstOrDefault(element => IsElement(element, "Fields"))
            ?.Elements()
            .Where(element => IsElement(element, "Field"))
            .ToArray()
            ?? [];

        if (fields.Length == 0)
            throw new InvalidOperationException(
                $"Dataset '{dataSetName}' does not define fields.");

        foreach (var field in fields)
        {
            var fieldName =
                (string?)field.Attribute("Name");

            var dataField =
                ChildValue(field, "DataField");

            var typeName = field
                .Descendants()
                .FirstOrDefault(element =>
                    IsElement(element, "TypeName"))
                ?.Value;

            var columnName =
                string.IsNullOrWhiteSpace(dataField)
                    ? fieldName
                    : dataField;

            if (string.IsNullOrWhiteSpace(columnName))
                throw new InvalidOperationException(
                    $"Dataset '{dataSetName}' contains an unnamed field.");

            table.Columns.Add(
                columnName,
                ResolveFieldType(
                    dataSetName,
                    columnName,
                    typeName));
        }

        if (includeSampleRow)
        {
            var row = table.NewRow();

            foreach (DataColumn column in table.Columns)
            {
                row[column] = CreateSampleValue(
                    column.ColumnName,
                    column.DataType);
            }

            table.Rows.Add(row);
        }

        return table;
    }
}
