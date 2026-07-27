using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(KaifacSalonDbContext))]
[Migration("20260727120000_AddEmployeeProfilePhotoUrl")]
public partial class AddEmployeeProfilePhotoUrl : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "photo_url",
            table: "employees",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "photo_url",
            table: "employees");
    }
}
