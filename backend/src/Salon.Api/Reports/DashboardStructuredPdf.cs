using System.Data;
using System.Globalization;
using System.Xml.Linq;
using Microsoft.Reporting.NETCore;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

/// <summary>
/// Separate, in-memory RDLC layout for structured Dashboard / Management reports.
/// The existing embedded Sales and generic report RDLC files are never modified.
/// </summary>
public static class DashboardStructuredPdf
{
    private static readonly HashSet<string> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        "daily-sales-summary", "monthly-sales-summary",
        "branch-wise-sales-comparison", "daily-collection-report",
        "cash-card-knet-online-summary", "top-performing-branches",
        "top-performing-staff", "top-selling-services",
        "branch-wise-profitability", "sales-target-vs-achievement",
        "sales-target-vs-achievement-staff-wise",
        "staff-sales-report", "staff-wise-service-sales", "staff-performance-ranking",
        "staff-target-vs-achievement", "staff-average-bill-value",
        "staff-discount-given", "staff-wise-daily-collection", "staff-customer-count"
    };
    public static bool Supports(string key) => Keys.Contains(key);

    private const string Template = "Salon.Api.Reports.TabularReport.rdlc";
    private static readonly XNamespace Rdl =
        "http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition";
    private static readonly XNamespace Designer =
        "http://schemas.microsoft.com/SQLServer/reporting/reportdesigner";

    private static XElement Child(XElement element, string name) =>
        element.Element(Rdl + name) ??
        throw new InvalidOperationException("Management RDLC missing " + name);

    private static XElement CloneCell(XElement template, string name, string expression)
    {
        var cell = new XElement(template);
        foreach (var span in cell.Descendants(Rdl + "ColSpan").ToArray())
            span.Remove();
        var textbox = cell.Descendants(Rdl + "Textbox").First();
        textbox.SetAttributeValue("Name", name);
        var value = cell.Descendants(Rdl + "TextRun").First().Element(Rdl + "Value")
            ?? throw new InvalidOperationException("RDLC cell value missing.");
        value.Value = expression;
        return cell;
    }

    // PDF receives every detail page; insert a subtotal only after the complete service group.
    // Subtotal numeric fields remain null so Grand Total never counts them twice.
    public static IReadOnlyList<TabularReportRowResult> GroupStaffServiceDetailsRows(
        IReadOnlyCollection<TabularReportRowResult> rows, int currencyDigits)
    {
        static string GroupKey(TabularReportRowResult row)
        {
            var key = row.Key;
            if (!key.StartsWith("staff-service-line:", StringComparison.Ordinal) ||
                key.LastIndexOf(':') < 0)
                throw new InvalidOperationException("Invalid staff service detail grouping key.");
            return key[..key.LastIndexOf(':')];
        }

        var ordered = rows.ToArray();
        var result = new List<TabularReportRowResult>(ordered.Length);
        var digits = Math.Clamp(currencyDigits, 0, 4);
        var start = 0;
        while (start < ordered.Length)
        {
            var groupKey = GroupKey(ordered[start]);
            var end = start;
            while (end < ordered.Length &&
                   string.Equals(GroupKey(ordered[end]), groupKey, StringComparison.Ordinal))
            {
                result.Add(ordered[end]);
                end++;
            }

            var sample = ordered[start].Dashboard ??
                throw new InvalidOperationException("Staff service detail columns missing.");
            if (sample.Cells.Length != 9)
                throw new InvalidOperationException("Staff service details require nine fields.");
            var cells = (string[])sample.Cells.Clone();
            cells[0] = "";
            cells[1] = "";
            cells[4] = "Service Subtotal / الإجمالي الفرعي";
            for (var i = 5; i < 9; i++)
            {
                var sum = ordered.Skip(start).Take(end - start)
                    .Sum(row => row.Dashboard!.Totals[i] ?? 0m);
                cells[i] = sum.ToString(i == 5 ? "0.###" : "N" + digits,
                    CultureInfo.InvariantCulture);
            }
            result.Add(new TabularReportRowResult(
                "staff-service-subtotal:" + start, "", "", 0, 0m, 0m)
            {
                Dashboard = new DashboardRowColumns(sample.HeadingsEnglish,
                    sample.HeadingsArabic, cells, new decimal?[9])
            });
            start = end;
        }
        return result;
    }

    public static byte[] Render(TabularReportResult report,
        IReadOnlyCollection<TabularReportRowResult> rows, string title,
        ReportBrandingData branding, string? language, string printedBy,
        string selectedFilters = "")
    {
        var first = rows.FirstOrDefault()?.Dashboard ??
            throw new InvalidOperationException("Structured Dashboard rows were not supplied.");
        var isStaffServiceDetail = report.ReportKey == "staff-wise-service-sales" &&
            report.ViewMode == "details";
        var printedRows = isStaffServiceDetail
            ? GroupStaffServiceDetailsRows(rows, report.CurrencyDecimalDigits)
            : rows;
        var count = first.Cells.Length;
        // The Total label spans all non-numeric columns, including S.No.
        // Example: Date, Invoice, Customer, Mobile, Cashier => ColSpan=6.
        var firstNumericIndex = Array.FindIndex(first.Totals, amount => amount.HasValue);
        if (firstNumericIndex < 0)
            throw new InvalidOperationException("Dashboard report has no summable column.");
        if (count is < 1 or > 10 || first.HeadingsEnglish.Length != count ||
            first.HeadingsArabic.Length != count || first.Totals.Length != count ||
            rows.Any(r => r.Dashboard?.Cells.Length != count))
            throw new InvalidOperationException("Invalid Management report column schema.");

        using var templateStream = typeof(DashboardStructuredPdf).Assembly
            .GetManifestResourceStream(Template)
            ?? throw new InvalidOperationException("Management print template missing.");
        var document = XDocument.Load(templateStream);
        var section = document.Descendants(Rdl + "ReportSection").Single();
        var body = Child(section, "Body");
        var reportItems = Child(body, "ReportItems");
        var table = reportItems.Elements(Rdl + "Tablix").Single();
        var tblBody = Child(table, "TablixBody");
        var columns = Child(tblBody, "TablixColumns");
        var tblRows = Child(tblBody, "TablixRows").Elements(Rdl + "TablixRow").ToArray();
        var header = tblRows[0];
        var detail = tblRows[1];
        var total = tblRows[2];

        var sampleHeader = Child(header, "TablixCells").Elements(Rdl + "TablixCell").First();
        var sampleDetail = Child(detail, "TablixCells").Elements(Rdl + "TablixCell").Skip(2).First();
        var sampleTotal = Child(total, "TablixCells").Elements(Rdl + "TablixCell").Last();

        var colCount = count + 1; // S.No is a real separate column.
        var isStaffSales = report.ReportKey is "staff-sales-report" or
            "staff-wise-service-sales" or "staff-performance-ranking" or
            "staff-target-vs-achievement" or "staff-average-bill-value" or
            "staff-discount-given" or "staff-wise-daily-collection" or "staff-customer-count";
        var staffSalesOnly = isStaffSales;
        var width = isStaffSales ? 18.5m : 27.2m; // A4 portrait for Staff Sales only.
        var serialWidth = staffSalesOnly ? 0.95m : isStaffSales ? 0.72m : 1.10m;
        // Give invoice, employee and service names more room so they do not
        // wrap unnecessarily. The total table width stays unchanged.
        decimal ColumnWeight(string heading) => heading switch
        {
            "Invoice No." => 1.6m,
            "Employee Name" or "Service Name" => 1.5m,
            "Customer" or "Customer Name" or "Cashier" or "Branch" => 1.3m,
            "Recorded Contribution" => 1.35m,
            "Branch Code" => 0.9m,
            "Cost Coverage" => 1.2m,
            "Date" => 0.85m,
            "Tax" or "Discount" or "Quantity" => 0.85m,
            _ => 1m
        };
        var weights = first.HeadingsEnglish.Select(ColumnWeight).ToArray();
        // Scope widths to this management report; other RDLCs stay unchanged.
        if (report.ReportKey == "branch-wise-profitability")
            weights = first.HeadingsEnglish.Select(h => h switch
            {
                "Date" => 0.80m,
                "Branch Code" => 0.62m,
                "Branch Name" => 2.65m,
                "Invoice Count" => 0.72m,
                "Net Sales" or "Product Cost" or "Commission" => 0.96m,
                "Other Expenses" => 1.07m,
                "Net Profit" => 0.95m,
                "Profit %" => 0.75m,
                _ => 1m
            }).ToArray();
        if (report.ReportKey is "sales-target-vs-achievement" or
            "sales-target-vs-achievement-staff-wise")
            weights = first.HeadingsEnglish.Select(h => h switch
            {
                "Date" => 0.9m,
                "Branch Code" or "Staff Code" => 0.87m,
                "Branch Name" => 2.1m,
                "Staff Name" => 1.85m,
                "Branches" => 1.15m,
                "Service Qty" or "Invoices" => 0.75m,
                "Target" or "Achieved" or "Balance" => 1.02m,
                "Achievement %" => 1.05m,
                "Target Status" or "Status" => 1.2m,
                _ => 1m
            }).ToArray();
        if (isStaffSales)
            weights = first.HeadingsEnglish.Select(h => h switch
            {
                "Employee Name" or "Service Name" => 1.6m,
                "Branch Name" => 1.4m,
                "Invoice No." => 1.15m,
                "Date" => 0.95m,
                "Quantity" or "Discount" => 0.85m,
                _ => 1m
            }).ToArray();
        if (staffSalesOnly)
            weights = first.HeadingsEnglish.Select(h => h switch
            {
                "Employee Name" => report.ViewMode == "details" ? 1.8m : 2.1m,
                "Branch Name" => report.ViewMode == "details" ? 1.65m : 1.8m,
                "Service Name" => 1.8m,
                "Invoice No." => 1.3m,
                "Date" => 1.05m,
                "Quantity" => 0.8m,
                "Total Services" => 1.05m,
                "Net Sales" or "Discount" or "Total Sales" => 0.95m,
                "Net Service Sales (KWD)" or "Avg. Net Sale / Invoice" => 1.35m,
                "Avg. Unit Price" or "Achieved Sales" => 1.2m,
                "Transactions" => report.ReportKey == "staff-target-vs-achievement"
                    ? 1.45m : 1m,
                "Service Qty" => report.ReportKey == "staff-target-vs-achievement"
                    ? 1.15m : 1m,
                "Txn Count" or "Unit Price" => 1m,
                "Registered Customers" or "Walk-in Invoices" => 1.15m,
                _ => 1m
            }).ToArray();
        var totalWeight = weights.Sum();
        var widths = new decimal[colCount];
        widths[0] = serialWidth;
        for (var i = 1; i < colCount; i++)
            widths[i] = Math.Round((width - serialWidth) * weights[i - 1] /
                totalWeight, 4, MidpointRounding.AwayFromZero);
        // Exact remainder correction avoids RDLC's common extra-blank-page fault.
        widths[^1] = width - widths.Take(colCount - 1).Sum();

        columns.RemoveNodes();
        foreach (var w in widths)
            columns.Add(new XElement(Rdl + "TablixColumn",
                new XElement(Rdl + "Width",
                    w.ToString("0.####", CultureInfo.InvariantCulture) + "cm")));

        void Cells(XElement row, XElement sample, Func<int, string> value,
            string prefix)
        {
            var cellSet = Child(row, "TablixCells");
            cellSet.RemoveNodes();
            for (var i = 0; i < colCount; i++)
                cellSet.Add(CloneCell(sample, prefix + i, value(i)));
        }

        Cells(header, sampleHeader, i => i == 0
            ? (staffSalesOnly
                ? "=\"S.No.\" & vbLf & \"م\""
                : "=IIF(Parameters!IsRtl.Value, \"م / S.No.\", \"S.No. / م\")")
            : "=Parameters!MgmtHeading" + (i - 1) + ".Value", "MgmtH");
        Cells(detail, sampleDetail, i => i == 0
            ? (isStaffServiceDetail ? "=Fields!MgmtSerial.Value" : "=RowNumber(Nothing)")
            : "=Fields!MgmtCell" + (i - 1) + ".Value", "MgmtD");
        if (isStaffServiceDetail)
        {
            foreach (var cell in Child(detail, "TablixCells").Elements(Rdl + "TablixCell"))
            {
                var textbox = cell.Descendants(Rdl + "Textbox").First();
                var textStyle = Child(textbox.Descendants(Rdl + "TextRun").First(), "Style");
                Child(textStyle, "FontSize").AddAfterSelf(new XElement(Rdl + "FontWeight",
                    "=IIF(Fields!MgmtSubtotal.Value, \"Bold\", \"Normal\")"));
                Child(Child(textbox, "Style"), "Border").AddAfterSelf(
                    new XElement(Rdl + "BackgroundColor",
                        "=IIF(Fields!MgmtSubtotal.Value, \"#EAF2FA\", \"White\")"));
            }
        }

        if (report.ReportKey == "branch-wise-profitability")
        {
            // Scope compact layout to profitability only. A wider name cell
            // accommodates the full Arabic name and the English branch ID.
            // Reducing excessive base row height keeps the Total on the same
            // page when the actual content fits, rather than a mostly empty P2.
            Child(detail, "Height").Value = "0.57cm";
            Child(total, "Height").Value = "0.57cm";
            foreach (var cell in Child(detail, "TablixCells").Elements(Rdl + "TablixCell"))
            {
                var textbox = cell.Descendants(Rdl + "Textbox").FirstOrDefault();
                if (textbox is null) continue;
                var style = Child(textbox, "Style");
                foreach (var padding in new[] { "PaddingTop", "PaddingBottom" })
                    Child(style, padding).Value = "0.5pt";
                foreach (var size in textbox.Descendants(Rdl + "FontSize"))
                    size.Value = "7pt";
            }
            var branchNameIndex = Array.IndexOf(first.HeadingsEnglish, "Branch Name");
            if (branchNameIndex >= 0)
            {
                var nameCell = Child(detail, "TablixCells")
                    .Elements(Rdl + "TablixCell").ElementAt(branchNameIndex + 1);
                foreach (var size in nameCell.Descendants(Rdl + "FontSize"))
                    size.Value = "6.8pt";
            }
        }
        // Build a real RDLC merged Total cell, not a sequence of blank cells.
        // RDL requires placeholder TablixCell elements after a ColSpan.
        var totalCells = Child(total, "TablixCells");
        totalCells.RemoveNodes();
        var labelSpan = firstNumericIndex + 1; // +1 for S.No.
        var label = CloneCell(sampleTotal, "MgmtTotalLabel",
            "=IIF(Parameters!IsRtl.Value, \"الإجمالي\", \"Total\")");
        if (labelSpan > 1)
            Child(label, "CellContents").Add(new XElement(Rdl + "ColSpan", labelSpan));
        totalCells.Add(label);
        for (var i = 1; i < labelSpan; i++)
            totalCells.Add(new XElement(Rdl + "TablixCell"));
        // Profit totals sum recorded amounts; a margin must be recomputed
        // from grand profit / grand net sales, never by summing row percentages.
        var productCostIndex = Array.IndexOf(first.HeadingsEnglish, "Product Cost");
        var netSalesIndex = Array.IndexOf(first.HeadingsEnglish, "Net Sales");
        var profitIndex = Array.IndexOf(first.HeadingsEnglish, "Net Profit");
        var profitPercentIndex = Array.IndexOf(first.HeadingsEnglish, "Profit %");
        var isProfitability = report.ReportKey == "branch-wise-profitability";
        var isStaffAverageSummary = report.ReportKey == "staff-average-bill-value" &&
            report.ViewMode == "summary";
        var isStaffTargetSummary = report.ReportKey == "staff-target-vs-achievement" &&
            report.ViewMode == "summary";
        var missingProductCost = isProfitability && productCostIndex >= 0 &&
            rows.Any(r => r.Dashboard!.Cells[productCostIndex] == "N/A");
        var isSalesTarget = report.ReportKey is "sales-target-vs-achievement" or
            "sales-target-vs-achievement-staff-wise";
        var targetIndex = Array.IndexOf(first.HeadingsEnglish, "Target");
        var achievedIndex = Array.IndexOf(first.HeadingsEnglish, "Achieved");
        var differenceIndex = Array.IndexOf(first.HeadingsEnglish, "Difference");
        var targetPercentIndex = Array.IndexOf(first.HeadingsEnglish, "Achievement %");
        var statusIndex = Array.FindIndex(first.HeadingsEnglish,
            h => h is "Status" or "Target Status");
        var incompleteStaffScope = report.ReportKey == "sales-target-vs-achievement-staff-wise" &&
            statusIndex >= 0 && rows.Any(r =>
                r.Dashboard?.Cells[statusIndex] == "Scope mismatch");
        for (var i = firstNumericIndex; i < count; i++)
        {
            var unavailableField = missingProductCost &&
                (i == productCostIndex || i == profitIndex || i == profitPercentIndex);
            string expression;
            if (unavailableField)
                expression = "=\"N/A\"";
            else if (incompleteStaffScope &&
                     (i == targetIndex || i == differenceIndex || i == targetPercentIndex))
                expression = "=\"—\"";
            else if (isSalesTarget && i == differenceIndex)
            {
                var differenceSum = "Sum(Fields!MgmtAmount" + i + ".Value)";
                expression = "=IIF(" + differenceSum + " > 0, \"+\", \"\") & " +
                    "FormatNumber(" + differenceSum + ", Parameters!MgmtDigits" + i + ".Value)";
            }
            else if (isSalesTarget && i == targetPercentIndex &&
                     achievedIndex >= 0 && targetIndex >= 0)
            {
                var totalTarget = "Sum(Fields!MgmtAmount" + targetIndex + ".Value)";
                var totalAchieved = "Sum(Fields!MgmtAmount" + achievedIndex + ".Value)";
                expression = "=IIF(" + totalTarget + " = 0, \"0%\", " +
                    "FormatNumber(100 * " + totalAchieved + " / " +
                    "IIF(" + totalTarget + " = 0, 1, " + totalTarget +
                    "), 2) & \"%\")";
            }
            else if (isStaffAverageSummary && first.HeadingsEnglish[i] == "Avg. Net Sale / Invoice")
            {
                var invoices = "Sum(Fields!MgmtAmount2.Value)";
                var revenue = "Sum(Fields!MgmtAmount3.Value)";
                expression = "=IIF(" + invoices + " = 0, \"0.000\", FormatNumber(Fix((" +
                    revenue + " / IIF(" + invoices + " = 0, 1, " + invoices +
                    ")) * 1000) / 1000, 3))";
            }
            else if (isStaffTargetSummary && first.HeadingsEnglish[i] == "Avg. Unit Price")
            {
                var gross = rows.Sum(row => row.Dashboard?.WeightedNumerator ?? 0m);
                var quantity = rows.Sum(row => row.Dashboard?.WeightedDenominator ?? 0m);
                var average = quantity > 0m ? gross / quantity : 0m;
                expression = "=FormatNumber(" +
                    average.ToString("0.########################", CultureInfo.InvariantCulture) +
                    ", Parameters!MgmtDigits" + i + ".Value)";
            }
            else if (isProfitability && i == profitPercentIndex &&
                     netSalesIndex >= 0 && profitIndex >= 0)
            {
                var netTotal = "Sum(Fields!MgmtAmount" + netSalesIndex + ".Value)";
                var profitTotal = "Sum(Fields!MgmtAmount" + profitIndex + ".Value)";
                // The inner guard also prevents eager IIF division-by-zero.
                expression = "=IIF(" + netTotal + " = 0, \"N/A\", " +
                    "FormatNumber(100 * " + profitTotal + " / " +
                    "IIF(" + netTotal + " = 0, 1, " + netTotal +
                    "), 2) & \"%\")";
            }
            else
                expression = "=IIF(Parameters!MgmtSum" + i +
                    ".Value, FormatNumber(Sum(Fields!MgmtAmount" + i +
                    ".Value), Parameters!MgmtDigits" + i + ".Value), \"\")";
            totalCells.Add(CloneCell(sampleTotal, "MgmtTotalAmount" + i, expression));
        }

        var memberSet = Child(Child(table, "TablixColumnHierarchy"), "TablixMembers");
        memberSet.RemoveNodes();
        for (var i = 0; i < colCount; i++)
            memberSet.Add(new XElement(Rdl + "TablixMember"));

        var pageWidth = isStaffSales ? "18.5cm" : "27.2cm";
        Child(table, "Width").Value = pageWidth;
        Child(section, "Width").Value = pageWidth;
        var page = Child(section, "Page");
        Child(page, "PageWidth").Value = isStaffSales ? "21cm" : "29.7cm";
        Child(page, "PageHeight").Value = isStaffSales ? "29.7cm" : "21cm";
        Child(page, "LeftMargin").Value = "1.25cm";
        Child(page, "RightMargin").Value = "1.25cm";

        void WidthOf(string name, string newWidth)
        {
            var item = reportItems.Descendants()
                .FirstOrDefault(x => (string?)x.Attribute("Name") == name);
            if (item is not null) Child(item, "Width").Value = newWidth;
        }
        WidthOf("ReportSalonName", pageWidth);
        WidthOf("ReportTitleText", pageWidth);
        WidthOf("SalonHeaderRule", pageWidth);
        var branchLabel = reportItems.Descendants(Rdl + "Textbox")
            .First(x => (string?)x.Attribute("Name") == "BranchInfoText");
        Child(branchLabel, "Left").Value = isStaffSales ? "0.25cm" : "1cm";
        Child(branchLabel, "Width").Value = isStaffSales ? "8.35cm" : "12cm";
        if (isStaffSales)
        {
            Child(branchLabel, "Height").Value = "1.0cm";
            Child(table, "Top").Value = "4.1cm";
            Child(detail, "Height").Value = "0.6cm";
        }
        if (staffSalesOnly)
        {
            var detailsLayout = report.ViewMode == "details";
            Child(header, "Height").Value = detailsLayout ? "1.05cm" : "0.92cm";
            Child(detail, "Height").Value = detailsLayout ? "0.56cm" : "0.62cm";
            foreach (var row in new[] { header, detail })
            {
                var fontSize = detailsLayout ? "7.4pt" : "8pt";
                foreach (var size in Child(row, "TablixCells")
                    .Descendants(Rdl + "FontSize"))
                    size.Value = fontSize;
            }
        }
        var dates = reportItems.Descendants(Rdl + "Textbox")
            .First(x => (string?)x.Attribute("Name") == "PeriodInfoText");
        Child(dates, "Left").Value = isStaffSales ? "9cm" : "14cm";
        Child(dates, "Width").Value = isStaffSales ? "9cm" : "12cm";
        var footerPage = page.Descendants(Rdl + "Textbox")
            .FirstOrDefault(x => (string?)x.Attribute("Name") == "PageNumberText");
        if (footerPage is not null)
            Child(footerPage, "Left").Value = isStaffSales ? "14cm" : "22.8cm";

        var dataSet = document.Descendants(Rdl + "DataSet")
            .Single(x => (string?)x.Attribute("Name") == "TabularReportRows");
        var fields = Child(dataSet, "Fields");
        var parameterRoot = document.Descendants(Rdl + "ReportParameters").Single();
        for (var i = 0; i < count; i++)
        {
            fields.Add(new XElement(Rdl + "Field",
                new XAttribute("Name", "MgmtCell" + i),
                new XElement(Rdl + "DataField", "MgmtCell" + i),
                new XElement(Designer + "TypeName", "System.String")));
            fields.Add(new XElement(Rdl + "Field",
                new XAttribute("Name", "MgmtAmount" + i),
                new XElement(Rdl + "DataField", "MgmtAmount" + i),
                new XElement(Designer + "TypeName", "System.Decimal")));
            foreach (var (name, dataType) in new[]
            {
                ("MgmtHeading" + i, "String"), ("MgmtSum" + i, "Boolean"),
                ("MgmtDigits" + i, "Integer")
            })
                parameterRoot.Add(new XElement(Rdl + "ReportParameter",
                    new XAttribute("Name", name),
                    new XElement(Rdl + "DataType", dataType),
                    new XElement(Rdl + "Prompt", name)));
        }

        if (isStaffServiceDetail)
        {
            foreach (var (fieldName, typeName) in new[]
            {
                ("MgmtSerial", "System.String"), ("MgmtSubtotal", "System.Boolean")
            })
                fields.Add(new XElement(Rdl + "Field",
                    new XAttribute("Name", fieldName),
                    new XElement(Rdl + "DataField", fieldName),
                    new XElement(Designer + "TypeName", typeName)));
        }
        var dataset = new DataTable("TabularReportRows") { Locale = CultureInfo.InvariantCulture };
        // Preserve the existing template datasource contract.
        dataset.Columns.Add("KeyText", typeof(string));
        dataset.Columns.Add("LabelText", typeof(string));
        dataset.Columns.Add("DetailText", typeof(string));
        dataset.Columns.Add("CountText", typeof(int));
        dataset.Columns.Add("AuxiliaryText", typeof(string));
        dataset.Columns.Add("Value", typeof(decimal));
        dataset.Columns.Add("SecondaryValue", typeof(decimal));
        dataset.Columns.Add("CurrencyCode", typeof(string));
        for (var i = 0; i < count; i++)
        {
            dataset.Columns.Add("MgmtCell" + i, typeof(string));
            dataset.Columns.Add("MgmtAmount" + i, typeof(decimal));
        }
        if (isStaffServiceDetail)
        {
            dataset.Columns.Add("MgmtSerial", typeof(string));
            dataset.Columns.Add("MgmtSubtotal", typeof(bool));
        }
        var isArabic = string.Equals(language, "ar", StringComparison.OrdinalIgnoreCase);
        var serial = 0;
        foreach (var r in printedRows)
        {
            var values = new List<object> { r.Key, r.Label, r.Detail,
                r.Count, "", r.Value, r.SecondaryValue, report.CurrencyCode };
            for (var i = 0; i < count; i++)
            {
                var cell = r.Dashboard!.Cells[i];
                if (staffSalesOnly &&
                    (first.HeadingsEnglish[i] is "Employee Name" or "Service Name"))
                {
                    var parts = cell.Split(['\r', '\n'],
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    if (parts.Length == 2)
                        cell = isArabic ? parts[1] : parts[0];
                }
                if (isArabic && isSalesTarget &&
                    (first.HeadingsEnglish[i] is "Status" or "Target Status"))
                    cell = cell switch
                    {
                        "Achieved" => "محقق",
                        "Below target" => "أقل من الهدف",
                        "Zero Target" => "الهدف صفر",
                        "Scope mismatch" => "نطاق الفروع غير مكتمل",
                        "Target below 1 unit" => "الهدف اليومي ضئيل",
                        _ => cell
                    };
                values.Add(cell);
                values.Add(r.Dashboard.Totals[i] ?? 0m);
            }
            if (isStaffServiceDetail)
            {
                var subtotal = r.Key.StartsWith("staff-service-subtotal:",
                    StringComparison.Ordinal);
                values.Add(subtotal ? "" : (++serial).ToString(CultureInfo.InvariantCulture));
                values.Add(subtotal);
            }
            dataset.Rows.Add(values.ToArray());
        }

        using var output = new MemoryStream();
        document.Save(output);
        output.Position = 0;
        using var local = new LocalReport();
        local.LoadReportDefinition(output);
        branding.AddTo(local);
        local.DataSources.Add(new ReportDataSource("TabularReportRows", dataset));

        var arabicTitle = report.ReportKey switch
        {
            "daily-sales-summary" => "ملخص المبيعات اليومية",
            "monthly-sales-summary" => "ملخص المبيعات الشهرية",
            "branch-wise-sales-comparison" => "مقارنة المبيعات حسب الفرع",
            "daily-collection-report" => "تقرير التحصيل اليومي",
            "cash-card-knet-online-summary" => "ملخص المدفوعات النقدية والبطاقات وكي نت والإلكترونية",
            "top-performing-branches" => "الفروع الأعلى أداءً",
            "top-performing-staff" => "الموظفون الأعلى أداءً",
            "top-selling-services" => "الخدمات الأكثر مبيعاً",
            "branch-wise-profitability" => "الربحية حسب الفرع",
            "sales-target-vs-achievement" => "أهداف المبيعات والإنجاز حسب الفرع",
            "sales-target-vs-achievement-staff-wise" => "أهداف المبيعات والإنجاز حسب الموظف",
            "staff-sales-report" => "تقرير مبيعات الموظفين",
            "staff-wise-service-sales" => "مبيعات الخدمات حسب الموظف",
            "staff-performance-ranking" => "ترتيب أداء الموظفين",
            "staff-target-vs-achievement" => "الهدف مقابل الإنجاز للموظفين",
            "staff-average-bill-value" => "متوسط قيمة الفاتورة حسب الموظف",
            "staff-discount-given" => "الخصومات المقدمة حسب الموظف",
            "staff-wise-daily-collection" => "التحصيل اليومي حسب الموظف",
            "staff-customer-count" => "عدد العملاء حسب الموظف",
            _ => ""
        };
        var englishTitle = title;
        var bilingualTitle = englishTitle + (arabicTitle.Length > 0 ? " / " + arabicTitle : "");
        var staffTitle = englishTitle +
            (report.ViewMode == "details" ? " - Details" : " - Summary") +
            "\n" + arabicTitle +
            (report.ViewMode == "details" ? " - تفاصيل" : " - ملخص");
        var staffFilters = selectedFilters;
        var staffBranch = staffSalesOnly &&
            string.Equals(report.BranchDisplay, "All Branches",
                StringComparison.OrdinalIgnoreCase)
            ? "All Branches / كل الفروع" : report.BranchDisplay ?? "All Branches / كل الفروع";
        var digits = Math.Clamp(report.CurrencyDecimalDigits, 0, 4);
        var parameters = new List<ReportParameter>();
        foreach (var param in parameterRoot.Elements(Rdl + "ReportParameter"))
        {
            var name = (string?)param.Attribute("Name") ?? "";
            var value = name switch
            {
                "ReportTitle" => staffSalesOnly ? staffTitle :
                    bilingualTitle + " - " + (report.ViewMode == "details"
                        ? "Details / تفاصيل" : "Summary / ملخص"),
                "KeyHeading" => "Date / التاريخ",
                "BranchLabel" => "Branch / الفرع",
                "BranchValue" => (staffSalesOnly ? staffBranch : report.BranchDisplay ?? "All Branches") +
                    (isStaffSales ? "\n" + (selectedFilters.Length > 0
                        ? (staffSalesOnly ? staffFilters : selectedFilters)
                        : (staffSalesOnly ? "Employee / الموظف: All / الكل"
                            : "Staff / الموظف: All / الكل")) : ""),
                "FromLabel" => "From / من",
                "FromValue" => report.From.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                "ToLabel" => "To / إلى",
                "ToValue" => report.To.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                "GeneratedByText" => printedBy,
                "CurrencyDecimalDigits" => digits.ToString(CultureInfo.InvariantCulture),
                "CurrencyCode" => report.CurrencyCode,
                "IsRtl" => isArabic ? "True" : "False",
                "Language" => isArabic ? "ar" : "en",
                _ => " "
            };
            if (name.StartsWith("MgmtHeading", StringComparison.Ordinal) &&
                int.TryParse(name["MgmtHeading".Length..], out var headingIndex))
                value = staffSalesOnly
                    ? first.HeadingsEnglish[headingIndex] + "\n" + first.HeadingsArabic[headingIndex]
                    : (isArabic ? first.HeadingsArabic : first.HeadingsEnglish)[headingIndex] +
                        "\n" + (isArabic ? first.HeadingsEnglish : first.HeadingsArabic)[headingIndex];
            if (name.StartsWith("MgmtSum", StringComparison.Ordinal) &&
                int.TryParse(name["MgmtSum".Length..], out var sumIndex))
                value = first.Totals[sumIndex].HasValue ? "True" : "False";
            if (name.StartsWith("MgmtDigits", StringComparison.Ordinal) &&
                int.TryParse(name["MgmtDigits".Length..], out var digitsIndex))
                value = isStaffAverageSummary &&
                    first.HeadingsEnglish[digitsIndex] == "Avg. Net Sale / Invoice"
                    ? "3" : first.HeadingsEnglish[digitsIndex] is
                    "Invoice Count" or "Invoices" or "Unique Customers" or
                    "Registered Customers" or "Walk-in Invoices" or
                    "Transactions" or "Txn Count" or "Records" or "Service Lines" or
                    "Discounted Invoices" or "Staff Count"
                    ? "0" : first.HeadingsEnglish[digitsIndex] == "Service Qty"
                        ? "3" : digits.ToString(CultureInfo.InvariantCulture);
            parameters.Add(new ReportParameter(name, value));
        }
        local.SetParameters(parameters);
        return local.Render("PDF");
    }
}
