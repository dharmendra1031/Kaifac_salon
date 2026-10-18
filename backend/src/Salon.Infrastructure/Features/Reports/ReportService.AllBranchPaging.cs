using Salon.Application.Features.Reports;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    // These queries already collect all explicitly authorized branches. Calling
    // them per branch would duplicate their result rows.
    private static readonly HashSet<string> NativeAllBranchSummaryKeys =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales", "sales-summary", "invoice-wise-sales",
            "net-sales-vs-gross-sales", "branch-performance",
            "branch-product-sales", "new-customer-by-branch", "branch-customer-count",
            "branch-staff-performance", "branch-inventory", "branch-stock-movement",
            "branch-stock-valuation", "branch-wise-discount", "branch-wise-payment-method",
            "branch-collection-report", "branch-service-performance",
            "branch-wise-appointment", "branch-wise-purchase",
            "branch-wise-membership", "branch-wise-package",
            "branch-new-vs-existing-customers", "branch-wise-activity",
            "customer-master-report", "customer-birthday-report"
        };

    private static readonly HashSet<string> NativeAllBranchDetailKeys =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "daily-sales", "sales-summary", "invoice-wise-sales", "customer-wise-sales",
            "net-sales-vs-gross-sales", "branch-performance",
            "new-customer-by-branch", "branch-collection-report",
            "branch-wise-payment-method", "branch-service-performance",
            "customer-birthday-report"
        };

    private static readonly HashSet<string> SalonWideSnapshotKeys =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "customer-master-report", "customer-birthday-report"
        };

    // Each branch is queried using the existing authorized branch report path,
    // retaining the original business filters and calculations. This avoids
    // leaking rows across branch access and preserves paging without loading
    // the entire salon's transactions into memory.
    private async Task<TabularReportResult> GetAllBranchPagedReportAsync(
        string reportKey,
        DateOnly from,
        DateOnly to,
        DateTime asOfUtc,
        int page,
        int pageSize,
        CancellationToken token,
        ReportFilterSelection filters,
        bool details)
    {
        var branches = await GetFilteredAuthorizedReportBranchesAsync(null, token);
        var totalCount = 0;
        var offset = ((long)page - 1) * pageSize;
        var resultRows = new List<TabularReportRowResult>(pageSize);

        foreach (var branch in branches)
        {
            Task<TabularReportResult> GetPage(int branchPage, int branchPageSize) =>
                details
                    ? GetSalesDetailReportAsync(reportKey, from, to, asOfUtc,
                        branchPage, branchPageSize, token, branch.BranchId, filters)
                    : GetTabularReportAsync(reportKey, from, to, asOfUtc,
                        branchPage, branchPageSize, token, branch.BranchId, filters);

            var first = await GetPage(1, 1);
            var count = first.TotalCount;
            totalCount = checked(totalCount + count);

            if (offset >= count)
            {
                offset -= count;
                continue;
            }

            if (resultRows.Count == pageSize)
            {
                offset = 0;
                continue;
            }

            var branchOffset = (int)offset;
            offset = 0;
            var branchLabel = branch.Code + " - " + branch.Name;

            while (branchOffset < count && resultRows.Count < pageSize)
            {
                const int batchSize = 200;
                var branchPage = (branchOffset / batchSize) + 1;
                var relativeOffset = branchOffset % batchSize;
                var batch = await GetPage(branchPage, batchSize);
                var selected = batch.Rows
                    .Skip(relativeOffset)
                    .Take(pageSize - resultRows.Count)
                    .ToArray();

                if (selected.Length == 0)
                    break;

                foreach (var row in selected)
                {
                    resultRows.Add(row with
                    {
                        Key = branch.BranchId + ":" + row.Key,
                        Detail = branchLabel + " · " + row.Detail,
                        Sales = row.Sales is null
                            ? null
                            : row.Sales with { Branch = branchLabel }
                    });
                }
                branchOffset += selected.Length;
            }
        }

        return new TabularReportResult(
            reportKey, details ? "details" : "summary", 0, from, to,
            asOfUtc, branches[0].CurrencyCode, branches[0].CurrencyDigits,
            page, pageSize, totalCount, resultRows, "All Branches");
    }
}
