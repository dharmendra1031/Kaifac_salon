using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase6EmployeeOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_invoice_line_employees_id_salon_id_invoice_id_invoice_line_id_employee_id",
                table: "invoice_line_employees",
                columns: new[] { "id", "salon_id", "invoice_id", "invoice_line_id", "employee_id" });

            migrationBuilder.CreateTable(
                name: "attendance_records",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "commission_rules",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    product_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                name: "employee_time_off",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    start_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    end_time = table.Column<TimeOnly>(type: "time", nullable: true),
                    type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    approved_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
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
                name: "payroll_periods",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    approved_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    paid_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    paid_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    payment_reference = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "employee_commissions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    invoice_line_employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    commission_rule_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    reverses_commission_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "payroll_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    payroll_period_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attendance_records");

            migrationBuilder.DropTable(
                name: "employee_commissions");

            migrationBuilder.DropTable(
                name: "employee_time_off");

            migrationBuilder.DropTable(
                name: "payroll_entries");

            migrationBuilder.DropTable(
                name: "commission_rules");

            migrationBuilder.DropTable(
                name: "payroll_periods");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_invoice_line_employees_id_salon_id_invoice_id_invoice_line_id_employee_id",
                table: "invoice_line_employees");
        }
    }
}
