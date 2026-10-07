using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AuditModelSync20261007 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM dbo.service_categories
                    WHERE deleted_at_utc IS NULL
                    GROUP BY salon_id, name_arabic HAVING COUNT(*) > 1
                ) OR EXISTS (
                    SELECT 1 FROM dbo.service_categories
                    WHERE deleted_at_utc IS NULL
                    GROUP BY salon_id, name_english HAVING COUNT(*) > 1
                ) OR EXISTS (
                    SELECT 1 FROM dbo.branches
                    WHERE deleted_at_utc IS NULL
                    GROUP BY salon_id, name HAVING COUNT(*) > 1
                )
                    THROW 51000, 'Duplicate branch or service category names must be resolved before this migration.', 1;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_service_categories_salon_id_name_arabic",
                table: "service_categories",
                columns: new[] { "salon_id", "name_arabic" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_service_categories_salon_id_name_english",
                table: "service_categories",
                columns: new[] { "salon_id", "name_english" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_branches_salon_id_name",
                table: "branches",
                columns: new[] { "salon_id", "name" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_service_categories_salon_id_name_arabic",
                table: "service_categories");

            migrationBuilder.DropIndex(
                name: "IX_service_categories_salon_id_name_english",
                table: "service_categories");

            migrationBuilder.DropIndex(
                name: "IX_branches_salon_id_name",
                table: "branches");
        }
    }
}
