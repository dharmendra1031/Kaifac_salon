using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

public partial class AlignSetupSchemaSnapshot : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(name: "branch_service_availabilities", newName: "branch_service_availability");
        migrationBuilder.RenameIndex(name: "IX_branch_service_availabilities_branch_id_salon_id", table: "branch_service_availability", newName: "IX_branch_service_availability_branch_id_salon_id");
        migrationBuilder.RenameIndex(name: "IX_branch_service_availabilities_service_id_salon_id", table: "branch_service_availability", newName: "IX_branch_service_availability_service_id_salon_id");
        migrationBuilder.RenameIndex(name: "IX_branch_service_availabilities_salon_id_branch_id_service_id", table: "branch_service_availability", newName: "IX_branch_service_availability_salon_id_branch_id_service_id");

        RenameConstraint(migrationBuilder, "PK_branch_service_availabilities", "PK_branch_service_availability");
        RenameConstraint(migrationBuilder, "FK_branch_service_availabilities_branches_branch_id_salon_id", "FK_branch_service_availability_branches_branch_id_salon_id");
        RenameConstraint(migrationBuilder, "FK_branch_service_availabilities_services_service_id_salon_id", "FK_branch_service_availability_services_service_id_salon_id");

        migrationBuilder.CreateIndex(
            name: "IX_branch_service_availability_is_active_deleted_at_utc",
            table: "branch_service_availability",
            columns: new[] { "is_active", "deleted_at_utc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_branch_service_availability_is_active_deleted_at_utc", table: "branch_service_availability");

        RenameConstraint(migrationBuilder, "PK_branch_service_availability", "PK_branch_service_availabilities");
        RenameConstraint(migrationBuilder, "FK_branch_service_availability_branches_branch_id_salon_id", "FK_branch_service_availabilities_branches_branch_id_salon_id");
        RenameConstraint(migrationBuilder, "FK_branch_service_availability_services_service_id_salon_id", "FK_branch_service_availabilities_services_service_id_salon_id");

        migrationBuilder.RenameIndex(name: "IX_branch_service_availability_branch_id_salon_id", table: "branch_service_availability", newName: "IX_branch_service_availabilities_branch_id_salon_id");
        migrationBuilder.RenameIndex(name: "IX_branch_service_availability_service_id_salon_id", table: "branch_service_availability", newName: "IX_branch_service_availabilities_service_id_salon_id");
        migrationBuilder.RenameIndex(name: "IX_branch_service_availability_salon_id_branch_id_service_id", table: "branch_service_availability", newName: "IX_branch_service_availabilities_salon_id_branch_id_service_id");
        migrationBuilder.RenameTable(name: "branch_service_availability", newName: "branch_service_availabilities");
    }

    private static void RenameConstraint(MigrationBuilder migrationBuilder, string currentName, string newName)
    {
        migrationBuilder.Sql($"EXEC sp_rename N'[dbo].[{currentName}]', N'{newName}', N'OBJECT';");
    }
}
