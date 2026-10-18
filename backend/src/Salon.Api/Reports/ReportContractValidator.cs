using System.Globalization;
using System.Reflection;
using System.Xml.Linq;

namespace Salon.Api.Reports;

/// <summary>
/// Verifies embedded RDLC dataset, branding and printable-layout contracts at startup.
/// This catches designer/runtime drift before a user opens a report.
/// </summary>
public static class ReportContractValidator
{
    private const string DataSetResourceName =
        "Salon.Api.Reports.ReportsDataSet.xsd";

    private static readonly HashSet<string> DataSetValidationExclusions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Salon.Api.Reports.PosInvoice.rdlc",
            "Salon.Api.Reports.PosReceipt.rdlc"
        };

    private static readonly string[] BrandingFields =
    [
        "SalonName",
        "Logo",
        "LogoMimeType"
    ];

    public static void ValidateEmbeddedContracts()
    {
        var assembly = typeof(ReportContractValidator).Assembly;
        var dataSets = ReadDataSetContracts(assembly);

        var reportResources = assembly
            .GetManifestResourceNames()
            .Where(name =>
                name.EndsWith(
                    ".rdlc",
                    StringComparison.OrdinalIgnoreCase))
            .OrderBy(
                name => name,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (reportResources.Length == 0)
        {
            throw new InvalidOperationException(
                "No embedded RDLC report resources were found.");
        }

        foreach (var resourceName in reportResources)
        {
            ValidateReportResource(
                assembly,
                resourceName,
                dataSets);
        }
    }

    private static IReadOnlyDictionary<string, HashSet<string>> ReadDataSetContracts(
        Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(DataSetResourceName)
            ?? throw new InvalidOperationException(
                $"Embedded report dataset '{DataSetResourceName}' was not found.");

        var document = XDocument.Load(stream);
        XNamespace xs =
            "http://www.w3.org/2001/XMLSchema";

        var rootDataSet = document
            .Descendants(xs + "element")
            .FirstOrDefault(element =>
                string.Equals(
                    (string?)element.Attribute("name"),
                    "ReportsDataSet",
                    StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                "ReportsDataSet.xsd does not contain the ReportsDataSet root element.");

        var choice = rootDataSet
            .Descendants(xs + "choice")
            .FirstOrDefault()
            ?? throw new InvalidOperationException(
                "ReportsDataSet.xsd does not contain a dataset table choice.");

        var result =
            new Dictionary<string, HashSet<string>>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var tableElement in choice.Elements(xs + "element"))
        {
            var tableName =
                (string?)tableElement.Attribute("name");

            if (string.IsNullOrWhiteSpace(tableName))
            {
                continue;
            }

            var sequence = tableElement
                .Descendants(xs + "sequence")
                .FirstOrDefault();

            var fields = sequence?
                .Elements(xs + "element")
                .Select(field =>
                    (string?)field.Attribute("name"))
                .Where(name =>
                    !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase)
                ?? new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            if (!result.TryAdd(tableName, fields))
            {
                throw new InvalidOperationException(
                    $"Duplicate dataset table '{tableName}' exists in ReportsDataSet.xsd.");
            }
        }

        return result;
    }

    private static void ValidateReportResource(
        Assembly assembly,
        string resourceName,
        IReadOnlyDictionary<string, HashSet<string>> dataSets)
    {
        using var stream =
            assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Embedded RDLC '{resourceName}' could not be opened.");

        var document = XDocument.Load(stream);

        ValidateBrandingContract(
            document,
            resourceName);

        ValidatePrintableLayout(
            document,
            resourceName);

        if (!DataSetValidationExclusions.Contains(resourceName))
        {
            ValidateDataSetContracts(
                document,
                resourceName,
                dataSets);
        }
    }

    private static void ValidateBrandingContract(
        XDocument document,
        string resourceName)
    {
        var brandingDataSet = document
            .Descendants()
            .FirstOrDefault(element =>
                IsElement(element, "DataSet") &&
                string.Equals(
                    (string?)element.Attribute("Name"),
                    ReportBrandingData.DataSourceName,
                    StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not define the '{ReportBrandingData.DataSourceName}' dataset.");

        var brandingFields = brandingDataSet
            .Descendants()
            .Where(element =>
                IsElement(element, "Field"))
            .Select(element =>
                (string?)element.Attribute("Name"))
            .Where(name =>
                !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToHashSet(
                StringComparer.OrdinalIgnoreCase);

        var missingFields = BrandingFields
            .Except(
                brandingFields,
                StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (missingFields.Length > 0)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' branding dataset is missing fields: " +
                $"[{string.Join(", ", missingFields)}].");
        }

        var logoIsDataBound = document
            .Descendants()
            .Where(element =>
                IsElement(element, "Image"))
            .Any(image =>
                string.Equals(
                    ChildValue(image, "Source"),
                    "Database",
                    StringComparison.OrdinalIgnoreCase) &&
                ContainsExpression(
                    ChildValue(image, "Value"),
                    "Fields!Logo.Value") &&
                ContainsExpression(
                    ChildValue(image, "Value"),
                    ReportBrandingData.DataSourceName) &&
                ContainsExpression(
                    ChildValue(image, "MIMEType"),
                    "Fields!LogoMimeType.Value"));

        if (!logoIsDataBound)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not bind its logo image to the '{ReportBrandingData.DataSourceName}' dataset.");
        }

        var salonNameIsDataBound = document
            .Descendants()
            .Where(element =>
                IsElement(element, "Value"))
            .Any(element =>
                ContainsExpression(
                    element.Value,
                    "Fields!SalonName.Value") &&
                ContainsExpression(
                    element.Value,
                    ReportBrandingData.DataSourceName));

        if (!salonNameIsDataBound)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not bind the salon name to the '{ReportBrandingData.DataSourceName}' dataset.");
        }

        var hasLegacyLogo = document
            .Descendants()
            .Any(element =>
                IsElement(element, "EmbeddedImage") &&
                string.Equals(
                    (string?)element.Attribute("Name"),
                    "SaloonBurhanLogo",
                    StringComparison.OrdinalIgnoreCase));

        if (hasLegacyLogo)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' still contains the legacy embedded salon logo.");
        }
    }

    private static void ValidatePrintableLayout(
        XDocument document,
        string resourceName)
    {
        const decimal toleranceCm = 0.02m;

        var reportSection = document
            .Descendants()
            .FirstOrDefault(element =>
                IsElement(element, "ReportSection"))
            ?? throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not define a report section.");

        var page = reportSection
            .Elements()
            .FirstOrDefault(element =>
                IsElement(element, "Page"))
            ?? throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not define page settings.");

        var pageWidth = ReadLengthCm(
            ChildValue(page, "PageWidth"),
            resourceName,
            "PageWidth");

        var leftMargin = ReadLengthCm(
            ChildValue(page, "LeftMargin"),
            resourceName,
            "LeftMargin");

        var rightMargin = ReadLengthCm(
            ChildValue(page, "RightMargin"),
            resourceName,
            "RightMargin");

        var reportWidth = ReadLengthCm(
            reportSection
                .Elements()
                .FirstOrDefault(element =>
                    IsElement(element, "Width"))
                ?.Value,
            resourceName,
            "ReportSection.Width");

        var printableWidth =
            pageWidth -
            leftMargin -
            rightMargin;

        if (reportWidth > printableWidth + toleranceCm)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' report width {reportWidth:0.###}cm exceeds " +
                $"printable width {printableWidth:0.###}cm.");
        }

        foreach (var tablix in document
                     .Descendants()
                     .Where(element =>
                         IsElement(element, "Tablix")))
        {
            var columns = tablix
                .Descendants()
                .FirstOrDefault(element =>
                    IsElement(element, "TablixColumns"));

            if (columns is null)
            {
                continue;
            }

            var tablixWidth = columns
                .Elements()
                .Where(element =>
                    IsElement(element, "TablixColumn"))
                .Select(column =>
                    column
                        .Elements()
                        .FirstOrDefault(element =>
                            IsElement(element, "Width"))
                        ?.Value)
                .Where(value =>
                    !string.IsNullOrWhiteSpace(value))
                .Sum(value =>
                    ReadLengthCm(
                        value,
                        resourceName,
                        "TablixColumn.Width"));

            if (tablixWidth > reportWidth + toleranceCm)
            {
                throw new InvalidOperationException(
                    $"RDLC '{resourceName}' tablix width {tablixWidth:0.###}cm exceeds " +
                    $"report width {reportWidth:0.###}cm.");
            }

            ValidateTablixCellSpans(tablix, resourceName);
        }

        ValidateManagementHeaderLayout(
            document,
            resourceName,
            toleranceCm);
    }


    // In RDLC a ColSpan covers physical TablixCell slots. The covered slots
    // must be present but have no CellContents; otherwise the PDF renderer
    // fails at runtime with an invalid TablixCell (the Total-row regression).
    private static void ValidateTablixCellSpans(XElement tablix, string resourceName)
    {
        var body = tablix.Elements().FirstOrDefault(element =>
            IsElement(element, "TablixBody"));
        if (body is null)
        {
            return;
        }

        var tablixName = (string?)tablix.Attribute("Name") ?? "<unnamed>";
        var rows = body.Descendants()
            .Where(element => IsElement(element, "TablixRow"));

        var rowIndex = 0;
        foreach (var row in rows)
        {
            rowIndex++;
            var cells = row.Descendants()
                .FirstOrDefault(element => IsElement(element, "TablixCells"))
                ?.Elements()
                .Where(element => IsElement(element, "TablixCell"))
                .ToArray();

            if (cells is null)
            {
                continue;
            }

            for (var cellIndex = 0; cellIndex < cells.Length; cellIndex++)
            {
                var contents = cells[cellIndex].Elements().FirstOrDefault(element =>
                    IsElement(element, "CellContents"));
                var spanText = contents?.Elements()
                    .FirstOrDefault(element => IsElement(element, "ColSpan"))
                    ?.Value;
                if (!int.TryParse(spanText, NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var span) || span <= 1)
                {
                    continue;
                }

                if (cellIndex + span > cells.Length)
                {
                    throw new InvalidOperationException(
                        $"RDLC '{resourceName}', tablix '{tablixName}', row {rowIndex}: " +
                        $"ColSpan {span} exceeds the row's {cells.Length} cells.");
                }

                for (var covered = cellIndex + 1; covered < cellIndex + span; covered++)
                {
                    if (cells[covered].Elements().Any(element =>
                            IsElement(element, "CellContents")))
                    {
                        throw new InvalidOperationException(
                            $"RDLC '{resourceName}', tablix '{tablixName}', row {rowIndex}, " +
                            $"cell {covered + 1} contains content covered by ColSpan {span}. " +
                            "Use an empty TablixCell for every covered column.");
                    }
                }
            }
        }
    }

    private static void ValidateManagementHeaderLayout(
        XDocument document,
        string resourceName,
        decimal toleranceCm)
    {
        var logo = FindNamedElement(
            document,
            "Image",
            "ReportSalonLogo");

        if (logo is null)
        {
            // POS invoice/receipt use a dedicated narrow-paper header.
            return;
        }

        var salonName = FindNamedElement(
            document,
            "Textbox",
            "ReportSalonName")
            ?? throw new InvalidOperationException(
                $"RDLC '{resourceName}' is missing ReportSalonName.");

        var reportTitle = FindNamedElement(
            document,
            "Textbox",
            "ReportTitleText")
            ?? throw new InvalidOperationException(
                $"RDLC '{resourceName}' is missing ReportTitleText.");

        // The approved A4 header positions the logo to the LEFT of the salon
        // name. Overlapping vertical ranges are valid if their X ranges do
        // not intersect; all other vertical ordering rules remain enforced.
        ValidateLogoAndSalonSeparation(
            logo,
            salonName,
            resourceName,
            toleranceCm);

        ValidateVerticalOrder(
            salonName,
            reportTitle,
            "ReportSalonName",
            "ReportTitleText",
            resourceName,
            toleranceCm);

        var branchInfo = FindNamedElement(
            document,
            "Textbox",
            "BranchInfoText");

        var periodInfo = FindNamedElement(
            document,
            "Textbox",
            "PeriodInfoText");

        if (branchInfo is not null)
        {
            ValidateVerticalOrder(
                reportTitle,
                branchInfo,
                "ReportTitleText",
                "BranchInfoText",
                resourceName,
                toleranceCm);
        }

        if (periodInfo is not null)
        {
            ValidateVerticalOrder(
                reportTitle,
                periodInfo,
                "ReportTitleText",
                "PeriodInfoText",
                resourceName,
                toleranceCm);
        }

        var firstTablix = document
            .Descendants()
            .FirstOrDefault(element =>
                IsElement(element, "Tablix"));

        if (firstTablix is null)
        {
            return;
        }

        if (branchInfo is not null)
        {
            ValidateVerticalOrder(
                branchInfo,
                firstTablix,
                "BranchInfoText",
                "Tablix",
                resourceName,
                toleranceCm);
        }

        if (periodInfo is not null)
        {
            ValidateVerticalOrder(
                periodInfo,
                firstTablix,
                "PeriodInfoText",
                "Tablix",
                resourceName,
                toleranceCm);
        }
    }

    private static void ValidateLogoAndSalonSeparation(
        XElement logo,
        XElement salonName,
        string resourceName,
        decimal toleranceCm)
    {
        var logoTop = ReadLengthCm(ChildValue(logo, "Top"), resourceName, "ReportSalonLogo.Top");
        var logoHeight = ReadLengthCm(ChildValue(logo, "Height"), resourceName, "ReportSalonLogo.Height");
        var salonTop = ReadLengthCm(ChildValue(salonName, "Top"), resourceName, "ReportSalonName.Top");
        var salonHeight = ReadLengthCm(ChildValue(salonName, "Height"), resourceName, "ReportSalonName.Height");

        if (logoTop + logoHeight <= salonTop + toleranceCm ||
            salonTop + salonHeight <= logoTop + toleranceCm)
        {
            return;
        }

        var logoLeft = ReadLengthCm(ChildValue(logo, "Left"), resourceName, "ReportSalonLogo.Left");
        var logoWidth = ReadLengthCm(ChildValue(logo, "Width"), resourceName, "ReportSalonLogo.Width");
        var salonLeft = ReadLengthCm(ChildValue(salonName, "Left"), resourceName, "ReportSalonName.Left");
        var salonWidth = ReadLengthCm(ChildValue(salonName, "Width"), resourceName, "ReportSalonName.Width");

        if (logoLeft + logoWidth <= salonLeft + toleranceCm ||
            salonLeft + salonWidth <= logoLeft + toleranceCm)
        {
            return;
        }

        // A full-page centered name has no visible text in the far-left
        // logo band. Preserve the real logo and report centering while
        // rejecting all other accidental header-rectangle intersections.
        var approvedCenteredHeading =
            salonLeft >= -toleranceCm &&
            salonLeft <= toleranceCm &&
            salonWidth >= 18.5m &&
            logoLeft >= 0m &&
            logoLeft + logoWidth <= salonWidth / 5m &&
            salonName.Descendants().Any(element =>
                IsElement(element, "TextAlign") &&
                string.Equals(element.Value.Trim(), "Center",
                    StringComparison.OrdinalIgnoreCase));

        if (approvedCenteredHeading)
        {
            return;
        }

        throw new InvalidOperationException(
            $"RDLC '{resourceName}' logo and salon name rectangles overlap.");
    }

    private static void ValidateVerticalOrder(
        XElement upper,
        XElement lower,
        string upperName,
        string lowerName,
        string resourceName,
        decimal toleranceCm)
    {
        var upperTop = ReadLengthCm(
            ChildValue(upper, "Top"),
            resourceName,
            $"{upperName}.Top");

        var upperHeight = ReadLengthCm(
            ChildValue(upper, "Height"),
            resourceName,
            $"{upperName}.Height");

        var lowerTop = ReadLengthCm(
            ChildValue(lower, "Top"),
            resourceName,
            $"{lowerName}.Top");

        if (upperTop + upperHeight >
            lowerTop + toleranceCm)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' has overlapping header items: " +
                $"{upperName} ends at {(upperTop + upperHeight):0.###}cm, " +
                $"but {lowerName} starts at {lowerTop:0.###}cm.");
        }
    }

    private static XElement? FindNamedElement(
        XDocument document,
        string localName,
        string name) =>
        document
            .Descendants()
            .FirstOrDefault(element =>
                IsElement(element, localName) &&
                string.Equals(
                    (string?)element.Attribute("Name"),
                    name,
                    StringComparison.Ordinal));

    private static void ValidateDataSetContracts(
        XDocument document,
        string resourceName,
        IReadOnlyDictionary<string, HashSet<string>> dataSets)
    {
        var reportDataSets = document
            .Descendants()
            .Where(element =>
                IsElement(element, "DataSet"))
            .ToArray();

        if (reportDataSets.Length == 0)
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' does not define a dataset.");
        }

        foreach (var reportDataSet in reportDataSets)
        {
            var dataSetName =
                (string?)reportDataSet.Attribute("Name");

            if (string.IsNullOrWhiteSpace(dataSetName))
            {
                throw new InvalidOperationException(
                    $"RDLC '{resourceName}' contains an unnamed dataset.");
            }

            if (!dataSets.TryGetValue(
                    dataSetName,
                    out var xsdFields))
            {
                throw new InvalidOperationException(
                    $"RDLC '{resourceName}' uses dataset '{dataSetName}', " +
                    "but ReportsDataSet.xsd does not define it.");
            }

            var reportFields = reportDataSet
                .Descendants()
                .Where(element =>
                    IsElement(element, "Field"))
                .Select(element =>
                    (string?)element.Attribute("Name"))
                .Where(name =>
                    !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

            var missingFromXsd = reportFields
                .Except(
                    xsdFields,
                    StringComparer.OrdinalIgnoreCase)
                // HasLogo is a runtime-only boolean derived from the already
                // validated ReportBranding logo bytes, not a persisted DB column.
                .Where(name =>
                    !string.Equals(dataSetName, ReportBrandingData.DataSourceName, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(name, "HasLogo", StringComparison.OrdinalIgnoreCase))
                .OrderBy(
                    name => name,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var missingFromRdlc = xsdFields
                .Except(
                    reportFields,
                    StringComparer.OrdinalIgnoreCase)
                .OrderBy(
                    name => name,
                    StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (missingFromXsd.Length == 0 &&
                missingFromRdlc.Length == 0)
            {
                continue;
            }

            throw new InvalidOperationException(
                $"RDLC/XSD dataset mismatch for '{resourceName}' / '{dataSetName}'. " +
                $"Missing in XSD: [{string.Join(", ", missingFromXsd)}]. " +
                $"Missing in RDLC: [{string.Join(", ", missingFromRdlc)}].");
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
                IsElement(
                    child,
                    localName))
            ?.Value;

    private static bool ContainsExpression(
        string? value,
        string expected) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Contains(
            expected,
            StringComparison.OrdinalIgnoreCase);

    private static decimal ReadLengthCm(
        string? value,
        string resourceName,
        string propertyName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"RDLC '{resourceName}' is missing {propertyName}.");
        }

        var trimmed = value.Trim();

        if (trimmed.EndsWith(
                "cm",
                StringComparison.OrdinalIgnoreCase) &&
            decimal.TryParse(
                trimmed[..^2],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var centimeters))
        {
            return centimeters;
        }

        if (trimmed.EndsWith(
                "in",
                StringComparison.OrdinalIgnoreCase) &&
            decimal.TryParse(
                trimmed[..^2],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var inches))
        {
            return inches * 2.54m;
        }

        throw new InvalidOperationException(
            $"RDLC '{resourceName}' has unsupported {propertyName} value '{value}'.");
    }
}
