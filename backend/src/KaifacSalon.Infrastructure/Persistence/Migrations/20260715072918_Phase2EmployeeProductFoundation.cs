using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase2EmployeeProductFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "employees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                name: "products",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    name_english = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    name_arabic = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                name: "employee_availability_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    day_of_week = table.Column<int>(type: "int", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "date", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "date", nullable: true),
                    is_available = table.Column<bool>(type: "bit", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    shift_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: false),
                    break_minutes = table.Column<int>(type: "int", nullable: false),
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
                name: "employee_skills",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    proficiency_level = table.Column<int>(type: "int", nullable: false),
                    custom_duration_minutes = table.Column<int>(type: "int", nullable: true),
                    is_bookable = table.Column<bool>(type: "bit", nullable: false),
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
                name: "branch_product_settings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    override_price = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    reorder_level = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    is_available_for_sale = table.Column<bool>(type: "bit", nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    quantity_on_hand = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    quantity_reserved = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_stock_balances", x => x.id);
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    barcode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    barcode_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    is_primary = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_product_barcodes", x => x.id);
                    table.ForeignKey(
                        name: "FK_product_barcodes_products_product_id_salon_id",
                        columns: x => new { x.product_id, x.salon_id },
                        principalTable: "products",
                        principalColumns: new[] { "id", "salon_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_app_users_employee_id_salon_id",
                table: "app_users",
                columns: new[] { "employee_id", "salon_id" });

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

            migrationBuilder.AddForeignKey(
                name: "FK_app_users_employees_employee_id_salon_id",
                table: "app_users",
                columns: new[] { "employee_id", "salon_id" },
                principalTable: "employees",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_app_users_employees_employee_id_salon_id",
                table: "app_users");

            migrationBuilder.DropTable(
                name: "branch_product_settings");

            migrationBuilder.DropTable(
                name: "branch_stock_balances");

            migrationBuilder.DropTable(
                name: "employee_availability_rules");

            migrationBuilder.DropTable(
                name: "employee_branch_assignments");

            migrationBuilder.DropTable(
                name: "employee_shifts");

            migrationBuilder.DropTable(
                name: "employee_skills");

            migrationBuilder.DropTable(
                name: "product_barcodes");

            migrationBuilder.DropTable(
                name: "employees");

            migrationBuilder.DropTable(
                name: "products");

            migrationBuilder.DropIndex(
                name: "IX_app_users_employee_id_salon_id",
                table: "app_users");
        }
    }
}
