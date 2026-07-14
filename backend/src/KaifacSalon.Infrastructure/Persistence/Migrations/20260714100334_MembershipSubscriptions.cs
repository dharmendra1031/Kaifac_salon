using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MembershipSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_customers_id_salon_id",
                table: "customers",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.CreateTable(
                name: "membership_subscriptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    membership_plan_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    renewed_from_subscription_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    plan_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    plan_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    plan_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    plan_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    purchased_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    paid_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    validity_days_snapshot = table.Column<int>(type: "int", nullable: false),
                    discount_percentage_snapshot = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    purchase_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_subscriptions", x => x.id);
                    table.UniqueConstraint("AK_membership_subscriptions_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_membership_subscriptions_cancellation", "([cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL) OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)");
                    table.CheckConstraint("ck_membership_subscriptions_dates", "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");
                    table.CheckConstraint("ck_membership_subscriptions_discount", "[discount_percentage_snapshot] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_membership_subscriptions_paid_amount", "[paid_amount] = [purchased_price]");
                    table.CheckConstraint("ck_membership_subscriptions_plan_price", "[plan_price_snapshot] >= 0");
                    table.CheckConstraint("ck_membership_subscriptions_purchased_price", "[purchased_price] >= 0");
                    table.CheckConstraint("ck_membership_subscriptions_validity_days", "[validity_days_snapshot] BETWEEN 1 AND 3650");
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_branches_purchase_branch_id_salon_id",
                        columns: x => new { x.purchase_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_membership_plans_membership_plan_id_salon_id",
                        columns: x => new { x.membership_plan_id, x.salon_id },
                        principalTable: "membership_plans",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id",
                        columns: x => new { x.renewed_from_subscription_id, x.salon_id },
                        principalTable: "membership_subscriptions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_customer_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_membership_plan_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "membership_plan_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_branch_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_customer_id_start_date_expiry_date",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "customer_id", "start_date", "expiry_date" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_membership_plan_id_purchase_date",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "membership_plan_id", "purchase_date" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_purchase_branch_id_purchase_date",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "purchase_branch_id", "purchase_date" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_renewed_from_subscription_id",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "renewed_from_subscription_id" },
                unique: true,
                filter: "[renewed_from_subscription_id] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "membership_subscriptions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customers_id_salon_id",
                table: "customers");
        }
    }
}
