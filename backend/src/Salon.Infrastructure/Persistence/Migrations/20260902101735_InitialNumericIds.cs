using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialNumericIds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: true),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    action = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    entity_name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    entity_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ip_address = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "cash_register_sessions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    cashier_user_id = table.Column<long>(type: "bigint", nullable: false),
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
                    approved_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    approval_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cash_register_sessions", x => x.id);
                    table.CheckConstraint("ck_cash_register_sessions_approval", "[approval_status] IN ('NOT_REQUIRED','PENDING','APPROVED')");
                    table.CheckConstraint("ck_cash_register_sessions_opening_float", "[opening_float_amount] >= 0");
                    table.CheckConstraint("ck_cash_register_sessions_status", "[status] IN ('OPEN','CLOSED')");
                });

            migrationBuilder.CreateTable(
                name: "country_profiles",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    country_code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    country_name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    default_currency_code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    default_currency_symbol = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    default_currency_decimal_digits = table.Column<int>(type: "int", nullable: false),
                    default_time_zone_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    default_language_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    phone_country_code = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    phone_min_length = table.Column<int>(type: "int", nullable: true),
                    phone_max_length = table.Column<int>(type: "int", nullable: true),
                    date_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    time_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    week_start_day = table.Column<int>(type: "int", nullable: false),
                    fiscal_year_start_month = table.Column<int>(type: "int", nullable: false),
                    fiscal_year_start_day = table.Column<int>(type: "int", nullable: false),
                    default_tax_system_code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_country_profiles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "customer_offers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    discount_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    discount_value = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    maximum_discount = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: true),
                    minimum_spend = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    starts_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    ends_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    first_booking_only = table.Column<bool>(type: "bit", nullable: false),
                    maximum_uses_per_customer = table.Column<int>(type: "int", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_offers", x => x.id);
                    table.CheckConstraint("CK_customer_offers_discount_type", "[discount_type] IN ('PERCENTAGE','FIXED')");
                });

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    scope = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    response_status_code = table.Column<int>(type: "int", nullable: true),
                    response_body_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    expires_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idempotency_records", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "languages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    native_name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    is_right_to_left = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_languages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "module_catalog",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    parent_module_id = table.Column<long>(type: "bigint", nullable: true),
                    code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    is_core = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_module_catalog", x => x.id);
                    table.ForeignKey(
                        name: "FK_module_catalog_module_catalog_parent_module_id",
                        column: x => x.parent_module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    message_type = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    payload_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    available_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    processed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    retry_count = table.Column<int>(type: "int", nullable: false),
                    last_error = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payment_method_catalog",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    supported_country_codes_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_method_catalog", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "payroll_periods",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    period_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    deduction_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    commission_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    approved_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    paid_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    paid_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    payment_reference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_periods", x => x.id);
                    table.UniqueConstraint("AK_payroll_periods_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_payroll_periods_amounts", "[gross_amount] >= 0 AND [deduction_amount] >= 0 AND [commission_amount] >= 0 AND [net_amount] >= 0");
                    table.CheckConstraint("ck_payroll_periods_approval", "([status] IN ('APPROVED','PAID') AND [approved_at_utc] IS NOT NULL AND [approved_by_user_id] IS NOT NULL) OR ([status] NOT IN ('APPROVED','PAID'))");
                    table.CheckConstraint("ck_payroll_periods_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_payroll_periods_dates", "[end_date] >= [start_date]");
                    table.CheckConstraint("ck_payroll_periods_payment", "([status] = 'PAID' AND [paid_at_utc] IS NOT NULL AND [paid_by_user_id] IS NOT NULL AND [payment_reference] IS NOT NULL) OR ([status] <> 'PAID' AND [paid_at_utc] IS NULL AND [paid_by_user_id] IS NULL)");
                    table.CheckConstraint("ck_payroll_periods_status", "[status] IN ('DRAFT','APPROVED','PAID','CANCELLED')");
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    module_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "setting_change_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    setting_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    old_value_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    new_value_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ip_address = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_setting_change_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "setting_definitions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    data_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    default_value_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    minimum_value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    maximum_value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    allowed_values_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_branch_overridable = table.Column<bool>(type: "bit", nullable: false),
                    required_permission_code = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_setting_definitions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "salons",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    country_profile_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    logo_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    business_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    business_email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salons", x => x.id);
                    table.ForeignKey(
                        name: "FK_salons_country_profiles_country_profile_id",
                        column: x => x.country_profile_id,
                        principalTable: "country_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "module_dependencies",
                columns: table => new
                {
                    module_id = table.Column<long>(type: "bigint", nullable: false),
                    depends_on_module_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_module_dependencies", x => new { x.module_id, x.depends_on_module_id });
                    table.ForeignKey(
                        name: "FK_module_dependencies_module_catalog_depends_on_module_id",
                        column: x => x.depends_on_module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_module_dependencies_module_catalog_module_id",
                        column: x => x.module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    cover_image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    gallery_image_urls_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    address_line1 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    address_line2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    locality = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    administrative_area = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    postal_code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    country_code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    time_zone_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.id);
                    table.UniqueConstraint("AK_branches_id_salon_id", x => new { x.id, x.salon_id });
                    table.ForeignKey(
                        name: "FK_branches_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    full_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    photo_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => x.id);
                    table.UniqueConstraint("AK_customers_id_salon_id", x => new { x.id, x.salon_id });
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

            migrationBuilder.CreateTable(
                name: "employees",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    photo_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    email_normalized = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    job_title_english = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    job_title_arabic = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    hire_date = table.Column<DateOnly>(type: "date", nullable: false),
                    is_bookable = table.Column<bool>(type: "bit", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employees", x => x.id);
                    table.UniqueConstraint("AK_employees_id_salon_id", x => new { x.id, x.salon_id });
                    table.ForeignKey(
                        name: "FK_employees_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_plans",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    artwork_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    validity_days = table.Column<int>(type: "int", nullable: false),
                    discount_percentage = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_plans", x => x.id);
                    table.UniqueConstraint("AK_membership_plans_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_membership_plans_discount", "[discount_percentage] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_membership_plans_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_membership_plans_price", "[price] >= 0");
                    table.CheckConstraint("ck_membership_plans_validity_days", "[validity_days] BETWEEN 1 AND 3650");
                    table.ForeignKey(
                        name: "FK_membership_plans_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "products",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    primary_image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    gallery_image_urls_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    brand = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    unit_of_measure = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    cost_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    retail_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    track_stock = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.id);
                    table.UniqueConstraint("AK_products_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_products_cost_price", "[cost_price] >= 0");
                    table.CheckConstraint("ck_products_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_products_retail_price", "[retail_price] >= 0");
                    table.ForeignKey(
                        name: "FK_products_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                    table.UniqueConstraint("AK_roles_id_salon_id", x => new { x.id, x.salon_id });
                    table.ForeignKey(
                        name: "FK_roles_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "salon_languages",
                columns: table => new
                {
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    language_id = table.Column<long>(type: "bigint", nullable: false),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    is_required = table.Column<bool>(type: "bit", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_languages", x => new { x.salon_id, x.language_id });
                    table.ForeignKey(
                        name: "FK_salon_languages_languages_language_id",
                        column: x => x.language_id,
                        principalTable: "languages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_languages_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salon_module_entitlements",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    module_id = table.Column<long>(type: "bigint", nullable: false),
                    is_allowed = table.Column<bool>(type: "bit", nullable: false),
                    starts_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    ends_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_module_entitlements", x => x.id);
                    table.ForeignKey(
                        name: "FK_salon_module_entitlements_module_catalog_module_id",
                        column: x => x.module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_module_entitlements_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salon_module_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    module_id = table.Column<long>(type: "bigint", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_module_settings", x => x.id);
                    table.ForeignKey(
                        name: "FK_salon_module_settings_module_catalog_module_id",
                        column: x => x.module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_module_settings_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salon_payment_methods",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    display_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    provider_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    secret_reference = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_payment_methods", x => x.id);
                    table.UniqueConstraint("AK_salon_payment_methods_id_salon_id_payment_method_id", x => new { x.id, x.salon_id, x.payment_method_id });
                    table.ForeignKey(
                        name: "FK_salon_payment_methods_payment_method_catalog_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_method_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salon_payment_methods_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "salon_setting_values",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    setting_definition_id = table.Column<long>(type: "bigint", nullable: false),
                    value_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_setting_values", x => x.id);
                    table.ForeignKey(
                        name: "FK_salon_setting_values_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_salon_setting_values_setting_definitions_setting_definition_id",
                        column: x => x.setting_definition_id,
                        principalTable: "setting_definitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "salon_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    country_code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    currency_code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_symbol = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    currency_decimal_digits = table.Column<int>(type: "int", nullable: false),
                    time_zone_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    default_language_code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    date_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    time_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    week_start_day = table.Column<int>(type: "int", nullable: false),
                    fiscal_year_start_month = table.Column<int>(type: "int", nullable: false),
                    fiscal_year_start_day = table.Column<int>(type: "int", nullable: false),
                    invoice_rounding_mode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    invoice_rounding_decimal_digits = table.Column<int>(type: "int", nullable: false),
                    is_tax_enabled = table.Column<bool>(type: "bit", nullable: false),
                    prices_include_tax = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_settings", x => x.id);
                    table.CheckConstraint("ck_salon_settings_currency_decimal_digits", "[currency_decimal_digits] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_salon_settings_fiscal_day", "[fiscal_year_start_day] BETWEEN 1 AND 31");
                    table.CheckConstraint("ck_salon_settings_fiscal_month", "[fiscal_year_start_month] BETWEEN 1 AND 12");
                    table.CheckConstraint("ck_salon_settings_rounding_decimal_digits", "[invoice_rounding_decimal_digits] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_salon_settings_week_start_day", "[week_start_day] BETWEEN 0 AND 6");
                    table.ForeignKey(
                        name: "FK_salon_settings_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "service_categories",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "service_packages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    banner_image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    validity_days = table.Column<int>(type: "int", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "suppliers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "tax_schemes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    country_code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    prices_include_tax = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_schemes", x => x.id);
                    table.UniqueConstraint("AK_tax_schemes_id_salon_id", x => new { x.id, x.salon_id });
                    table.ForeignKey(
                        name: "FK_tax_schemes_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "branch_module_overrides",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    module_id = table.Column<long>(type: "bigint", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    override_salon_setting = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_module_overrides", x => x.id);
                    table.ForeignKey(
                        name: "FK_branch_module_overrides_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_branch_module_overrides_module_catalog_module_id",
                        column: x => x.module_id,
                        principalTable: "module_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_payment_method_overrides",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_payment_method_overrides", x => x.id);
                    table.ForeignKey(
                        name: "FK_branch_payment_method_overrides_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_branch_payment_method_overrides_payment_method_catalog_payment_method_id",
                        column: x => x.payment_method_id,
                        principalTable: "payment_method_catalog",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_setting_values",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    setting_definition_id = table.Column<long>(type: "bigint", nullable: false),
                    value_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_setting_values", x => x.id);
                    table.ForeignKey(
                        name: "FK_branch_setting_values_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_branch_setting_values_setting_definitions_setting_definition_id",
                        column: x => x.setting_definition_id,
                        principalTable: "setting_definitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    currency_code = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    currency_symbol = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    currency_decimal_digits = table.Column<int>(type: "int", nullable: true),
                    time_zone_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    date_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    time_format = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    invoice_rounding_mode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    invoice_rounding_decimal_digits = table.Column<int>(type: "int", nullable: true),
                    is_tax_enabled = table.Column<bool>(type: "bit", nullable: true),
                    prices_include_tax = table.Column<bool>(type: "bit", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_settings", x => x.id);
                    table.CheckConstraint("ck_branch_settings_currency_decimal_digits", "[currency_decimal_digits] IS NULL OR [currency_decimal_digits] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_branch_settings_rounding_decimal_digits", "[invoice_rounding_decimal_digits] IS NULL OR [invoice_rounding_decimal_digits] BETWEEN 0 AND 4");
                    table.ForeignKey(
                        name: "FK_branch_settings_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_offer_branches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    offer_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_offer_branches", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_offer_branches_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_offer_branches_customer_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "customer_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_signup_challenges",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    default_branch_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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

            migrationBuilder.CreateTable(
                name: "document_sequences",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<long>(type: "bigint", nullable: false),
                    document_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    prefix = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    current_value = table.Column<long>(type: "bigint", nullable: false),
                    reset_policy = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    last_reset_date = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_document_sequences", x => x.id);
                    table.ForeignKey(
                        name: "FK_document_sequences_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_document_sequences_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "notification_templates",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<long>(type: "bigint", nullable: false),
                    language_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    banner_image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_templates", x => x.id);
                    table.ForeignKey(
                        name: "FK_notification_templates_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notification_templates_languages_language_id",
                        column: x => x.language_id,
                        principalTable: "languages",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notification_templates_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "stock_transactions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    transaction_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    transaction_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    source_reference_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    source_reference_id = table.Column<long>(type: "bigint", nullable: true),
                    source_reference_number = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    reverses_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    posted_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    guest_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    guest_mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    local_appointment_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    end_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    local_start_time_snapshot = table.Column<TimeOnly>(type: "time", nullable: false),
                    local_end_time_snapshot = table.Column<TimeOnly>(type: "time", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    customer_notes_snapshot = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    no_show_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    checked_in_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    started_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    completed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.id);
                    table.UniqueConstraint("AK_appointments_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_appointments_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.CheckConstraint("ck_salon_appointments_cancelled_timestamp", "[status] <> 'CANCELLED' OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)");
                    table.CheckConstraint("ck_salon_appointments_completed_timestamp", "[status] <> 'COMPLETED' OR [completed_at_utc] IS NOT NULL");
                    table.CheckConstraint("ck_salon_appointments_guest_identity", "[customer_id] IS NOT NULL OR ([source] = 'WALK_IN' AND [guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
                    table.CheckConstraint("ck_salon_appointments_source", "[source] IN ('ADMIN','WALK_IN','CUSTOMER_APP','ONLINE_BOOKING')");
                    table.CheckConstraint("ck_salon_appointments_status", "[status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
                    table.CheckConstraint("ck_salon_appointments_time", "[start_at_utc] < [end_at_utc]");
                    table.ForeignKey(
                        name: "FK_appointments_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointments_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointments_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_activations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    default_branch_id = table.Column<long>(type: "bigint", nullable: false),
                    token_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    redeemed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_activations", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_activations_branches_default_branch_id_salon_id",
                        columns: x => new { x.default_branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_activations_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_device_registrations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    installation_id = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    platform = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    push_token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    app_version = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    last_seen_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_device_registrations", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_device_registrations_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_favourites",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    target_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    target_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_favourites", x => x.id);
                    table.CheckConstraint("CK_customer_favourites_target_type", "[target_type] IN ('SERVICE','EMPLOYEE')");
                    table.ForeignKey(
                        name: "FK_customer_favourites_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_notifications",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    action_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    action_reference_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    read_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_notifications", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_notifications_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_offer_redemptions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    offer_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_id = table.Column<long>(type: "bigint", nullable: true),
                    invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    eligible_subtotal_snapshot = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    discount_amount_snapshot = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    redeemed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_offer_redemptions", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_offer_redemptions_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_offer_redemptions_customer_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "customer_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_offer_redemptions_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_accounts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    current_points = table.Column<long>(type: "bigint", nullable: false),
                    last_transaction_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_accounts", x => x.id);
                    table.UniqueConstraint("AK_loyalty_accounts_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_loyalty_accounts_id_salon_id_customer_id", x => new { x.id, x.salon_id, x.customer_id });
                    table.CheckConstraint("ck_loyalty_accounts_current_points", "[current_points] >= 0");
                    table.ForeignKey(
                        name: "FK_loyalty_accounts_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "app_users",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    avatar_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    full_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    email_normalized = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    phone_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    password_hash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    user_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    auth_version = table.Column<int>(type: "int", nullable: false),
                    last_login_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_app_users", x => x.id);
                    table.UniqueConstraint("AK_app_users_id_salon_id", x => new { x.id, x.salon_id });
                    table.ForeignKey(
                        name: "FK_app_users_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_app_users_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attendance_records",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    local_attendance_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    check_in_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    check_out_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    scheduled_minutes = table.Column<int>(type: "int", nullable: false),
                    worked_minutes = table.Column<int>(type: "int", nullable: false),
                    break_minutes = table.Column<int>(type: "int", nullable: false),
                    late_minutes = table.Column<int>(type: "int", nullable: false),
                    overtime_minutes = table.Column<int>(type: "int", nullable: false),
                    source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_records", x => x.id);
                    table.CheckConstraint("ck_attendance_records_minutes", "[scheduled_minutes] BETWEEN 0 AND 1440 AND [worked_minutes] BETWEEN 0 AND 1440 AND [break_minutes] BETWEEN 0 AND 1440 AND [late_minutes] BETWEEN 0 AND 1440 AND [overtime_minutes] BETWEEN 0 AND 1440");
                    table.CheckConstraint("ck_attendance_records_source", "[source] IN ('MANUAL','CLOCK','IMPORT')");
                    table.CheckConstraint("ck_attendance_records_status", "[status] IN ('PRESENT','ABSENT','LEAVE','HALF_DAY')");
                    table.CheckConstraint("ck_attendance_records_times", "[check_out_at_utc] IS NULL OR ([check_in_at_utc] IS NOT NULL AND [check_out_at_utc] >= [check_in_at_utc])");
                    table.ForeignKey(
                        name: "FK_attendance_records_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attendance_records_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_availability_rules",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    day_of_week = table.Column<int>(type: "int", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    is_available = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_availability_rules", x => x.id);
                    table.CheckConstraint("ck_employee_availability_dates", "[effective_to] IS NULL OR [effective_to] >= [effective_from]");
                    table.CheckConstraint("ck_employee_availability_day", "[day_of_week] BETWEEN 0 AND 6");
                    table.CheckConstraint("ck_employee_availability_time", "[start_time] < [end_time]");
                    table.ForeignKey(
                        name: "FK_employee_availability_rules_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_availability_rules_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_branch_assignments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_branch_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_employee_branch_assignments_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_branch_assignments_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_shifts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    shift_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    break_minutes = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_shifts", x => x.id);
                    table.CheckConstraint("ck_employee_shifts_break", "[break_minutes] BETWEEN 0 AND 720");
                    table.CheckConstraint("ck_employee_shifts_time", "[start_time] < [end_time]");
                    table.ForeignKey(
                        name: "FK_employee_shifts_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_shifts_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_time_off",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    approved_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_time_off", x => x.id);
                    table.CheckConstraint("ck_employee_time_off_approval", "([status] = 'APPROVED' AND [approved_by_user_id] IS NOT NULL AND [approved_at_utc] IS NOT NULL) OR ([status] <> 'APPROVED')");
                    table.CheckConstraint("ck_employee_time_off_dates", "[end_date] >= [start_date]");
                    table.CheckConstraint("ck_employee_time_off_status", "[status] IN ('PENDING','APPROVED','REJECTED','CANCELLED')");
                    table.CheckConstraint("ck_employee_time_off_times", "([start_time] IS NULL AND [end_time] IS NULL) OR ([start_time] IS NOT NULL AND [end_time] IS NOT NULL AND [start_time] < [end_time])");
                    table.CheckConstraint("ck_employee_time_off_type", "[type] IN ('ANNUAL_LEAVE','SICK_LEAVE','UNPAID_LEAVE','OTHER')");
                    table.ForeignKey(
                        name: "FK_employee_time_off_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_time_off_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    payroll_period_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    employee_name_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    base_salary_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    attendance_deduction_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    commission_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    net_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    scheduled_minutes = table.Column<int>(type: "int", nullable: false),
                    worked_minutes = table.Column<int>(type: "int", nullable: false),
                    absent_days = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_entries", x => x.id);
                    table.CheckConstraint("ck_payroll_entries_amounts", "[base_salary_amount] >= 0 AND [attendance_deduction_amount] >= 0 AND [commission_amount] >= 0 AND [gross_amount] >= 0 AND [net_amount] >= 0");
                    table.CheckConstraint("ck_payroll_entries_minutes", "[scheduled_minutes] >= 0 AND [worked_minutes] >= 0 AND [absent_days] >= 0");
                    table.CheckConstraint("ck_payroll_entries_status", "[status] IN ('DRAFT','APPROVED','PAID','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_payroll_entries_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_entries_payroll_periods_payroll_period_id_salon_id",
                        columns: x => new { x.payroll_period_id, x.salon_id },
                        principalTable: "payroll_periods",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_membership_plans",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    membership_plan_id = table.Column<long>(type: "bigint", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_membership_plans", x => x.id);
                    table.CheckConstraint("ck_branch_membership_plans_price", "[override_price] IS NULL OR [override_price] >= 0");
                    table.ForeignKey(
                        name: "FK_branch_membership_plans_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_membership_plans_membership_plans_membership_plan_id_salon_id",
                        columns: x => new { x.membership_plan_id, x.salon_id },
                        principalTable: "membership_plans",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_product_settings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    reorder_level = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    is_available_for_sale = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_product_settings", x => x.id);
                    table.CheckConstraint("ck_branch_product_override_price", "[override_price] IS NULL OR [override_price] >= 0");
                    table.CheckConstraint("ck_branch_product_reorder_level", "[reorder_level] >= 0");
                    table.ForeignKey(
                        name: "FK_branch_product_settings_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_product_settings_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_stock_balances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity_on_hand = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    quantity_reserved = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    average_cost = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    last_movement_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_stock_balances", x => x.id);
                    table.CheckConstraint("ck_branch_stock_average_cost", "[average_cost] >= 0");
                    table.CheckConstraint("ck_branch_stock_on_hand", "[quantity_on_hand] >= 0");
                    table.CheckConstraint("ck_branch_stock_reserved", "[quantity_reserved] >= 0");
                    table.CheckConstraint("ck_branch_stock_reserved_not_exceed_on_hand", "[quantity_reserved] <= [quantity_on_hand]");
                    table.ForeignKey(
                        name: "FK_branch_stock_balances_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_stock_balances_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_barcodes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    barcode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    barcode_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_barcodes", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_barcodes_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                columns: table => new
                {
                    role_id = table.Column<long>(type: "bigint", nullable: false),
                    permission_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "FK_role_permissions_permissions_permission_id",
                        column: x => x.permission_id,
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "services",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    service_category_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    image_url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    description_english = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    description_arabic = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    duration_minutes = table.Column<int>(type: "int", nullable: false),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_services", x => x.id);
                    table.UniqueConstraint("AK_services_id_salon_id", x => new { x.id, x.salon_id });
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

            migrationBuilder.CreateTable(
                name: "branch_service_packages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    service_package_id = table.Column<long>(type: "bigint", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    available_from = table.Column<DateOnly>(type: "date", nullable: true),
                    available_to = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "purchase_orders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    supplier_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                name: "tax_components",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tax_scheme_id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    calculation_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_components", x => x.id);
                    table.UniqueConstraint("AK_tax_components_id_tax_scheme_id", x => new { x.id, x.tax_scheme_id });
                    table.ForeignKey(
                        name: "FK_tax_components_tax_schemes_tax_scheme_id",
                        column: x => x.tax_scheme_id,
                        principalTable: "tax_schemes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    source_branch_id = table.Column<long>(type: "bigint", nullable: false),
                    destination_branch_id = table.Column<long>(type: "bigint", nullable: false),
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
                    outbound_stock_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    inbound_stock_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    stock_transaction_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    source_line_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "appointment_status_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    branch_id_snapshot = table.Column<long>(type: "bigint", nullable: false),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_status_history", x => x.id);
                    table.CheckConstraint("ck_appointment_status_history_from_status", "[from_status] IS NULL OR [from_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
                    table.CheckConstraint("ck_appointment_status_history_to_status", "[to_status] IN ('BOOKED','CONFIRMED','CHECKED_IN','IN_SERVICE','COMPLETED','CANCELLED','NO_SHOW')");
                    table.ForeignKey(
                        name: "FK_appointment_status_history_appointments_appointment_id_salon_id",
                        columns: x => new { x.appointment_id, x.salon_id },
                        principalTable: "appointments",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_appointment_reviews",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_id = table.Column<long>(type: "bigint", nullable: false),
                    rating = table.Column<int>(type: "int", nullable: false),
                    comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_appointment_reviews", x => x.id);
                    table.CheckConstraint("CK_customer_appointment_reviews_rating", "[rating] >= 1 AND [rating] <= 5");
                    table.ForeignKey(
                        name: "FK_customer_appointment_reviews_appointments_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "appointments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_appointment_reviews_customers_customer_id_salon_id",
                        columns: x => new { x.customer_id, x.salon_id },
                        principalTable: "customers",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "salon_invoices",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_id = table.Column<long>(type: "bigint", nullable: true),
                    customer_id = table.Column<long>(type: "bigint", nullable: true),
                    invoice_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    completion_idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    completion_request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    country_code_snapshot = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    time_zone_id_snapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    cashier_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    salon_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    branch_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    branch_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    branch_phone_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    branch_email_snapshot = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    branch_address_line1_snapshot = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    branch_address_line2_snapshot = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    branch_locality_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    branch_administrative_area_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    branch_postal_code_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    customer_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    customer_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    customer_mobile_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    guest_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    guest_mobile_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    commercial_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_invoices", x => x.id);
                    table.UniqueConstraint("AK_salon_invoices_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_salon_invoices_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.CheckConstraint("ck_salon_invoices_adjustment_limits", "[line_adjustment_amount] + [invoice_adjustment_amount] <= [gross_amount]");
                    table.CheckConstraint("ck_salon_invoices_commercial_status", "[commercial_status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_salon_invoices_completion_idempotency", "([completion_idempotency_key] IS NULL AND [completion_request_hash] IS NULL) OR ([completion_idempotency_key] IS NOT NULL AND [completion_request_hash] IS NOT NULL)");
                    table.CheckConstraint("ck_salon_invoices_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_salon_invoices_customer_snapshots", "[customer_id] IS NULL OR ([customer_code_snapshot] IS NOT NULL AND [customer_name_snapshot] IS NOT NULL AND [customer_mobile_snapshot] IS NOT NULL)");
                    table.CheckConstraint("ck_salon_invoices_draft_state", "[commercial_status] <> 'DRAFT' OR ([invoice_number] IS NULL AND [posted_at_utc] IS NULL AND [voided_at_utc] IS NULL AND [paid_amount] = 0 AND [refunded_amount] = 0 AND [settlement_status] = 'UNPAID')");
                    table.CheckConstraint("ck_salon_invoices_identity", "[commercial_status] = 'DRAFT' OR [customer_id] IS NOT NULL OR ([guest_name] IS NOT NULL AND LEN(LTRIM(RTRIM([guest_name]))) > 0)");
                    table.CheckConstraint("ck_salon_invoices_payment_totals", "[refunded_amount] <= [paid_amount] AND [balance_due_amount] = [grand_total_amount] - [paid_amount]");
                    table.CheckConstraint("ck_salon_invoices_posted_state", "[commercial_status] = 'DRAFT' OR ([invoice_number] IS NOT NULL AND [posted_at_utc] IS NOT NULL AND [balance_due_amount] = 0)");
                    table.CheckConstraint("ck_salon_invoices_settlement_status", "[settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')");
                    table.CheckConstraint("ck_salon_invoices_settlement_totals", "([settlement_status] = 'UNPAID' AND [commercial_status] = 'DRAFT' AND [paid_amount] = 0 AND [refunded_amount] = 0) OR ([settlement_status] = 'PAID' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = 0) OR ([settlement_status] = 'PARTIALLY_REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] > 0 AND [refunded_amount] < [paid_amount]) OR ([settlement_status] = 'REFUNDED' AND [paid_amount] = [grand_total_amount] AND [refunded_amount] = [paid_amount])");
                    table.CheckConstraint("ck_salon_invoices_source", "[source] IN ('POS','APPOINTMENT')");
                    table.CheckConstraint("ck_salon_invoices_totals_nonnegative", "[gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [invoice_adjustment_amount] >= 0 AND [taxable_amount] >= 0 AND [tax_amount] >= 0 AND [grand_total_amount] >= 0 AND [paid_amount] >= 0 AND [refunded_amount] >= 0 AND [balance_due_amount] >= 0");
                    table.CheckConstraint("ck_salon_invoices_void_state", "([commercial_status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL) OR ([commercial_status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");
                    table.CheckConstraint("ck_salon_invoices_zero_total", "[grand_total_amount] <> 0 OR ([paid_amount] = 0 AND ([commercial_status] = 'DRAFT' OR [settlement_status] = 'PAID'))");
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
                name: "customer_password_reset_challenges",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    login_normalized = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    code_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    failed_attempt_count = table.Column<int>(type: "int", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    verified_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    reset_token_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    consumed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_password_reset_challenges", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_password_reset_challenges_app_users_user_id",
                        column: x => x.user_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_branch_access",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_branch_access", x => new { x.user_id, x.branch_id });
                    table.ForeignKey(
                        name: "FK_user_branch_access_app_users_user_id",
                        column: x => x.user_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_branch_access_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_role_assignments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    role_id = table.Column<long>(type: "bigint", nullable: false),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<long>(type: "bigint", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_role_assignments", x => x.id);
                    table.CheckConstraint("ck_user_role_assignment_scope", "([scope_type] = 'SALON' AND [branch_id] IS NULL AND [scope_id] = [salon_id]) OR ([scope_type] = 'BRANCH' AND [branch_id] IS NOT NULL AND [scope_id] = [branch_id])");
                    table.ForeignKey(
                        name: "FK_user_role_assignments_app_users_user_id_salon_id",
                        columns: x => new { x.user_id, x.salon_id },
                        principalTable: "app_users",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_roles_role_id_salon_id",
                        columns: x => new { x.role_id, x.salon_id },
                        principalTable: "roles",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appointment_services",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    service_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    service_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    service_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    duration_minutes_snapshot = table.Column<int>(type: "int", nullable: false),
                    unit_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    quantity = table.Column<int>(type: "int", nullable: false),
                    line_start_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    line_end_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_services", x => x.id);
                    table.UniqueConstraint("AK_appointment_services_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_appointment_services_id_salon_id_appointment_id_service_id", x => new { x.id, x.salon_id, x.appointment_id, x.service_id });
                    table.CheckConstraint("ck_appointment_services_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_appointment_services_duration", "[duration_minutes_snapshot] BETWEEN 5 AND 720");
                    table.CheckConstraint("ck_appointment_services_price", "[unit_price_snapshot] >= 0");
                    table.CheckConstraint("ck_appointment_services_quantity", "[quantity] BETWEEN 1 AND 999");
                    table.CheckConstraint("ck_appointment_services_status", "[status] IN ('PENDING','IN_SERVICE','COMPLETED','CANCELLED')");
                    table.CheckConstraint("ck_appointment_services_time", "[line_start_at_utc] < [line_end_at_utc]");
                    table.ForeignKey(
                        name: "FK_appointment_services_appointments_appointment_id_salon_id",
                        columns: x => new { x.appointment_id, x.salon_id },
                        principalTable: "appointments",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_services_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branch_service_price_overrides",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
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
                name: "commission_rules",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    employee_id = table.Column<long>(type: "bigint", nullable: true),
                    service_id = table.Column<long>(type: "bigint", nullable: true),
                    product_id = table.Column<long>(type: "bigint", nullable: true),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    applies_to = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    calculation_method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    basis = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    value = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    priority = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_commission_rules", x => x.id);
                    table.UniqueConstraint("AK_commission_rules_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_commission_rules_applies_to", "[applies_to] IN ('SERVICE','PRODUCT','ALL')");
                    table.CheckConstraint("ck_commission_rules_basis", "[basis] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')");
                    table.CheckConstraint("ck_commission_rules_dates", "[effective_to] IS NULL OR [effective_to] >= [effective_from]");
                    table.CheckConstraint("ck_commission_rules_method", "[calculation_method] IN ('PERCENTAGE','FIXED')");
                    table.CheckConstraint("ck_commission_rules_target", "([applies_to] = 'SERVICE' AND [product_id] IS NULL) OR ([applies_to] = 'PRODUCT' AND [service_id] IS NULL) OR ([applies_to] = 'ALL' AND [service_id] IS NULL AND [product_id] IS NULL)");
                    table.CheckConstraint("ck_commission_rules_value", "[value] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [value] <= 100)");
                    table.ForeignKey(
                        name: "FK_commission_rules_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commission_rules_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commission_rules_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_commission_rules_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_offer_services",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    offer_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_offer_services", x => x.id);
                    table.ForeignKey(
                        name: "FK_customer_offer_services_customer_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "customer_offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_offer_services_services_service_id",
                        column: x => x.service_id,
                        principalTable: "services",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_skills",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    proficiency_level = table.Column<int>(type: "int", nullable: false),
                    custom_duration_minutes = table.Column<int>(type: "int", nullable: true),
                    is_bookable = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_skills", x => x.id);
                    table.CheckConstraint("ck_employee_skills_custom_duration", "[custom_duration_minutes] IS NULL OR [custom_duration_minutes] BETWEEN 5 AND 720");
                    table.CheckConstraint("ck_employee_skills_proficiency", "[proficiency_level] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_employee_skills_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_skills_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "service_package_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    service_package_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    allowed_quantity = table.Column<int>(type: "int", nullable: false),
                    validity_days_override = table.Column<int>(type: "int", nullable: true),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_package_items", x => x.id);
                    table.UniqueConstraint("AK_service_package_items_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_service_package_items_id_salon_id_service_package_id", x => new { x.id, x.salon_id, x.service_package_id });
                    table.UniqueConstraint("AK_service_package_items_id_salon_id_service_package_id_service_id", x => new { x.id, x.salon_id, x.service_package_id, x.service_id });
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

            migrationBuilder.CreateTable(
                name: "goods_receipts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_order_id = table.Column<long>(type: "bigint", nullable: false),
                    supplier_id = table.Column<long>(type: "bigint", nullable: false),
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
                    posted_stock_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    reversal_stock_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_order_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_order_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    branch_id_snapshot = table.Column<long>(type: "bigint", nullable: false),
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
                name: "tax_rates",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tax_component_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<long>(type: "bigint", nullable: false),
                    percentage = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_rates", x => x.id);
                    table.ForeignKey(
                        name: "FK_tax_rates_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tax_rates_tax_components_tax_component_id",
                        column: x => x.tax_component_id,
                        principalTable: "tax_components",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "inventory_transfer_lines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    inventory_transfer_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    inventory_transfer_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    branch_id_snapshot = table.Column<long>(type: "bigint", nullable: true),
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
                name: "invoice_status_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    event_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    from_commercial_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_commercial_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    from_settlement_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_settlement_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_status_history", x => x.id);
                    table.CheckConstraint("ck_invoice_status_history_commercial_status", "([from_commercial_status] IS NULL OR [from_commercial_status] IN ('DRAFT','POSTED','VOIDED')) AND ([to_commercial_status] IS NULL OR [to_commercial_status] IN ('DRAFT','POSTED','VOIDED'))");
                    table.CheckConstraint("ck_invoice_status_history_dimension", "([event_type] = 'COMMERCIAL' AND [to_commercial_status] IS NOT NULL AND [from_settlement_status] IS NULL AND [to_settlement_status] IS NULL) OR ([event_type] = 'SETTLEMENT' AND [to_settlement_status] IS NOT NULL AND [from_commercial_status] IS NULL AND [to_commercial_status] IS NULL)");
                    table.CheckConstraint("ck_invoice_status_history_event_type", "[event_type] IN ('COMMERCIAL','SETTLEMENT')");
                    table.CheckConstraint("ck_invoice_status_history_settlement_status", "([from_settlement_status] IS NULL OR [from_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED')) AND ([to_settlement_status] IS NULL OR [to_settlement_status] IN ('UNPAID','PAID','PARTIALLY_REFUNDED','REFUNDED'))");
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    return_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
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
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    posted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    voided_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    void_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_returns", x => x.id);
                    table.UniqueConstraint("AK_sales_returns_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_sales_returns_id_salon_id_branch_id", x => new { x.id, x.salon_id, x.branch_id });
                    table.UniqueConstraint("AK_sales_returns_id_salon_id_branch_id_invoice_id", x => new { x.id, x.salon_id, x.branch_id, x.invoice_id });
                    table.CheckConstraint("ck_sales_returns_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");
                    table.CheckConstraint("ck_sales_returns_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_sales_returns_idempotency", "([idempotency_key] IS NULL AND [request_hash] IS NULL) OR ([idempotency_key] IS NOT NULL AND [request_hash] IS NOT NULL)");
                    table.CheckConstraint("ck_sales_returns_posted_state", "[status] <> 'POSTED' OR [posted_at_utc] IS NOT NULL");
                    table.CheckConstraint("ck_sales_returns_status", "[status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_sales_returns_void_state", "([status] = 'VOIDED' AND [voided_at_utc] IS NOT NULL AND [void_reason] IS NOT NULL AND [posted_at_utc] IS NULL) OR ([status] <> 'VOIDED' AND [voided_at_utc] IS NULL AND [void_reason] IS NULL)");
                    table.ForeignKey(
                        name: "FK_sales_returns_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "appointment_service_employees",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    appointment_service_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    role_code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    contribution_method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    contribution_value = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    assigned_start_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    assigned_end_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_service_employees", x => x.id);
                    table.CheckConstraint("ck_appointment_service_employees_contribution_method", "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
                    table.CheckConstraint("ck_appointment_service_employees_contribution_value", "[contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_appointment_service_employees_percentage_required", "[contribution_method] <> 'PERCENTAGE' OR [contribution_value] IS NOT NULL");
                    table.CheckConstraint("ck_appointment_service_employees_time", "[assigned_start_at_utc] < [assigned_end_at_utc]");
                    table.ForeignKey(
                        name: "FK_appointment_service_employees_appointment_services_appointment_service_id_salon_id",
                        columns: x => new { x.appointment_service_id, x.salon_id },
                        principalTable: "appointment_services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_appointment_service_employees_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    line_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: true),
                    product_id = table.Column<long>(type: "bigint", nullable: true),
                    membership_plan_id = table.Column<long>(type: "bigint", nullable: true),
                    service_package_id = table.Column<long>(type: "bigint", nullable: true),
                    appointment_service_id = table.Column<long>(type: "bigint", nullable: true),
                    item_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    item_name_english_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    item_name_arabic_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    unit_of_measure_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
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
                    item_reference_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_lines", x => x.id);
                    table.UniqueConstraint("AK_invoice_lines_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_invoice_lines_id_salon_id_invoice_id", x => new { x.id, x.salon_id, x.invoice_id });
                    table.UniqueConstraint("AK_invoice_lines_id_salon_id_invoice_id_line_type_item_reference_id", x => new { x.id, x.salon_id, x.invoice_id, x.line_type, x.item_reference_id });
                    table.CheckConstraint("ck_invoice_lines_appointment_service", "[appointment_service_id] IS NULL OR [line_type] = 'SERVICE'");
                    table.CheckConstraint("ck_invoice_lines_catalog_reference", "([line_type] = 'SERVICE' AND [service_id] IS NOT NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PRODUCT' AND [service_id] IS NULL AND [product_id] IS NOT NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NULL) OR ([line_type] = 'MEMBERSHIP' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NOT NULL AND [service_package_id] IS NULL) OR ([line_type] = 'PACKAGE' AND [service_id] IS NULL AND [product_id] IS NULL AND [membership_plan_id] IS NULL AND [service_package_id] IS NOT NULL)");
                    table.CheckConstraint("ck_invoice_lines_cost_snapshots", "([line_type] = 'PRODUCT' AND [product_unit_cost_snapshot] IS NOT NULL AND [product_total_cost_snapshot] IS NOT NULL AND [product_unit_cost_snapshot] >= 0 AND [product_total_cost_snapshot] = [quantity] * [product_unit_cost_snapshot]) OR ([line_type] <> 'PRODUCT' AND [product_unit_cost_snapshot] IS NULL AND [product_total_cost_snapshot] IS NULL)");
                    table.CheckConstraint("ck_invoice_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_invoice_lines_formulas", "[gross_amount] = [quantity] * [charged_unit_price_snapshot] AND [discounted_amount] = [gross_amount] - [line_adjustment_amount] - [allocated_invoice_adjustment_amount] AND (([prices_include_tax_snapshot] = 1 AND [line_total_amount] = [discounted_amount] AND [taxable_base_amount] = [discounted_amount] - [tax_amount]) OR ([prices_include_tax_snapshot] = 0 AND [taxable_base_amount] = [discounted_amount] AND [line_total_amount] = [discounted_amount] + [tax_amount]))");
                    table.CheckConstraint("ck_invoice_lines_money", "[catalog_unit_price_snapshot] >= 0 AND [charged_unit_price_snapshot] >= 0 AND [gross_amount] >= 0 AND [line_adjustment_amount] >= 0 AND [allocated_invoice_adjustment_amount] >= 0 AND [discounted_amount] >= 0 AND [taxable_base_amount] >= 0 AND [tax_amount] >= 0 AND [line_total_amount] >= 0");
                    table.CheckConstraint("ck_invoice_lines_price_override_reason", "[catalog_unit_price_snapshot] = [charged_unit_price_snapshot] OR ([price_override_reason] IS NOT NULL AND LEN(LTRIM(RTRIM([price_override_reason]))) > 0)");
                    table.CheckConstraint("ck_invoice_lines_quantity", "[quantity] > 0 AND ([line_type] NOT IN ('MEMBERSHIP','PACKAGE') OR [quantity] = 1)");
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
                name: "goods_receipt_status_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    goods_receipt_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    branch_id_snapshot = table.Column<long>(type: "bigint", nullable: false),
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    goods_receipt_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_order_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_order_line_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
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

            migrationBuilder.CreateTable(
                name: "invoice_payments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    sales_return_id = table.Column<long>(type: "bigint", nullable: true),
                    parent_payment_id = table.Column<long>(type: "bigint", nullable: true),
                    payment_number = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    salon_payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    method_code_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    method_name_snapshot = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    provider_code_snapshot = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    direction = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    cash_tendered_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    cash_change_returned_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    currency_code_snapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    currency_decimal_digits_snapshot = table.Column<int>(type: "int", nullable: false),
                    external_reference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    provider_transaction_id = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    masked_display_value = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    initiated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    succeeded_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    failed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    failure_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_payments", x => x.id);
                    table.UniqueConstraint("AK_invoice_payments_id_salon_id_branch_id_invoice_id", x => new { x.id, x.salon_id, x.branch_id, x.invoice_id });
                    table.CheckConstraint("ck_invoice_payments_amount", "[amount] > 0");
                    table.CheckConstraint("ck_invoice_payments_cash", "([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH' AND [cash_tendered_amount] IS NOT NULL AND [cash_change_returned_amount] IS NOT NULL AND [cash_tendered_amount] >= [amount] AND [cash_change_returned_amount] = [cash_tendered_amount] - [amount]) OR (NOT ([direction] = 'PAYMENT' AND [status] = 'SUCCEEDED' AND [method_code_snapshot] = 'CASH') AND [cash_tendered_amount] IS NULL AND [cash_change_returned_amount] IS NULL)");
                    table.CheckConstraint("ck_invoice_payments_cash_status", "[method_code_snapshot] <> 'CASH' OR [status] = 'SUCCEEDED'");
                    table.CheckConstraint("ck_invoice_payments_currency_digits", "[currency_decimal_digits_snapshot] BETWEEN 0 AND 4");
                    table.CheckConstraint("ck_invoice_payments_direction", "[direction] IN ('PAYMENT','REFUND')");
                    table.CheckConstraint("ck_invoice_payments_method_code", "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD')");
                    table.CheckConstraint("ck_invoice_payments_relationship", "([direction] = 'PAYMENT' AND [parent_payment_id] IS NULL AND [sales_return_id] IS NULL) OR ([direction] = 'REFUND' AND [parent_payment_id] IS NOT NULL)");
                    table.CheckConstraint("ck_invoice_payments_status", "[status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
                    table.CheckConstraint("ck_invoice_payments_status_timestamps", "([status] = 'PENDING' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'SUCCEEDED' AND [succeeded_at_utc] IS NOT NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'FAILED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NOT NULL AND [cancelled_at_utc] IS NULL) OR ([status] = 'CANCELLED' AND [succeeded_at_utc] IS NULL AND [failed_at_utc] IS NULL AND [cancelled_at_utc] IS NOT NULL)");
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
                name: "sales_return_status_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    sales_return_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_return_status_history", x => x.id);
                    table.CheckConstraint("ck_sales_return_status_history_from_status", "[from_status] IS NULL OR [from_status] IN ('DRAFT','POSTED','VOIDED')");
                    table.CheckConstraint("ck_sales_return_status_history_to_status", "[to_status] IN ('DRAFT','POSTED','VOIDED')");
                    table.ForeignKey(
                        name: "FK_sales_return_status_history_sales_returns_sales_return_id_salon_id_branch_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_packages",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    service_package_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_branch_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    package_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    package_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    package_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    package_price_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    purchased_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    validity_days_snapshot = table.Column<int>(type: "int", nullable: false),
                    purchase_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    cancelled_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    cancellation_reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_packages", x => x.id);
                    table.UniqueConstraint("AK_customer_packages_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_customer_packages_cancellation", "([status] = 'CANCELLED' AND [cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL) OR ([status] <> 'CANCELLED' AND [cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL)");
                    table.CheckConstraint("ck_customer_packages_prices", "[package_price_snapshot] >= 0 AND [purchased_price] >= 0");
                    table.CheckConstraint("ck_customer_packages_status", "[status] IN ('ACTIVE','CONSUMED','EXPIRED','CANCELLED')");
                    table.CheckConstraint("ck_customer_packages_validity", "[validity_days_snapshot] BETWEEN 1 AND 3650 AND [purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    employee_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    employee_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
                    contribution_method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    contribution_value = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_line_employees", x => x.id);
                    table.UniqueConstraint("AK_invoice_line_employees_id_salon_id_invoice_id_invoice_line_id_employee_id", x => new { x.id, x.salon_id, x.invoice_id, x.invoice_line_id, x.employee_id });
                    table.CheckConstraint("ck_invoice_line_employees_contribution_method", "[contribution_method] IN ('PERCENTAGE','ROLE_BASED','INDIVIDUAL')");
                    table.CheckConstraint("ck_invoice_line_employees_contribution_value", "([contribution_method] = 'PERCENTAGE' AND [contribution_value] BETWEEN 0 AND 100) OR ([contribution_method] <> 'PERCENTAGE' AND ([contribution_value] IS NULL OR [contribution_value] BETWEEN 0 AND 100))");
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    source_tax_scheme_id = table.Column<long>(type: "bigint", nullable: true),
                    source_tax_component_id = table.Column<long>(type: "bigint", nullable: true),
                    component_code_snapshot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    component_name_english_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    component_name_arabic_snapshot = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    prices_include_tax_snapshot = table.Column<bool>(type: "bit", nullable: false),
                    tax_rate_percentage = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    taxable_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    calculation_order = table.Column<int>(type: "int", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_line_tax_components", x => x.id);
                    table.CheckConstraint("ck_invoice_line_tax_components_amounts", "[taxable_amount] >= 0 AND [tax_amount] >= 0");
                    table.CheckConstraint("ck_invoice_line_tax_components_order", "[calculation_order] BETWEEN 0 AND 9999 AND [display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_invoice_line_tax_components_rate", "[tax_rate_percentage] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_invoice_line_tax_components_source", "([source_tax_scheme_id] IS NULL AND [source_tax_component_id] IS NULL) OR ([source_tax_scheme_id] IS NOT NULL AND [source_tax_component_id] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_tax_components_source_tax_component_id_source_tax_scheme_id",
                        columns: x => new { x.source_tax_component_id, x.source_tax_scheme_id },
                        principalTable: "tax_components",
                        principalColumns: new[] { "id", "tax_scheme_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_line_tax_components_tax_schemes_source_tax_scheme_id_salon_id",
                        columns: x => new { x.source_tax_scheme_id, x.salon_id },
                        principalTable: "tax_schemes",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loyalty_transactions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    loyalty_account_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    reverses_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: true),
                    sales_return_id = table.Column<long>(type: "bigint", nullable: true),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loyalty_transactions", x => x.id);
                    table.UniqueConstraint("AK_loyalty_transactions_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_loyalty_transactions_id_salon_id_loyalty_account_id_customer_id", x => new { x.id, x.salon_id, x.loyalty_account_id, x.customer_id });
                    table.CheckConstraint("ck_loyalty_transactions_balance", "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [points_delta]");
                    table.CheckConstraint("ck_loyalty_transactions_points_range", "[points_delta] BETWEEN -1000000000 AND 1000000000 AND [points_delta] <> 0");
                    table.CheckConstraint("ck_loyalty_transactions_reversal", "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_loyalty_transactions_source", "[source_type] IN ('MANUAL', 'POS', 'SYSTEM', 'MIGRATION')");
                    table.CheckConstraint("ck_loyalty_transactions_type_delta", "([transaction_type] = 'EARN' AND [points_delta] > 0) OR ([transaction_type] IN ('REDEEM', 'EXPIRE') AND [points_delta] < 0) OR ([transaction_type] IN ('ADJUSTMENT', 'REVERSAL') AND [points_delta] <> 0)");
                    table.CheckConstraint("ck_loyalty_transactions_typed_reference", "([invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL) AND ([sales_return_id] IS NULL OR ([invoice_id] IS NOT NULL AND [source_type] = 'POS' AND [transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL))");
                    table.CheckConstraint("ck_loyalty_transactions_typed_source", "[source_type] <> 'POS' OR [invoice_id] IS NOT NULL OR [sales_return_id] IS NOT NULL");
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
                        name: "FK_loyalty_transactions_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_loyalty_accounts_loyalty_account_id_salon_id_customer_id",
                        columns: x => new { x.loyalty_account_id, x.salon_id, x.customer_id },
                        principalTable: "loyalty_accounts",
                        principalColumns: new[] { "id", "salon_id", "customer_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                        columns: x => new { x.reverses_transaction_id, x.salon_id, x.loyalty_account_id, x.customer_id },
                        principalTable: "loyalty_transactions",
                        principalColumns: new[] { "id", "salon_id", "loyalty_account_id", "customer_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loyalty_transactions_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_subscriptions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    membership_plan_id = table.Column<long>(type: "bigint", nullable: false),
                    purchase_branch_id = table.Column<long>(type: "bigint", nullable: false),
                    renewed_from_subscription_id = table.Column<long>(type: "bigint", nullable: true),
                    purchase_invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    purchase_invoice_line_id = table.Column<long>(type: "bigint", nullable: true),
                    purchase_invoice_line_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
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
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_subscriptions", x => x.id);
                    table.UniqueConstraint("AK_membership_subscriptions_id_salon_id", x => new { x.id, x.salon_id });
                    table.UniqueConstraint("AK_membership_subscriptions_id_salon_id_customer_id_membership_plan_id", x => new { x.id, x.salon_id, x.customer_id, x.membership_plan_id });
                    table.CheckConstraint("ck_membership_subscriptions_cancellation", "([cancelled_at_utc] IS NULL AND [cancellation_reason] IS NULL) OR ([cancelled_at_utc] IS NOT NULL AND [cancellation_reason] IS NOT NULL)");
                    table.CheckConstraint("ck_membership_subscriptions_dates", "[purchase_date] <= [start_date] AND [expiry_date] >= [start_date] AND DATEDIFF(day, [start_date], [expiry_date]) + 1 = [validity_days_snapshot]");
                    table.CheckConstraint("ck_membership_subscriptions_discount", "[discount_percentage_snapshot] BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_membership_subscriptions_paid_amount", "[paid_amount] = [purchased_price]");
                    table.CheckConstraint("ck_membership_subscriptions_plan_price", "[plan_price_snapshot] >= 0");
                    table.CheckConstraint("ck_membership_subscriptions_purchase_source", "([purchase_invoice_id] IS NULL AND [purchase_invoice_line_id] IS NULL AND [purchase_invoice_line_type] IS NULL) OR ([purchase_invoice_id] IS NOT NULL AND [purchase_invoice_line_id] IS NOT NULL AND [purchase_invoice_line_type] IS NOT NULL AND [purchase_invoice_line_type] = 'MEMBERSHIP')");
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
                        name: "FK_membership_subscriptions_invoice_lines_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_memb~",
                        columns: x => new { x.purchase_invoice_line_id, x.salon_id, x.purchase_invoice_id, x.purchase_invoice_line_type, x.membership_plan_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id", "line_type", "item_reference_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_membership_plans_membership_plan_id_salon_id",
                        columns: x => new { x.membership_plan_id, x.salon_id },
                        principalTable: "membership_plans",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                        columns: x => new { x.renewed_from_subscription_id, x.salon_id, x.customer_id, x.membership_plan_id },
                        principalTable: "membership_subscriptions",
                        principalColumns: new[] { "id", "salon_id", "customer_id", "membership_plan_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_membership_subscriptions_salon_invoices_purchase_invoice_id_salon_id_purchase_branch_id",
                        columns: x => new { x.purchase_invoice_id, x.salon_id, x.purchase_branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_return_lines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    sales_return_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    returned_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    gross_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    adjustment_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    tax_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    return_total_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    restock_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    disposition = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sales_return_lines", x => x.id);
                    table.CheckConstraint("ck_sales_return_lines_amounts", "[gross_amount] >= 0 AND [adjustment_amount] >= 0 AND [tax_amount] >= 0 AND [return_total_amount] >= 0 AND [adjustment_amount] <= [gross_amount]");
                    table.CheckConstraint("ck_sales_return_lines_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_sales_return_lines_disposition", "[disposition] IN ('RESTOCK','DAMAGED','NO_STOCK_EFFECT')");
                    table.CheckConstraint("ck_sales_return_lines_quantity", "[returned_quantity] > 0 AND [restock_quantity] BETWEEN 0 AND [returned_quantity]");
                    table.CheckConstraint("ck_sales_return_lines_restock", "[disposition] = 'RESTOCK' OR [restock_quantity] = 0");
                    table.ForeignKey(
                        name: "FK_sales_return_lines_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sales_return_lines_sales_returns_sales_return_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.sales_return_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "sales_returns",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_payment_status_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_payment_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    to_status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    changed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    metadata_json = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_payment_status_history", x => x.id);
                    table.CheckConstraint("ck_invoice_payment_status_history_from_status", "[from_status] IS NULL OR [from_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
                    table.CheckConstraint("ck_invoice_payment_status_history_to_status", "[to_status] IN ('PENDING','SUCCEEDED','FAILED','CANCELLED')");
                    table.ForeignKey(
                        name: "FK_invoice_payment_status_history_invoice_payments_invoice_payment_id_salon_id_branch_id_invoice_id",
                        columns: x => new { x.invoice_payment_id, x.salon_id, x.branch_id, x.invoice_id },
                        principalTable: "invoice_payments",
                        principalColumns: new[] { "id", "salon_id", "branch_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_package_balances",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_package_id = table.Column<long>(type: "bigint", nullable: false),
                    service_package_item_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    allowed_quantity_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    consumed_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    expired_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    cancelled_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    remaining_quantity = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    last_transaction_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_package_balances", x => x.id);
                    table.UniqueConstraint("AK_customer_package_balances_id_salon_id_customer_package_id", x => new { x.id, x.salon_id, x.customer_package_id });
                    table.CheckConstraint("ck_customer_package_balances", "[allowed_quantity_snapshot] >= 0 AND [consumed_quantity] >= 0 AND [expired_quantity] >= 0 AND [cancelled_quantity] >= 0 AND [remaining_quantity] >= 0 AND [allowed_quantity_snapshot] = [consumed_quantity] + [expired_quantity] + [cancelled_quantity] + [remaining_quantity]");
                    table.ForeignKey(
                        name: "FK_customer_package_balances_customer_packages_customer_package_id_salon_id",
                        columns: x => new { x.customer_package_id, x.salon_id },
                        principalTable: "customer_packages",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_balances_service_package_items_service_package_item_id_salon_id",
                        columns: x => new { x.service_package_item_id, x.salon_id },
                        principalTable: "service_package_items",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_balances_services_service_id_salon_id",
                        columns: x => new { x.service_id, x.salon_id },
                        principalTable: "services",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employee_commissions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    employee_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_employee_id = table.Column<long>(type: "bigint", nullable: false),
                    commission_rule_id = table.Column<long>(type: "bigint", nullable: true),
                    reverses_commission_id = table.Column<long>(type: "bigint", nullable: true),
                    local_business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    calculation_method_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    basis_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    basis_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    rule_value = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    contribution_percentage = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    commission_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    earned_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employee_commissions", x => x.id);
                    table.UniqueConstraint("AK_employee_commissions_id_salon_id", x => new { x.id, x.salon_id });
                    table.CheckConstraint("ck_employee_commissions_amounts", "[basis_amount] >= 0 AND [rule_value] >= 0 AND [contribution_percentage] BETWEEN 0 AND 100 AND [commission_amount] <> 0");
                    table.CheckConstraint("ck_employee_commissions_basis", "[basis_snapshot] IN ('GROSS','NET_BEFORE_TAX','NET_AFTER_TAX')");
                    table.CheckConstraint("ck_employee_commissions_method", "[calculation_method_snapshot] IN ('PERCENTAGE','FIXED')");
                    table.CheckConstraint("ck_employee_commissions_reversal", "([status] = 'EARNED' AND [reverses_commission_id] IS NULL AND [commission_amount] > 0) OR ([status] = 'REVERSED' AND [reverses_commission_id] IS NOT NULL AND [commission_amount] < 0)");
                    table.CheckConstraint("ck_employee_commissions_status", "[status] IN ('EARNED','REVERSED')");
                    table.ForeignKey(
                        name: "FK_employee_commissions_commission_rules_commission_rule_id_salon_id",
                        columns: x => new { x.commission_rule_id, x.salon_id },
                        principalTable: "commission_rules",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_commissions_employee_commissions_reverses_commission_id_salon_id",
                        columns: x => new { x.reverses_commission_id, x.salon_id },
                        principalTable: "employee_commissions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_commissions_employees_employee_id_salon_id",
                        columns: x => new { x.employee_id, x.salon_id },
                        principalTable: "employees",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_commissions_invoice_line_employees_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id",
                        columns: x => new { x.invoice_line_employee_id, x.salon_id, x.invoice_id, x.invoice_line_id, x.employee_id },
                        principalTable: "invoice_line_employees",
                        principalColumns: new[] { "id", "salon_id", "invoice_id", "invoice_line_id", "employee_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_commissions_invoice_lines_invoice_line_id_salon_id_invoice_id",
                        columns: x => new { x.invoice_line_id, x.salon_id, x.invoice_id },
                        principalTable: "invoice_lines",
                        principalColumns: new[] { "id", "salon_id", "invoice_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employee_commissions_salon_invoices_invoice_id_salon_id_branch_id",
                        columns: x => new { x.invoice_id, x.salon_id, x.branch_id },
                        principalTable: "salon_invoices",
                        principalColumns: new[] { "id", "salon_id", "branch_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_adjustments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: true),
                    scope = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    adjustment_type = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    calculation_method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    requested_value = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    calculated_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    source_membership_subscription_id = table.Column<long>(type: "bigint", nullable: true),
                    source_loyalty_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    source_customer_package_id = table.Column<long>(type: "bigint", nullable: true),
                    loyalty_points_snapshot = table.Column<long>(type: "bigint", nullable: true),
                    loyalty_conversion_rate_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    package_covered_quantity_snapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_adjustments", x => x.id);
                    table.UniqueConstraint("AK_invoice_adjustments_id_salon_id_invoice_id", x => new { x.id, x.salon_id, x.invoice_id });
                    table.CheckConstraint("ck_invoice_adjustments_display_order", "[display_order] BETWEEN 0 AND 9999");
                    table.CheckConstraint("ck_invoice_adjustments_method", "[calculation_method] IN ('AMOUNT','PERCENTAGE')");
                    table.CheckConstraint("ck_invoice_adjustments_scope", "([scope] = 'LINE' AND [invoice_line_id] IS NOT NULL) OR ([scope] = 'INVOICE' AND [invoice_line_id] IS NULL)");
                    table.CheckConstraint("ck_invoice_adjustments_source", "([adjustment_type] = 'MANUAL_DISCOUNT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'MEMBERSHIP_DISCOUNT' AND [source_membership_subscription_id] IS NOT NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NULL) OR ([adjustment_type] = 'LOYALTY_REDEMPTION' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NOT NULL AND [source_customer_package_id] IS NULL AND [loyalty_points_snapshot] IS NOT NULL AND [loyalty_points_snapshot] > 0 AND [loyalty_conversion_rate_snapshot] IS NOT NULL AND [loyalty_conversion_rate_snapshot] > 0) OR ([adjustment_type] = 'PACKAGE_CREDIT' AND [source_membership_subscription_id] IS NULL AND [source_loyalty_transaction_id] IS NULL AND [source_customer_package_id] IS NOT NULL AND [package_covered_quantity_snapshot] IS NOT NULL AND [package_covered_quantity_snapshot] > 0)");
                    table.CheckConstraint("ck_invoice_adjustments_type", "[adjustment_type] IN ('MANUAL_DISCOUNT','MEMBERSHIP_DISCOUNT','LOYALTY_REDEMPTION','PACKAGE_CREDIT')");
                    table.CheckConstraint("ck_invoice_adjustments_values", "[requested_value] >= 0 AND [calculated_amount] >= 0 AND ([calculation_method] <> 'PERCENTAGE' OR [requested_value] <= 100)");
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_customer_packages_source_customer_package_id_salon_id",
                        columns: x => new { x.source_customer_package_id, x.salon_id },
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
                        name: "FK_invoice_adjustments_loyalty_transactions_source_loyalty_transaction_id_salon_id",
                        columns: x => new { x.source_loyalty_transaction_id, x.salon_id },
                        principalTable: "loyalty_transactions",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_invoice_adjustments_membership_subscriptions_source_membership_subscription_id_salon_id",
                        columns: x => new { x.source_membership_subscription_id, x.salon_id },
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
                name: "customer_package_usage_transactions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_package_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_package_balance_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    service_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: true),
                    sales_return_id = table.Column<long>(type: "bigint", nullable: true),
                    reverses_transaction_id = table.Column<long>(type: "bigint", nullable: true),
                    transaction_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    quantity_delta = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    balance_before = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    balance_after = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    idempotency_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    request_hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    occurred_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_package_usage_transactions", x => x.id);
                    table.UniqueConstraint("AK_customer_package_usage_transactions_id_salon_id_customer_package_id", x => new { x.id, x.salon_id, x.customer_package_id });
                    table.CheckConstraint("ck_customer_package_usage_balance", "[balance_before] >= 0 AND [balance_after] >= 0 AND [balance_after] = [balance_before] + [quantity_delta] AND [quantity_delta] <> 0");
                    table.CheckConstraint("ck_customer_package_usage_delta", "([transaction_type] IN ('OPENING','REVERSAL') AND [quantity_delta] > 0) OR ([transaction_type] IN ('CONSUME','EXPIRE','CANCEL') AND [quantity_delta] < 0)");
                    table.CheckConstraint("ck_customer_package_usage_invoice_reference", "[invoice_line_id] IS NULL OR [invoice_id] IS NOT NULL");
                    table.CheckConstraint("ck_customer_package_usage_return_reference", "[sales_return_id] IS NULL OR [invoice_id] IS NOT NULL");
                    table.CheckConstraint("ck_customer_package_usage_reversal", "([transaction_type] = 'REVERSAL' AND [reverses_transaction_id] IS NOT NULL) OR ([transaction_type] <> 'REVERSAL' AND [reverses_transaction_id] IS NULL)");
                    table.CheckConstraint("ck_customer_package_usage_type", "[transaction_type] IN ('OPENING','CONSUME','REVERSAL','EXPIRE','CANCEL')");
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_branches_branch_id_salon_id",
                        columns: x => new { x.branch_id, x.salon_id },
                        principalTable: "branches",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_package_balances_customer_package_balance_id_salon_id_customer_package_id",
                        columns: x => new { x.customer_package_balance_id, x.salon_id, x.customer_package_id },
                        principalTable: "customer_package_balances",
                        principalColumns: new[] { "id", "salon_id", "customer_package_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                        columns: x => new { x.reverses_transaction_id, x.salon_id, x.customer_package_id },
                        principalTable: "customer_package_usage_transactions",
                        principalColumns: new[] { "id", "salon_id", "customer_package_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_package_usage_transactions_customer_packages_customer_package_id_salon_id",
                        columns: x => new { x.customer_package_id, x.salon_id },
                        principalTable: "customer_packages",
                        principalColumns: new[] { "id", "salon_id" },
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
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_adjustment_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_line_id = table.Column<long>(type: "bigint", nullable: false),
                    allocated_amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invoice_adjustment_allocations", x => x.id);
                    table.CheckConstraint("ck_invoice_adjustment_allocations_amount", "[allocated_amount] >= 0");
                    table.CheckConstraint("ck_invoice_adjustment_allocations_display_order", "[display_order] BETWEEN 0 AND 9999");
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
                });

            migrationBuilder.CreateIndex(
                name: "IX_app_users_employee_id_salon_id",
                table: "app_users",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_app_users_is_active_deleted_at_utc",
                table: "app_users",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_app_users_salon_id_customer_id",
                table: "app_users",
                columns: new[] { "salon_id", "customer_id" },
                unique: true,
                filter: "[customer_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_app_users_salon_id_email_normalized",
                table: "app_users",
                columns: new[] { "salon_id", "email_normalized" },
                unique: true,
                filter: "[email_normalized] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_app_users_salon_id_employee_id",
                table: "app_users",
                columns: new[] { "salon_id", "employee_id" },
                unique: true,
                filter: "[employee_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_app_users_salon_id_phone_normalized",
                table: "app_users",
                columns: new[] { "salon_id", "phone_normalized" },
                unique: true,
                filter: "[phone_normalized] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_service_employees_appointment_service_id_is_primary",
                table: "appointment_service_employees",
                columns: new[] { "appointment_service_id", "is_primary" },
                unique: true,
                filter: "[is_primary] = 1 AND [deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_service_employees_appointment_service_id_salon_id",
                table: "appointment_service_employees",
                columns: new[] { "appointment_service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_service_employees_employee_id_salon_id",
                table: "appointment_service_employees",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_service_employees_salon_id_appointment_service_id_employee_id",
                table: "appointment_service_employees",
                columns: new[] { "salon_id", "appointment_service_id", "employee_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_service_employees_salon_id_employee_id_assigned_start_at_utc_assigned_end_at_utc",
                table: "appointment_service_employees",
                columns: new[] { "salon_id", "employee_id", "assigned_start_at_utc", "assigned_end_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_services_appointment_id_salon_id",
                table: "appointment_services",
                columns: new[] { "appointment_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_services_salon_id_appointment_id_display_order",
                table: "appointment_services",
                columns: new[] { "salon_id", "appointment_id", "display_order" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointment_services_salon_id_service_id",
                table: "appointment_services",
                columns: new[] { "salon_id", "service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_services_service_id_salon_id",
                table: "appointment_services",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_status_history_appointment_id_salon_id",
                table: "appointment_status_history",
                columns: new[] { "appointment_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_status_history_salon_id_appointment_id_changed_at_utc",
                table: "appointment_status_history",
                columns: new[] { "salon_id", "appointment_id", "changed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_appointments_branch_id_salon_id",
                table: "appointments",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointments_customer_id_salon_id",
                table: "appointments",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_appointments_salon_id_appointment_number",
                table: "appointments",
                columns: new[] { "salon_id", "appointment_number" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_appointments_salon_id_branch_id_local_appointment_date_status",
                table: "appointments",
                columns: new[] { "salon_id", "branch_id", "local_appointment_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_appointments_salon_id_customer_id_start_at_utc",
                table: "appointments",
                columns: new[] { "salon_id", "customer_id", "start_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_appointments_salon_id_start_at_utc_end_at_utc",
                table: "appointments",
                columns: new[] { "salon_id", "start_at_utc", "end_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_branch_id_salon_id",
                table: "attendance_records",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_employee_id_salon_id",
                table: "attendance_records",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_salon_id_branch_id_local_attendance_date_status",
                table: "attendance_records",
                columns: new[] { "salon_id", "branch_id", "local_attendance_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_salon_id_employee_id_branch_id_local_attendance_date",
                table: "attendance_records",
                columns: new[] { "salon_id", "employee_id", "branch_id", "local_attendance_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_entity_name_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_name", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_salon_id_branch_id_created_at_utc",
                table: "audit_logs",
                columns: new[] { "salon_id", "branch_id", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_branch_id_salon_id",
                table: "branch_membership_plans",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_is_active_deleted_at_utc",
                table: "branch_membership_plans",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_membership_plan_id_salon_id",
                table: "branch_membership_plans",
                columns: new[] { "membership_plan_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_membership_plans_salon_id_branch_id_membership_plan_id",
                table: "branch_membership_plans",
                columns: new[] { "salon_id", "branch_id", "membership_plan_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_branch_module_overrides_branch_id_module_id",
                table: "branch_module_overrides",
                columns: new[] { "branch_id", "module_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branch_module_overrides_module_id",
                table: "branch_module_overrides",
                column: "module_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_payment_method_overrides_branch_id_payment_method_id",
                table: "branch_payment_method_overrides",
                columns: new[] { "branch_id", "payment_method_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branch_payment_method_overrides_payment_method_id",
                table: "branch_payment_method_overrides",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_product_settings_branch_id_salon_id",
                table: "branch_product_settings",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_product_settings_is_active_deleted_at_utc",
                table: "branch_product_settings",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_product_settings_product_id_salon_id",
                table: "branch_product_settings",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_product_settings_salon_id_branch_id_product_id",
                table: "branch_product_settings",
                columns: new[] { "salon_id", "branch_id", "product_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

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
                name: "IX_branch_setting_values_branch_id_setting_definition_id",
                table: "branch_setting_values",
                columns: new[] { "branch_id", "setting_definition_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branch_setting_values_setting_definition_id",
                table: "branch_setting_values",
                column: "setting_definition_id");

            migrationBuilder.CreateIndex(
                name: "IX_branch_settings_branch_id",
                table: "branch_settings",
                column: "branch_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branch_stock_balances_branch_id_salon_id",
                table: "branch_stock_balances",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_stock_balances_product_id_salon_id",
                table: "branch_stock_balances",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_stock_balances_salon_id_branch_id_product_id",
                table: "branch_stock_balances",
                columns: new[] { "salon_id", "branch_id", "product_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branches_is_active_deleted_at_utc",
                table: "branches",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branches_salon_id_code",
                table: "branches",
                columns: new[] { "salon_id", "code" },
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_branch_id_salon_id",
                table: "commission_rules",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_employee_id_salon_id",
                table: "commission_rules",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_is_active_deleted_at_utc",
                table: "commission_rules",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_product_id_salon_id",
                table: "commission_rules",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_salon_id_branch_id_employee_id_applies_to_effective_from",
                table: "commission_rules",
                columns: new[] { "salon_id", "branch_id", "employee_id", "applies_to", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_salon_id_code",
                table: "commission_rules",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_commission_rules_service_id_salon_id",
                table: "commission_rules",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_country_profiles_country_code",
                table: "country_profiles",
                column: "country_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_country_profiles_is_active_deleted_at_utc",
                table: "country_profiles",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activations_customer_id_redeemed_at_utc_revoked_at_utc",
                table: "customer_activations",
                columns: new[] { "customer_id", "redeemed_at_utc", "revoked_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activations_customer_id_salon_id",
                table: "customer_activations",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activations_default_branch_id_salon_id",
                table: "customer_activations",
                columns: new[] { "default_branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activations_token_hash",
                table: "customer_activations",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointment_reviews_appointment_id",
                table: "customer_appointment_reviews",
                column: "appointment_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointment_reviews_customer_id_salon_id",
                table: "customer_appointment_reviews",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_appointment_reviews_salon_id_customer_id_appointment_id",
                table: "customer_appointment_reviews",
                columns: new[] { "salon_id", "customer_id", "appointment_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_device_registrations_customer_id_salon_id",
                table: "customer_device_registrations",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_device_registrations_is_active_deleted_at_utc",
                table: "customer_device_registrations",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_device_registrations_salon_id_customer_id_installation_id",
                table: "customer_device_registrations",
                columns: new[] { "salon_id", "customer_id", "installation_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_device_registrations_salon_id_push_token",
                table: "customer_device_registrations",
                columns: new[] { "salon_id", "push_token" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_favourites_customer_id_salon_id",
                table: "customer_favourites",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_favourites_salon_id_customer_id_target_type_target_id",
                table: "customer_favourites",
                columns: new[] { "salon_id", "customer_id", "target_type", "target_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_notifications_customer_id_salon_id",
                table: "customer_notifications",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_notifications_salon_id_customer_id_occurred_at_utc",
                table: "customer_notifications",
                columns: new[] { "salon_id", "customer_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_notifications_salon_id_customer_id_read_at_utc",
                table: "customer_notifications",
                columns: new[] { "salon_id", "customer_id", "read_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_branches_branch_id",
                table: "customer_offer_branches",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_branches_offer_id_branch_id",
                table: "customer_offer_branches",
                columns: new[] { "offer_id", "branch_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_redemptions_branch_id",
                table: "customer_offer_redemptions",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_redemptions_customer_id",
                table: "customer_offer_redemptions",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_redemptions_invoice_id",
                table: "customer_offer_redemptions",
                column: "invoice_id",
                unique: true,
                filter: "[invoice_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_redemptions_offer_id",
                table: "customer_offer_redemptions",
                column: "offer_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_redemptions_salon_id_customer_id_offer_id_redeemed_at_utc",
                table: "customer_offer_redemptions",
                columns: new[] { "salon_id", "customer_id", "offer_id", "redeemed_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_services_offer_id_service_id",
                table: "customer_offer_services",
                columns: new[] { "offer_id", "service_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_offer_services_service_id",
                table: "customer_offer_services",
                column: "service_id");

            migrationBuilder.CreateIndex(
                name: "IX_customer_offers_is_active_deleted_at_utc",
                table: "customer_offers",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_offers_salon_id_code",
                table: "customer_offers",
                columns: new[] { "salon_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_customer_package_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_salon_id_customer_package_id_service_package_item_id",
                table: "customer_package_balances",
                columns: new[] { "salon_id", "customer_package_id", "service_package_item_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_salon_id_service_id_remaining_quantity",
                table: "customer_package_balances",
                columns: new[] { "salon_id", "service_id", "remaining_quantity" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_balances_service_package_item_id_salon_id",
                table: "customer_package_balances",
                columns: new[] { "service_package_item_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_branch_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_balance_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_balance_id", "salon_id", "customer_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_customer_package_id_salon_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_invoice_id_salon_id_branch_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_invoice_line_id_salon_id_invoice_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_reverses_transaction_id_salon_id_customer_package_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "customer_package_id" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_package_usage_transactions_sales_return_id_salon_id_branch_id_invoice_id",
                table: "customer_package_usage_transactions",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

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
                name: "IX_customer_packages_salon_id_purchase_branch_id_purchase_date",
                table: "customer_packages",
                columns: new[] { "salon_id", "purchase_branch_id", "purchase_date" });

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
                name: "IX_customer_password_reset_challenges_salon_id_login_normalized_created_at_utc",
                table: "customer_password_reset_challenges",
                columns: new[] { "salon_id", "login_normalized", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_password_reset_challenges_user_id_expires_at_utc",
                table: "customer_password_reset_challenges",
                columns: new[] { "user_id", "expires_at_utc" });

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

            migrationBuilder.CreateIndex(
                name: "IX_document_sequences_branch_id",
                table: "document_sequences",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_sequences_salon_id",
                table: "document_sequences",
                column: "salon_id");

            migrationBuilder.CreateIndex(
                name: "IX_document_sequences_scope_type_scope_id_document_type",
                table: "document_sequences",
                columns: new[] { "scope_type", "scope_id", "document_type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employee_availability_rules_branch_id_salon_id",
                table: "employee_availability_rules",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_availability_rules_employee_id_salon_id",
                table: "employee_availability_rules",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_availability_rules_is_active_deleted_at_utc",
                table: "employee_availability_rules",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_availability_rules_salon_id_employee_id_branch_id_day_of_week_effective_from",
                table: "employee_availability_rules",
                columns: new[] { "salon_id", "employee_id", "branch_id", "day_of_week", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_branch_assignments_branch_id_salon_id",
                table: "employee_branch_assignments",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_branch_assignments_employee_id_salon_id",
                table: "employee_branch_assignments",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_branch_assignments_is_active_deleted_at_utc",
                table: "employee_branch_assignments",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_branch_assignments_salon_id_employee_id_branch_id",
                table: "employee_branch_assignments",
                columns: new[] { "salon_id", "employee_id", "branch_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employee_branch_assignments_salon_id_employee_id_is_active_is_primary",
                table: "employee_branch_assignments",
                columns: new[] { "salon_id", "employee_id", "is_active", "is_primary" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_commission_rule_id_salon_id",
                table: "employee_commissions",
                columns: new[] { "commission_rule_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_employee_id_salon_id",
                table: "employee_commissions",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_invoice_id_salon_id_branch_id",
                table: "employee_commissions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_invoice_line_employee_id_salon_id_invoice_id_invoice_line_id_employee_id",
                table: "employee_commissions",
                columns: new[] { "invoice_line_employee_id", "salon_id", "invoice_id", "invoice_line_id", "employee_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_invoice_line_id_salon_id_invoice_id",
                table: "employee_commissions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_reverses_commission_id_salon_id",
                table: "employee_commissions",
                columns: new[] { "reverses_commission_id", "salon_id" },
                unique: true,
                filter: "[reverses_commission_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_salon_id_employee_id_local_business_date_status",
                table: "employee_commissions",
                columns: new[] { "salon_id", "employee_id", "local_business_date", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_commissions_salon_id_invoice_line_employee_id",
                table: "employee_commissions",
                columns: new[] { "salon_id", "invoice_line_employee_id" },
                unique: true,
                filter: "[reverses_commission_id] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employee_shifts_branch_id_salon_id",
                table: "employee_shifts",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_shifts_employee_id_salon_id",
                table: "employee_shifts",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_shifts_is_active_deleted_at_utc",
                table: "employee_shifts",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_shifts_salon_id_branch_id_shift_date",
                table: "employee_shifts",
                columns: new[] { "salon_id", "branch_id", "shift_date" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_shifts_salon_id_employee_id_shift_date_start_time",
                table: "employee_shifts",
                columns: new[] { "salon_id", "employee_id", "shift_date", "start_time" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_skills_employee_id_salon_id",
                table: "employee_skills",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_skills_is_active_deleted_at_utc",
                table: "employee_skills",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_skills_salon_id_employee_id_service_id",
                table: "employee_skills",
                columns: new[] { "salon_id", "employee_id", "service_id" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employee_skills_service_id_salon_id",
                table: "employee_skills",
                columns: new[] { "service_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_time_off_branch_id_salon_id",
                table: "employee_time_off",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_time_off_employee_id_salon_id",
                table: "employee_time_off",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_time_off_is_active_deleted_at_utc",
                table: "employee_time_off",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employee_time_off_salon_id_employee_id_start_date_end_date",
                table: "employee_time_off",
                columns: new[] { "salon_id", "employee_id", "start_date", "end_date" });

            migrationBuilder.CreateIndex(
                name: "IX_employees_is_active_deleted_at_utc",
                table: "employees",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_employees_salon_id_code",
                table: "employees",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employees_salon_id_email_normalized",
                table: "employees",
                columns: new[] { "salon_id", "email_normalized" },
                unique: true,
                filter: "[email_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employees_salon_id_mobile_normalized",
                table: "employees",
                columns: new[] { "salon_id", "mobile_normalized" },
                unique: true,
                filter: "[mobile_normalized] IS NOT NULL AND [deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_employees_salon_id_name_english",
                table: "employees",
                columns: new[] { "salon_id", "name_english" });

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
                name: "IX_idempotency_records_expires_at_utc",
                table: "idempotency_records",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_idempotency_records_scope_idempotency_key",
                table: "idempotency_records",
                columns: new[] { "scope", "idempotency_key" },
                unique: true);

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
                name: "IX_invoice_adjustment_allocations_invoice_adjustment_id_salon_id_invoice_id",
                table: "invoice_adjustment_allocations",
                columns: new[] { "invoice_adjustment_id", "salon_id", "invoice_id" });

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
                name: "IX_invoice_adjustment_allocations_salon_id_invoice_id_display_order",
                table: "invoice_adjustment_allocations",
                columns: new[] { "salon_id", "invoice_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_invoice_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "invoice_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_invoice_line_id_salon_id_invoice_id",
                table: "invoice_adjustments",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_salon_id_invoice_id_display_order",
                table: "invoice_adjustments",
                columns: new[] { "salon_id", "invoice_id", "display_order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_salon_id_invoice_line_id",
                table: "invoice_adjustments",
                columns: new[] { "salon_id", "invoice_line_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_source_customer_package_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_customer_package_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_source_loyalty_transaction_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_loyalty_transaction_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_adjustments_source_membership_subscription_id_salon_id",
                table: "invoice_adjustments",
                columns: new[] { "source_membership_subscription_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_employee_id_salon_id",
                table: "invoice_line_employees",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_employees_invoice_line_id_is_primary",
                table: "invoice_line_employees",
                columns: new[] { "invoice_line_id", "is_primary" },
                unique: true,
                filter: "[is_primary] = 1");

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
                name: "IX_invoice_line_tax_components_invoice_line_id_salon_id_invoice_id",
                table: "invoice_line_tax_components",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_salon_id_invoice_id_display_order",
                table: "invoice_line_tax_components",
                columns: new[] { "salon_id", "invoice_id", "display_order" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_salon_id_invoice_line_id_component_code_snapshot",
                table: "invoice_line_tax_components",
                columns: new[] { "salon_id", "invoice_line_id", "component_code_snapshot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_source_tax_component_id_source_tax_scheme_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_component_id", "source_tax_scheme_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_line_tax_components_source_tax_scheme_id_salon_id",
                table: "invoice_line_tax_components",
                columns: new[] { "source_tax_scheme_id", "salon_id" });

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
                name: "IX_invoice_lines_salon_id_appointment_service_id",
                table: "invoice_lines",
                columns: new[] { "salon_id", "appointment_service_id" });

            migrationBuilder.CreateIndex(
                name: "IX_invoice_lines_salon_id_invoice_id_display_order",
                table: "invoice_lines",
                columns: new[] { "salon_id", "invoice_id", "display_order" },
                unique: true);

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
                name: "IX_invoice_payments_salon_id_external_reference_direction",
                table: "invoice_payments",
                columns: new[] { "salon_id", "external_reference", "direction" },
                unique: true,
                filter: "[external_reference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invoice_payments_salon_id_idempotency_key",
                table: "invoice_payments",
                columns: new[] { "salon_id", "idempotency_key" },
                unique: true);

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
                name: "IX_languages_code",
                table: "languages",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_languages_is_active_deleted_at_utc",
                table: "languages",
                columns: new[] { "is_active", "deleted_at_utc" });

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
                name: "IX_loyalty_transactions_invoice_id_salon_id_branch_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_id", "salon_id", "branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_invoice_line_id_salon_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_loyalty_account_id_salon_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "loyalty_account_id", "salon_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_reverses_transaction_id_salon_id_loyalty_account_id_customer_id",
                table: "loyalty_transactions",
                columns: new[] { "reverses_transaction_id", "salon_id", "loyalty_account_id", "customer_id" });

            migrationBuilder.CreateIndex(
                name: "IX_loyalty_transactions_sales_return_id_salon_id_branch_id_invoice_id",
                table: "loyalty_transactions",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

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

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_is_active_deleted_at_utc",
                table: "membership_plans",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_salon_id_code",
                table: "membership_plans",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_plans_salon_id_display_order_name_english",
                table: "membership_plans",
                columns: new[] { "salon_id", "display_order", "name_english" });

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
                name: "IX_membership_subscriptions_purchase_invoice_id_salon_id_purchase_branch_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_id", "salon_id", "purchase_branch_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_purchase_invoice_line_id_salon_id_purchase_invoice_id_purchase_invoice_line_type_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "purchase_invoice_line_id", "salon_id", "purchase_invoice_id", "purchase_invoice_line_type", "membership_plan_id" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_renewed_from_subscription_id_salon_id_customer_id_membership_plan_id",
                table: "membership_subscriptions",
                columns: new[] { "renewed_from_subscription_id", "salon_id", "customer_id", "membership_plan_id" });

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
                name: "IX_membership_subscriptions_salon_id_purchase_invoice_line_id",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "purchase_invoice_line_id" },
                unique: true,
                filter: "[purchase_invoice_line_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_membership_subscriptions_salon_id_renewed_from_subscription_id",
                table: "membership_subscriptions",
                columns: new[] { "salon_id", "renewed_from_subscription_id" },
                unique: true,
                filter: "[renewed_from_subscription_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_module_catalog_code",
                table: "module_catalog",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_module_catalog_is_active_deleted_at_utc",
                table: "module_catalog",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_module_catalog_parent_module_id",
                table: "module_catalog",
                column: "parent_module_id");

            migrationBuilder.CreateIndex(
                name: "IX_module_dependencies_depends_on_module_id",
                table: "module_dependencies",
                column: "depends_on_module_id");

            migrationBuilder.CreateIndex(
                name: "IX_notification_templates_branch_id",
                table: "notification_templates",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_notification_templates_is_active_deleted_at_utc",
                table: "notification_templates",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_notification_templates_language_id",
                table: "notification_templates",
                column: "language_id");

            migrationBuilder.CreateIndex(
                name: "IX_notification_templates_salon_id",
                table: "notification_templates",
                column: "salon_id");

            migrationBuilder.CreateIndex(
                name: "IX_notification_templates_scope_type_scope_id_code_channel_language_id",
                table: "notification_templates",
                columns: new[] { "scope_type", "scope_id", "code", "channel", "language_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_processed_at_utc_available_at_utc",
                table: "outbox_messages",
                columns: new[] { "processed_at_utc", "available_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_method_catalog_code",
                table: "payment_method_catalog",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_method_catalog_is_active_deleted_at_utc",
                table: "payment_method_catalog",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_entries_employee_id_salon_id",
                table: "payroll_entries",
                columns: new[] { "employee_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_entries_payroll_period_id_salon_id",
                table: "payroll_entries",
                columns: new[] { "payroll_period_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_entries_salon_id_payroll_period_id_employee_id",
                table: "payroll_entries",
                columns: new[] { "salon_id", "payroll_period_id", "employee_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_periods_salon_id_period_number",
                table: "payroll_periods",
                columns: new[] { "salon_id", "period_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_periods_salon_id_start_date_end_date",
                table: "payroll_periods",
                columns: new[] { "salon_id", "start_date", "end_date" });

            migrationBuilder.CreateIndex(
                name: "IX_permissions_code",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permissions_is_active_deleted_at_utc",
                table: "permissions",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_is_active_deleted_at_utc",
                table: "product_barcodes",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_product_id_salon_id",
                table: "product_barcodes",
                columns: new[] { "product_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_salon_id_barcode",
                table: "product_barcodes",
                columns: new[] { "salon_id", "barcode" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_product_barcodes_salon_id_product_id_is_active_is_primary",
                table: "product_barcodes",
                columns: new[] { "salon_id", "product_id", "is_active", "is_primary" });

            migrationBuilder.CreateIndex(
                name: "IX_products_is_active_deleted_at_utc",
                table: "products",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_products_salon_id_code",
                table: "products",
                columns: new[] { "salon_id", "code" },
                unique: true,
                filter: "[deleted_at_utc] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_products_salon_id_display_order_name_english",
                table: "products",
                columns: new[] { "salon_id", "display_order", "name_english" });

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
                name: "IX_role_permissions_permission_id",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "IX_roles_is_active_deleted_at_utc",
                table: "roles",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_roles_salon_id_code",
                table: "roles",
                columns: new[] { "salon_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_invoice_line_id_salon_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "invoice_line_id", "salon_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_sales_return_id_salon_id_branch_id_invoice_id",
                table: "sales_return_lines",
                columns: new[] { "sales_return_id", "salon_id", "branch_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_return_lines_salon_id_invoice_id_invoice_line_id",
                table: "sales_return_lines",
                columns: new[] { "salon_id", "invoice_id", "invoice_line_id" });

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
                name: "IX_sales_returns_salon_id_invoice_id_status",
                table: "sales_returns",
                columns: new[] { "salon_id", "invoice_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_sales_returns_salon_id_return_number",
                table: "sales_returns",
                columns: new[] { "salon_id", "return_number" },
                unique: true);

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
                filter: "[appointment_id] IS NOT NULL AND [commercial_status] <> 'VOIDED'");

            migrationBuilder.CreateIndex(
                name: "IX_salon_invoices_salon_id_branch_id_local_business_date_commercial_status",
                table: "salon_invoices",
                columns: new[] { "salon_id", "branch_id", "local_business_date", "commercial_status" });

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

            migrationBuilder.CreateIndex(
                name: "IX_salon_languages_language_id",
                table: "salon_languages",
                column: "language_id");

            migrationBuilder.CreateIndex(
                name: "IX_salon_module_entitlements_module_id",
                table: "salon_module_entitlements",
                column: "module_id");

            migrationBuilder.CreateIndex(
                name: "IX_salon_module_entitlements_salon_id_module_id",
                table: "salon_module_entitlements",
                columns: new[] { "salon_id", "module_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salon_module_settings_module_id",
                table: "salon_module_settings",
                column: "module_id");

            migrationBuilder.CreateIndex(
                name: "IX_salon_module_settings_salon_id_module_id",
                table: "salon_module_settings",
                columns: new[] { "salon_id", "module_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salon_payment_methods_payment_method_id",
                table: "salon_payment_methods",
                column: "payment_method_id");

            migrationBuilder.CreateIndex(
                name: "IX_salon_payment_methods_salon_id_payment_method_id",
                table: "salon_payment_methods",
                columns: new[] { "salon_id", "payment_method_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salon_setting_values_salon_id_setting_definition_id",
                table: "salon_setting_values",
                columns: new[] { "salon_id", "setting_definition_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salon_setting_values_setting_definition_id",
                table: "salon_setting_values",
                column: "setting_definition_id");

            migrationBuilder.CreateIndex(
                name: "IX_salon_settings_salon_id",
                table: "salon_settings",
                column: "salon_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salons_code",
                table: "salons",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_salons_country_profile_id",
                table: "salons",
                column: "country_profile_id");

            migrationBuilder.CreateIndex(
                name: "IX_salons_is_active_deleted_at_utc",
                table: "salons",
                columns: new[] { "is_active", "deleted_at_utc" });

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

            migrationBuilder.CreateIndex(
                name: "IX_setting_change_history_salon_id_branch_id_created_at_utc",
                table: "setting_change_history",
                columns: new[] { "salon_id", "branch_id", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_setting_definitions_is_active_deleted_at_utc",
                table: "setting_definitions",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_setting_definitions_key",
                table: "setting_definitions",
                column: "key",
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_tax_components_is_active_deleted_at_utc",
                table: "tax_components",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_tax_components_tax_scheme_id_code",
                table: "tax_components",
                columns: new[] { "tax_scheme_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tax_rates_branch_id",
                table: "tax_rates",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_tax_rates_tax_component_id_scope_type_scope_id_effective_from",
                table: "tax_rates",
                columns: new[] { "tax_component_id", "scope_type", "scope_id", "effective_from" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tax_schemes_is_active_deleted_at_utc",
                table: "tax_schemes",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_tax_schemes_salon_id_code",
                table: "tax_schemes",
                columns: new[] { "salon_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_branch_id_is_active",
                table: "user_branch_access",
                columns: new[] { "branch_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_user_id",
                table: "user_branch_access",
                column: "user_id",
                unique: true,
                filter: "[is_default] = 1 AND [is_active] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_branch_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_role_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "role_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_salon_id_branch_id_is_active",
                table: "user_role_assignments",
                columns: new[] { "salon_id", "branch_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_user_id_role_id_scope_type_scope_id",
                table: "user_role_assignments",
                columns: new[] { "user_id", "role_id", "scope_type", "scope_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_user_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "user_id", "salon_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointment_service_employees");

            migrationBuilder.DropTable(
                name: "appointment_status_history");

            migrationBuilder.DropTable(
                name: "attendance_records");

            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "branch_membership_plans");

            migrationBuilder.DropTable(
                name: "branch_module_overrides");

            migrationBuilder.DropTable(
                name: "branch_payment_method_overrides");

            migrationBuilder.DropTable(
                name: "branch_product_settings");

            migrationBuilder.DropTable(
                name: "branch_service_packages");

            migrationBuilder.DropTable(
                name: "branch_service_price_overrides");

            migrationBuilder.DropTable(
                name: "branch_setting_values");

            migrationBuilder.DropTable(
                name: "branch_settings");

            migrationBuilder.DropTable(
                name: "branch_stock_balances");

            migrationBuilder.DropTable(
                name: "cash_register_sessions");

            migrationBuilder.DropTable(
                name: "customer_activations");

            migrationBuilder.DropTable(
                name: "customer_appointment_reviews");

            migrationBuilder.DropTable(
                name: "customer_device_registrations");

            migrationBuilder.DropTable(
                name: "customer_favourites");

            migrationBuilder.DropTable(
                name: "customer_notifications");

            migrationBuilder.DropTable(
                name: "customer_offer_branches");

            migrationBuilder.DropTable(
                name: "customer_offer_redemptions");

            migrationBuilder.DropTable(
                name: "customer_offer_services");

            migrationBuilder.DropTable(
                name: "customer_package_usage_transactions");

            migrationBuilder.DropTable(
                name: "customer_password_reset_challenges");

            migrationBuilder.DropTable(
                name: "customer_signup_challenges");

            migrationBuilder.DropTable(
                name: "document_sequences");

            migrationBuilder.DropTable(
                name: "employee_availability_rules");

            migrationBuilder.DropTable(
                name: "employee_branch_assignments");

            migrationBuilder.DropTable(
                name: "employee_commissions");

            migrationBuilder.DropTable(
                name: "employee_shifts");

            migrationBuilder.DropTable(
                name: "employee_skills");

            migrationBuilder.DropTable(
                name: "employee_time_off");

            migrationBuilder.DropTable(
                name: "goods_receipt_lines");

            migrationBuilder.DropTable(
                name: "goods_receipt_status_history");

            migrationBuilder.DropTable(
                name: "idempotency_records");

            migrationBuilder.DropTable(
                name: "inventory_transfer_lines");

            migrationBuilder.DropTable(
                name: "inventory_transfer_status_history");

            migrationBuilder.DropTable(
                name: "invoice_adjustment_allocations");

            migrationBuilder.DropTable(
                name: "invoice_line_tax_components");

            migrationBuilder.DropTable(
                name: "invoice_payment_status_history");

            migrationBuilder.DropTable(
                name: "invoice_status_history");

            migrationBuilder.DropTable(
                name: "module_dependencies");

            migrationBuilder.DropTable(
                name: "notification_templates");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "payroll_entries");

            migrationBuilder.DropTable(
                name: "product_barcodes");

            migrationBuilder.DropTable(
                name: "purchase_order_status_history");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "sales_return_lines");

            migrationBuilder.DropTable(
                name: "sales_return_status_history");

            migrationBuilder.DropTable(
                name: "salon_languages");

            migrationBuilder.DropTable(
                name: "salon_module_entitlements");

            migrationBuilder.DropTable(
                name: "salon_module_settings");

            migrationBuilder.DropTable(
                name: "salon_setting_values");

            migrationBuilder.DropTable(
                name: "salon_settings");

            migrationBuilder.DropTable(
                name: "setting_change_history");

            migrationBuilder.DropTable(
                name: "stock_movements");

            migrationBuilder.DropTable(
                name: "tax_rates");

            migrationBuilder.DropTable(
                name: "user_branch_access");

            migrationBuilder.DropTable(
                name: "user_role_assignments");

            migrationBuilder.DropTable(
                name: "customer_offers");

            migrationBuilder.DropTable(
                name: "customer_package_balances");

            migrationBuilder.DropTable(
                name: "commission_rules");

            migrationBuilder.DropTable(
                name: "invoice_line_employees");

            migrationBuilder.DropTable(
                name: "purchase_order_lines");

            migrationBuilder.DropTable(
                name: "goods_receipts");

            migrationBuilder.DropTable(
                name: "inventory_transfers");

            migrationBuilder.DropTable(
                name: "invoice_adjustments");

            migrationBuilder.DropTable(
                name: "invoice_payments");

            migrationBuilder.DropTable(
                name: "payroll_periods");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "languages");

            migrationBuilder.DropTable(
                name: "module_catalog");

            migrationBuilder.DropTable(
                name: "setting_definitions");

            migrationBuilder.DropTable(
                name: "tax_components");

            migrationBuilder.DropTable(
                name: "app_users");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "service_package_items");

            migrationBuilder.DropTable(
                name: "purchase_orders");

            migrationBuilder.DropTable(
                name: "stock_transactions");

            migrationBuilder.DropTable(
                name: "customer_packages");

            migrationBuilder.DropTable(
                name: "loyalty_transactions");

            migrationBuilder.DropTable(
                name: "membership_subscriptions");

            migrationBuilder.DropTable(
                name: "salon_payment_methods");

            migrationBuilder.DropTable(
                name: "tax_schemes");

            migrationBuilder.DropTable(
                name: "employees");

            migrationBuilder.DropTable(
                name: "suppliers");

            migrationBuilder.DropTable(
                name: "loyalty_accounts");

            migrationBuilder.DropTable(
                name: "sales_returns");

            migrationBuilder.DropTable(
                name: "invoice_lines");

            migrationBuilder.DropTable(
                name: "payment_method_catalog");

            migrationBuilder.DropTable(
                name: "appointment_services");

            migrationBuilder.DropTable(
                name: "membership_plans");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropTable(
                name: "salon_invoices");

            migrationBuilder.DropTable(
                name: "service_packages");

            migrationBuilder.DropTable(
                name: "services");

            migrationBuilder.DropTable(
                name: "appointments");

            migrationBuilder.DropTable(
                name: "service_categories");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "salons");

            migrationBuilder.DropTable(
                name: "country_profiles");
        }
    }
}
