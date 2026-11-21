using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Salon.Infrastructure.Persistence.Migrations;

[DbContext(typeof(SalonDbContext))]
[Migration("20261121120000_AddServiceReportAliases")]
public sealed class AddServiceReportAliases : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE dbo.service_report_aliases (
                SalonId bigint NOT NULL,
                BranchId bigint NOT NULL,
                HistoricalServiceId bigint NOT NULL,
                CurrentServiceId bigint NOT NULL,
                CONSTRAINT PK_service_report_aliases PRIMARY KEY (SalonId, BranchId, HistoricalServiceId),
                CONSTRAINT CK_service_report_aliases_distinct CHECK (HistoricalServiceId <> CurrentServiceId)
            );
            CREATE INDEX IX_service_report_aliases_current
                ON dbo.service_report_aliases (SalonId, BranchId, CurrentServiceId);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM dbo.service_report_aliases)
                THROW 51000, 'Service report aliases are in use. Restore the pre-cutover database before rolling back this migration.', 1;
            DROP TABLE dbo.service_report_aliases;
            """);
    }
}
