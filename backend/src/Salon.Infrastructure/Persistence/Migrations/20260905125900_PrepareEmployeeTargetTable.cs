using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20260905125900_PrepareEmployeeTargetTable")]
public sealed class PrepareEmployeeTargetTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // The next shared migration was generated with the former table name.
        migrationBuilder.RenameTable(name: "employees", newName: "employee_profiles");
        migrationBuilder.Sql(
            "EXEC sp_rename N'[dbo].[AK_services_id_salon_id]', " +
            "N'AK_services_id_salon_id_pre_branch_availability', N'OBJECT';");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "EXEC sp_rename N'[dbo].[AK_services_id_salon_id_pre_branch_availability]', " +
            "N'AK_services_id_salon_id', N'OBJECT';");
        migrationBuilder.RenameTable(name: "employee_profiles", newName: "employees");
    }
}
