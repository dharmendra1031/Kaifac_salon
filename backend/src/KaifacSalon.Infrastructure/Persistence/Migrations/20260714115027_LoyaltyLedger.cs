using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LoyaltyLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loyalty_accounts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    current_points = table.Column<long>(type: "bigint", nullable: false),
                    last_transaction_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_accounts", x => x.id);
                    table.UniqueConstraint("AK_loyalty_accounts_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_loyalty_accounts_current_points", "[current_points] >= 0");
                    table.ForeignKey(
                        name: "FK_loyalty_accounts_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    loyalty_account_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    reverses_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    transaction_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    points_delta = table.Column<long>(type: "bigint", nullable: false),
                    balance_before = table.Column<long>(type: "bigint", nullable: false),
                    balance_after = table.Column<long>(type: "bigint", nullable: false),
                    source_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reference_type = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    reference_id = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    idempotency_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_transactions", x => x.id);
                    table.UniqueConstraint("AK_loyalty_transactions_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_loyalty_transactions_balance", "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [points_delta]");
                    table.CheckConstraint("ck_loyalty_transactions_points_range", "[points_delta] BETWEEN -1000000000 AND 1000000000 AND [points_delta] <> 0");
                    table.CheckConstraint("ck_loyalty_transactions_reversal", "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_loyalty_transactions_source", "[source_type] IN ('MANUAL', 'POS', 'SYSTEM', 'MIGRATION')");
                    table.CheckConstraint("ck_loyalty_transactions_type_delta", "([transaction_type] = 'EARN' AND [points_delta] > 0) OR ([transaction_type] IN ('REDEEM', 'EXPIRE') AND [points_delta] < 0) OR ([transaction_type] IN ('ADJUSTMENT', 'REVERSAL') AND [points_delta] <> 0)");
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id",
                        columns: x => new { x.loyalty_account_id, x.salon_id },
                        principalTable: "loyalty_accounts",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id",
                        columns: x => new { x.reverses_transaction_id, x.salon_id },
                        principalTable: "loyalty_transactions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_accounts_customer_id_salon_id",
                table: "loyalty_accounts",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_accounts_salon_id_customer_id",
                table: "loyalty_accounts",
                columns: new[] { "salon_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_accounts_salon_id_last_transaction_at_utc",
                table: "loyalty_accounts",
                columns: new[] { "salon_id", "last_transaction_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_branch_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_customer_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_salon_id_branch_id_occurred_at_utc",
                table: "loyalty_transactions",
                columns: new[] { "salon_id", "branch_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_salon_id_customer_id_occurred_at_utc",
                table: "loyalty_transactions",
                columns: new[] { "salon_id", "customer_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_salon_id_idempotency_key",
                table: "loyalty_transactions",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_salon_id_reverses_transaction_id",
                table: "loyalty_transactions",
                columns: new[] { "salon_id", "reverses_transaction_id" },
                unique: true,
                filter: "[reverses_transaction_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_salon_id_transaction_type_occurred_at_utc",
                table: "loyalty_transactions",
                columns: new[] { "salon_id", "transaction_type", "occurred_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loyalty_transactions");

            migrationBuilder.DropTable(
                name: "loyalty_accounts");
        }
    }
}
