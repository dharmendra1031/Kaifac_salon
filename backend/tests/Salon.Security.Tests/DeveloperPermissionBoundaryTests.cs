using Salon.Application.Common.Security;
using Xunit;

namespace Salon.Security.Tests;

public sealed class DeveloperPermissionBoundaryTests
{
    [Theory]
    [InlineData("developer.modules.manage")]
    [InlineData("DEVELOPER.diagnostics.view")]
    [InlineData("Developer.licence.manage")]
    public void TechnicalPermission_IsReserved(string code) =>
        Assert.True(DeveloperPermissionBoundary.IsReserved(code));

    [Theory]
    [InlineData("settings.modules.manage")]
    [InlineData("appointments.view")]
    [InlineData("pos.create_sale")]
    [InlineData("reports.view")]
    public void ExistingBusinessPermission_RemainsAvailable(string code) =>
        Assert.False(DeveloperPermissionBoundary.IsReserved(code));
}
