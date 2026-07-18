using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase3AppointmentScheduling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "appointments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_number = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointments", x => x.id);
                    table.UniqueConstraint("AK_appointments_id_salon_id", x => new { x.id, x.salon_id });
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
                name: "appointment_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_services", x => x.id);
                    table.UniqueConstraint("AK_appointment_services_id_salon_id", x => new { x.id, x.salon_id });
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
                name: "appointment_status_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                name: "appointment_service_employees",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    employee_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointment_service_employees");

            migrationBuilder.DropTable(
                name: "appointment_status_history");

            migrationBuilder.DropTable(
                name: "appointment_services");

            migrationBuilder.DropTable(
                name: "appointments");
        }
    }
}
