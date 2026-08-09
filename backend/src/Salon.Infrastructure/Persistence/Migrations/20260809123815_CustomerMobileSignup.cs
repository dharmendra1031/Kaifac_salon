using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerMobileSignup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_signup_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    default_branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    code_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    failed_attempt_count = table.Column<int>(type: "int", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    verified_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    registration_token_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    consumed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_signup_challenges", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_signup_challenges_branches_default_branch_id_salon_id",
                        columns: x => new { x.default_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_signup_challenges_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_customer_signup_challenges_default_branch_id_salon_id",
                table: "customer_signup_challenges",
                columns: new[] { "default_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_signup_challenges_salon_id_mobile_normalized",
                table: "customer_signup_challenges",
                columns: new[] { "salon_id", "mobile_normalized" },
                filter: "[consumed_at_utc] IS NULL AND [revoked_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customer_signup_challenges_salon_id_mobile_normalized_created_at_utc",
                table: "customer_signup_challenges",
                columns: new[] { "salon_id", "mobile_normalized", "created_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "customer_signup_challenges");
        }
    }
}
