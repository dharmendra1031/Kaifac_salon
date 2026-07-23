using KaifacSalon.Application.Features.Reports;
using System.Globalization;
using System.Text;

namespace KaifacSalon.Api.Endpoints.Reports;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/reports/catalog", () => Results.Ok(ReportCatalog.All))
            .WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/detail/{reportKey}", async (string reportKey, DateOnly? from, DateOnly? to, int? page, int? pageSize, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetTabularReportAsync(reportKey, from.Value, to.Value, page ?? 1, pageSize ?? 25, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/export/{reportKey}", async (string reportKey, DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try
            {
                var csv = new StringBuilder();
                switch (reportKey)
                {
                    case "sales-summary":
                        var sales = await service.GetOperationalAsync(from.Value, to.Value, token); csv.Append("Date,Invoices,Gross Sales,Discounts,Tax,Refunds,Net Sales\r\n");
                        foreach (var row in sales.DailySales) AppendCsv(csv, row.Date, row.InvoiceCount, row.GrossSales, row.Discounts, row.Tax, row.Refunds, row.NetSales); break;
                    case "branch-performance":
                        var branches = await service.GetBranchPerformanceAsync(from.Value, to.Value, token); csv.Append("Branch Code,Branch Name,Currency,Invoices,Gross Sales,Discounts,Tax,Refunds,Net Sales\r\n");
                        foreach (var row in branches.Rows) AppendCsv(csv, row.BranchCode, row.BranchName, row.CurrencyCode, row.InvoiceCount, row.GrossSales, row.Discounts, row.Tax, row.Refunds, row.NetSales); break;
                    case "tax-summary":
                        var tax = await service.GetTaxSummaryAsync(from.Value, to.Value, token); csv.Append("Code,English Name,Arabic Name,Rate,Taxable Amount,Tax Amount,Lines\r\n");
                        foreach (var row in tax.Rows) AppendCsv(csv, row.ComponentCode, row.ComponentNameEnglish, row.ComponentNameArabic, row.RatePercentage, row.TaxableAmount, row.TaxAmount, row.LineCount); break;
                    case "discount-performance":
                        var discounts = await service.GetDiscountPerformanceAsync(from.Value, to.Value, token); csv.Append("Adjustment Type,Invoices,Adjustments,Discount Amount\r\n");
                        foreach (var row in discounts.Rows) AppendCsv(csv, row.AdjustmentType, row.InvoiceCount, row.AdjustmentCount, row.DiscountAmount); break;
                    case "payment-reconciliation":
                        var payments = await service.GetPaymentReconciliationAsync(from.Value, to.Value, token); csv.Append("Method Code,Method Name,Collections,Collected Amount,Refunds,Refunded Amount,Net Collected\r\n");
                        foreach (var row in payments.Rows) AppendCsv(csv, row.MethodCode, row.MethodName, row.CollectionCount, row.CollectedAmount, row.RefundCount, row.RefundedAmount, row.NetCollected); break;
                    case "refund-reconciliation":
                        var refunds = await service.GetRefundReconciliationAsync(from.Value, to.Value, token); csv.Append("Date,Refunds,Refunded Amount,Affected Invoices\r\n");
                        foreach (var row in refunds.Rows) AppendCsv(csv, row.Date, row.RefundCount, row.RefundedAmount, row.InvoiceCount); break;
                    case "sales-performance":
                        var performance = await service.GetSalesPerformanceAsync(from.Value, to.Value, token); csv.Append("Type,Code,Name,Quantity,Gross Sales,Discounts,Net Sales\r\n");
                        foreach (var row in performance.Rows) AppendCsv(csv, row.Type, row.Code, row.Name, row.Quantity, row.GrossSales, row.Discounts, row.NetSales); break;
                    default:
                        csv.Append("Key,Label,Detail,Count,Value,Secondary Value\r\n"); var page = 1;
                        while (true)
                        {
                            var result = await service.GetTabularReportAsync(reportKey, from.Value, to.Value, page, 200, token);
                            foreach (var row in result.Rows) AppendCsv(csv, row.Key, row.Label, row.Detail, row.Count, row.Value, row.SecondaryValue);
                            if (page * result.PageSize >= result.TotalCount) break; page++;
                        }
                        break;
                }
                return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8", $"{reportKey}-{from:yyyyMMdd}-{to:yyyyMMdd}.csv");
            }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => { policy.RequireClaim("permission", ReportPermissionCodes.View); policy.RequireClaim("permission", ReportPermissionCodes.Export); });

        endpoints.MapGet("/api/reports/payment-reconciliation", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetPaymentReconciliationAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/refund-reconciliation", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetRefundReconciliationAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/sales-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetSalesPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/branch-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetBranchPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/tax-summary", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetTaxSummaryAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/discount-performance", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetDiscountPerformanceAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/operational", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try { return Results.Ok(await service.GetOperationalAsync(from.Value, to.Value, token)); }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
            catch (KeyNotFoundException) { return Results.NotFound(); }
        }).WithTags("Reports").RequireAuthorization(policy => policy.RequireClaim("permission", ReportPermissionCodes.View));

        endpoints.MapGet("/api/reports/operational/export", async (DateOnly? from, DateOnly? to, IReportService service, CancellationToken token) =>
        {
            if (from is null || to is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["From and to dates are required."] });
            try
            {
                var report = await service.GetOperationalAsync(from.Value, to.Value, token);
                var csv = new StringBuilder("Date,Invoices,Gross Sales,Discounts,Tax,Refunds,Net Sales\r\n");
                foreach (var row in report.DailySales)
                    csv.Append(row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.InvoiceCount).Append(',').Append(row.GrossSales.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.Discounts.ToString(CultureInfo.InvariantCulture)).Append(',').Append(row.Tax.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(row.Refunds.ToString(CultureInfo.InvariantCulture)).Append(',').Append(row.NetSales.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
                return Results.File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv; charset=utf-8",
                    $"sales-{report.BranchCode}-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.csv");
            }
            catch (ArgumentException exception) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = [exception.Message] }); }
        }).WithTags("Reports").RequireAuthorization(policy =>
        {
            policy.RequireClaim("permission", ReportPermissionCodes.View);
            policy.RequireClaim("permission", ReportPermissionCodes.Export);
        });
        return endpoints;
    }

    private static void AppendCsv(StringBuilder csv, params object?[] values)
    {
        csv.AppendJoin(',', values.Select(CsvValue));
        csv.Append("\r\n");
    }

    private static string CsvValue(object? value)
    {
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        if (text.Length > 0 && text[0] is '=' or '+' or '-' or '@') text = "'" + text;
        return $"\"{text.Replace("\"", "\"\"")}\"";
    }
}
