using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                name: "country_profiles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_country_profiles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    native_name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    is_right_to_left = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_languages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "module_catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parent_module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    is_core = table.Column<bool>(type: "bit", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    supported_country_codes_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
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
                    table.PrimaryKey("PK_payment_method_catalog", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    module_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "setting_change_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    changed_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    country_profile_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    business_phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    business_email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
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
                    module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    depends_on_module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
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
                name: "app_users",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    full_name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    email_normalized = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    phone_normalized = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    password_hash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    user_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    last_login_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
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
                    table.PrimaryKey("PK_app_users", x => x.id);
                    table.ForeignKey(
                        name: "FK_app_users_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.id);
                    table.ForeignKey(
                        name: "FK_branches_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("PK_roles", x => x.id);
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
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    language_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_allowed = table.Column<bool>(type: "bit", nullable: false),
                    starts_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    ends_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    display_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    provider_code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    secret_reference = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salon_payment_methods", x => x.id);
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    setting_definition_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    value_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "tax_schemes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    country_code = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    prices_include_tax = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_tax_schemes", x => x.id);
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    module_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    override_salon_setting = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payment_method_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    display_order = table.Column<int>(type: "int", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    setting_definition_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    value_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "document_sequences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    document_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    prefix = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    current_value = table.Column<long>(type: "bigint", nullable: false),
                    reset_policy = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    last_reset_date = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    language_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    subject = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    body = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                name: "user_branch_access",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                name: "role_permissions",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    permission_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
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
                name: "user_role_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    role_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_role_assignments", x => x.id);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_app_users_user_id",
                        column: x => x.user_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_roles_role_id",
                        column: x => x.role_id,
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_role_assignments_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tax_components",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tax_scheme_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    calculation_order = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_tax_components", x => x.id);
                    table.ForeignKey(
                        name: "FK_tax_components_tax_schemes_tax_scheme_id",
                        column: x => x.tax_scheme_id,
                        principalTable: "tax_schemes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "tax_rates",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tax_component_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    scope_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    scope_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    percentage = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    is_enabled = table.Column<bool>(type: "bit", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "IX_audit_logs_entity_name_entity_id",
                table: "audit_logs",
                columns: new[] { "entity_name", "entity_id" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_salon_id_branch_id_created_at_utc",
                table: "audit_logs",
                columns: new[] { "salon_id", "branch_id", "created_at_utc" });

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
                name: "IX_branches_is_active_deleted_at_utc",
                table: "branches",
                columns: new[] { "is_active", "deleted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_branches_salon_id_code",
                table: "branches",
                columns: new[] { "salon_id", "code" },
                unique: true);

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
                name: "IX_idempotency_records_expires_at_utc",
                table: "idempotency_records",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_idempotency_records_scope_idempotency_key",
                table: "idempotency_records",
                columns: new[] { "scope", "idempotency_key" },
                unique: true);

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
                name: "IX_permissions_code",
                table: "permissions",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_permissions_is_active_deleted_at_utc",
                table: "permissions",
                columns: new[] { "is_active", "deleted_at_utc" });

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
                name: "IX_user_role_assignments_branch_id",
                table: "user_role_assignments",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_role_id",
                table: "user_role_assignments",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_salon_id_branch_id_is_active",
                table: "user_role_assignments",
                columns: new[] { "salon_id", "branch_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_user_id_role_id_scope_type_scope_id",
                table: "user_role_assignments",
                columns: new[] { "user_id", "role_id", "scope_type", "scope_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "branch_module_overrides");

            migrationBuilder.DropTable(
                name: "branch_payment_method_overrides");

            migrationBuilder.DropTable(
                name: "branch_setting_values");

            migrationBuilder.DropTable(
                name: "branch_settings");

            migrationBuilder.DropTable(
                name: "document_sequences");

            migrationBuilder.DropTable(
                name: "idempotency_records");

            migrationBuilder.DropTable(
                name: "module_dependencies");

            migrationBuilder.DropTable(
                name: "notification_templates");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "role_permissions");

            migrationBuilder.DropTable(
                name: "salon_languages");

            migrationBuilder.DropTable(
                name: "salon_module_entitlements");

            migrationBuilder.DropTable(
                name: "salon_module_settings");

            migrationBuilder.DropTable(
                name: "salon_payment_methods");

            migrationBuilder.DropTable(
                name: "salon_setting_values");

            migrationBuilder.DropTable(
                name: "salon_settings");

            migrationBuilder.DropTable(
                name: "setting_change_history");

            migrationBuilder.DropTable(
                name: "tax_rates");

            migrationBuilder.DropTable(
                name: "user_branch_access");

            migrationBuilder.DropTable(
                name: "user_role_assignments");

            migrationBuilder.DropTable(
                name: "permissions");

            migrationBuilder.DropTable(
                name: "languages");

            migrationBuilder.DropTable(
                name: "module_catalog");

            migrationBuilder.DropTable(
                name: "payment_method_catalog");

            migrationBuilder.DropTable(
                name: "setting_definitions");

            migrationBuilder.DropTable(
                name: "tax_components");

            migrationBuilder.DropTable(
                name: "app_users");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "tax_schemes");

            migrationBuilder.DropTable(
                name: "salons");

            migrationBuilder.DropTable(
                name: "country_profiles");
        }
    }
}
