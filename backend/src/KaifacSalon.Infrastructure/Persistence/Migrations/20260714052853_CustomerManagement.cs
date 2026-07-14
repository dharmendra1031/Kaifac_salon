using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    full_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    whats_app_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    email_normalized = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    gender = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: true),
                    preferred_language_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    address_line1 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    address_line2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    locality = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    administrative_area = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    postal_code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    last_visit_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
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
                    table.PrimaryKey("PK_customers", x => x.id);
                    table.CheckConstraint("ck_customers_gender", "[gender] IS NULL OR [gender] IN ('MALE', 'FEMALE', 'OTHER', 'PREFER_NOT_TO_SAY')");
                    table.CheckConstraint("ck_customers_mobile_normalized", "LEN([mobile_normalized]) BETWEEN 1 AND 30 AND [mobile_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'");
                    table.CheckConstraint("ck_customers_whatsapp_normalized", "[whats_app_normalized] IS NULL OR (LEN([whats_app_normalized]) BETWEEN 1 AND 30 AND [whats_app_normalized] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%')");
                    table.ForeignKey(
                        name: "FK_customers_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customers_is_active_deleted_at_utc",
                table: "customers",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_code",
                table: "customers",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_date_of_birth",
                table: "customers",
                columns: new[] { "salon_id", "date_of_birth" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_email_normalized",
                table: "customers",
                columns: new[] { "salon_id", "email_normalized" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_full_name",
                table: "customers",
                columns: new[] { "salon_id", "full_name" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_last_visit_at_utc",
                table: "customers",
                columns: new[] { "salon_id", "last_visit_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_salon_id_mobile_normalized",
                table: "customers",
                columns: new[] { "salon_id", "mobile_normalized" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customers");
        }
    }
}
