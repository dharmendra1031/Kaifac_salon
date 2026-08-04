using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CustomerAppCompletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "customer_appointment_reviews",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    rating = table.Column<int>(type: "int", nullable: false),
                    comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "customer_device_registrations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    installation_id = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    platform = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    push_token = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    app_version = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    last_seen_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    target_type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    target_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "customer_offers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_offers", x => x.id);
                    table.CheckConstraint("CK_customer_offers_discount_type", "[discount_type] IN ('PERCENTAGE','FIXED')");
                });

            migrationBuilder.CreateTable(
                name: "customer_password_reset_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "customer_offer_branches",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    offer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "customer_offer_redemptions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    offer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    customer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    branch_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    appointment_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    invoice_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    eligible_subtotal_snapshot = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    discount_amount_snapshot = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    redeemed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "customer_offer_services",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    salon_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    offer_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    service_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                name: "IX_customer_password_reset_challenges_salon_id_login_normalized_created_at_utc",
                table: "customer_password_reset_challenges",
                columns: new[] { "salon_id", "login_normalized", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_password_reset_challenges_user_id_expires_at_utc",
                table: "customer_password_reset_challenges",
                columns: new[] { "user_id", "expires_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
                name: "customer_password_reset_challenges");

            migrationBuilder.DropTable(
                name: "customer_offers");
        }
    }
}
