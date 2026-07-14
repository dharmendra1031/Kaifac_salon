using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SecurityIntegrityHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_app_users_user_id",
                table: "user_role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_branches_branch_id",
                table: "user_role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_roles_role_id",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_branch_id",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_role_id",
                table: "user_role_assignments");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_roles_id_salon_id",
                table: "roles",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_app_users_id_salon_id",
                table: "app_users",
                columns: new[] { "id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_branch_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "branch_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_role_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "role_id", "salon_id" });

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_user_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "user_id", "salon_id" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_user_role_assignment_scope",
                table: "user_role_assignments",
                sql: "([scope_type] = 'SALON' AND [branch_id] IS NULL AND [scope_id] = [salon_id]) OR ([scope_type] = 'BRANCH' AND [branch_id] IS NOT NULL AND [scope_id] = [branch_id])");

            migrationBuilder.CreateIndex(
                name: "IX_user_branch_access_user_id",
                table: "user_branch_access",
                column: "user_id",
                unique: true,
                filter: "[is_default] = 1 AND [is_active] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_app_users_user_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "user_id", "salon_id" },
                principalTable: "app_users",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_branches_branch_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "branch_id", "salon_id" },
                principalTable: "branches",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_roles_role_id_salon_id",
                table: "user_role_assignments",
                columns: new[] { "role_id", "salon_id" },
                principalTable: "roles",
                principalColumns: new[] { "id", "salon_id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_app_users_user_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_branches_branch_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropForeignKey(
                name: "FK_user_role_assignments_roles_role_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_branch_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_role_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_role_assignments_user_id_salon_id",
                table: "user_role_assignments");

            migrationBuilder.DropCheckConstraint(
                name: "ck_user_role_assignment_scope",
                table: "user_role_assignments");

            migrationBuilder.DropIndex(
                name: "IX_user_branch_access_user_id",
                table: "user_branch_access");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_roles_id_salon_id",
                table: "roles");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_app_users_id_salon_id",
                table: "app_users");

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_branch_id",
                table: "user_role_assignments",
                column: "branch_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_role_assignments_role_id",
                table: "user_role_assignments",
                column: "role_id");

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_app_users_user_id",
                table: "user_role_assignments",
                column: "user_id",
                principalTable: "app_users",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_branches_branch_id",
                table: "user_role_assignments",
                column: "branch_id",
                principalTable: "branches",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_user_role_assignments_roles_role_id",
                table: "user_role_assignments",
                column: "role_id",
                principalTable: "roles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
