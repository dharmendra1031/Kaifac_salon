namespace Salon.Application.Features.Administration;

public static class AdministrationPermissionPrerequisites
{
    private static readonly IReadOnlyDictionary<string, string[]> RequiredByPermission =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["branches.manage"] = ["branches.view"],
            ["users.manage"] = ["users.view"],
            ["customers.manage"] = ["customers.view"],
            ["services.manage"] = ["services.view"],
            ["appointments.manage"] = ["appointments.view"],
            ["appointments.assign_employee"] = ["appointments.view", "appointments.manage"],
            ["appointments.complete"] = ["appointments.view"],
            ["appointments.cancel"] = ["appointments.view"],
            ["pos.create_sale"] = ["pos.view"],
            ["pos.apply_discount"] = ["pos.view", "pos.create_sale"],
            ["pos.refund"] = ["pos.view"],
            ["pos.void"] = ["pos.view"],
            ["products.manage"] = ["products.view"],
            ["inventory.adjust"] = ["inventory.view"],
            ["inventory.transfer"] = ["inventory.view"],
            ["purchase.manage"] = ["purchase.view"],
            ["purchase.approve"] = ["purchase.view"],
            ["purchase.receive"] = ["purchase.view"],
            ["employees.manage"] = ["employees.view"],
            ["attendance.manage"] = ["attendance.view"],
            ["commission.manage"] = ["commission.view"],
            ["payroll.manage"] = ["payroll.view"],
            ["payroll.approve"] = ["payroll.view"],
            ["loyalty.adjust"] = ["loyalty.view"],
            ["membership.manage"] = ["membership.view"],
            ["reports.export"] = ["reports.view"],
        };

    public static IReadOnlyCollection<string> GetRequired(string permissionCode) =>
        RequiredByPermission.TryGetValue(permissionCode, out var required)
            ? required
            : Array.Empty<string>();
}
