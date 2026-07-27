using KaifacSalon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KaifacSalon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(KaifacSalonDbContext))]
[Migration("20260727143000_AddSharedMediaFields")]
public partial class AddSharedMediaFields : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        Add(migrationBuilder, "customers", "photo_url", 500);
        Add(migrationBuilder, "salons", "logo_url", 500);
        Add(migrationBuilder, "branches", "cover_image_url", 500);
        Add(migrationBuilder, "branches", "gallery_image_urls_json", 4000);
        Add(migrationBuilder, "products", "primary_image_url", 500);
        Add(migrationBuilder, "products", "gallery_image_urls_json", 4000);
        Add(migrationBuilder, "services", "image_url", 500);
        Add(migrationBuilder, "service_packages", "banner_image_url", 500);
        Add(migrationBuilder, "membership_plans", "artwork_url", 500);
        Add(migrationBuilder, "app_users", "avatar_url", 500);
        Add(migrationBuilder, "notification_templates", "banner_image_url", 500);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        Drop(migrationBuilder, "notification_templates", "banner_image_url");
        Drop(migrationBuilder, "app_users", "avatar_url");
        Drop(migrationBuilder, "membership_plans", "artwork_url");
        Drop(migrationBuilder, "service_packages", "banner_image_url");
        Drop(migrationBuilder, "services", "image_url");
        Drop(migrationBuilder, "products", "gallery_image_urls_json");
        Drop(migrationBuilder, "products", "primary_image_url");
        Drop(migrationBuilder, "branches", "gallery_image_urls_json");
        Drop(migrationBuilder, "branches", "cover_image_url");
        Drop(migrationBuilder, "salons", "logo_url");
        Drop(migrationBuilder, "customers", "photo_url");
    }

    private static void Add(MigrationBuilder builder, string table, string name, int length) =>
        builder.AddColumn<string>(name: name, table: table, type: $"nvarchar({length})", maxLength: length, nullable: true);

    private static void Drop(MigrationBuilder builder, string table, string name) => builder.DropColumn(name: name, table: table);
}
