using System.Data;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;

namespace Salon.Api.Reports;

public sealed record RdlcRenderVerificationResult(
    int ReportCount,
    int RenderCount);

public static class RdlcRenderVerifier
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

    private static Type ResolveFieldType(
        string dataSetName,
        string fieldName,
        string? typeName) =>
        typeName switch
        {
            null or "" => typeof(string),
            "System.String" => typeof(string),
            "System.Int16" => typeof(short),
            "System.Int32" => typeof(int),
            "System.Int64" => typeof(long),
            "System.Decimal" => typeof(decimal),
            "System.Double" => typeof(double),
            "System.Single" => typeof(float),
            "System.Boolean" => typeof(bool),
            "System.DateTime" => typeof(DateTime),
            "System.Byte" => typeof(byte),
            "System.Byte[]" => typeof(byte[]),
            _ => throw new InvalidOperationException(
                $"Dataset '{dataSetName}' field '{fieldName}' uses unsupported type '{typeName}'.")
        };

    private static object CreateSampleValue(
        string fieldName,
        Type type)
    {
        if (type == typeof(string))
            return CreateSampleText(fieldName);

        if (type == typeof(short))
            return (short)1;

        if (type == typeof(int))
            return 1;

        if (type == typeof(long))
            return 1L;

        if (type == typeof(decimal))
            return 1.250m;

        if (type == typeof(double))
            return 1.250d;

        if (type == typeof(float))
            return 1.250f;

        if (type == typeof(bool))
            return false;

        if (type == typeof(DateTime))
            return new DateTime(
                2026,
                10,
                4,
                12,
                0,
                0,
                DateTimeKind.Utc);

        if (type == typeof(byte))
            return (byte)1;

        if (type == typeof(byte[]))
            return Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

        throw new InvalidOperationException(
            $"No RDLC sample value exists for '{fieldName}' ({type.FullName}).");
    }

    private static string CreateSampleText(
        string fieldName)
    {
        if (fieldName.Contains("Currency", StringComparison.OrdinalIgnoreCase))
            return "KWD";

        if (fieldName.Contains("Mime", StringComparison.OrdinalIgnoreCase))
            return "image/png";

        if (fieldName.Contains("Date", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Contains("Time", StringComparison.OrdinalIgnoreCase))
            return "04-10-2026";

        if (fieldName.Contains("Mobile", StringComparison.OrdinalIgnoreCase))
            return "96500000000";

        if (fieldName.Contains("Email", StringComparison.OrdinalIgnoreCase))
            return "smoke@example.invalid";

        if (fieldName.Contains("Status", StringComparison.OrdinalIgnoreCase))
            return "ACTIVE";

        if (fieldName.Contains("Number", StringComparison.OrdinalIgnoreCase))
            return "SMOKE-001";

        if (fieldName.Contains("Code", StringComparison.OrdinalIgnoreCase))
            return "SMOKE";

        if (fieldName.Contains("Name", StringComparison.OrdinalIgnoreCase))
            return "Verification";

        if (fieldName.Contains("Detail", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Contains("Description", StringComparison.OrdinalIgnoreCase) ||
            fieldName.Contains("Notes", StringComparison.OrdinalIgnoreCase))
            return "Verification row";

        return "1";
    }

    private static List<ReportParameter> CreateParameters(
        XDocument document)
    {
        var result = new List<ReportParameter>();

        foreach (var parameter in document
                     .Descendants()
                     .Where(element =>
                         IsElement(element, "ReportParameter")))
        {
            var name =
                (string?)parameter.Attribute("Name");

            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException(
                    "RDLC contains an unnamed report parameter.");

            var dataType =
                ChildValue(parameter, "DataType")
                ?? "String";

            var value = CreateParameterValue(
                name,
                dataType);

            var isMultiValue = string.Equals(
                ChildValue(parameter, "MultiValue"),
                "true",
                StringComparison.OrdinalIgnoreCase);

            result.Add(
                isMultiValue
                    ? new ReportParameter(
                        name,
                        [value])
                    : new ReportParameter(
                        name,
                        value));
        }

        return result;
    }

    private static string CreateParameterValue(
        string name,
        string dataType)
    {
        if (string.Equals(
                name,
                "CurrencyDecimalDigits",
                StringComparison.OrdinalIgnoreCase))
            return "3";

        if (string.Equals(
                name,
                "Language",
                StringComparison.OrdinalIgnoreCase))
            return "en";

        return dataType switch
        {
            "Boolean" => "false",
            "DateTime" => "2026-10-04T12:00:00Z",
            "Integer" => "1",
            "Float" => "1.25",
            "String" => name.Contains(
                    "Title",
                    StringComparison.OrdinalIgnoreCase)
                ? "RDLC Render Verification"
                : "Verification",
            _ => throw new InvalidOperationException(
                $"Report parameter '{name}' uses unsupported type '{dataType}'.")
        };
    }

    private static void ValidatePdf(
        string resourceName,
        bool includeSampleRow,
        byte[] pdf)
    {
        var scenario = includeSampleRow
            ? "sample-data"
            : "zero-data";

        if (pdf.Length < MinimumPdfSize)
        {
            throw new InvalidOperationException(
                $"{scenario} PDF is unexpectedly small ({pdf.Length} bytes).");
        }

        var headerLength = Math.Min(5, pdf.Length);
        var header = Encoding.ASCII.GetString(
            pdf,
            0,
            headerLength);

        if (!string.Equals(
                header,
                "%PDF-",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"{scenario} output is not a PDF.");
        }
    }

    private static bool IsElement(
        XElement element,
        string localName) =>
        string.Equals(
            element.Name.LocalName,
            localName,
            StringComparison.Ordinal);

    private static string? ChildValue(
        XElement element,
        string localName) =>
        element
            .Elements()
            .FirstOrDefault(child =>
                IsElement(child, localName))
            ?.Value;
}
