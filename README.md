# Salon Management Software

Multi-branch salon platform containing an ASP.NET Core API, React Admin portal and React POS. Customer-facing branding comes from the configured salon record; technical names such as `Salon.Api` are intentionally retained for compatibility.

## Applications and local URLs

| Folder | Application | Default URL |
|---|---|---|
| `backend/` | ASP.NET Core 8 API | `https://localhost:7001` and `http://localhost:5001` |
| `admin/` | React Admin | `http://localhost:5173` |
| `pos/` | React POS | `http://localhost:5174` |
| `apps/salon_customer/` | Flutter customer app | device-specific |
| `apps/salon_owner/` | Flutter owner app | device-specific |

The normal development scope is Backend + Admin + POS. Flutter is optional.

## Prerequisites

- Git and PowerShell (PowerShell 7 recommended; Windows PowerShell supported)
- .NET SDK compatible with `global.json` (`8.0.100` baseline, `latestFeature` roll-forward)
- Node.js `20.19+` or `22.12+` and npm
- Microsoft SQL Server LocalDB (zero-configuration default), SQL Express or SQL Server Database Engine
- Flutter SDK only for mobile development

From the repository root, confirm the basic tools:

```powershell
dotnet --version
node --version
npm --version
```

## Which command should I run?

| Situation | Command | Database behavior |
|---|---|---|
| First setup on a new computer | `.\scripts\setup-project.ps1` | Creates the configured DB only if missing; otherwise applies pending migrations. Never recreates a compatible existing DB. |
| Existing project DB after pulling code | `.\scripts\seed-foundation-data.ps1` | Applies only pending forward migrations and synchronizes idempotent foundation data. Existing salon/business data is retained. |
| Production database update | `.\scripts\seed-foundation-data.ps1 -ExpectedDatabase "NewClientDb"` | Requires the independently verified database name before applying migrations or seeding. |
| Normal daily startup | `.\scripts\start-development.ps1` | Applies pending migrations before starting a stopped Backend, then starts Backend, Admin and POS. |
| Validate an installed environment | `.\scripts\validate-installation.ps1` | Checks configuration and, unless skipped, applies pending migrations/seed before builds. |
| Intentional EF model change | `.\scripts\create-initial-migration.ps1 -MigrationName "AddFeatureName"` | Creates a new migration; does not apply it unless `-ApplyDatabase` is supplied. The filename is historical. |
| Existing legacy GUID database | Back up first, then follow [the legacy database guide](docs/GUID_AND_EMPLOYEE_UPDATE_GUIDE.md) | Never deleted automatically. Local recreation requires two explicit confirmation switches. |

## Fresh setup

Run from the repository root:

```powershell
.\scripts\setup-project.ps1
```

The guided setup:

1. validates required tools and the selected .NET SDK;
2. creates missing local `.env` files without overwriting existing files;
3. uses the safe tracked LocalDB default, an existing local value, or an explicitly supplied SQL Server connection string;
4. validates whether the target database is missing, empty, compatible BIGINT, legacy GUID or unsupported;
5. preserves valid existing JWT/setup secrets and generates only missing/placeholder secrets;
6. restores packages and local .NET tools;
7. applies pending EF Core migrations;
8. synchronizes repeat-safe foundation catalogs;
9. verifies Backend, Admin and POS builds; and
10. prints the one-time Admin setup key.

To supply a connection string directly:

```powershell
.\scripts\setup-project.ps1 `
  -ConnectionString "Server=localhost;Database=Salon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
```

To enter one interactively instead:

```powershell
.\scripts\setup-project.ps1 -PromptForConnectionString
```

To setup and start immediately:

```powershell
.\scripts\setup-project.ps1 -StartServers
```

On a fresh database, open `http://localhost:5173` and complete the one-time salon wizard. On an existing configured database, sign in; do not run the salon wizard again.

## Existing database: update, do not recreate

For a compatible database already containing salon data:

```powershell
.\scripts\seed-foundation-data.ps1
```

This command is safe to repeat. It runs EF's forward update to the latest committed migration and then synchronizes shared catalogs. EF records applied migrations in `__EFMigrationsHistory`, so already-applied migrations are not run again.

It does **not**:

- drop or recreate a compatible database;
- delete salon, branch, customer, appointment, invoice or POS data;
- rerun the one-time salon setup; or
- create duplicate migrations.

If the database is reported as `LegacyGuid` or `Unsupported`, stop. Do not force an EF update. Follow [INSTALLATION.md](INSTALLATION.md) and make a reviewed backup/migration plan.

## Daily development

After pulling code, stop any old Backend process when the pull contains migrations, then run:

```powershell
.\scripts\start-development.ps1
```

On a fresh checkout this command automatically runs the one-time setup first. The script opens separate Backend, Admin and POS terminals. A newly started Backend applies pending migrations first. Existing healthy processes are reused. Stop local development with `Ctrl+C` in each opened terminal.

If an older Backend is already running when schema changes were pulled, stop it and rerun the command so migration preflight executes against the new build.

## Creating and applying migrations

Never edit, rename or delete an applied migration. For an intentional entity/configuration change:

```powershell
.\scripts\create-initial-migration.ps1 -MigrationName "AddAppointmentReminderStatus"
```

Then review all generated artifacts:

- migration `Up` and `Down` operations;
- generated designer;
- `SalonDbContextModelSnapshot.cs`;
- table/column names, nullability, defaults, indexes, foreign keys and data-loss risk.

Apply reviewed committed migrations and resynchronize catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

`-ApplyDatabase` is available on the migration-creation script for local development, but the separate seed command is preferred because it also verifies foundation data. Back up shared/production databases and use a controlled deployment identity before applying there.

## Validation

Full installation validation:

```powershell
.\scripts\validate-installation.ps1
```

After services are running:

```powershell
.\scripts\validate-installation.ps1 -CheckRunningServices -AllowUntrustedCertificate
```

## Daily Development

New contributors should first read [`docs/CODEBASE_GUIDE.md`](docs/CODEBASE_GUIDE.md) for application boundaries, feature navigation, naming rules, and the pull-request definition of done.

Start the Backend, Admin and POS:

```powershell
.\scripts\start-development.ps1
```

Run the normal development gate:

```powershell
.\scripts\verify-development.ps1
```

This runs the code-structure non-regression audit, Backend Release build, and Admin/POS lint, CSS audit and production builds. On a clean checkout it uses `npm ci`; when `node_modules` already exists it uses a non-destructive dependency check so a running Windows dev server does not cause a native-module `EPERM` unlink error. `npm run format:check` remains an optional baseline-cleanup check and is not part of the required gate while existing formatting debt is being resolved. There is currently no Backend test project or configured Playwright suite; `-IncludeBrowserTests` reports that browser smoke remains manual. Flutter checks are opt-in:

```powershell
.\scripts\verify-development.ps1 -IncludeFlutter
```

## Script catalog

Run public scripts from the repository root.

| Script | When to use it | Notes |
|---|---|---|
| `setup-project.ps1` | First setup or reconfiguration | Main guided installer. Existing compatible DBs are migrated, not recreated. Destructive legacy-local recreation needs both `-RecreateLegacyGuidDatabase` and `-ConfirmDatabaseRecreation`. |
| `seed-foundation-data.ps1` | After pulling migrations; deployment database update | Restores/builds Backend, applies pending migrations, runs idempotent foundation seed and integrity verification. |
| `start-development.ps1` | Daily Backend/Admin/POS startup | Reuses healthy processes; a newly launched Backend migrates first. Requires prior setup. |
| `validate-installation.ps1` | Installation/handover diagnosis | Validates files, secrets, DB compatibility, migrations/seed and builds. Add `-CheckRunningServices` for live endpoints. |
| `verify-development.ps1` | Before pushing a coherent change | Standard Backend/Admin/POS static/build gate. `-IncludeFlutter` adds mobile verification. |
| `create-initial-migration.ps1` | Create a reviewed EF migration | Historical filename. Always pass a descriptive unique `-MigrationName`. |
| `assert-dotnet-sdk.ps1` | Called by other scripts | Verifies `global.json` SDK selection; normally do not run directly. |
| `database-schema.ps1` | Dot-sourced by setup scripts | Shared DB state/safety functions; do not execute as a standalone workflow. |
| `start-customer-mobile.ps1` | Customer Flutter app development | Requires Flutter and a running API; supports emulator/LAN URL selection. |
| `verify-postman-workspace.ps1` | Validate committed Postman artifacts | Static request/secret hygiene checks. |
| `generate-postman-collection.mjs` | Maintainers regenerating Postman artifacts | Review generated changes before committing. |
| `check-ui-localization.mjs` | UI localization audit | Maintainer/static audit helper. |
| `audit-code-structure.mjs` | Architecture non-regression check | Called by `verify-development.ps1`; current large-file counts are baseline budgets. |
| `verify-phase2-master-data.ps1` | Historical Phase 2 static verification | Not needed for fresh setup or daily development. |
| `verify-phase5-database.ps1` | Historical numeric-ID migration audit | DB apply requires explicit confirmation and expected DB name. |
| `run-phase2-functions.ps1` | Historical Phase 2 runtime wrapper | Its companion runtime script is not present; do not use for current setup. |
| `verify-phase3.ps1` | Historical Phase 3 wrapper | Its companion appointment smoke script is not present; use the normal gate/manual smoke instead. |
| `verify-phase4.ps1` | Historical Phase 4 wrapper | Its companion inventory smoke script is not present; use the normal gate/manual smoke instead. |

- Audit existing entities, migrations, routes, permissions and UI modules before adding a new feature.
- Keep trusted totals, tax, stock, loyalty, packages, payments and commission rules on the Backend.
- Reuse the existing API clients, authentication providers, route guards and design systems.
- Keep generated build outputs, local environment files, logs, screenshots and Playwright artifacts out of Git.
- Never edit or delete committed migrations after they have been applied to a shared database.
- Never commit SQL passwords, JWT keys, setup keys or real customer data.
- Do not hardcode a customer salon name/code in UI or API requests; load public branding from `/api/public/branding`.
