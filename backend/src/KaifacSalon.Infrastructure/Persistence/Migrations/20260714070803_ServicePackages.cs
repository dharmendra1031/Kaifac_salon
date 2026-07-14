using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ServicePackages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_services_id_salon_id",
                table: "services",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_branches_id_salon_id",
                table: "branches",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.CreateTable(
                name: "branch_service_price_overrides",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_branch_service_price_overrides", x => x.id);
                    table.CheckConstraint("ck_branch_service_price_overrides_dates", "[effective_to] IS NULL OR [effective_to] >= [effective_from]");
                    table.CheckConstraint("ck_branch_service_price_overrides_price", "[price] >= 0");
                    table.ForeignKey(
                        name: "FK_branch_service_price_overrides_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_service_price_overrides_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_packages",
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
                    table.PrimaryKey("PK_service_packages", x => x.id);
                    table.UniqueConstraint("AK_service_packages_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_service_packages_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_service_packages_price", "[price] >= 0");
                    table.CheckConstraint("ck_service_packages_validity_days", "[validity_days] BETWEEN 1 AND 3650");
                    table.ForeignKey(
                        name: "FK_service_packages_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_service_packages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    available_from = table.Column<DateOnly>(type: "date", nullable: true),
                    available_to = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_branch_service_packages", x => x.id);
                    table.CheckConstraint("ck_branch_service_packages_dates", "[available_to] IS NULL OR [available_from] IS NULL OR [available_to] >= [available_from]");
                    table.CheckConstraint("ck_branch_service_packages_price", "[override_price] IS NULL OR [override_price] >= 0");
                    table.ForeignKey(
                        name: "FK_branch_service_packages_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_service_packages_service_packages_service_package_id_salon_id",
                        columns: x => new { x.service_package_id, x.salon_id },
                        principalTable: "service_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_package_items",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    allowed_quantity = table.Column<int>(type: "int", nullable: false),
                    validity_days_override = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_service_package_items", x => x.id);
                    table.CheckConstraint("ck_service_package_items_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_service_package_items_quantity", "[allowed_quantity] BETWEEN 1 AND 999");
                    table.CheckConstraint("ck_service_package_items_validity_override", "[validity_days_override] IS NULL OR [validity_days_override] BETWEEN 1 AND 3650");
                    table.ForeignKey(
                        name: "FK_service_package_items_service_packages_service_package_id_salon_id",
                        columns: x => new { x.service_package_id, x.salon_id },
                        principalTable: "service_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_service_package_items_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_packages_branch_id_salon_id",
                table: "branch_service_packages",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_packages_is_active_deleted_at_utc",
                table: "branch_service_packages",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_packages_salon_id_branch_id_service_package_id",
                table: "branch_service_packages",
                columns: new[] { "salon_id", "branch_id", "service_package_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_packages_service_package_id_salon_id",
                table: "branch_service_packages",
                columns: new[] { "service_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_price_overrides_branch_id_salon_id",
                table: "branch_service_price_overrides",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_price_overrides_is_active_deleted_at_utc",
                table: "branch_service_price_overrides",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_from",
                table: "branch_service_price_overrides",
                columns: new[] { "salon_id", "branch_id", "service_id", "effective_from" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_price_overrides_salon_id_branch_id_service_id_effective_to",
                table: "branch_service_price_overrides",
                columns: new[] { "salon_id", "branch_id", "service_id", "effective_to" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_service_price_overrides_service_id_salon_id",
                table: "branch_service_price_overrides",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_service_package_items_is_active_deleted_at_utc",
                table: "service_package_items",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_service_package_items_salon_id_service_package_id_display_order",
                table: "service_package_items",
                columns: new[] { "salon_id", "service_package_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "IX_service_package_items_salon_id_service_package_id_service_id",
                table: "service_package_items",
                columns: new[] { "salon_id", "service_package_id", "service_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_service_package_items_service_id_salon_id",
                table: "service_package_items",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_service_package_items_service_package_id_salon_id",
                table: "service_package_items",
                columns: new[] { "service_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_service_packages_is_active_deleted_at_utc",
                table: "service_packages",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_service_packages_salon_id_code",
                table: "service_packages",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_service_packages_salon_id_display_order_name_english",
                table: "service_packages",
                columns: new[] { "salon_id", "display_order", "name_english" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "branch_service_packages");

            migrationBuilder.DropTable(
                name: "branch_service_price_overrides");

            migrationBuilder.DropTable(
                name: "service_package_items");

            migrationBuilder.DropTable(
                name: "service_packages");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_services_id_salon_id",
                table: "services");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_branches_id_salon_id",
                table: "branches");
        }
    }
}
