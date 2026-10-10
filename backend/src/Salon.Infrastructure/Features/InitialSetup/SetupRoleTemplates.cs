using Salon.Domain.Entities;
using Salon.Application.Features.InitialSetup;

namespace Salon.Infrastructure.Features.InitialSetup;

internal static class SetupRoleTemplates
{
    private sealed record Template(string Code, string Name, string Description, string[] Permissions);

    private static readonly Template[] Templates =
    [
        new("BRANCH_MANAGER", "Branch Manager", "Branch operations and staff management.",
            ["branches.view", "customers.view", "customers.manage", "services.view", "appointments.view",
             "appointments.manage", "appointments.assign_employee", "appointments.complete", "appointments.cancel",
             "pos.view", "pos.create_sale", "pos.apply_discount", "pos.refund", "pos.void",
             "products.view", "inventory.view", "employees.view", "employees.manage", "attendance.view",
             "reports.view"]),
        new("RECEPTIONIST", "Receptionist", "Customer reception and appointment scheduling.",
            ["customers.view", "customers.manage", "services.view", "appointments.view",
             "appointments.manage", "appointments.assign_employee", "appointments.cancel", "employees.view"]),
        new("SERVICE_STAFF", "Stylist / Service Staff", "Employee-linked service account; booking access requires a dedicated own-bookings permission.", []),
        new("INVENTORY_MANAGER", "Inventory Manager", "Products, stock, purchases and branch transfers.",
            ["products.view", "products.manage", "inventory.view", "inventory.adjust", "inventory.transfer",
             "purchase.view", "purchase.manage", "purchase.receive", "branches.view"]),
        new("ACCOUNTANT", "Accountant", "Financial and payroll review.",
            ["reports.view", "reports.export", "payroll.view", "commission.view", "purchase.view"]),
        new("HR_PAYROLL_MANAGER", "HR / Payroll Manager", "Employees, attendance, commission and payroll preparation.",
            ["employees.view", "employees.manage", "attendance.view", "attendance.manage",
             "commission.view", "commission.manage", "payroll.view", "payroll.manage"])
    ];

    public static IReadOnlyCollection<Role> Create(long salonId, long ownerUserId,
        IReadOnlyDictionary<string, Permission> permissionsByCode)
    {
        var missing = Templates.SelectMany(item => item.Permissions).Distinct()
            .Where(code => !permissionsByCode.ContainsKey(code)).ToArray();
        if (missing.Length > 0)
            throw new InitialSetupConfigurationException(
                $"Starter role permission(s) are missing: {string.Join(", ", missing)}. Run the foundation seed before setup.");

        return Templates.Select(template => new Role
        {
            SalonId = salonId,
            Code = template.Code,
            Name = template.Name,
            Description = template.Description,
            CreatedByUserId = ownerUserId,
            Permissions = template.Permissions.Select(code => new RolePermission
            {
                PermissionId = permissionsByCode[code].Id
            }).ToList()
        }).ToArray();
    }
}
