using Salon.Api.Endpoints.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ReportModuleAccessPolicyTests
{
    private static HashSet<string> Modules(params string[] modules) =>
        new(modules, StringComparer.OrdinalIgnoreCase);

    [Theory]
    [InlineData("daily-sales")]
    [InlineData("invoice-wise-sales")]
    [InlineData("payment-collection-report")]
    public void CoreSalesReports_AreVisible_WhenOptionalModulesAreOff(string key)
    {
        Assert.True(ReportModuleAccessPolicy.IsReportAllowed(key, Modules()));
    }

    [Theory]
    [InlineData("membership-sold", "MEMBERSHIP")]
    [InlineData("customer-membership-status", "MEMBERSHIP")]
    [InlineData("package-sales", "PACKAGES")]
    [InlineData("customer-loyalty-points", "LOYALTY")]
    [InlineData("product-wise-sales", "PRODUCTS")]
    [InlineData("top-selling-products", "PRODUCTS")]
    [InlineData("branch-wise-sales-comparison", "MULTI_BRANCH")]
    public void OptionalReports_AreBlockedUnlessTheirModuleIsEnabled(string key, string module)
    {
        Assert.False(ReportModuleAccessPolicy.IsReportAllowed(key, Modules()));
        Assert.True(ReportModuleAccessPolicy.IsReportAllowed(key, Modules(module)));
    }

    [Fact]
    public void BranchInventory_NeedsBothBranchAndInventoryModules()
    {
        Assert.False(ReportModuleAccessPolicy.IsReportAllowed("branch-inventory", Modules()));
        Assert.False(ReportModuleAccessPolicy.IsReportAllowed("branch-inventory", Modules("MULTI_BRANCH")));
        Assert.False(ReportModuleAccessPolicy.IsReportAllowed("branch-inventory", Modules("INVENTORY")));
        Assert.True(ReportModuleAccessPolicy.IsReportAllowed(
            "branch-inventory", Modules("MULTI_BRANCH", "INVENTORY")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("disabled-test-report")]
    [InlineData("branch-profit-loss")]
    public void UnknownOrNotYetImplementedReports_AreNotCallable(string key)
    {
        Assert.False(ReportModuleAccessPolicy.IsReportAllowed(
            key, Modules("MULTI_BRANCH", "PRODUCTS", "INVENTORY", "MEMBERSHIP", "PACKAGES")));
    }

    [Fact]
    public void DisabledOptionalModuleReports_AreNotAdvertisedInAvailableCatalog()
    {
        var catalog = ReportModuleAccessPolicy.GetAvailableCatalog(Modules());
        Assert.DoesNotContain(catalog.SelectMany(group => group.Reports),
            report => report.Key == "membership-sold");
        Assert.DoesNotContain(catalog.SelectMany(group => group.Reports),
            report => report.Key == "product-wise-sales");
        Assert.Contains(catalog.SelectMany(group => group.Reports),
            report => report.Key == "daily-sales");
    }
}
