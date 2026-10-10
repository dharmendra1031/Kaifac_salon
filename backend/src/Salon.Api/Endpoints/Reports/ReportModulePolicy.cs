using Salon.Application.Features.Reports;

namespace Salon.Api.Endpoints.Reports;

/// <summary>
/// Maps report categories to their required optional/core business module.
/// UI filtering and direct report execution must use the same policy.
/// </summary>
public static class ReportModulePolicy
{
    private static readonly IReadOnlyDictionary<string, string> RequiredModules =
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

    public static bool IsCategoryEnabled(string categoryKey, IReadOnlySet<string> enabledModules) =>
        !RequiredModules.TryGetValue(categoryKey, out var requiredModule) ||
        enabledModules.Contains(requiredModule);

    public static bool IsReportEnabled(string reportKey, IReadOnlySet<string> enabledModules)
    {
        var category = ReportCatalog.All.FirstOrDefault(group =>
            group.Reports.Any(report =>
                string.Equals(report.Key, reportKey, StringComparison.OrdinalIgnoreCase)));

        // Let the report service reject unknown keys; this method only enforces module access.
        return category is null || IsCategoryEnabled(category.Key, enabledModules);
    }
}
