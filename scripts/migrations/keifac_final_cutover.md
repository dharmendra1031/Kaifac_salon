# KeifacSalonDB cutover runbook — prepared, not executed

Stop POS/API writes for the cutover, retain the verified backup, and run each command from the `development` worktree. Do not target `saloonshams`. Historical Service ID filtering is implemented in `ReportService.MatchingServiceLineIds` and its EF query was checked against the test copy; a full report endpoint smoke check after cutover remains necessary.

1. Confirm target and baseline with read-only SQL:

   ```powershell
   sqlcmd -S '(localdb)\MSSQLLocalDB' -d KeifacSalonDB -E -b -Q "IF DB_NAME()<>N'KeifacSalonDB' THROW 51000,'Wrong database',1; SELECT (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory) migrations,(SELECT COUNT(*) FROM dbo.setting_definitions) settings,(SELECT COUNT(*) FROM dbo.services) services,(SELECT COUNT(*) FROM dbo.salon_invoices) invoices;"
   ```

2. Take a new `COPY_ONLY, CHECKSUM` backup of `KeifacSalonDB` to a new path. Verify it with `RESTORE VERIFYONLY WITH CHECKSUM`; never use `WITH REPLACE` or overwrite an existing backup. From PowerShell, set `$backup` to a new full path and verify `-not (Test-Path -LiteralPath $backup)` first, then run:

   ```powershell
   if (Test-Path -LiteralPath $backup) { throw 'Choose a new backup path.' }
   $backupSql = $backup.Replace("'", "''")
   sqlcmd -S '(localdb)\MSSQLLocalDB' -d master -E -b -Q "IF DB_NAME()<>N'master' THROW 51000,'Wrong context',1; BACKUP DATABASE [KeifacSalonDB] TO DISK=N'$backupSql' WITH COPY_ONLY, INIT, CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'$backupSql' WITH CHECKSUM;"
   ```

3. Apply EF migrations only through `20261007121850_AuditModelSync20261007`, using an explicit connection. EF will apply `20261006114500_ExpandPosPaymentMethodConstraint` first:

   ```powershell
   $productionConn = 'Server=(localdb)\MSSQLLocalDB;Database=KeifacSalonDB;Integrated Security=True;TrustServerCertificate=True'
   dotnet ef database update 20261007121850_AuditModelSync20261007 --project backend/src/Salon.Infrastructure --startup-project backend/src/Salon.Api --connection $productionConn
   ```

4. Add only the five missing definitions with `keifac_five_settings.sql`. Its default `@Apply = 0` prevents execution; set it to 1 in a reviewed execution copy, then run `sqlcmd -S '(localdb)\MSSQLLocalDB' -d KeifacSalonDB -E -b -i <reviewed-settings-copy.sql>`. Do not run the full foundation seeder because it also upserts unrelated catalogs.

5. Review `keifac_branch_services_production.sql`. It asserts **exactly** `KeifacSalonDB` and has `@Apply = 0` by default. Recheck the baseline counts, backup, JSON drafts, filtered indexes and SET options. Change only `@Apply` to 1 in a reviewed execution copy, then run `sqlcmd -S '(localdb)\MSSQLLocalDB' -d KeifacSalonDB -E -b -i <reviewed-execution-copy.sql>`. Stop on any error and verify rollback before proceeding.

6. Run `sqlcmd -S '(localdb)\MSSQLLocalDB' -d KeifacSalonDB -E -b -i scripts/migrations/keifac_verify_cutover.sql`. It requires 11 migrations, 33 settings, 209 total services, 190 active services/assignments/mappings, 475 mapped skills, 137 invoices, 174 historical service lines, 1 held bill, 13 temp lines and no unmapped drafts. The cutover transaction checks unchanged POS JSON fields; compare invoice details with the fresh backup if independent proof is required.

7. If cutover must be rolled back after commit, stop writes and use the verified fresh backup with `keifac_restore_backup.sql` from `master`; it has `@Apply = 0` and an empty path by default. Confirm the backup is for `KeifacSalonDB`, set both values in a reviewed copy, then run `sqlcmd -S '(localdb)\MSSQLLocalDB' -d master -E -b -i <reviewed-rollback-copy.sql>`. Restoring loses all writes after the backup. A failure inside the branch-service transaction rolls back automatically and does not need this restore.

Report filter check: the shared matcher accepts old and branch-specific new Service IDs and constrains the pair by the invoice branch and salon. On the migrated test copy, selecting new ID 44 returned 14 historical lines for old ID 3 in branch 5, with no other branch. On the existing POS billing test copy, selecting old ID 1 included the new-ID-20 invoice line in branch 1. Backend build passed. Historical invoice snapshots remain untouched. After cutover, smoke-check a filtered report; unfiltered summaries may still show separate historical and new catalog codes because they display saved invoice snapshots.
