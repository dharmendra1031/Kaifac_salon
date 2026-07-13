# Kaifac Salon Backend

## Requirements

- .NET SDK 8 or newer
- Microsoft SQL Server Database Engine (Developer, Express, or LocalDB)
- SQL Server Management Studio is recommended for viewing and managing the database

SSMS alone is only a management tool. A SQL Server Database Engine instance must also be installed and running.

## Environment Setup

From the repository root:

```powershell
Copy-Item .env.example .env
```

Open `.env` and update `SQLSERVER_SERVER` for the installed instance.

Common examples:

```text
localhost
.\SQLEXPRESS
(localdb)\MSSQLLocalDB
```

Replace the JWT placeholder with a random secret of at least 32 characters. Do not commit `.env`.

The API and EF migration factory automatically load the nearest `.env` file. Existing operating-system environment variables take precedence over values in `.env`.

The default template uses Windows Authentication:

```text
Server=${SQLSERVER_SERVER};Database=${SQLSERVER_DATABASE};Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

For SQL Authentication, replace the connection string with the commented example in `.env.example` and provide a restricted application login.

## Verify SQL Server in SSMS

Connect to the same server name configured in `.env`. Typical names are `localhost`, `.\SQLEXPRESS`, or `(localdb)\MSSQLLocalDB`.

The EF migration can create the `KaifacSalon` database when the configured login has permission. It is not necessary to create an empty database manually.

## Build

From the repository root:

```powershell
dotnet tool restore
dotnet restore backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj
dotnet build backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj --configuration Release --no-restore
```

## Create the Initial Migration

Run only after the foundation entity and DbContext review is complete:

```powershell
.\scripts\create-initial-migration.ps1
```

To generate and immediately apply the migration to SQL Server:

```powershell
.\scripts\create-initial-migration.ps1 -ApplyDatabase
```

The script refuses to create a duplicate `InitialFoundation` migration and always restores and builds the backend first.

After applying the migration, refresh **Databases** in SSMS and open:

```text
Databases
└── KaifacSalon
    └── Tables
```

## Seed Foundation Catalogs

After the database migration is applied, run:

```powershell
.\scripts\seed-foundation-data.ps1
```

The seed command is idempotent and safe to run again. It adds or corrects only shared foundation catalogs:

- India and Kuwait country profiles
- English, Arabic, and Hindi languages
- module catalog and module dependencies
- India and Kuwait payment-method catalog
- global permission catalog
- branch-overridable setting definitions

It intentionally does not create a fake salon, branch, user, role, tax percentage, or business transaction. Salon-specific roles, module entitlement, payment enablement, languages, tax schemes, and tax rates are created during salon onboarding.

Verify the shared catalogs in SSMS:

```sql
USE KaifacSalon;

SELECT * FROM country_profiles ORDER BY country_code;
SELECT * FROM languages ORDER BY code;
SELECT * FROM payment_method_catalog ORDER BY code;
SELECT COUNT(*) AS module_count FROM module_catalog;
SELECT COUNT(*) AS permission_count FROM permissions;
SELECT COUNT(*) AS setting_definition_count FROM setting_definitions;
```

## Run the API

```powershell
dotnet run --project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj
```

Health endpoint:

```text
GET /health
```

A successful database connection reports `sqlserver-connected`.

## Architecture

- `KaifacSalon.Domain`: business entities and rules
- `KaifacSalon.Application`: use-case contracts
- `KaifacSalon.Infrastructure`: SQL Server, EF mappings, migrations, seeding, and external integrations
- `KaifacSalon.Api`: HTTP, authentication, command entry points, and request context

The database is multi-country and multi-branch from the foundation. Country defaults, salon settings, and branch overrides are separate. Module entitlement, module enablement, and user permission are also separate checks.

Branch access must always be validated on the backend before reading or writing branch-owned data. Secrets must never be stored in business tables or committed files.
