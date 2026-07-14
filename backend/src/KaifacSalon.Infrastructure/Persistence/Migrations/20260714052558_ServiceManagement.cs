using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ServiceManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_categories",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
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
                    table.PrimaryKey("PK_service_categories", x => x.id);
                    table.UniqueConstraint("AK_service_categories_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_service_categories_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.ForeignKey(
                        name: "FK_service_categories_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_category_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    duration_minutes = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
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
                    table.PrimaryKey("PK_services", x => x.id);
                    table.CheckConstraint("ck_services_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_services_duration_minutes", "[duration_minutes] BETWEEN 5 AND 720");
                    table.CheckConstraint("ck_services_price", "[price] >= 0");
                    table.ForeignKey(
                        name: "FK_services_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_services_service_categories_service_category_id_salon_id",
                        columns: x => new { x.service_category_id, x.salon_id },
                        principalTable: "service_categories",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_service_categories_is_active_deleted_at_utc",
                table: "service_categories",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_service_categories_salon_id_code",
                table: "service_categories",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_service_categories_salon_id_display_order_name_english",
                table: "service_categories",
                columns: new[] { "salon_id", "display_order", "name_english" });

            migrationBuilder.CreateIndex(
                name: "IX_services_is_active_deleted_at_utc",
                table: "services",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_services_salon_id_code",
                table: "services",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_services_salon_id_service_category_id_display_order_name_english",
                table: "services",
                columns: new[] { "salon_id", "service_category_id", "display_order", "name_english" });

            migrationBuilder.CreateIndex(
                name: "IX_services_service_category_id_salon_id",
                table: "services",
                columns: new[] { "service_category_id", "salon_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "services");

            migrationBuilder.DropTable(
                name: "service_categories");
        }
    }
}
