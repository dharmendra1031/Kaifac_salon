using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cash_register_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    cashier_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    opened_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    opening_float_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    closed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cash_received_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    cash_change_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    cash_refund_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    expected_cash_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    declared_cash_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    variance_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    approval_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    approval_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_register_sessions", x => x.id);
                    table.CheckConstraint("ck_cash_register_sessions_approval", "[approval_status] IN ('NOT_REQUIRED','PENDING','APPROVED')");
                    table.CheckConstraint("ck_cash_register_sessions_opening_float", "[opening_float_amount] >= 0");
                    table.CheckConstraint("ck_cash_register_sessions_status", "[status] IN ('OPEN','CLOSED')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_cash_register_sessions_salon_id_branch_id_cashier_user_id_status",
                table: "cash_register_sessions",
                columns: new[] { "salon_id", "branch_id", "cashier_user_id", "status" },
                unique: true,
                filter: "[status] = 'OPEN'");

            migrationBuilder.CreateIndex(
                name: "IX_cash_register_sessions_salon_id_branch_id_opened_at_utc",
                table: "cash_register_sessions",
                columns: new[] { "salon_id", "branch_id", "opened_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_sessions");
        }
    }
}
