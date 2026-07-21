using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase5PosPaymentFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "purchase_invoice_id",
                table: "membership_subscriptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "purchase_invoice_line_id",
                table: "membership_subscriptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "invoice_id",
                table: "loyalty_transactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "invoice_line_id",
                table: "loyalty_transactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "sales_return_id",
                table: "loyalty_transactions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_tax_schemes_id_salon_id",
                table: "tax_schemes",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_tax_components_id_tax_scheme_id",
                table: "tax_components",
                columns: new[] { "id", "tax_scheme_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_service_package_items_id_salon_id_service_package_id",
                table: "service_package_items",
                columns: new[] { "id", "salon_id", "service_package_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_service_package_items_id_salon_id_service_package_id_service_id",
                table: "service_package_items",
                columns: new[] { "id", "salon_id", "service_package_id", "service_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_salon_payment_methods_id_salon_id_payment_method_id",
                table: "salon_payment_methods",
                columns: new[] { "id", "salon_id", "payment_method_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_appointments_id_salon_id_branch_id",
                table: "appointments",
                columns: new[] { "id", "salon_id", "branch_id" });

            migrationBuilder.CreateTable(
                name: "salon_invoices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    invoice_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    source = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    completion_idempotency_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    completion_request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    country_code_snapshot = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    customer_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    customer_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    customer_mobile_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    guest_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    guest_mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    settlement_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    line_adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    invoice_adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    taxable_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    rounding_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    grand_total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    paid_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    refunded_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    balance_due_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    voided_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    void_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_invoices", x => x.id);
                    table.UniqueConstraint("AK_salon_invoices_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_salon_invoices_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.CheckConstraint("ck_salon_invoices_balance", "[balance_due_amount] = [grand_total_amount] - [paid_amount]");
                    table.CheckConstraint("ck_salon_invoices_completion_idempotency", "([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL) OR ([completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL)");
                    table.CheckConstraint("ck_salon_invoices_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_salon_invoices_draft_state", "[status] <> 'DRAFT' OR ([settlement_status] = 'UNPAID' AND [invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0)");
                    table.CheckConstraint("ck_salon_invoices_nonnegative_totals", "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [refunded_amount] <= [paid_amount] AND [balance_due_amount] >= 0");
                    table.CheckConstraint("ck_salon_invoices_posted_identity", "[status] = 'DRAFT' OR ([customer_id] IS NOT NULL AND [customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL) OR ([customer_id] IS NULL AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
                    table.CheckConstraint("ck_salon_invoices_posting", "[status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL)");
                    table.CheckConstraint("ck_salon_invoices_settled_posting", "[status] = 'DRAFT' OR ([paid_amount] = [grand_total_amount] AND [balance_due_amount] = 0)");
                    table.CheckConstraint("ck_salon_invoices_settlement", "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
                    table.CheckConstraint("ck_salon_invoices_settlement_amounts", "([status] = 'DRAFT' AND [settlement_status] = 'UNPAID') OR ([status] = 'POSTED' AND (([settlement_status] = 'PAID' AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] > 0 AND [refunded_amount] = [paid_amount]))) OR ([status] = 'VOIDED' AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount])");
                    table.CheckConstraint("ck_salon_invoices_source", "[source] IN ('POS','APPOINTMENT')");
                    table.CheckConstraint("ck_salon_invoices_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_salon_invoices_void_state", "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [settlement_status] = 'REFUNDED' AND [refunded_amount] = [paid_amount])");
                    table.ForeignKey(
                        name: "FK_salon_invoices_appointments_appointment_id_salon_id_branch_id",
                        columns: x => new { x.appointment_id, x.salon_id, x.branch_id },
                        principalTable: "appointments",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_invoices_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_invoices_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_invoices_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    membership_plan_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    service_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    appointment_service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    line_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    item_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    item_name_english_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    item_name_arabic_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    unit_of_measure_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    catalog_unit_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    charged_unit_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    price_override_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    product_unit_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    product_total_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    line_adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    allocated_invoice_adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    discounted_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    taxable_base_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    line_total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    prices_include_tax_snapshot = table.Column<bool>(type: "bit", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_lines", x => x.id);
                    table.UniqueConstraint("AK_invoice_lines_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_invoice_lines_id_salon_id_invoice_id", x => new { x.id, x.salon_id, x.invoice_id });
                    table.CheckConstraint("ck_invoice_lines_amounts", "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");
                    table.CheckConstraint("ck_invoice_lines_appointment_service", "[appointment_service_id] IS NULL OR [line_type] = 'SERVICE'");
                    table.CheckConstraint("ck_invoice_lines_product_cost", "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");
                    table.CheckConstraint("ck_invoice_lines_product_cost_amounts", "[product_unit_cost_snapshot] IS NULL OR ([product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] >= 0)");
                    table.CheckConstraint("ck_invoice_lines_quantity", "[quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)");
                    table.CheckConstraint("ck_invoice_lines_reference", "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");
                    table.CheckConstraint("ck_invoice_lines_type", "[line_type] IN ('SERVICE','PRODUCT','MEMBERSHIP','PACKAGE')");
                    table.ForeignKey(
                        name: "FK_invoice_lines_appointment_services_appointment_service_id_salon_id",
                        columns: x => new { x.appointment_service_id, x.salon_id },
                        principalTable: "appointment_services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_lines_membership_plans_membership_plan_id_salon_id",
                        columns: x => new { x.membership_plan_id, x.salon_id },
                        principalTable: "membership_plans",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_lines_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_lines_salon_invoices_invoice_id_salon_id",
                        columns: x => new { x.invoice_id, x.salon_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_lines_service_packages_service_package_id_salon_id",
                        columns: x => new { x.service_package_id, x.salon_id },
                        principalTable: "service_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_lines_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    event_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_status_history", x => x.id);
                    table.CheckConstraint("ck_invoice_status_history_event", "([event_type] = 'COMMERCIAL' AND ([from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')) AND [to_status] IN ('DRAFT','POSTED','VOIDED')) OR ([event_type] = 'SETTLEMENT' AND ([from_status] IS NULL OR [from_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND [to_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");
                    table.CheckConstraint("ck_invoice_status_history_transition", "[from_status] IS NULL OR [from_status] <> [to_status]");
                    table.ForeignKey(
                        name: "FK_invoice_status_history_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_returns",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    return_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    country_code_snapshot = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    return_total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    idempotency_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    voided_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    void_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_returns", x => x.id);
                    table.UniqueConstraint("AK_sales_returns_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_sales_returns_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.UniqueConstraint("AK_sales_returns_id_salon_id_branch_id_invoice_id", x => new { x.id, x.salon_id, x.branch_id, x.invoice_id });
                    table.UniqueConstraint("AK_sales_returns_id_salon_id_invoice_id", x => new { x.id, x.salon_id, x.invoice_id });
                    table.CheckConstraint("ck_sales_returns_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");
                    table.CheckConstraint("ck_sales_returns_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_sales_returns_posting", "[status] <> 'POSTED' OR ([return_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");
                    table.CheckConstraint("ck_sales_returns_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_sales_returns_void", "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_sales_returns_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_packages",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    package_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    package_name_english_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    package_name_arabic_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    package_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    purchased_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    purchase_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_packages", x => x.id);
                    table.UniqueConstraint("AK_customer_packages_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_customer_packages_id_salon_id_customer_id", x => new { x.id, x.salon_id, x.customer_id });
                    table.UniqueConstraint("AK_customer_packages_id_salon_id_service_package_id", x => new { x.id, x.salon_id, x.service_package_id });
                    table.CheckConstraint("ck_customer_packages_amounts", "[package_price_snapshot] >= 0 AND [purchased_price] >= 0");
                    table.CheckConstraint("ck_customer_packages_cancellation", "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");
                    table.CheckConstraint("ck_customer_packages_dates", "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date]");
                    table.CheckConstraint("ck_customer_packages_status", "[status] IN ('ACTIVE','CONSUMED','EXPIRED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_customer_packages_branches_purchase_branch_id_salon_id",
                        columns: x => new { x.purchase_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_packages_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_packages_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                        columns: x => new { x.purchase_invoice_line_id, x.salon_id, x.purchase_invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_packages_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id",
                        columns: x => new { x.purchase_invoice_id, x.salon_id, x.purchase_branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_packages_service_packages_service_package_id_salon_id",
                        columns: x => new { x.service_package_id, x.salon_id },
                        principalTable: "service_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_line_employees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    employee_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    contribution_method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    contribution_value = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_line_employees", x => x.id);
                    table.CheckConstraint("ck_invoice_line_employees_contribution", "([contribution_method] = 'PERCENTAGE' AND [contribution_value] > 0 AND [contribution_value] <= 100) OR ([contribution_method] IN ('ROLE_BASED','INDIVIDUAL') AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");
                    table.ForeignKey(
                        name: "FK_invoice_line_employees_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_line_employees_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_line_tax_components",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tax_scheme_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tax_component_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    component_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    component_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    component_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    prices_include_tax_snapshot = table.Column<bool>(type: "bit", nullable: false),
                    rate_percentage_snapshot = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    taxable_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    calculation_order = table.Column<int>(type: "int", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_line_tax_components", x => x.id);
                    table.CheckConstraint("ck_invoice_line_tax_components_amounts", "[rate_percentage_snapshot] BETWEEN 0 AND 100 AND [taxable_amount] >= 0 AND [tax_amount] >= 0");
                    table.CheckConstraint("ck_invoice_line_tax_components_source", "([tax_scheme_id] IS NULL AND [tax_component_id] IS NULL) OR ([tax_scheme_id] IS NOT NULL AND [tax_component_id] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_tax_components_tax_component_id_tax_scheme_id",
                        columns: x => new { x.tax_component_id, x.tax_scheme_id },
                        principalTable: "tax_components",
                        principalColumns: new[] { "id", "tax_scheme_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_tax_schemes_tax_scheme_id_salon_id",
                        columns: x => new { x.tax_scheme_id, x.salon_id },
                        principalTable: "tax_schemes",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_payments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    sales_return_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    parent_payment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    payment_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    salon_payment_method_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    method_code_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    method_name_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    provider_code_snapshot = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    direction = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    refund_source_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    cash_tendered_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    cash_change_returned_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    external_reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    provider_reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    masked_display_data = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    succeeded_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    failed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    failure_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_payments", x => x.id);
                    table.UniqueConstraint("AK_invoice_payments_id_salon_id_branch_id_invoice_id", x => new { x.id, x.salon_id, x.branch_id, x.invoice_id });
                    table.CheckConstraint("ck_invoice_payments_amount", "[amount] > 0");
                    table.CheckConstraint("ck_invoice_payments_cash", "([method_code_snapshot] = 'CASH' AND [direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR ([method_code_snapshot] <> 'CASH' OR [direction] <> 'PAYMENT' OR [status] <> 'SUCCEEDED') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL");
                    table.CheckConstraint("ck_invoice_payments_direction", "[direction] IN ('PAYMENT','REFUND')");
                    table.CheckConstraint("ck_invoice_payments_lifecycle", "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");
                    table.CheckConstraint("ck_invoice_payments_number", "[status] <> 'SUCCEEDED' OR [payment_number] IS NOT NULL");
                    table.CheckConstraint("ck_invoice_payments_pending_method", "[status] <> 'PENDING' OR [method_code_snapshot] <> 'CASH'");
                    table.CheckConstraint("ck_invoice_payments_source", "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL AND [refund_source_type] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL AND (([refund_source_type] = 'SALES_RETURN' AND [sales_return_id] IS NOT NULL) OR ([refund_source_type] = 'INVOICE_VOID' AND [sales_return_id] IS NULL)))");
                    table.CheckConstraint("ck_invoice_payments_status", "[status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_invoice_payments_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.parent_payment_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "invoice_payments",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_payments_payment_method_catalog_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_method_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_payments_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_payments_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_payments_salon_payment_methods_salon_payment_method_id_salon_id_payment_method_id",
                        columns: x => new { x.salon_payment_method_id, x.salon_id, x.payment_method_id },
                        principalTable: "salon_payment_methods",
                        principalColumns: new[] { "id", "salon_id", "payment_method_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_return_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    sales_return_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    returned_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    return_total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    restock_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    disposition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_return_lines", x => x.id);
                    table.CheckConstraint("ck_sales_return_lines_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0");
                    table.CheckConstraint("ck_sales_return_lines_disposition", "[disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')");
                    table.CheckConstraint("ck_sales_return_lines_quantities", "[returned_quantity] > 0 AND [restock_quantity] >= 0 AND [restock_quantity] <= [returned_quantity]");
                    table.ForeignKey(
                        name: "FK_sales_return_lines_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_invoice_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.invoice_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_return_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    sales_return_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_return_status_history", x => x.id);
                    table.CheckConstraint("ck_sales_return_history_transition", "([from_status] IS NULL AND [to_status] = 'DRAFT') OR ([from_status] = 'DRAFT' AND [to_status] IN ('POSTED','VOIDED'))");
                    table.ForeignKey(
                        name: "FK_sales_return_status_history_sales_returns_sales_return_id_salon_id_branch_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_package_balances",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_package_item_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    allowed_quantity_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    consumed_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    expired_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    cancelled_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    remaining_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    last_transaction_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_package_balances", x => x.id);
                    table.UniqueConstraint("AK_customer_package_balances_id_salon_id_customer_package_id", x => new { x.id, x.salon_id, x.customer_package_id });
                    table.UniqueConstraint("AK_customer_package_balances_id_salon_id_customer_package_id_service_id", x => new { x.id, x.salon_id, x.customer_package_id, x.service_id });
                    table.CheckConstraint("ck_customer_package_balances", "[allowed_quantity_snapshot] > 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]");
                    table.ForeignKey(
                        name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id_service_package_id",
                        columns: x => new { x.customer_package_id, x.salon_id, x.service_package_id },
                        principalTable: "customer_packages",
                        principalColumns: new[] { "id", "salon_id", "service_package_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id_service_package_id_service_id",
                        columns: x => new { x.service_package_item_id, x.salon_id, x.service_package_id, x.service_id },
                        principalTable: "service_package_items",
                        principalColumns: new[] { "id", "salon_id", "service_package_id", "service_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_balances_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_adjustments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    scope = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    adjustment_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    calculation_method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    requested_value = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    calculated_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    membership_subscription_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    loyalty_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    customer_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    loyalty_points_snapshot = table.Column<long>(type: "bigint", nullable: true),
                    loyalty_conversion_rate_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    package_covered_quantity_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_adjustments", x => x.id);
                    table.UniqueConstraint("AK_invoice_adjustments_id_salon_id_invoice_id", x => new { x.id, x.salon_id, x.invoice_id });
                    table.CheckConstraint("ck_invoice_adjustments_amount", "[requested_value] >= 0 AND [calculated_amount] >= 0");
                    table.CheckConstraint("ck_invoice_adjustments_method", "[calculation_method] IN ('AMOUNT','PERCENTAGE')");
                    table.CheckConstraint("ck_invoice_adjustments_percentage", "[calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100");
                    table.CheckConstraint("ck_invoice_adjustments_scope", "([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)");
                    table.CheckConstraint("ck_invoice_adjustments_source", "([adjustment_type] = 'MANUAL_DISCOUNT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [membership_subscription_id] IS NOT NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NOT NULL AND [customer_package_id] IS NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] > 0 AND [package_covered_quantity_snapshot] IS NULL) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [membership_subscription_id] IS NULL AND [loyalty_transaction_id] IS NULL AND [customer_package_id] IS NOT NULL AND [loyalty_points_snapshot] IS NULL AND [loyalty_conversion_rate_snapshot] IS NULL AND [package_covered_quantity_snapshot] > 0)");
                    table.CheckConstraint("ck_invoice_adjustments_type", "[adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')");
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_customer_packages_customer_package_id_salon_id",
                        columns: x => new { x.customer_package_id, x.salon_id },
                        principalTable: "customer_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_loyalty_transactions_loyalty_transaction_id_salon_id",
                        columns: x => new { x.loyalty_transaction_id, x.salon_id },
                        principalTable: "loyalty_transactions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_membership_subscriptions_membership_subscription_id_salon_id",
                        columns: x => new { x.membership_subscription_id, x.salon_id },
                        principalTable: "membership_subscriptions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_salon_invoices_invoice_id_salon_id",
                        columns: x => new { x.invoice_id, x.salon_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_payment_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_payment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_payment_status_history", x => x.id);
                    table.CheckConstraint("ck_invoice_payment_history_from", "[from_status] IS NULL OR [from_status] = 'PENDING'");
                    table.CheckConstraint("ck_invoice_payment_history_to", "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_invoice_payment_status_history_invoice_payments_invoice_payment_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.invoice_payment_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "invoice_payments",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_package_usage_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_package_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_package_balance_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    sales_return_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reverses_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    transaction_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    quantity_delta = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    balance_before = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    balance_after = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    idempotency_key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_package_usage_transactions", x => x.id);
                    table.UniqueConstraint("AK_customer_package_usage_transactions_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_customer_package_usage_transactions_id_salon_id_customer_package_id_customer_package_balance_id_customer_id_service_id", x => new { x.id, x.salon_id, x.customer_package_id, x.customer_package_balance_id, x.customer_id, x.service_id });
                    table.CheckConstraint("ck_customer_package_usage_balance", "[quantity_delta] <> 0 AND [balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta]");
                    table.CheckConstraint("ck_customer_package_usage_delta", "([transaction_type] IN ('OPENING','REVERSAL') AND [quantity_delta] > 0) OR ([transaction_type] IN ('CONSUME','EXPIRE','CANCEL') AND [quantity_delta] < 0)");
                    table.CheckConstraint("ck_customer_package_usage_return_source", "[sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [invoice_line_id] IS NOT NULL)");
                    table.CheckConstraint("ck_customer_package_usage_reversal", "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_customer_package_usage_type", "[transaction_type] IN ('OPENING','CONSUME','REVERSAL','EXPIRE','CANCEL')");
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id_servi~",
                        columns: x => new { x.customer_package_balance_id, x.salon_id, x.customer_package_id, x.service_id },
                        principalTable: "customer_package_balances",
                        principalColumns: new[] { "id", "salon_id", "customer_package_id", "service_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id~",
                        columns: x => new { x.reverses_transaction_id, x.salon_id, x.customer_package_id, x.customer_package_balance_id, x.customer_id, x.service_id },
                        principalTable: "customer_package_usage_transactions",
                        principalColumns: new[] { "id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id_customer_id",
                        columns: x => new { x.customer_package_id, x.salon_id, x.customer_id },
                        principalTable: "customer_packages",
                        principalColumns: new[] { "id", "salon_id", "customer_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_adjustment_allocations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_adjustment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    allocated_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_adjustment_allocations", x => x.id);
                    table.CheckConstraint("ck_invoice_adjustment_allocations_amount", "[allocated_amount] >= 0");
                    table.ForeignKey(
                        name: "FK_invoice_adjustment_allocations_invoice_adjustments_invoice_adjustment_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_adjustment_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_adjustments",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustment_allocations_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustment_allocations_salon_invoices_invoice_id_salon_id",
                        columns: x => new { x.invoice_id, x.salon_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_id", "salon_id", "purchase_branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_purchase_invoice_line_id",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "purchase_invoice_line_id" },
                unique: true,
                filter: "[purchase_invoice_line_id] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions",
                sql: "([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_invoice_id_salon_id_branch_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions",
                sql: "([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR [invoice_id] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_loyalty_transactions_typed_source",
                table: "loyalty_transactions",
                sql: "[source_type] <> 'POS' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id_service_package_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id", "service_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id",
                table: "customer_package_balances",
                columns: new[] { "salon_id", "customer_package_id", "service_package_item_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id_service_package_id_service_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id", "service_package_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_branch_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id_service_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id_customer_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id_customer_package_balance_id_custome~",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id", "customer_package_balance_id", "customer_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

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

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_service_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_customer_id_salon_id",
                table: "customer_packages",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_purchase_branch_id_salon_id",
                table: "customer_packages",
                columns: new[] { "purchase_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "customer_packages",
                columns: new[] { "purchase_invoice_id", "salon_id", "purchase_branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "customer_packages",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_salon_id_customer_id_status_expiry_date",
                table: "customer_packages",
                columns: new[] { "salon_id", "customer_id", "status", "expiry_date" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_salon_id_purchase_invoice_line_id",
                table: "customer_packages",
                columns: new[] { "salon_id", "purchase_invoice_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_packages_service_package_id_salon_id",
                table: "customer_packages",
                columns: new[] { "service_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_adjustment_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_invoice_id_salon_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_invoice_line_id_salon_id_invoice_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustment_allocations_salon_id_invoice_adjustment_id_invoice_line_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "salon_id", "invoice_adjustment_id", "invoice_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_customer_package_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_invoice_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "invoice_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id",
                table: "invoice_adjustments",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "loyalty_transaction_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "membership_subscription_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_salon_id_invoice_id_display_order",
                table: "invoice_adjustments",
                columns: new[] { "salon_id", "invoice_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_employee_id_salon_id",
                table: "invoice_line_employees",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_invoice_line_id_salon_id_invoice_id",
                table: "invoice_line_employees",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_salon_id_invoice_line_id_employee_id",
                table: "invoice_line_employees",
                columns: new[] { "salon_id", "invoice_line_id", "employee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_salon_id_invoice_line_id_is_primary",
                table: "invoice_line_employees",
                columns: new[] { "salon_id", "invoice_line_id", "is_primary" },
                unique: true,
                filter: "[is_primary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id",
                table: "invoice_line_tax_components",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot",
                table: "invoice_line_tax_components",
                columns: new[] { "salon_id", "invoice_line_id", "component_code_snapshot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_tax_component_id_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_component_id", "tax_scheme_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "tax_scheme_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_appointment_service_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "appointment_service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_invoice_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "invoice_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_membership_plan_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "membership_plan_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_product_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_invoice_id_display_order",
                table: "invoice_lines",
                columns: new[] { "salon_id", "invoice_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_service_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_service_package_id_salon_id",
                table: "invoice_lines",
                columns: new[] { "service_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payment_status_history_invoice_payment_id_salon_id_branch_id_invoice_id",
                table: "invoice_payment_status_history",
                columns: new[] { "invoice_payment_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payment_status_history_salon_id_invoice_payment_id_changed_at_utc",
                table: "invoice_payment_status_history",
                columns: new[] { "salon_id", "invoice_payment_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_invoice_id_salon_id_branch_id",
                table: "invoice_payments",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_parent_payment_id_salon_id_branch_id_invoice_id",
                table: "invoice_payments",
                columns: new[] { "parent_payment_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_payment_method_id",
                table: "invoice_payments",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_sales_return_id_salon_id_branch_id_invoice_id",
                table: "invoice_payments",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_idempotency_key",
                table: "invoice_payments",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_payment_method_id_salon_id_payment_method_id",
                table: "invoice_payments",
                columns: new[] { "salon_payment_method_id", "salon_id", "payment_method_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_status_history_invoice_id_salon_id_branch_id",
                table: "invoice_status_history",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_status_history_salon_id_invoice_id_changed_at_utc",
                table: "invoice_status_history",
                columns: new[] { "salon_id", "invoice_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_invoice_line_id_salon_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_salon_id_sales_return_id_invoice_line_id",
                table: "sales_return_lines",
                columns: new[] { "salon_id", "sales_return_id", "invoice_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_status_history_sales_return_id_salon_id_branch_id",
                table: "sales_return_status_history",
                columns: new[] { "sales_return_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_status_history_salon_id_sales_return_id_changed_at_utc",
                table: "sales_return_status_history",
                columns: new[] { "salon_id", "sales_return_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_invoice_id_salon_id_branch_id",
                table: "sales_returns",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_branch_id_local_business_date_status",
                table: "sales_returns",
                columns: new[] { "salon_id", "branch_id", "local_business_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_idempotency_key",
                table: "sales_returns",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns",
                columns: new[] { "salon_id", "return_number" },
                unique: true,
                filter: "[return_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_appointment_id_salon_id_branch_id",
                table: "salon_invoices",
                columns: new[] { "appointment_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_branch_id_salon_id",
                table: "salon_invoices",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_customer_id_salon_id",
                table: "salon_invoices",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_appointment_id",
                table: "salon_invoices",
                columns: new[] { "salon_id", "appointment_id" },
                unique: true,
                filter: "[appointment_id] IS NOT NULL AND [status] <> 'VOIDED'");

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_branch_id_local_business_date_status",
                table: "salon_invoices",
                columns: new[] { "salon_id", "branch_id", "local_business_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_branch_id_settlement_status_local_business_date",
                table: "salon_invoices",
                columns: new[] { "salon_id", "branch_id", "settlement_status", "local_business_date" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_completion_idempotency_key",
                table: "salon_invoices",
                columns: new[] { "salon_id", "completion_idempotency_key" },
                unique: true,
                filter: "[completion_idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_customer_id_local_business_date",
                table: "salon_invoices",
                columns: new[] { "salon_id", "customer_id", "local_business_date" });

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_invoice_number",
                table: "salon_invoices",
                columns: new[] { "salon_id", "invoice_number" },
                unique: true,
                filter: "[invoice_number] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" },
                principalTable: "invoice_lines",
                principalColumns: new[] { "id", "salon_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" },
                principalTable: "sales_returns",
                principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" },
                principalTable: "salon_invoices",
                principalColumns: new[] { "id", "salon_id", "branch_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id" },
                principalTable: "invoice_lines",
                principalColumns: new[] { "id", "salon_id", "invoice_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_id", "salon_id", "purchase_branch_id" },
                principalTable: "salon_invoices",
                principalColumns: new[] { "id", "salon_id", "branch_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id",
                table: "loyalty_transactions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions");

            migrationBuilder.DropForeignKey(
                name: "FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "membership_subscriptions");

            migrationBuilder.DropTable(
                name: "customer_package_usage_transactions");

            migrationBuilder.DropTable(
                name: "invoice_adjustment_allocations");

            migrationBuilder.DropTable(
                name: "invoice_line_employees");

            migrationBuilder.DropTable(
                name: "invoice_line_tax_components");

            migrationBuilder.DropTable(
                name: "invoice_payment_status_history");

            migrationBuilder.DropTable(
                name: "invoice_status_history");

            migrationBuilder.DropTable(
                name: "sales_return_lines");

            migrationBuilder.DropTable(
                name: "sales_return_status_history");

            migrationBuilder.DropTable(
                name: "customer_package_balances");

            migrationBuilder.DropTable(
                name: "invoice_adjustments");

            migrationBuilder.DropTable(
                name: "invoice_payments");

            migrationBuilder.DropTable(
                name: "customer_packages");

            migrationBuilder.DropTable(
                name: "sales_returns");

            migrationBuilder.DropTable(
                name: "invoice_lines");

            migrationBuilder.DropTable(
                name: "salon_invoices");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_tax_schemes_id_salon_id",
                table: "tax_schemes");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_tax_components_id_tax_scheme_id",
                table: "tax_components");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_service_package_items_id_salon_id_service_package_id",
                table: "service_package_items");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_service_package_items_id_salon_id_service_package_id_service_id",
                table: "service_package_items");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_salon_payment_methods_id_salon_id_payment_method_id",
                table: "salon_payment_methods");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_membership_subscriptions_salon_id_purchase_invoice_line_id",
                table: "membership_subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_membership_subscriptions_purchase_source",
                table: "membership_subscriptions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_invoice_id_salon_id_branch_id",
                table: "loyalty_transactions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id",
                table: "loyalty_transactions");

            migrationBuilder.DropIndex(
                name: "IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id",
                table: "loyalty_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_loyalty_transactions_typed_reference",
                table: "loyalty_transactions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_loyalty_transactions_typed_source",
                table: "loyalty_transactions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_appointments_id_salon_id_branch_id",
                table: "appointments");

            migrationBuilder.DropColumn(
                name: "purchase_invoice_id",
                table: "membership_subscriptions");

            migrationBuilder.DropColumn(
                name: "purchase_invoice_line_id",
                table: "membership_subscriptions");

            migrationBuilder.DropColumn(
                name: "invoice_id",
                table: "loyalty_transactions");

            migrationBuilder.DropColumn(
                name: "invoice_line_id",
                table: "loyalty_transactions");

            migrationBuilder.DropColumn(
                name: "sales_return_id",
                table: "loyalty_transactions");
        }
    }
}
