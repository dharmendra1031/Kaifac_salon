using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261006114500_ExpandPosPaymentMethodConstraint")]
public partial class ExpandPosPaymentMethodConstraint : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_invoice_payments_method_code",
            table: "invoice_payments");

        migrationBuilder.AddCheckConstraint(
            name: "ck_invoice_payments_method_code",
            table: "invoice_payments",
            sql: "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD','KNET','VISA','MASTERCARD','APPLE_PAY','NET_BANKING','WALLET')");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_invoice_payments_method_code",
            table: "invoice_payments");

        migrationBuilder.AddCheckConstraint(
            name: "ck_invoice_payments_method_code",
            table: "invoice_payments",
            sql: "[method_code_snapshot] IN ('CASH','CARD','UPI','WAMD')");
    }
}
