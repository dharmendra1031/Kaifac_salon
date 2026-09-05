using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20260904190000_AddInvoiceLinesTemp")]
public partial class AddInvoiceLinesTemp : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "invoice_lines_temp",
            columns: table => new
            {
                id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                salon_id = table.Column<long>(type: "bigint", nullable: false),
                branch_id = table.Column<long>(type: "bigint", nullable: false),
                pos_no = table.Column<int>(type: "int", nullable: false),
                user_id = table.Column<long>(type: "bigint", nullable: false),
                line_key = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                display_order = table.Column<int>(type: "int", nullable: false),
                line_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                draft_context_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                updated_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                version_number = table.Column<long>(type: "bigint", nullable: false, defaultValue: 1L)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_invoice_lines_temp", x => x.id);
                table.CheckConstraint("ck_invoice_lines_temp_pos_no", "[pos_no] > 0");
                table.CheckConstraint("ck_invoice_lines_temp_display_order", "[display_order] >= 0");
                table.ForeignKey("FK_invoice_lines_temp_branches_branch_id", x => x.branch_id, "branches", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_invoice_lines_temp_app_users_user_id", x => x.user_id, "app_users", "id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_invoice_lines_temp_branch_id", "invoice_lines_temp", "branch_id");
        migrationBuilder.CreateIndex("IX_invoice_lines_temp_user_id", "invoice_lines_temp", "user_id");
        migrationBuilder.CreateIndex("IX_invoice_lines_temp_scope_line", "invoice_lines_temp", new[] { "salon_id", "branch_id", "pos_no", "user_id", "line_key" }, unique: true);
        migrationBuilder.CreateIndex("IX_invoice_lines_temp_scope_order", "invoice_lines_temp", new[] { "salon_id", "branch_id", "pos_no", "user_id", "display_order" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "invoice_lines_temp");
}
