using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MembershipPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "membership_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    validity_days = table.Column<int>(type: "int", nullable: false),
                    discount_percentage = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_plans", x => x.id);
                    table.UniqueConstraint("AK_membership_plans_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_membership_plans_discount", "[discount_percentage] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_membership_plans_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_membership_plans_price", "[price] >= 0");
                    table.CheckConstraint("ck_membership_plans_validity_days", "[validity_days] BETWEEN 1 AND 3650");
                    table.ForeignKey(
                        name: "FK_membership_plans_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_membership_plans",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    membership_plan_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_membership_plans", x => x.id);
                    table.CheckConstraint("ck_branch_membership_plans_price", "[override_price] IS NULL OR [override_price] >= 0");
                    table.ForeignKey(
                        name: "FK_branch_membership_plans_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_membership_plans_membership_plans_membership_plan_id_salon_id",
                        columns: x => new { x.membership_plan_id, x.salon_id },
                        principalTable: "membership_plans",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_branch_id_salon_id",
                table: "branch_membership_plans",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_is_active_deleted_at_utc",
                table: "branch_membership_plans",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_membership_plan_id_salon_id",
                table: "branch_membership_plans",
                columns: new[] { "membership_plan_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_salon_id_branch_id_membership_plan_id",
                table: "branch_membership_plans",
                columns: new[] { "salon_id", "branch_id", "membership_plan_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_is_active_deleted_at_utc",
                table: "membership_plans",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_salon_id_code",
                table: "membership_plans",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_salon_id_display_order_name_english",
                table: "membership_plans",
                columns: new[] { "salon_id", "display_order", "name_english" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "branch_membership_plans");

            migrationBuilder.DropTable(
                name: "membership_plans");
        }
    }
}
