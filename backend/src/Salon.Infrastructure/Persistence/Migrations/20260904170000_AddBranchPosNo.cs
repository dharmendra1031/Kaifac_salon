using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20260904170000_AddBranchPosNo")]
public partial class AddBranchPosNo : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "pos_no",
            table: "branches",
            type: "int",
            nullable: false,
            defaultValue: 1);

        migrationBuilder.AddCheckConstraint(
            name: "ck_branches_pos_no",
            table: "branches",
            sql: "[pos_no] > 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_branches_pos_no",
            table: "branches");

        migrationBuilder.DropColumn(
            name: "pos_no",
            table: "branches");
    }
}
