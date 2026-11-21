# Database schema snapshots — 21 November 2026

These two SQL files are **reference-only, schema-only exports** provided for auditing the two independently deployed salon databases against the current `development` code:

- `KeifacSalonDB.schema-only.sql` — source database `KeifacSalonDB`.
- `saloonshams.schema-only.sql` — source database `saloonshams`.

**DO NOT EXECUTE THESE SCRIPTS** against production, local originals, or migration rehearsal databases. They contain `CREATE DATABASE`, `ALTER DATABASE`, `CREATE TABLE`, and constraint statements, including original server-specific database paths. They are not upgrades, deployment steps, or a substitute for a verified SQL Server backup.

The uploaded exports contain schema definitions only, not table rows (no data-insertion statements). They do not establish the live row counts or prove that any particular migration has been applied. The separate `*_Audit_Merge` databases and read-only service audits must be used to validate live-like data.

The service report-alias table appears in the newer EF migration `20261121120000_AddServiceReportAliases`; these original schema exports do not include it. Check each target's `__EFMigrationsHistory` before applying any migration.

Never include production `.env`, credentials, customer data, or database backups in these snapshots.
