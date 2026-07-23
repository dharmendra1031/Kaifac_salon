using KaifacSalon.Application.Features.Reports;
using System.Globalization;
using System.Text;

namespace KaifacSalon.Api.Endpoints.Reports;

public static class ReportEndpoints
{
    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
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
}
