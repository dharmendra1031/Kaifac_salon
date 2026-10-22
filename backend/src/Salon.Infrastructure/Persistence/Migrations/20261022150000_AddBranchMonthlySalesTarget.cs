using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261022150000_AddBranchMonthlySalesTarget")]
public partial class AddBranchMonthlySalesTarget : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "monthly_sales_target",
            table: "branches",
            type: "decimal(18,3)",
            nullable: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_branches_monthly_sales_target",
            table: "branches",
            sql: "[monthly_sales_target] IS NULL OR [monthly_sales_target] >= 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_branches_monthly_sales_target",
            table: "branches");

        migrationBuilder.DropColumn(
            name: "monthly_sales_target",
            table: "branches");
    }
}
