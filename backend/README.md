# Salon Backend

ASP.NET Core 8 Web API using Entity Framework Core 8 and Microsoft SQL Server.

`Salon` is the neutral product fallback. The real customer salon name, code, contacts and logo are stored in the `Salons` data and exposed to clients through:

```text
GET /api/public/branding
```

The API selects the active non-deleted salon when no optional `salonCode` is supplied. Technical namespaces and project filenames such as `Salon.Api` are intentionally preserved for build and migration compatibility.

## Requirements

- .NET SDK 8 or newer
- Microsoft SQL Server Database Engine
- SQL Server Management Studio or another SQL client

## Environment

From the repository root:

```powershell
Copy-Item .env.example .env
```

Example local values:

```env
SQLSERVER_SERVER=(localdb)\MSSQLLocalDB
SQLSERVER_DATABASE=Salon
Jwt__Issuer=Salon.Api
Jwt__Audience=Salon.Clients
Jwt__Key=<random-secret-at-least-32-characters>
InitialSetup__Key=<different-random-secret-at-least-32-characters>
```

Do not commit `.env`. Operating-system environment variables override values loaded from the file.

## Restore, Build and Test

```powershell
dotnet tool restore
dotnet restore backend/src/Salon.Api/Salon.Api.csproj
dotnet restore backend/tests/Salon.Application.Tests/Salon.Application.Tests.csproj
dotnet build backend/src/Salon.Api/Salon.Api.csproj --configuration Release --no-restore
dotnet test backend/tests/Salon.Application.Tests/Salon.Application.Tests.csproj --configuration Release --no-restore
```

Repository-level verification:

```powershell
.\scripts\verify-development.ps1
```

## Database Setup

Apply committed migrations and seed foundation catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

The command applies pending migrations, synchronizes shared catalogs and verifies seed integrity. It does not create a fake salon, branch or owner.

If an older local developer database still uses GUID (`uniqueidentifier`) entity IDs, the scripts stop without changing data. After taking any required backup, recreate that disposable local database explicitly:

```powershell
.\scripts\setup-project.ps1 -RecreateLegacyGuidDatabase -ConfirmDatabaseRecreation
```

This destructive option is restricted to local SQL Server connections and refuses SQL Server system databases. Never use it for shared or production data.

Never delete, rename or edit a committed migration after it has been applied to a shared database.

Create a new migration only for an intentional reviewed model change:

```powershell
.\scripts\create-initial-migration.ps1 -MigrationName "DescriptiveMigrationName"
```

## Run the API

```powershell
dotnet run --project backend/src/Salon.Api/Salon.Api.csproj --launch-profile https
```

Endpoints:

```text
GET https://localhost:7001/health
GET https://localhost:7001/api/setup/status
GET https://localhost:7001/api/public/branding
```

Before one-time setup, the branding endpoint returns `404` because no active salon exists. After setup it returns the real salon branding used by Admin, POS and mobile applications.

## One-Time Salon Setup

The Admin setup wizard calls:

```text
POST /api/setup/initialize
X-Setup-Key: <InitialSetup__Key>
```

The transaction creates the real salon, main branch, settings, languages, payment methods, owner role, owner account, access assignments, document sequences and audit record together.

A second salon setup request is rejected after initialization is complete.

## Project Structure

```text
backend/
├── src/
│   ├── Salon.Domain/          business entities and rules
│   ├── Salon.Application/     contracts, validation and abstractions
│   ├── Salon.Infrastructure/  EF Core, SQL Server and implementations
│   └── Salon.Api/             endpoints, JWT and composition root
├── tests/                           application tests
└── http/                            focused local request files
```

These technical names are internal identities, not visible salon branding.
