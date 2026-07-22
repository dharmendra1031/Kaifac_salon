using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5PosPaymentModelSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id_service_package_id",
                table: "customer_package_balances");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id_service_package_id_service_id",
                table: "customer_package_balances");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id_servi~",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id~",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id_customer_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustment_allocations_salon_invoices_invoice_id_salon_id",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_customer_packages_customer_package_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_loyalty_transactions_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_membership_subscriptions_membership_subscription_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_line_tax_components_tax_components_tax_component_id_tax_scheme_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_line_tax_components_tax_schemes_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id",
                table: "membership_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_invoice_id",
                table: "sales_return_lines");

            migrationBuilder.DropIndex(
                name: "IX_salon_invoices_salon_id_appointment_id",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_balance",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_draft_state",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_nonnegative_totals",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_posted_identity",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_posting",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_settled_posting",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_settlement",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_settlement_amounts",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_status",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_void_state",
                table: "salon_invoices");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_sales_returns_id_salon_id_invoice_id",
                table: "sales_returns");

            migrationBuilder.DropIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_amounts",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_posting",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_void",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_history_transition",
                table: "sales_return_status_history");

            migrationBuilder.DropIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_invoice_id",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_amounts",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_quantities",
                table: "sales_return_lines");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id",
                table: "membership_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id",
                table: "loyalty_transactions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id",
                table: "loyalty_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_event",
                table: "invoice_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_transition",
                table: "invoice_status_history");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_invoice_id_status",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_payment_number",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_provider_code_snapshot_provider_reference",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_cash",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_lifecycle",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_number",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_pending_method",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_source",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payment_history_from",
                table: "invoice_payment_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payment_history_to",
                table: "invoice_payment_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_amounts",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_product_cost",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_product_cost_amounts",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_reference",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_tax_components_tax_component_id_tax_scheme_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_tax_components_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_amounts",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_source",
                table: "invoice_line_tax_components");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_employees_salon_id_invoice_line_id_is_primary",
                table: "invoice_line_employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_employees_contribution",
                table: "invoice_line_employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_amount",
                table: "invoice_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_percentage",
                table: "invoice_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_source",
                table: "invoice_adjustments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_adjustment_allocations_invoice_id_salon_id",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_packages_id_salon_id_customer_id",
                table: "customer_packages");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_packages_id_salon_id_service_package_id",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_amounts",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_cancellation",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_dates",
                table: "customer_packages");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id_customer_package_id_customer_package_balance_id_customer_id_service_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id_service_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id_customer_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id_customer_package_balance_id_custome~",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_occurred_at_utc",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_idempotency_key",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_reverses_transaction_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_usage_balance",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_usage_return_source",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_package_balances_id_salon_id_customer_package_id_service_id",
                table: "customer_package_balances");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id_service_package_id",
                table: "customer_package_balances");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id_service_package_id_service_id",
                table: "customer_package_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_balances",
                table: "customer_package_balances");

            migrationBuilder.DropColumn(
                name: "to_status",
                table: "invoice_status_history");

            migrationBuilder.DropColumn(
                name: "refund_source_type",
                table: "invoice_payments");

            migrationBuilder.DropColumn(
                name: "notes",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "rate_percentage_snapshot",
                table: "invoice_line_tax_components");

            migrationBuilder.DropColumn(
                name: "employee_name_snapshot",
                table: "invoice_line_employees");

            migrationBuilder.DropColumn(
                name: "service_package_id",
                table: "customer_package_balances");

            migrationBuilder.RenameColumn(
                name: "status",
                table: "salon_invoices",
                newName: "commercial_status");

            migrationBuilder.RenameIndex(
                name: "IX_salon_invoices_salon_id_branch_id_local_business_date_status",
                table: "salon_invoices",
                newName: "IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status");

            migrationBuilder.RenameColumn(
                name: "from_status",
                table: "invoice_status_history",
                newName: "to_settlement_status");

            migrationBuilder.RenameColumn(
                name: "provider_reference",
                table: "invoice_payments",
                newName: "provider_transaction_id");

            migrationBuilder.RenameColumn(
                name: "masked_display_data",
                table: "invoice_payments",
                newName: "masked_display_value");

            migrationBuilder.RenameColumn(
                name: "tax_scheme_id",
                table: "invoice_line_tax_components",
                newName: "updated_by_user_id");

            migrationBuilder.RenameColumn(
                name: "tax_component_id",
                table: "invoice_line_tax_components",
                newName: "source_tax_scheme_id");

            migrationBuilder.RenameColumn(
                name: "membership_subscription_id",
                table: "invoice_adjustments",
                newName: "source_membership_subscription_id");

            migrationBuilder.RenameColumn(
                name: "loyalty_transaction_id",
                table: "invoice_adjustments",
                newName: "source_loyalty_transaction_id");

            migrationBuilder.RenameColumn(
                name: "customer_package_id",
                table: "invoice_adjustments",
                newName: "source_customer_package_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_source_membership_subscription_id_salon_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_source_loyalty_transaction_id_salon_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_customer_package_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_source_customer_package_id_salon_id");

            migrationBuilder.AlterColumn<string>(
                name: "source",
                table: "salon_invoices",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "guest_name",
                table: "salon_invoices",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "completion_idempotency_key",
                table: "salon_invoices",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "return_number",
                table: "sales_returns",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "sales_returns",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "reason",
                table: "sales_return_lines",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "branch_id",
                table: "sales_return_lines",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "sales_return_lines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "display_order",
                table: "sales_return_lines",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by_user_id",
                table: "sales_return_lines",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "purchase_invoice_line_type",
                table: "membership_subscriptions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "from_commercial_status",
                table: "invoice_status_history",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "from_settlement_status",
                table: "invoice_status_history",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "to_commercial_status",
                table: "invoice_status_history",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "payment_number",
                table: "invoice_payments",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "method_name_snapshot",
                table: "invoice_payments",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "metadata_json",
                table: "invoice_payments",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "invoice_payments",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "external_reference",
                table: "invoice_payments",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "provider_transaction_id",
                table: "invoice_payments",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "masked_display_value",
                table: "invoice_payments",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AddColumn<int>(
                name: "currency_decimal_digits_snapshot",
                table: "invoice_payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "initiated_at_utc",
                table: "invoice_payments",
                type: "datetime2(6)",
                precision: 6,
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AlterColumn<string>(
                name: "unit_of_measure_snapshot",
                table: "invoice_lines",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AddColumn<Guid>(
                name: "item_reference_id",
                table: "invoice_lines",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "invoice_line_tax_components",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "source_tax_component_id",
                table: "invoice_line_tax_components",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tax_rate_percentage",
                table: "invoice_line_tax_components",
                type: "decimal(7,4)",
                precision: 7,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "contribution_value",
                table: "invoice_line_employees",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(7,4)",
                oldPrecision: 7,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "invoice_line_employees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "employee_name_arabic_snapshot",
                table: "invoice_line_employees",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "employee_name_english_snapshot",
                table: "invoice_line_employees",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by_user_id",
                table: "invoice_line_employees",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "invoice_adjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by_user_id",
                table: "invoice_adjustments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_user_id",
                table: "invoice_adjustment_allocations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by_user_id",
                table: "invoice_adjustment_allocations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "package_name_english_snapshot",
                table: "customer_packages",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "package_name_arabic_snapshot",
                table: "customer_packages",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AddColumn<int>(
                name: "validity_days_snapshot",
                table: "customer_packages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "customer_package_usage_transactions",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_service_package_items_id_salon_id",
                table: "service_package_items",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "id", "salon_id", "customer_id", "membership_plan_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "id", "salon_id", "loyalty_account_id", "customer_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_loyalty_accounts_id_salon_id_customer_id",
                table: "loyalty_accounts",
                columns: new[] { "id", "salon_id", "customer_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id",
                table: "invoice_lines",
                columns: new[] { "id", "salon_id", "invoice_id", "line_type", "item_reference_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "id", "salon_id", "customer_package_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_appointment_services_id_salon_id_appointment_id_service_id",
                table: "appointment_services",
                columns: new[] { "id", "salon_id", "appointment_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_appointment_id",
                table: "salon_invoices",
                columns: new[] { "salon_id", "appointment_id" },
                unique: true,
                filter: "[appointment_id] IS NOT NULL AND [commercial_status] <> 'VOIDED'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_adjustment_limits",
                table: "salon_invoices",
                sql: "[line_adjustment_amount] + [invoice_adjustment_amount] <= [gross_amount]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_commercial_status",
                table: "salon_invoices",
                sql: "[commercial_status] IN ('DRAFT','POSTED','VOIDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_customer_snapshots",
                table: "salon_invoices",
                sql: "[customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_draft_state",
                table: "salon_invoices",
                sql: "[commercial_status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [settlement_status] = 'UNPAID')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_identity",
                table: "salon_invoices",
                sql: "[commercial_status] = 'DRAFT' OR [customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_payment_totals",
                table: "salon_invoices",
                sql: "[refunded_amount] <= [paid_amount] AND [balance_due_amount] = [grand_total_amount] - [paid_amount]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_posted_state",
                table: "salon_invoices",
                sql: "[commercial_status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_settlement_status",
                table: "salon_invoices",
                sql: "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_settlement_totals",
                table: "salon_invoices",
                sql: "([settlement_status] = 'UNPAID' AND [commercial_status] = 'DRAFT' AND [paid_amount] = 0 AND [refunded_amount] = 0) OR ([settlement_status] = 'PAID' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = [paid_amount])");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_totals_nonnegative",
                table: "salon_invoices",
                sql: "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_void_state",
                table: "salon_invoices",
                sql: "([commercial_status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL) OR ([commercial_status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_zero_total",
                table: "salon_invoices",
                sql: "[grand_total_amount] <> 0 OR ([paid_amount] = 0 AND ([commercial_status] = 'DRAFT' OR [settlement_status] = 'PAID'))");

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_invoice_id_status",
                table: "sales_returns",
                columns: new[] { "salon_id", "invoice_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns",
                columns: new[] { "salon_id", "return_number" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_amounts",
                table: "sales_returns",
                sql: "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_idempotency",
                table: "sales_returns",
                sql: "([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_posted_state",
                table: "sales_returns",
                sql: "[status] <> 'POSTED' OR [posted_at_utc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_void_state",
                table: "sales_returns",
                sql: "([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_status_history_from_status",
                table: "sales_return_status_history",
                sql: "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_status_history_to_status",
                table: "sales_return_status_history",
                sql: "[to_status] IN ('DRAFT','POSTED','VOIDED')");

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_salon_id_invoice_id_invoice_line_id",
                table: "sales_return_lines",
                columns: new[] { "salon_id", "invoice_id", "invoice_line_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_amounts",
                table: "sales_return_lines",
                sql: "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_display_order",
                table: "sales_return_lines",
                sql: "[display_order] BETWEEN 0 AND 9999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_quantity",
                table: "sales_return_lines",
                sql: "[returned_quantity] > 0 AND [restock_quantity] BETWEEN 0 AND [returned_quantity]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_restock",
                table: "sales_return_lines",
                sql: "[disposition] = 'RESTOCK' OR [restock_quantity] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id", "purchase_invoice_line_type", "membership_plan_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id", "customer_id", "membership_plan_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions",
                sql: "([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = 'MEMBERSHIP')");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "loyalty_account_id", "customer_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions",
                sql: "([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = 'POS' AND [transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_commercial_status",
                table: "invoice_status_history",
                sql: "([from_commercial_status] IS NULL OR [from_commercial_status] IN ('DRAFT','POSTED','VOIDED')) AND ([to_commercial_status] IS NULL OR [to_commercial_status] IN ('DRAFT','POSTED','VOIDED'))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_dimension",
                table: "invoice_status_history",
                sql: "([event_type] = 'COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL) OR ([event_type] = 'SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_event_type",
                table: "invoice_status_history",
                sql: "[event_type] IN ('COMMERCIAL','SETTLEMENT')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_settlement_status",
                table: "invoice_status_history",
                sql: "([from_settlement_status] IS NULL OR [from_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND ([to_settlement_status] IS NULL OR [to_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_external_reference_direction",
                table: "invoice_payments",
                columns: new[] { "salon_id", "external_reference", "direction" },
                unique: true,
                filter: "[external_reference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_invoice_id_status_direction",
                table: "invoice_payments",
                columns: new[] { "salon_id", "invoice_id", "status", "direction" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_parent_payment_id",
                table: "invoice_payments",
                columns: new[] { "salon_id", "parent_payment_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_payment_number",
                table: "invoice_payments",
                columns: new[] { "salon_id", "payment_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction",
                table: "invoice_payments",
                columns: new[] { "salon_id", "provider_code_snapshot", "provider_transaction_id", "direction" },
                unique: true,
                filter: "[provider_transaction_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_sales_return_id",
                table: "invoice_payments",
                columns: new[] { "salon_id", "sales_return_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_cash",
                table: "invoice_payments",
                sql: "([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR (NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_cash_status",
                table: "invoice_payments",
                sql: "[method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_currency_digits",
                table: "invoice_payments",
                sql: "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_method_code",
                table: "invoice_payments",
                sql: "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_relationship",
                table: "invoice_payments",
                sql: "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_status_timestamps",
                table: "invoice_payments",
                sql: "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payment_status_history_from_status",
                table: "invoice_payment_status_history",
                sql: "[from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payment_status_history_to_status",
                table: "invoice_payment_status_history",
                sql: "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_appointment_service_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "appointment_service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_membership_plan_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "membership_plan_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_product_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_service_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_service_package_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "service_package_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_catalog_reference",
                table: "invoice_lines",
                sql: "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_cost_snapshots",
                table: "invoice_lines",
                sql: "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_display_order",
                table: "invoice_lines",
                sql: "[display_order] BETWEEN 0 AND 9999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_formulas",
                table: "invoice_lines",
                sql: "[gross_amount] = [quantity] * [charged_unit_price_snapshot] AND [discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount] AND (([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR ([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount]))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_money",
                table: "invoice_lines",
                sql: "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_price_override_reason",
                table: "invoice_lines",
                sql: "[catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_salon_id_invoice_id_display_order",
                table: "invoice_line_tax_components",
                columns: new[] { "salon_id", "invoice_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_component_id", "source_tax_scheme_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_source_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_scheme_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_amounts",
                table: "invoice_line_tax_components",
                sql: "[taxable_amount] >= 0 AND [tax_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_order",
                table: "invoice_line_tax_components",
                sql: "[calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_rate",
                table: "invoice_line_tax_components",
                sql: "[tax_rate_percentage] BETWEEN 0 AND 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_source",
                table: "invoice_line_tax_components",
                sql: "([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL) OR ([source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_invoice_line_id_is_primary",
                table: "invoice_line_employees",
                columns: new[] { "invoice_line_id", "is_primary" },
                unique: true,
                filter: "[is_primary] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_employees_contribution_method",
                table: "invoice_line_employees",
                sql: "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_employees_contribution_value",
                table: "invoice_line_employees",
                sql: "([contribution_method] = 'PERCENTAGE' AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] <> 'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_salon_id_invoice_line_id",
                table: "invoice_adjustments",
                columns: new[] { "salon_id", "invoice_line_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_display_order",
                table: "invoice_adjustments",
                sql: "[display_order] BETWEEN 0 AND 9999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_source",
                table: "invoice_adjustments",
                sql: "([adjustment_type] = 'MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_values",
                table: "invoice_adjustments",
                sql: "[requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order",
                table: "invoice_adjustment_allocations",
                columns: new[] { "salon_id", "invoice_id", "display_order" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustment_allocations_display_order",
                table: "invoice_adjustment_allocations",
                sql: "[display_order] BETWEEN 0 AND 9999");

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_salon_id_purchase_branch_id_purchase_date",
                table: "customer_packages",
                columns: new[] { "salon_id", "purchase_branch_id", "purchase_date" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_cancellation",
                table: "customer_packages",
                sql: "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_prices",
                table: "customer_packages",
                sql: "[package_price_snapshot] >= 0 AND [purchased_price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_validity",
                table: "customer_packages",
                sql: "[validity_days_snapshot] BETWEEN 1 AND 3650 AND [purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "branch_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "customer_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "customer_package_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "customer_package_id", "reverses_transaction_id" },
                unique: true,
                filter: "[reverses_transaction_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "invoice_id", "invoice_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_sales_return_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "sales_return_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_usage_balance",
                table: "customer_package_usage_transactions",
                sql: "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta] AND [quantity_delta] <> 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_usage_invoice_reference",
                table: "customer_package_usage_transactions",
                sql: "[invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_usage_return_reference",
                table: "customer_package_usage_transactions",
                sql: "[sales_return_id] IS NULL OR [invoice_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_salon_id_service_id_remaining_quantity",
                table: "customer_package_balances",
                columns: new[] { "salon_id", "service_id", "remaining_quantity" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_balances",
                table: "customer_package_balances",
                sql: "[allowed_quantity_snapshot] >= 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]");

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id" },
                principalTable: "service_package_items",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id" },
                principalTable: "customer_package_balances",
                principalColumns: new[] { "id", "salon_id", "customer_package_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id" },
                principalTable: "customer_package_usage_transactions",
                principalColumns: new[] { "id", "salon_id", "customer_package_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_customer_package_id", "salon_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_loyalty_transaction_id", "salon_id" },
                principalTable: "loyalty_transactions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_membership_subscription_id", "salon_id" },
                principalTable: "membership_subscriptions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_component_id", "source_tax_scheme_id" },
                principalTable: "tax_components",
                principalColumns: new[] { "id", "tax_scheme_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_scheme_id", "salon_id" },
                principalTable: "tax_schemes",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id", "customer_id" },
                principalTable: "loyalty_accounts",
                principalColumns: new[] { "id", "salon_id", "customer_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "loyalty_account_id", "customer_id" },
                principalTable: "loyalty_transactions",
                principalColumns: new[] { "id", "salon_id", "loyalty_account_id", "customer_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id", "purchase_invoice_line_type", "membership_plan_id" },
                principalTable: "invoice_lines",
                principalColumns: new[] { "id", "salon_id", "invoice_id", "line_type", "item_reference_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id", "customer_id", "membership_plan_id" },
                principalTable: "membership_subscriptions",
                principalColumns: new[] { "id", "salon_id", "customer_id", "membership_plan_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" },
                principalTable: "sales_returns",
                principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id",
                table: "customer_package_balances");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id",
                table: "customer_package_balances");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id",
                table: "invoice_adjustments");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~",
                table: "membership_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                table: "sales_return_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_service_package_items_id_salon_id",
                table: "service_package_items");

            migrationBuilder.DropIndex(
                name: "IX_salon_invoices_salon_id_appointment_id",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_adjustment_limits",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_commercial_status",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_customer_snapshots",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_draft_state",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_identity",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_payment_totals",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_posted_state",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_settlement_status",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_settlement_totals",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_totals_nonnegative",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_void_state",
                table: "salon_invoices");

            migrationBuilder.DropCheckConstraint(
                name: "ck_salon_invoices_zero_total",
                table: "salon_invoices");

            migrationBuilder.DropIndex(
                name: "IX_sales_returns_salon_id_invoice_id_status",
                table: "sales_returns");

            migrationBuilder.DropIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_amounts",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_idempotency",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_posted_state",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_returns_void_state",
                table: "sales_returns");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_status_history_from_status",
                table: "sales_return_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_status_history_to_status",
                table: "sales_return_status_history");

            migrationBuilder.DropIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id",
                table: "sales_return_lines");

            migrationBuilder.DropIndex(
                name: "IX_sales_return_lines_salon_id_invoice_id_invoice_line_id",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_amounts",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_display_order",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_quantity",
                table: "sales_return_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_sales_return_lines_restock",
                table: "sales_return_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id",
                table: "loyalty_transactions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_loyalty_accounts_id_salon_id_customer_id",
                table: "loyalty_accounts");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_commercial_status",
                table: "invoice_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_dimension",
                table: "invoice_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_event_type",
                table: "invoice_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_status_history_settlement_status",
                table: "invoice_status_history");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_external_reference_direction",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_invoice_id_status_direction",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_parent_payment_id",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_payment_number",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_provider_code_snapshot_provider_transaction_id_direction",
                table: "invoice_payments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_payments_salon_id_sales_return_id",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_cash",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_cash_status",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_currency_digits",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_method_code",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_relationship",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payments_status_timestamps",
                table: "invoice_payments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payment_status_history_from_status",
                table: "invoice_payment_status_history");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_payment_status_history_to_status",
                table: "invoice_payment_status_history");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_salon_id_appointment_service_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_salon_id_membership_plan_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_salon_id_product_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_salon_id_service_id",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_lines_salon_id_service_package_id",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_catalog_reference",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_cost_snapshots",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_display_order",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_formulas",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_money",
                table: "invoice_lines");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_lines_price_override_reason",
                table: "invoice_lines");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_tax_components_salon_id_invoice_id_display_order",
                table: "invoice_line_tax_components");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_tax_components_source_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_amounts",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_order",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_rate",
                table: "invoice_line_tax_components");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_tax_components_source",
                table: "invoice_line_tax_components");

            migrationBuilder.DropIndex(
                name: "IX_invoice_line_employees_invoice_line_id_is_primary",
                table: "invoice_line_employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_employees_contribution_method",
                table: "invoice_line_employees");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_line_employees_contribution_value",
                table: "invoice_line_employees");

            migrationBuilder.DropIndex(
                name: "IX_invoice_adjustments_salon_id_invoice_line_id",
                table: "invoice_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_display_order",
                table: "invoice_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_source",
                table: "invoice_adjustments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustments_values",
                table: "invoice_adjustments");

            migrationBuilder.DropIndex(
                name: "IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropCheckConstraint(
                name: "ck_invoice_adjustment_allocations_display_order",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropIndex(
                name: "IX_customer_packages_salon_id_purchase_branch_id_purchase_date",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_cancellation",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_prices",
                table: "customer_packages");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_packages_validity",
                table: "customer_packages");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_branch_id_occurred_at_utc",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_id_occurred_at_utc",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_idempotency_key",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_reverses_transaction_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_invoice_id_invoice_line_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_usage_transactions_salon_id_sales_return_id",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_usage_balance",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_usage_invoice_reference",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_usage_return_reference",
                table: "customer_package_usage_transactions");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id",
                table: "customer_package_balances");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_balances_salon_id_service_id_remaining_quantity",
                table: "customer_package_balances");

            migrationBuilder.DropIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id",
                table: "customer_package_balances");

            migrationBuilder.DropCheckConstraint(
                name: "ck_customer_package_balances",
                table: "customer_package_balances");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_appointment_services_id_salon_id_appointment_id_service_id",
                table: "appointment_services");

            migrationBuilder.DropColumn(
                name: "branch_id",
                table: "sales_return_lines");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "sales_return_lines");

            migrationBuilder.DropColumn(
                name: "display_order",
                table: "sales_return_lines");

            migrationBuilder.DropColumn(
                name: "updated_by_user_id",
                table: "sales_return_lines");

            migrationBuilder.DropColumn(
                name: "purchase_invoice_line_type",
                table: "membership_subscriptions");

            migrationBuilder.DropColumn(
                name: "from_commercial_status",
                table: "invoice_status_history");

            migrationBuilder.DropColumn(
                name: "from_settlement_status",
                table: "invoice_status_history");

            migrationBuilder.DropColumn(
                name: "to_commercial_status",
                table: "invoice_status_history");

            migrationBuilder.DropColumn(
                name: "currency_decimal_digits_snapshot",
                table: "invoice_payments");

            migrationBuilder.DropColumn(
                name: "initiated_at_utc",
                table: "invoice_payments");

            migrationBuilder.DropColumn(
                name: "item_reference_id",
                table: "invoice_lines");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropColumn(
                name: "source_tax_component_id",
                table: "invoice_line_tax_components");

            migrationBuilder.DropColumn(
                name: "tax_rate_percentage",
                table: "invoice_line_tax_components");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "invoice_line_employees");

            migrationBuilder.DropColumn(
                name: "employee_name_arabic_snapshot",
                table: "invoice_line_employees");

            migrationBuilder.DropColumn(
                name: "employee_name_english_snapshot",
                table: "invoice_line_employees");

            migrationBuilder.DropColumn(
                name: "updated_by_user_id",
                table: "invoice_line_employees");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "invoice_adjustments");

            migrationBuilder.DropColumn(
                name: "updated_by_user_id",
                table: "invoice_adjustments");

            migrationBuilder.DropColumn(
                name: "created_by_user_id",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropColumn(
                name: "updated_by_user_id",
                table: "invoice_adjustment_allocations");

            migrationBuilder.DropColumn(
                name: "validity_days_snapshot",
                table: "customer_packages");

            migrationBuilder.RenameColumn(
                name: "commercial_status",
                table: "salon_invoices",
                newName: "status");

            migrationBuilder.RenameIndex(
                name: "IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status",
                table: "salon_invoices",
                newName: "IX_salon_invoices_salon_id_branch_id_local_business_date_status");

            migrationBuilder.RenameColumn(
                name: "to_settlement_status",
                table: "invoice_status_history",
                newName: "from_status");

            migrationBuilder.RenameColumn(
                name: "provider_transaction_id",
                table: "invoice_payments",
                newName: "provider_reference");

            migrationBuilder.RenameColumn(
                name: "masked_display_value",
                table: "invoice_payments",
                newName: "masked_display_data");

            migrationBuilder.RenameColumn(
                name: "updated_by_user_id",
                table: "invoice_line_tax_components",
                newName: "tax_scheme_id");

            migrationBuilder.RenameColumn(
                name: "source_tax_scheme_id",
                table: "invoice_line_tax_components",
                newName: "tax_component_id");

            migrationBuilder.RenameColumn(
                name: "source_membership_subscription_id",
                table: "invoice_adjustments",
                newName: "membership_subscription_id");

            migrationBuilder.RenameColumn(
                name: "source_loyalty_transaction_id",
                table: "invoice_adjustments",
                newName: "loyalty_transaction_id");

            migrationBuilder.RenameColumn(
                name: "source_customer_package_id",
                table: "invoice_adjustments",
                newName: "customer_package_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_source_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_membership_subscription_id_salon_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_source_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_loyalty_transaction_id_salon_id");

            migrationBuilder.RenameIndex(
                name: "IX_invoice_adjustments_source_customer_package_id_salon_id",
                table: "invoice_adjustments",
                newName: "IX_invoice_adjustments_customer_package_id_salon_id");

            migrationBuilder.AlterColumn<string>(
                name: "source",
                table: "salon_invoices",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AlterColumn<string>(
                name: "guest_name",
                table: "salon_invoices",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "completion_idempotency_key",
                table: "salon_invoices",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "return_number",
                table: "sales_returns",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "sales_returns",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "reason",
                table: "sales_return_lines",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AddColumn<string>(
                name: "to_status",
                table: "invoice_status_history",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "payment_number",
                table: "invoice_payments",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(60)",
                oldMaxLength: 60);

            migrationBuilder.AlterColumn<string>(
                name: "method_name_snapshot",
                table: "invoice_payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "metadata_json",
                table: "invoice_payments",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "invoice_payments",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AlterColumn<string>(
                name: "external_reference",
                table: "invoice_payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "provider_reference",
                table: "invoice_payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "masked_display_data",
                table: "invoice_payments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "refund_source_type",
                table: "invoice_payments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "unit_of_measure_snapshot",
                table: "invoice_lines",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "notes",
                table: "invoice_lines",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "rate_percentage_snapshot",
                table: "invoice_line_tax_components",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AlterColumn<decimal>(
                name: "contribution_value",
                table: "invoice_line_employees",
                type: "decimal(7,4)",
                precision: 7,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(9,4)",
                oldPrecision: 9,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "employee_name_snapshot",
                table: "invoice_line_employees",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "package_name_english_snapshot",
                table: "customer_packages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AlterColumn<string>(
                name: "package_name_arabic_snapshot",
                table: "customer_packages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AlterColumn<string>(
                name: "idempotency_key",
                table: "customer_package_usage_transactions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(160)",
                oldMaxLength: 160);

            migrationBuilder.AddColumn<Guid>(
                name: "service_package_id",
                table: "customer_package_balances",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddUniqueConstraint(
                name: "AK_sales_returns_id_salon_id_invoice_id",
                table: "sales_returns",
                columns: new[] { "id", "salon_id", "invoice_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_packages_id_salon_id_customer_id",
                table: "customer_packages",
                columns: new[] { "id", "salon_id", "customer_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_packages_id_salon_id_service_package_id",
                table: "customer_packages",
                columns: new[] { "id", "salon_id", "service_package_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_package_usage_transactions_id_salon_id_customer_package_id_customer_package_balance_id_customer_id_service_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_customer_package_balances_id_salon_id_customer_package_id_service_id",
                table: "customer_package_balances",
                columns: new[] { "id", "salon_id", "customer_package_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_appointment_id",
                table: "salon_invoices",
                columns: new[] { "salon_id", "appointment_id" },
                unique: true,
                filter: "[appointment_id] IS NOT NULL AND [status] <> 'VOIDED'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_balance",
                table: "salon_invoices",
                sql: "[balance_due_amount] = [grand_total_amount] - [paid_amount]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_draft_state",
                table: "salon_invoices",
                sql: "[status] <> 'DRAFT' OR ([settlement_status] = 'UNPAID' AND [invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_nonnegative_totals",
                table: "salon_invoices",
                sql: "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [refunded_amount] <= [paid_amount] AND [balance_due_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_posted_identity",
                table: "salon_invoices",
                sql: "[status] = 'DRAFT' OR ([customer_id] IS NOT NULL AND [customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL) OR ([customer_id] IS NULL AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_posting",
                table: "salon_invoices",
                sql: "[status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_settled_posting",
                table: "salon_invoices",
                sql: "[status] = 'DRAFT' OR ([paid_amount] = [grand_total_amount] AND [balance_due_amount] = 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_settlement",
                table: "salon_invoices",
                sql: "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_settlement_amounts",
                table: "salon_invoices",
                sql: "([status] = 'DRAFT' AND [settlement_status] = 'UNPAID') OR ([status] = 'POSTED' AND (([settlement_status] = 'PAID' AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] > 0 AND [refunded_amount] = [paid_amount]))) OR ([status] = 'VOIDED' AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount])");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_status",
                table: "salon_invoices",
                sql: "[status] IN ('DRAFT','POSTED','VOIDED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_salon_invoices_void_state",
                table: "salon_invoices",
                sql: "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount])");

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns",
                columns: new[] { "salon_id", "return_number" },
                unique: true,
                filter: "[return_number] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_amounts",
                table: "sales_returns",
                sql: "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_posting",
                table: "sales_returns",
                sql: "[status] <> 'POSTED' OR ([return_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_returns_void",
                table: "sales_returns",
                sql: "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_history_transition",
                table: "sales_return_status_history",
                sql: "([from_status] IS NULL AND [to_status] = 'DRAFT') OR ([from_status] = 'DRAFT' AND [to_status] IN ('POSTED','VOIDED'))");

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "invoice_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_amounts",
                table: "sales_return_lines",
                sql: "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_sales_return_lines_quantities",
                table: "sales_return_lines",
                sql: "[returned_quantity] > 0 AND [restock_quantity] >= 0 AND [restock_quantity] <= [returned_quantity]");

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions",
                sql: "([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions",
                sql: "([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_event",
                table: "invoice_status_history",
                sql: "([event_type] = 'COMMERCIAL' AND ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')) AND [to_status] IN ('DRAFT','POSTED','VOIDED')) OR ([event_type] = 'SETTLEMENT' AND ([from_status] IS NULL OR [from_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND [to_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_status_history_transition",
                table: "invoice_status_history",
                sql: "[from_status] IS NULL OR [from_status] <> [to_status]");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_invoice_id_status",
                table: "invoice_payments",
                columns: new[] { "salon_id", "invoice_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_payment_number",
                table: "invoice_payments",
                columns: new[] { "salon_id", "payment_number" },
                unique: true,
                filter: "[payment_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_provider_code_snapshot_provider_reference",
                table: "invoice_payments",
                columns: new[] { "salon_id", "provider_code_snapshot", "provider_reference" },
                unique: true,
                filter: "[provider_reference] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_cash",
                table: "invoice_payments",
                sql: "([method_code_snapshot] = 'CASH' AND [direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR ([method_code_snapshot] <> 'CASH' OR [direction] <> 'PAYMENT' OR [status] <> 'SUCCEEDED') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_lifecycle",
                table: "invoice_payments",
                sql: "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_number",
                table: "invoice_payments",
                sql: "[status] <> 'SUCCEEDED' OR [payment_number] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_pending_method",
                table: "invoice_payments",
                sql: "[status] <> 'PENDING' OR [method_code_snapshot] <> 'CASH'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payments_source",
                table: "invoice_payments",
                sql: "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL AND [refund_source_type] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL AND (([refund_source_type] = 'SALES_RETURN' AND [sales_return_id] IS NOT NULL) OR ([refund_source_type] = 'INVOICE_VOID' AND [sales_return_id] IS NULL)))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payment_history_from",
                table: "invoice_payment_status_history",
                sql: "[from_status] IS NULL OR [from_status] = 'PENDING'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_payment_history_to",
                table: "invoice_payment_status_history",
                sql: "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_amounts",
                table: "invoice_lines",
                sql: "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_product_cost",
                table: "invoice_lines",
                sql: "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_product_cost_amounts",
                table: "invoice_lines",
                sql: "[product_unit_cost_snapshot] IS NULL OR ([product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_lines_reference",
                table: "invoice_lines",
                sql: "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_tax_component_id_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_component_id", "tax_scheme_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_scheme_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_amounts",
                table: "invoice_line_tax_components",
                sql: "[rate_percentage_snapshot] BETWEEN 0 AND 100 AND [taxable_amount] >= 0 AND [tax_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_tax_components_source",
                table: "invoice_line_tax_components",
                sql: "([tax_scheme_id] IS NULL AND [tax_component_id] IS NULL) OR ([tax_scheme_id] IS NOT NULL AND [tax_component_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_salon_id_invoice_line_id_is_primary",
                table: "invoice_line_employees",
                columns: new[] { "salon_id", "invoice_line_id", "is_primary" },
                unique: true,
                filter: "[is_primary] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_line_employees_contribution",
                table: "invoice_line_employees",
                sql: "([contribution_method] = 'PERCENTAGE' AND [contribution_value] > 0 AND [contribution_value] <= 100) OR ([contribution_method] IN ('ROLE_BASED','INDIVIDUAL') AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_amount",
                table: "invoice_adjustments",
                sql: "[requested_value] >= 0 AND [calculated_amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_percentage",
                table: "invoice_adjustments",
                sql: "[calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_invoice_adjustments_source",
                table: "invoice_adjustments",
                sql: "([adjustment_type] = 'MANUAL_DISCOUNT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [membership_subscription_id] IS NOT NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NOT NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] > 0 AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NOT NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] > 0)");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_invoice_id_salon_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_amounts",
                table: "customer_packages",
                sql: "[package_price_snapshot] >= 0 AND [purchased_price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_cancellation",
                table: "customer_packages",
                sql: "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_packages_dates",
                table: "customer_packages",
                sql: "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date]");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id_service_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id_customer_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id_customer_package_balance_id_custome~",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_customer_package_id_occurred_at_utc",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "customer_package_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_idempotency_key",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_salon_id_reverses_transaction_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "salon_id", "reverses_transaction_id" },
                unique: true,
                filter: "[reverses_transaction_id] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_usage_balance",
                table: "customer_package_usage_transactions",
                sql: "[quantity_delta] <> 0 AND [balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_usage_return_source",
                table: "customer_package_usage_transactions",
                sql: "[sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [invoice_line_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id_service_package_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id", "service_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id_service_package_id_service_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id", "service_package_id", "service_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_customer_package_balances",
                table: "customer_package_balances",
                sql: "[allowed_quantity_snapshot] > 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]");

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id_service_package_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id", "service_package_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id", "service_package_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id_service_package_id_service_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id", "service_package_id", "service_id" },
                principalTable: "service_package_items",
                principalColumns: new[] { "id", "salon_id", "service_package_id", "service_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id_servi~",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id", "service_id" },
                principalTable: "customer_package_balances",
                principalColumns: new[] { "id", "salon_id", "customer_package_id", "service_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id~",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" },
                principalTable: "customer_package_usage_transactions",
                principalColumns: new[] { "id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id_customer_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id", "customer_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id", "customer_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustment_allocations_salon_invoices_invoice_id_salon_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_id", "salon_id" },
                principalTable: "salon_invoices",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_customer_packages_customer_package_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "customer_package_id", "salon_id" },
                principalTable: "customer_packages",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_loyalty_transactions_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "loyalty_transaction_id", "salon_id" },
                principalTable: "loyalty_transactions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_adjustments_membership_subscriptions_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "membership_subscription_id", "salon_id" },
                principalTable: "membership_subscriptions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_line_tax_components_tax_components_tax_component_id_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_component_id", "tax_scheme_id" },
                principalTable: "tax_components",
                principalColumns: new[] { "id", "tax_scheme_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_line_tax_components_tax_schemes_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_scheme_id", "salon_id" },
                principalTable: "tax_schemes",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id" },
                principalTable: "loyalty_accounts",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id" },
                principalTable: "loyalty_transactions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id" },
                principalTable: "invoice_lines",
                principalColumns: new[] { "id", "salon_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id" },
                principalTable: "membership_subscriptions",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "invoice_id" },
                principalTable: "sales_returns",
                principalColumns: new[] { "id", "salon_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
