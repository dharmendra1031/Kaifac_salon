using Salon.Application.Features.Reports;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ReportDetailCatalogTests
{
    [Theory]
    [InlineData("daily-sales-summary")]
    [InlineData("branch-wise-sales-comparison")]
    [InlineData("payment-method-summary")]
    [InlineData("staff-wise-sales")]
    public void SupportedAliasesAdvertiseDetailView(string key)
    {
        var report = ReportCatalog.All.SelectMany(group => group.Reports)
            .First(item => item.Key == key);

        Assert.True(report.SupportsDetails);
    }

    [Theory]
    [InlineData("daily-closing-report")]
    [InlineData("current-stock-report")]
    public void ReportsWithoutDetailQueryDoNotAdvertiseDetailView(string key)
    {
        var report = ReportCatalog.All.SelectMany(group => group.Reports)
            .First(item => item.Key == key);

        Assert.False(report.SupportsDetails);
    }
}
