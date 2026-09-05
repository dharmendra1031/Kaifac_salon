using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20260904180000_AddInvoicePosNo")]
public partial class AddInvoicePosNo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "pos_no",
            table: "salon_invoices",
            type: "int",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.Sql(
            "SET QUOTED_IDENTIFIER ON; UPDATE invoice SET invoice.pos_no = branch.pos_no " +
            "FROM salon_invoices AS invoice " +
            "INNER JOIN branches AS branch ON branch.id = invoice.branch_id AND branch.salon_id = invoice.salon_id;");

        migrationBuilder.AddCheckConstraint(
            name: "ck_salon_invoices_pos_no",
            table: "salon_invoices",
            sql: "[pos_no] > 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_salon_invoices_pos_no",
            table: "salon_invoices");

        migrationBuilder.DropColumn(
            name: "pos_no",
            table: "salon_invoices");
    }
}
