using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase4InventoryPurchaseFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Phase 4 introduces an append-only stock ledger as the inventory source of truth.
            // Refuse a silent conversion when legacy balances already contain stock but have no ledger history.
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM [branch_stock_balances]
                    WHERE [quantity_on_hand] <> 0
                       OR [quantity_reserved] <> 0
                )
                BEGIN
                    THROW 51000, 'Phase 4 inventory migration requires zero legacy branch stock balances. Convert existing quantities into audited opening-balance stock transactions before applying this migration.', 1;
                END;
                """);

            migrationBuilder.AddColumn<decimal>(
                name: "average_cost",
                table: "branch_stock_balances",
                type: "decimal(19,4)",
                precision: 19,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "last_movement_at_utc",
                table: "branch_stock_balances",
                type: "datetime2(6)",
                precision: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "stock_transactions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    transaction_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    transaction_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    source_reference_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    source_reference_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    source_reference_number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    reverses_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    posted_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_transactions", x => x.id);
                    table.UniqueConstraint("AK_stock_transactions_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_stock_transactions_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.CheckConstraint("ck_stock_transactions_reason", "[transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','SUPPLIER_RETURN','POS_VOID','CUSTOMER_RETURN') OR ([reason] IS NOT NULL AND LEN(LTRIM(RTRIM([reason]))) > 0)");
                    table.CheckConstraint("ck_stock_transactions_reference_type", "[source_reference_type] IN ('GOODS_RECEIPT','INVENTORY_ADJUSTMENT','INVENTORY_TRANSFER','INVOICE','OPENING_BALANCE')");
                    table.CheckConstraint("ck_stock_transactions_reversal", "[transaction_type] NOT IN ('PURCHASE_RECEIPT_REVERSAL','POS_VOID') OR [reverses_transaction_id] IS NOT NULL");
                    table.CheckConstraint("ck_stock_transactions_type", "[transaction_type] IN ('OPENING_BALANCE','PURCHASE_RECEIPT','PURCHASE_RECEIPT_REVERSAL','MANUAL_ADJUSTMENT','DAMAGE_WASTAGE','TRANSFER_OUT','TRANSFER_IN','SUPPLIER_RETURN','POS_SALE','POS_VOID','CUSTOMER_RETURN')");
                    table.ForeignKey(
                        name: "FK_stock_transactions_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_transactions_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_transactions_stock_transactions_reverses_transaction_id_salon_id_branch_id",
                        columns: x => new { x.reverses_transaction_id, x.salon_id, x.branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "suppliers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    contact_person = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    email_normalized = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    tax_registration_number = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    address_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    address_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    payment_terms_days = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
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
                    table.PrimaryKey("PK_suppliers", x => x.id);
                    table.UniqueConstraint("AK_suppliers_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_suppliers_payment_terms_days", "[payment_terms_days] BETWEEN 0 AND 3650");
                    table.ForeignKey(
                        name: "FK_suppliers_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    source_branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    destination_branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    transfer_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    local_transfer_date = table.Column<DateOnly>(type: "date", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    shipped_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    received_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    outbound_stock_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    inbound_stock_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_transfers", x => x.id);
                    table.UniqueConstraint("AK_inventory_transfers_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_inventory_transfers_approved", "[status] NOT IN ('APPROVED','IN_TRANSIT','RECEIVED') OR [approved_at_utc] IS NOT NULL");
                    table.CheckConstraint("ck_inventory_transfers_branches", "[source_branch_id] <> [destination_branch_id]");
                    table.CheckConstraint("ck_inventory_transfers_cancelled", "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)");
                    table.CheckConstraint("ck_inventory_transfers_draft_fields", "[status] <> 'DRAFT' OR ([transfer_number] IS NULL AND [approved_at_utc] IS NULL AND [shipped_at_utc] IS NULL AND [received_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [outbound_stock_transaction_id] IS NULL AND [inbound_stock_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_inventory_transfers_number", "[status] IN ('DRAFT','CANCELLED') OR ([transfer_number] IS NOT NULL AND LEN(LTRIM(RTRIM([transfer_number]))) > 0)");
                    table.CheckConstraint("ck_inventory_transfers_received", "[status] <> 'RECEIVED' OR ([received_at_utc] IS NOT NULL AND [inbound_stock_transaction_id] IS NOT NULL)");
                    table.CheckConstraint("ck_inventory_transfers_shipped", "[status] NOT IN ('IN_TRANSIT','RECEIVED') OR ([shipped_at_utc] IS NOT NULL AND [outbound_stock_transaction_id] IS NOT NULL)");
                    table.CheckConstraint("ck_inventory_transfers_status", "[status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_inventory_transfers_branches_destination_branch_id_salon_id",
                        columns: x => new { x.destination_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transfers_branches_source_branch_id_salon_id",
                        columns: x => new { x.source_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transfers_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transfers_stock_transactions_inbound_stock_transaction_id_salon_id_destination_branch_id",
                        columns: x => new { x.inbound_stock_transaction_id, x.salon_id, x.destination_branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transfers_stock_transactions_outbound_stock_transaction_id_salon_id_source_branch_id",
                        columns: x => new { x.outbound_stock_transaction_id, x.salon_id, x.source_branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    stock_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    source_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    quantity_delta = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    quantity_before = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    quantity_after = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    unit_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    average_cost_before = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    average_cost_after = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_movements", x => x.id);
                    table.CheckConstraint("ck_stock_movements_costs", "[unit_cost_snapshot] >= 0 AND [average_cost_before] >= 0 AND [average_cost_after] >= 0");
                    table.CheckConstraint("ck_stock_movements_delta", "[quantity_delta] <> 0");
                    table.CheckConstraint("ck_stock_movements_quantities", "[quantity_before] >= 0 AND [quantity_after] >= 0 AND [quantity_after] = [quantity_before] + [quantity_delta]");
                    table.ForeignKey(
                        name: "FK_stock_movements_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_movements_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_stock_movements_stock_transactions_stock_transaction_id_salon_id_branch_id",
                        columns: x => new { x.stock_transaction_id, x.salon_id, x.branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_orders",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    supplier_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    supplier_name_english_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    supplier_name_arabic_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    supplier_mobile_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    supplier_tax_registration_snapshot = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    local_order_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expected_delivery_date = table.Column<DateOnly>(type: "date", nullable: true),
                    subtotal_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    discount_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    rejection_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    close_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    submitted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    rejected_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    closed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_orders", x => x.id);
                    table.UniqueConstraint("AK_purchase_orders_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_purchase_orders_id_salon_id_branch_id_supplier_id", x => new { x.id, x.salon_id, x.branch_id, x.supplier_id });
                    table.CheckConstraint("ck_purchase_orders_amounts", "[subtotal_amount] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
                    table.CheckConstraint("ck_purchase_orders_approved", "[status] NOT IN ('APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED') OR [approved_at_utc] IS NOT NULL");
                    table.CheckConstraint("ck_purchase_orders_cancelled", "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([cancellation_reason]))) > 0)");
                    table.CheckConstraint("ck_purchase_orders_closed", "[status] <> 'CLOSED' OR [closed_at_utc] IS NOT NULL");
                    table.CheckConstraint("ck_purchase_orders_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_purchase_orders_dates", "[expected_delivery_date] IS NULL OR [expected_delivery_date] >= [local_order_date]");
                    table.CheckConstraint("ck_purchase_orders_discount_limit", "[discount_amount] <= [subtotal_amount]");
                    table.CheckConstraint("ck_purchase_orders_draft_fields", "[status] <> 'DRAFT' OR ([purchase_order_number] IS NULL AND [submitted_at_utc] IS NULL AND [approved_at_utc] IS NULL AND [rejected_at_utc] IS NULL AND [cancelled_at_utc] IS NULL AND [closed_at_utc] IS NULL)");
                    table.CheckConstraint("ck_purchase_orders_number", "[status] IN ('DRAFT','CANCELLED') OR ([purchase_order_number] IS NOT NULL AND LEN(LTRIM(RTRIM([purchase_order_number]))) > 0)");
                    table.CheckConstraint("ck_purchase_orders_rejected", "[status] <> 'REJECTED' OR ([rejected_at_utc] IS NOT NULL AND [rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)");
                    table.CheckConstraint("ck_purchase_orders_status", "[status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
                    table.CheckConstraint("ck_purchase_orders_submitted", "[status] NOT IN ('SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED') OR [submitted_at_utc] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_purchase_orders_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_orders_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_orders_suppliers_supplier_id_salon_id",
                        columns: x => new { x.supplier_id, x.salon_id },
                        principalTable: "suppliers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfer_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    inventory_transfer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    product_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    product_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    unit_of_measure_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    requested_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    shipped_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    received_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    unit_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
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
                    table.PrimaryKey("PK_inventory_transfer_lines", x => x.id);
                    table.UniqueConstraint("AK_inventory_transfer_lines_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_inventory_transfer_lines_cost", "[unit_cost_snapshot] >= 0");
                    table.CheckConstraint("ck_inventory_transfer_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_inventory_transfer_lines_quantities", "[requested_quantity] > 0 AND [shipped_quantity] >= 0 AND [received_quantity] >= 0 AND [shipped_quantity] <= [requested_quantity] AND [received_quantity] <= [shipped_quantity]");
                    table.ForeignKey(
                        name: "FK_inventory_transfer_lines_inventory_transfers_inventory_transfer_id_salon_id",
                        columns: x => new { x.inventory_transfer_id, x.salon_id },
                        principalTable: "inventory_transfers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_transfer_lines_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfer_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    inventory_transfer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    branch_id_snapshot = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_transfer_status_history", x => x.id);
                    table.CheckConstraint("ck_inventory_transfer_history_from_status", "[from_status] IS NULL OR [from_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
                    table.CheckConstraint("ck_inventory_transfer_history_to_status", "[to_status] IN ('DRAFT','APPROVED','IN_TRANSIT','RECEIVED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_inventory_transfer_status_history_inventory_transfers_inventory_transfer_id_salon_id",
                        columns: x => new { x.inventory_transfer_id, x.salon_id },
                        principalTable: "inventory_transfers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goods_receipts",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    supplier_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    receipt_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    supplier_invoice_number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    supplier_invoice_date = table.Column<DateOnly>(type: "date", nullable: true),
                    local_receipt_date = table.Column<DateOnly>(type: "date", nullable: false),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    subtotal_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    voided_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    void_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    posted_stock_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reversal_stock_transaction_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_receipts", x => x.id);
                    table.UniqueConstraint("AK_goods_receipts_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_goods_receipts_id_salon_id_purchase_order_id", x => new { x.id, x.salon_id, x.purchase_order_id });
                    table.CheckConstraint("ck_goods_receipts_amounts", "[subtotal_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
                    table.CheckConstraint("ck_goods_receipts_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_goods_receipts_draft_fields", "[status] <> 'DRAFT' OR ([receipt_number] IS NULL AND [posted_at_utc] IS NULL AND [posted_stock_transaction_id] IS NULL AND [voided_at_utc] IS NULL AND [reversal_stock_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_goods_receipts_posted_fields", "[status] = 'DRAFT' OR ([receipt_number] IS NOT NULL AND LEN(LTRIM(RTRIM([receipt_number]))) > 0 AND [posted_at_utc] IS NOT NULL AND [posted_stock_transaction_id] IS NOT NULL)");
                    table.CheckConstraint("ck_goods_receipts_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_goods_receipts_void_fields", "[status] <> 'VOIDED' OR ([voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([void_reason]))) > 0 AND [reversal_stock_transaction_id] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_goods_receipts_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipts_purchase_orders_purchase_order_id_salon_id_branch_id_supplier_id",
                        columns: x => new { x.purchase_order_id, x.salon_id, x.branch_id, x.supplier_id },
                        principalTable: "purchase_orders",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "supplier_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipts_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipts_stock_transactions_posted_stock_transaction_id_salon_id_branch_id",
                        columns: x => new { x.posted_stock_transaction_id, x.salon_id, x.branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipts_stock_transactions_reversal_stock_transaction_id_salon_id_branch_id",
                        columns: x => new { x.reversal_stock_transaction_id, x.salon_id, x.branch_id },
                        principalTable: "stock_transactions",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipts_suppliers_supplier_id_salon_id",
                        columns: x => new { x.supplier_id, x.salon_id },
                        principalTable: "suppliers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_order_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    product_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    product_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    unit_of_measure_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ordered_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    received_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    unit_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    discount_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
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
                    table.PrimaryKey("PK_purchase_order_lines", x => x.id);
                    table.UniqueConstraint("AK_purchase_order_lines_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_purchase_order_lines_id_salon_id_purchase_order_id_product_id", x => new { x.id, x.salon_id, x.purchase_order_id, x.product_id });
                    table.CheckConstraint("ck_purchase_order_lines_amounts", "[unit_cost_snapshot] >= 0 AND [discount_amount] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
                    table.CheckConstraint("ck_purchase_order_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_purchase_order_lines_quantities", "[ordered_quantity] > 0 AND [received_quantity] >= 0 AND [received_quantity] <= [ordered_quantity]");
                    table.ForeignKey(
                        name: "FK_purchase_order_lines_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_purchase_order_lines_purchase_orders_purchase_order_id_salon_id",
                        columns: x => new { x.purchase_order_id, x.salon_id },
                        principalTable: "purchase_orders",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "purchase_order_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    branch_id_snapshot = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_purchase_order_status_history", x => x.id);
                    table.CheckConstraint("ck_purchase_order_history_from_status", "[from_status] IS NULL OR [from_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
                    table.CheckConstraint("ck_purchase_order_history_to_status", "[to_status] IN ('DRAFT','SUBMITTED','APPROVED','PARTIALLY_RECEIVED','RECEIVED','CLOSED','REJECTED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_purchase_order_status_history_purchase_orders_purchase_order_id_salon_id",
                        columns: x => new { x.purchase_order_id, x.salon_id },
                        principalTable: "purchase_orders",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goods_receipt_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    goods_receipt_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    branch_id_snapshot = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_receipt_status_history", x => x.id);
                    table.CheckConstraint("ck_goods_receipt_history_from_status", "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_goods_receipt_history_to_status", "[to_status] IN ('DRAFT','POSTED','VOIDED')");
                    table.ForeignKey(
                        name: "FK_goods_receipt_status_history_goods_receipts_goods_receipt_id_salon_id",
                        columns: x => new { x.goods_receipt_id, x.salon_id },
                        principalTable: "goods_receipts",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "goods_receipt_lines",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    goods_receipt_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    purchase_order_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    product_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    product_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    unit_of_measure_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    accepted_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    rejected_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    unit_cost_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    rejection_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_goods_receipt_lines", x => x.id);
                    table.UniqueConstraint("AK_goods_receipt_lines_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_goods_receipt_lines_amounts", "[unit_cost_snapshot] >= 0 AND [tax_amount] >= 0 AND [total_amount] >= 0");
                    table.CheckConstraint("ck_goods_receipt_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_goods_receipt_lines_quantities", "[accepted_quantity] >= 0 AND [rejected_quantity] >= 0 AND ([accepted_quantity] + [rejected_quantity]) > 0");
                    table.CheckConstraint("ck_goods_receipt_lines_rejection_reason", "[rejected_quantity] = 0 OR ([rejection_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([rejection_reason]))) > 0)");
                    table.ForeignKey(
                        name: "FK_goods_receipt_lines_goods_receipts_goods_receipt_id_salon_id_purchase_order_id",
                        columns: x => new { x.goods_receipt_id, x.salon_id, x.purchase_order_id },
                        principalTable: "goods_receipts",
                        principalColumns: new[] { "id", "salon_id", "purchase_order_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipt_lines_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_goods_receipt_lines_purchase_order_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id",
                        columns: x => new { x.purchase_order_line_id, x.salon_id, x.purchase_order_id, x.product_id },
                        principalTable: "purchase_order_lines",
                        principalColumns: new[] { "id", "salon_id", "purchase_order_id", "product_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_branch_stock_average_cost",
                table: "branch_stock_balances",
                sql: "[average_cost] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_lines_goods_receipt_id_salon_id_purchase_order_id",
                table: "goods_receipt_lines",
                columns: new[] { "goods_receipt_id", "salon_id", "purchase_order_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_lines_product_id_salon_id",
                table: "goods_receipt_lines",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_lines_purchase_order_line_id_salon_id_purchase_order_id_product_id",
                table: "goods_receipt_lines",
                columns: new[] { "purchase_order_line_id", "salon_id", "purchase_order_id", "product_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_lines_salon_id_goods_receipt_id_display_order",
                table: "goods_receipt_lines",
                columns: new[] { "salon_id", "goods_receipt_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_lines_salon_id_goods_receipt_id_purchase_order_line_id",
                table: "goods_receipt_lines",
                columns: new[] { "salon_id", "goods_receipt_id", "purchase_order_line_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_status_history_goods_receipt_id_salon_id",
                table: "goods_receipt_status_history",
                columns: new[] { "goods_receipt_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipt_status_history_salon_id_goods_receipt_id_changed_at_utc",
                table: "goods_receipt_status_history",
                columns: new[] { "salon_id", "goods_receipt_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_branch_id_salon_id",
                table: "goods_receipts",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_posted_stock_transaction_id_salon_id_branch_id",
                table: "goods_receipts",
                columns: new[] { "posted_stock_transaction_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_purchase_order_id_salon_id_branch_id_supplier_id",
                table: "goods_receipts",
                columns: new[] { "purchase_order_id", "salon_id", "branch_id", "supplier_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_reversal_stock_transaction_id_salon_id_branch_id",
                table: "goods_receipts",
                columns: new[] { "reversal_stock_transaction_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_salon_id_branch_id_local_receipt_date_status",
                table: "goods_receipts",
                columns: new[] { "salon_id", "branch_id", "local_receipt_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_salon_id_idempotency_key",
                table: "goods_receipts",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_salon_id_purchase_order_id_status",
                table: "goods_receipts",
                columns: new[] { "salon_id", "purchase_order_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_salon_id_receipt_number",
                table: "goods_receipts",
                columns: new[] { "salon_id", "receipt_number" },
                unique: true,
                filter: "[receipt_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_salon_id_supplier_id_supplier_invoice_number",
                table: "goods_receipts",
                columns: new[] { "salon_id", "supplier_id", "supplier_invoice_number" },
                unique: true,
                filter: "[supplier_invoice_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_goods_receipts_supplier_id_salon_id",
                table: "goods_receipts",
                columns: new[] { "supplier_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_lines_inventory_transfer_id_salon_id",
                table: "inventory_transfer_lines",
                columns: new[] { "inventory_transfer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_lines_product_id_salon_id",
                table: "inventory_transfer_lines",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_lines_salon_id_inventory_transfer_id_display_order",
                table: "inventory_transfer_lines",
                columns: new[] { "salon_id", "inventory_transfer_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_lines_salon_id_inventory_transfer_id_product_id",
                table: "inventory_transfer_lines",
                columns: new[] { "salon_id", "inventory_transfer_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_status_history_inventory_transfer_id_salon_id",
                table: "inventory_transfer_status_history",
                columns: new[] { "inventory_transfer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfer_status_history_salon_id_inventory_transfer_id_changed_at_utc",
                table: "inventory_transfer_status_history",
                columns: new[] { "salon_id", "inventory_transfer_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_destination_branch_id_salon_id",
                table: "inventory_transfers",
                columns: new[] { "destination_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_inbound_stock_transaction_id_salon_id_destination_branch_id",
                table: "inventory_transfers",
                columns: new[] { "inbound_stock_transaction_id", "salon_id", "destination_branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_outbound_stock_transaction_id_salon_id_source_branch_id",
                table: "inventory_transfers",
                columns: new[] { "outbound_stock_transaction_id", "salon_id", "source_branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_salon_id_destination_branch_id_local_transfer_date_status",
                table: "inventory_transfers",
                columns: new[] { "salon_id", "destination_branch_id", "local_transfer_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_salon_id_idempotency_key",
                table: "inventory_transfers",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_salon_id_source_branch_id_local_transfer_date_status",
                table: "inventory_transfers",
                columns: new[] { "salon_id", "source_branch_id", "local_transfer_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_salon_id_transfer_number",
                table: "inventory_transfers",
                columns: new[] { "salon_id", "transfer_number" },
                unique: true,
                filter: "[transfer_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_transfers_source_branch_id_salon_id",
                table: "inventory_transfers",
                columns: new[] { "source_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_product_id_salon_id",
                table: "purchase_order_lines",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_purchase_order_id_salon_id",
                table: "purchase_order_lines",
                columns: new[] { "purchase_order_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_salon_id_purchase_order_id_display_order",
                table: "purchase_order_lines",
                columns: new[] { "salon_id", "purchase_order_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_lines_salon_id_purchase_order_id_product_id",
                table: "purchase_order_lines",
                columns: new[] { "salon_id", "purchase_order_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_status_history_purchase_order_id_salon_id",
                table: "purchase_order_status_history",
                columns: new[] { "purchase_order_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_order_status_history_salon_id_purchase_order_id_changed_at_utc",
                table: "purchase_order_status_history",
                columns: new[] { "salon_id", "purchase_order_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_branch_id_salon_id",
                table: "purchase_orders",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_salon_id_branch_id_local_order_date_status",
                table: "purchase_orders",
                columns: new[] { "salon_id", "branch_id", "local_order_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_salon_id_purchase_order_number",
                table: "purchase_orders",
                columns: new[] { "salon_id", "purchase_order_number" },
                unique: true,
                filter: "[purchase_order_number] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_salon_id_supplier_id_local_order_date",
                table: "purchase_orders",
                columns: new[] { "salon_id", "supplier_id", "local_order_date" });

            migrationBuilder.CreateIndex(
                name: "IX_purchase_orders_supplier_id_salon_id",
                table: "purchase_orders",
                columns: new[] { "supplier_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_branch_id_salon_id",
                table: "stock_movements",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_product_id_salon_id",
                table: "stock_movements",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_salon_id_branch_id_product_id_occurred_at_utc",
                table: "stock_movements",
                columns: new[] { "salon_id", "branch_id", "product_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_salon_id_stock_transaction_id_product_id",
                table: "stock_movements",
                columns: new[] { "salon_id", "stock_transaction_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_movements_stock_transaction_id_salon_id_branch_id",
                table: "stock_movements",
                columns: new[] { "stock_transaction_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_branch_id_salon_id",
                table: "stock_transactions",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_reverses_transaction_id_salon_id_branch_id",
                table: "stock_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_salon_id_branch_id_local_business_date_transaction_type",
                table: "stock_transactions",
                columns: new[] { "salon_id", "branch_id", "local_business_date", "transaction_type" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_salon_id_idempotency_key",
                table: "stock_transactions",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true,
                filter: "[idempotency_key] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_salon_id_reverses_transaction_id",
                table: "stock_transactions",
                columns: new[] { "salon_id", "reverses_transaction_id" },
                unique: true,
                filter: "[reverses_transaction_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_salon_id_transaction_number",
                table: "stock_transactions",
                columns: new[] { "salon_id", "transaction_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_transactions_salon_id_transaction_type_source_reference_type_source_reference_id",
                table: "stock_transactions",
                columns: new[] { "salon_id", "transaction_type", "source_reference_type", "source_reference_id" },
                unique: true,
                filter: "[source_reference_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_is_active_deleted_at_utc",
                table: "suppliers",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_salon_id_code",
                table: "suppliers",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_salon_id_email_normalized",
                table: "suppliers",
                columns: new[] { "salon_id", "email_normalized" },
                unique: true,
                filter: "[email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_salon_id_mobile_normalized",
                table: "suppliers",
                columns: new[] { "salon_id", "mobile_normalized" },
                unique: true,
                filter: "[mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_salon_id_name_english",
                table: "suppliers",
                columns: new[] { "salon_id", "name_english" });

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_salon_id_tax_registration_number",
                table: "suppliers",
                columns: new[] { "salon_id", "tax_registration_number" },
                unique: true,
                filter: "[tax_registration_number] IS NOT NULL AND [deleted_at_utc] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "goods_receipt_lines");

            migrationBuilder.DropTable(
                name: "goods_receipt_status_history");

            migrationBuilder.DropTable(
                name: "inventory_transfer_lines");

            migrationBuilder.DropTable(
                name: "inventory_transfer_status_history");

            migrationBuilder.DropTable(
                name: "purchase_order_status_history");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "purchase_order_lines");

            migrationBuilder.DropTable(
                name: "goods_receipts");

            migrationBuilder.DropTable(
                name: "inventory_transfers");

            migrationBuilder.DropTable(
                name: "purchase_orders");

            migrationBuilder.DropTable(
                name: "stock_transactions");

            migrationBuilder.DropTable(
                name: "suppliers");

            migrationBuilder.DropCheckConstraint(
                name: "ck_branch_stock_average_cost",
                table: "branch_stock_balances");

            migrationBuilder.DropColumn(
                name: "average_cost",
                table: "branch_stock_balances");

            migrationBuilder.DropColumn(
                name: "last_movement_at_utc",
                table: "branch_stock_balances");
        }
    }
}
