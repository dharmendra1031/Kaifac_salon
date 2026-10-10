using System.Data;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;

namespace Salon.Api.Reports;

public static partial class RdlcRenderVerifier
{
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
