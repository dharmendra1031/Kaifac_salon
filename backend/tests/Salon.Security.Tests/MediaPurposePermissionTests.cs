using Salon.Api.Endpoints.Media;
using Xunit;

namespace Salon.Security.Tests;

public sealed class MediaPurposePermissionTests
{
    [Fact]
    public void PackageUpload_RequiresPackagesManage_NotServicesManage()
    {
        Assert.False(MediaEndpoints.IsPurposeAuthorized("package", ["services.manage"]));
        Assert.True(MediaEndpoints.IsPurposeAuthorized("package", ["packages.manage"]));
        Assert.True(MediaEndpoints.IsPurposeAuthorized("package", ["services.manage", "packages.manage"]));
    }

    [Fact]
    public void EmployeeAndCustomerUploads_KeepTheirDedicatedManagePermissions()
    {
        Assert.True(MediaEndpoints.IsPurposeAuthorized("employee", ["employees.manage"]));
        Assert.True(MediaEndpoints.IsPurposeAuthorized("customer", ["customers.manage"]));
        Assert.False(MediaEndpoints.IsPurposeAuthorized("employee", ["customers.manage"]));
        Assert.False(MediaEndpoints.IsPurposeAuthorized("customer", ["employees.manage"]));
    }

    [Fact]
    public void PurposeUpload_RejectsUnknownPurposeOrMissingPermission()
    {
        Assert.False(MediaEndpoints.IsPurposeAuthorized("invalid-purpose", ["services.manage", "packages.manage"]));
        Assert.False(MediaEndpoints.IsPurposeAuthorized("package", []));
        Assert.False(MediaEndpoints.IsPurposeAuthorized("package", ["packages.view"]));
        Assert.True(MediaEndpoints.IsPurposeAuthorized("PACKAGE", ["PACKAGES.MANAGE"]));
    }
}
