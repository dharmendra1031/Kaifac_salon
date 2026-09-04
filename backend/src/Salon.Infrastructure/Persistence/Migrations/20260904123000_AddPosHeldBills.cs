using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Salon.Infrastructure.Persistence;

#nullable disable

namespace Salon.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(SalonDbContext))]
    [Migration("20260904123000_AddPosHeldBills")]
    public partial class AddPosHeldBills : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pos_held_bills",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    salon_id = table.Column<long>(type: "bigint", nullable: false),
                    branch_id = table.Column<long>(type: "bigint", nullable: false),
                    label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    schema_version = table.Column<int>(type: "int", nullable: false),
                    draft_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    context_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    item_count = table.Column<int>(type: "int", nullable: false),
                    guest_name_snapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    guest_mobile_snapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    consumed_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    consumed_invoice_id = table.Column<long>(type: "bigint", nullable: true),
                    discarded_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    discarded_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    version_number = table.Column<long>(type: "bigint", nullable: false),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    updated_by_user_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pos_held_bills", x => x.id);
                    table.CheckConstraint(
                        "ck_pos_held_bills_item_count",
                        "[item_count] BETWEEN 1 AND 200");
                    table.CheckConstraint(
                        "ck_pos_held_bills_schema_version",
                        "[schema_version] BETWEEN 1 AND 100");
                    table.CheckConstraint(
                        "ck_pos_held_bills_status",
                        "[status] IN ('ACTIVE','CONSUMED','DISCARDED')");
                    table.ForeignKey(
                        name: "FK_pos_held_bills_branches_branch_id",
                        column: x => x.branch_id,
                        principalTable: "branches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pos_held_bills_salon_invoices_consumed_invoice_id",
                        column: x => x.consumed_invoice_id,
                        principalTable: "salon_invoices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pos_held_bills_salons_salon_id",
                        column: x => x.salon_id,
                        principalTable: "salons",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pos_held_bills_branch_id",
                table: "pos_held_bills",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_pos_held_bills_consumed_invoice_id",
                table: "pos_held_bills",
                column: "consumed_invoice_id",
                unique: true,
                filter: "[consumed_invoice_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_pos_held_bills_salon_id_branch_id_created_at_utc",
                table: "pos_held_bills",
                columns: new[] { "salon_id", "branch_id", "created_at_utc" },
                filter: "[status] = 'ACTIVE'");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "pos_held_bills");
        }
    }
}
