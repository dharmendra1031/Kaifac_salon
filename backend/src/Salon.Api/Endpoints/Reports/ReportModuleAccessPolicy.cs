using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Infrastructure.Features.Configuration;

namespace Salon.Api.Endpoints.Reports;

/// <summary>
/// Reject disabled feature reports at the actual data/export/PDF boundary, not only in the catalog UI.
/// </summary>
public static class ReportModuleAccessPolicy
{
    private static readonly IReadOnlyDictionary<string, string> CategoryModules =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["branch-reports"] = "MULTI_BRANCH",
            ["staff-reports"] = "EMPLOYEES",
            ["appointment-reports"] = "APPOINTMENTS",
            ["service-reports"] = "SERVICES",
            ["product-retail-reports"] = "PRODUCTS",
            ["inventory-reports"] = "INVENTORY",
            ["purchase-reports"] = "PURCHASE",
            ["membership-reports"] = "MEMBERSHIP",
            ["package-reports"] = "PACKAGES",
            ["marketing-reports"] = "MARKETING"
        };

    // Cross-category reports cannot bypass their feature module through a dashboard/sales alias.
    private static readonly IReadOnlyDictionary<string, string[]> AdditionalReportModules =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["branch-wise-sales-comparison"] = ["MULTI_BRANCH"],
            ["branch-performance"] = ["MULTI_BRANCH"],
            ["top-performing-branches"] = ["MULTI_BRANCH"],
            ["top-selling-services"] = ["SERVICES"],
            ["top-selling-products"] = ["PRODUCTS"],
            ["product-wise-sales"] = ["PRODUCTS"],
            ["product-performance"] = ["PRODUCTS"],
            ["staff-wise-sales"] = ["EMPLOYEES"],
            ["top-performing-staff"] = ["EMPLOYEES"],
            ["customer-loyalty-points"] = ["LOYALTY"],
            ["customer-membership-status"] = ["MEMBERSHIP"],
            ["customer-membership-expiry"] = ["MEMBERSHIP"],
            ["customer-wise-product-purchase"] = ["PRODUCTS"],
            ["branch-inventory"] = ["MULTI_BRANCH", "INVENTORY"],
            ["branch-stock-movement"] = ["MULTI_BRANCH", "INVENTORY"],
            ["branch-stock-valuation"] = ["MULTI_BRANCH", "INVENTORY"],
            ["branch-product-sales"] = ["MULTI_BRANCH", "PRODUCTS"],
            ["branch-service-performance"] = ["MULTI_BRANCH", "SERVICES"],
            ["branch-wise-appointment"] = ["MULTI_BRANCH", "APPOINTMENTS"],
            ["branch-wise-product-sales"] = ["MULTI_BRANCH", "PRODUCTS"],
            ["staff-product-sales"] = ["EMPLOYEES", "PRODUCTS"],
        };

    public static bool IsReportAllowed(string? reportKey, IReadOnlySet<string> enabledModules)
    {
        if (string.IsNullOrWhiteSpace(reportKey)) return false;

        // Only advertised report keys are callable; aliases must be resolved from the catalog first.
        var categories = ReportCatalog.All
            .Where(category => category.Reports.Any(report =>
                report.IsAvailable && string.Equals(report.Key, reportKey, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        if (categories.Length == 0) return false;

        if (AdditionalReportModules.TryGetValue(reportKey, out var requiredModules) &&
            requiredModules.Any(module => !enabledModules.Contains(module)))
            return false;

        return categories.Any(category =>
            !CategoryModules.TryGetValue(category.Key, out var module) || enabledModules.Contains(module));
    }

    public static IReadOnlyCollection<ReportCategoryResult> GetAvailableCatalog(IReadOnlySet<string> modules) =>
        ReportCatalog.All
            .Where(category =>
                !CategoryModules.TryGetValue(category.Key, out var requiredModule) ||
                modules.Contains(requiredModule))
            .Select(category =>
            {
                // Setup placeholders still belong to their category and must not leak
                // disabled-feature navigation. Available reports get an additional key gate.
                var visible = category.Reports
                    .Where(report => !report.IsAvailable || IsReportAllowed(report.Key, modules))
                    .ToArray();
                return category with { Reports = visible };
            })
            .Where(category => category.Reports.Count > 0)
            .ToArray();

    public static RouteHandlerBuilder RequireAvailableReportModule(this RouteHandlerBuilder route,
        string? fixedReportKey = null) =>
        route.AddEndpointFilter(async (context, next) =>
        {
            var key = fixedReportKey ?? Convert.ToString(context.HttpContext.Request.RouteValues["reportKey"]);
            if (string.IsNullOrWhiteSpace(key))
                key = context.HttpContext.Request.Query["reportKey"].ToString();
            var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUserContext>();
            if (currentUser.SalonId is not long salonId ||
                currentUser.BranchId is not long currentBranchId)
                return Results.Unauthorized();

            // ReportService performs independent branch authorization. Module visibility must
            // match the report's requested branch, not a different branch's settings.
            var branchId = currentBranchId;
            var branchQuery = context.HttpContext.Request.Query["branchId"].ToString();
            if (long.TryParse(branchQuery, out var requestedBranch) && requestedBranch > 0)
                branchId = requestedBranch;

            var resolver = context.HttpContext.RequestServices.GetRequiredService<ModuleAccessResolver>();
            var modules = await resolver.GetEnabledModuleCodesAsync(
                salonId, branchId, context.HttpContext.RequestAborted);

            return IsReportAllowed(key, modules) ? await next(context) : Results.NotFound();
        });
}
