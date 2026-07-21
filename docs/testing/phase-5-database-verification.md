# Phase 5 Database Verification

## Purpose

Use this gate after the Phase 5 POS/payment model and migrations are finalized, and before runtime API or UI sign-off. It verifies that the migration artifacts match the EF model and documents the two required database applications:

1. a new empty disposable database;
2. a disposable copy of the current Phase 4 database.

Never perform the first Phase 5 migration trial against production. The verification script does not create, drop, restore or roll back a database.

## Automated source and model gate

From the repository root, run:

```powershell
.\scripts\verify-phase5-database.ps1
```

Restore backend packages once on a fresh checkout before running this gate. The gate uses the existing lock/assets files and builds with `--no-restore`, so verification does not silently depend on package-network availability.

The command must pass:

- presence of exactly one `Phase5PosPaymentFoundation` migration and its designer;
- presence of the EF model snapshot and all 15 expected Phase 5 table definitions;
- backend Release build;
- Entity Framework CLI availability;
- `has-pending-model-changes` with no differences.

Without apply flags, the command does not connect to or change a database.

## Safe apply contract

Database apply is intentionally guarded by three arguments:

```powershell
.\scripts\verify-phase5-database.ps1 `
    -ApplyDatabase `
    -ConfirmDatabaseApply `
    -ExpectedDatabaseName 'Kaifac_Phase5_Clean'
```

The script reads the effective `ConnectionStrings__DefaultConnection`, parses its database name and stops before EF runs unless it exactly matches `-ExpectedDatabaseName`. It refuses SQL Server system databases. It invokes `dotnet ef database update` without a target migration, so it performs a forward update to the latest committed migration and never requests a downgrade.

An environment variable overrides `.env` for a one-session disposable target:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=Kaifac_Phase5_Clean;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;'
```

Do not paste credentials into source-controlled files, terminal screenshots or test reports.

## Manual SQL review

Generate an idempotent review script from the Phase 4 baseline through every current Phase 5 migration:

```powershell
dotnet ef migrations script `
    20260718092651_Phase4InventoryPurchaseFoundation `
    --idempotent `
    --configuration Release `
    --project backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj `
    --startup-project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj `
    --context KaifacSalonDbContext `
    --output .runtime-logs/phase5-pos-payments.sql
```

Review the generated SQL and migration source for all of the following:

- only the approved Phase 5 schema additions appear in `Up`;
- no unexpected `DROP TABLE`, `DROP COLUMN`, destructive rename, data truncation or raw destructive SQL appears in `Up`;
- the 15 tables are present:
  - `salon_invoices`
  - `invoice_lines`
  - `invoice_adjustments`
  - `invoice_adjustment_allocations`
  - `invoice_line_employees`
  - `invoice_line_tax_components`
  - `invoice_payments`
  - `invoice_payment_status_history`
  - `invoice_status_history`
  - `sales_returns`
  - `sales_return_lines`
  - `sales_return_status_history`
  - `customer_packages`
  - `customer_package_balances`
  - `customer_package_usage_transactions`
- membership subscriptions receive nullable purchase-invoice and purchase-invoice-line links;
- loyalty transactions receive nullable invoice, invoice-line and sales-return links;
- all money columns use `decimal(19,4)` and date/time precision matches the design;
- invoice, payment and return document numbers have the approved filtered unique indexes;
- appointment and idempotency filtered unique indexes have the intended filters;
- same-salon and branch-owned relationships use the approved composite keys;
- new transactional foreign keys use `NO ACTION`/`Restrict`, with no new cascade path;
- check constraints cover statuses, directions, source/reference shapes, quantities, non-negative values, cash tender/change and ledger balances;
- the `Down` method is dependency-safe, but is not executed as part of this verification.

Record the reviewer, migration IDs and SQL artifact checksum in the Phase 5 sign-off.

## Clean database verification

1. Create a new empty disposable database with a unique name such as `Kaifac_Phase5_Clean`.
2. Point `ConnectionStrings__DefaultConnection` to that database for the current shell only.
3. Run the guarded apply command with the exact database name.
4. Run foundation seeding:

   ```powershell
   .\scripts\seed-foundation-data.ps1
   ```

5. Run `verify-phase5-database.ps1` again without apply flags.
6. Verify `__EFMigrationsHistory` contains the Phase 1 through Phase 5 migration IDs.
7. Verify all 15 Phase 5 tables, keys, indexes, checks and foreign keys exist.
8. Verify the new transactional tables are empty before runtime smoke data is created.
9. Verify foundation data includes:
   - `CASH` for `IN` and `KW`;
   - `CARD` for `IN` and `KW`;
   - `UPI` for `IN` only;
   - `WAMD` for `KW` only;
   - all five POS permissions.
10. Verify OWNER permission synchronization completed.

## Current Phase 4 database-copy verification

1. Back up the current Phase 4 development database.
2. Restore it under a new disposable name such as `Kaifac_Phase4_UpgradeCopy`. Do not use the original database.
3. Confirm its latest applied migration is `20260718092651_Phase4InventoryPurchaseFoundation`.
4. Capture pre-migration row counts for salons, branches, customers, appointments, products, stock ledgers, memberships and loyalty ledgers.
5. Point the current shell connection string at the restored copy.
6. Run the guarded Phase 5 apply command using the restored database name.
7. Confirm all captured legacy row counts are unchanged.
8. Confirm existing membership and loyalty rows remain readable and their new typed source columns are null.
9. Confirm the 15 new tables are initially empty.
10. Run foundation seeding and confirm it updates the CARD country mapping and inserts WAMD without duplicating catalog rows.
11. Confirm existing salon payment settings were not silently enabled or disabled. Enable WAMD explicitly for a Kuwait test salon when required.
12. Run the source/model gate again and then proceed to Phase 5 runtime smoke tests.

## Failure handling

- Stop on the first failed build, pending-model check or migration command.
- Preserve the disposable database and generated SQL for diagnosis.
- Do not run `database update 0`, target an older migration, drop the database or edit migration history as an automated recovery step.
- Fix the model/migration, recreate or restore the disposable database, and repeat the full gate.
- LocalDB is scoped to a Windows user. Run LocalDB database checks under the same user identity that owns the instance, or use a dedicated SQL Server/Express test instance.

## Sign-off record

Record:

- Release build result;
- pending-model result;
- migration and snapshot commit IDs;
- manual SQL reviewer and checksum;
- clean database apply result;
- Phase 4 copy apply result and before/after row counts;
- seed and OWNER synchronization result;
- SQL Server edition/version;
- remaining defects or intentionally deferred checks.
