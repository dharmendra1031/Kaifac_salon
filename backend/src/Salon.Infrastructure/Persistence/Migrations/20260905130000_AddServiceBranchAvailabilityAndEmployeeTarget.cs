using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(SalonDbContext))]
    [Migration("20260905130000_AddServiceBranchAvailabilityAndEmployeeTarget")]
    public partial class AddServiceBranchAvailabilityAndEmployeeTarget : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "target",
                table: "employee_profiles",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "ck_employee_profiles_target",
                table: "employee_profiles",
                sql: "[target] >= 0");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_services_id_salon_id",
                table: "services",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.CreateTable(
                name: "branch_service_availabilities",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_service_availabilities", x => x.id);
                    table.ForeignKey(
                        name: "FK_branch_service_availabilities_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_service_availabilities_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_availabilities_branch_id_salon_id",
                table: "branch_service_availabilities",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_availabilities_service_id_salon_id",
                table: "branch_service_availabilities",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_availabilities_salon_id_branch_id_service_id",
                table: "branch_service_availabilities",
                columns: new[] { "salon_id", "branch_id", "service_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            // Existing services pehle salon-wide the. Migration ke samay unhe har active
            // branch me enable karke current production behavior preserve karte hain.
            migrationBuilder.Sql(
                """
                INSERT INTO [branch_service_availabilities]
                    ([salon_id], [branch_id], [service_id], [created_at_utc], [updated_at_utc],
                     [version_number], [created_by_user_id], [updated_by_user_id], [is_active], [deleted_at_utc])
                SELECT
                    s.[salon_id], b.[id], s.[id], SYSUTCDATETIME(), NULL,
                    1, NULL, NULL, CAST(1 AS bit), NULL
                FROM [services] s
                INNER JOIN [branches] b
                    ON b.[salon_id] = s.[salon_id]
                   AND b.[is_active] = 1
                   AND b.[deleted_at_utc] IS NULL
                WHERE s.[deleted_at_utc] IS NULL;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "branch_service_availabilities");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_services_id_salon_id",
                table: "services");

            migrationBuilder.DropCheckConstraint(
                name: "ck_employee_profiles_target",
                table: "employee_profiles");

            migrationBuilder.DropColumn(
                name: "target",
                table: "employee_profiles");
        }
    }
}
