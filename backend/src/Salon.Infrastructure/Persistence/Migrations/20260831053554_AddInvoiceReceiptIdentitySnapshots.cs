using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceReceiptIdentitySnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "branch_address_line1_snapshot",
                table: "salon_invoices",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_address_line2_snapshot",
                table: "salon_invoices",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_administrative_area_snapshot",
                table: "salon_invoices",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_code_snapshot",
                table: "salon_invoices",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_email_snapshot",
                table: "salon_invoices",
                type: "nvarchar(320)",
                maxLength: 320,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_locality_snapshot",
                table: "salon_invoices",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_name_snapshot",
                table: "salon_invoices",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_phone_snapshot",
                table: "salon_invoices",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "branch_postal_code_snapshot",
                table: "salon_invoices",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cashier_name_snapshot",
                table: "salon_invoices",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "salon_name_snapshot",
                table: "salon_invoices",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE invoice_row
                SET cashier_name_snapshot = creator.full_name,
                    salon_name_snapshot = salon_row.name,
                    branch_code_snapshot = branch_row.code,
                    branch_name_snapshot = branch_row.name,
                    branch_phone_snapshot = branch_row.phone,
                    branch_email_snapshot = branch_row.email,
                    branch_address_line1_snapshot = branch_row.address_line1,
                    branch_address_line2_snapshot = branch_row.address_line2,
                    branch_locality_snapshot = branch_row.locality,
                    branch_administrative_area_snapshot = branch_row.administrative_area,
                    branch_postal_code_snapshot = branch_row.postal_code
                FROM salon_invoices AS invoice_row
                INNER JOIN branches AS branch_row
                    ON branch_row.id = invoice_row.branch_id AND branch_row.salon_id = invoice_row.salon_id
                INNER JOIN salons AS salon_row ON salon_row.id = invoice_row.salon_id
                LEFT JOIN app_users AS creator
                    ON creator.id = invoice_row.created_by_user_id AND creator.salon_id = invoice_row.salon_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "branch_address_line1_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_address_line2_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_administrative_area_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_code_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_email_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_locality_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_name_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_phone_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "branch_postal_code_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "cashier_name_snapshot",
                table: "salon_invoices");

            migrationBuilder.DropColumn(
                name: "salon_name_snapshot",
                table: "salon_invoices");

        }
    }
}
