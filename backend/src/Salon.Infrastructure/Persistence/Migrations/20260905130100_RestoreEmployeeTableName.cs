using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20260905130100_RestoreEmployeeTableName")]
public sealed class RestoreEmployeeTableName : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropUniqueConstraint(
            name: "AK_services_id_salon_id",
            table: "services");
        migrationBuilder.Sql(
            "EXEC sp_rename N'[dbo].[AK_services_id_salon_id_pre_branch_availability]', " +
            "N'AK_services_id_salon_id', N'OBJECT';");
        migrationBuilder.RenameTable(name: "employee_profiles", newName: "employees");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(name: "employees", newName: "employee_profiles");
        migrationBuilder.Sql(
            "EXEC sp_rename N'[dbo].[AK_services_id_salon_id]', " +
            "N'AK_services_id_salon_id_pre_branch_availability', N'OBJECT';");
        migrationBuilder.AddUniqueConstraint(
            name: "AK_services_id_salon_id",
            table: "services",
            columns: new[] { "id", "salon_id" });
    }
}
