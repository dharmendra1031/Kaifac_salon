# Kaifac Salon Backend

## Requirements

- .NET 8 SDK
- Docker Desktop or a local MySQL 8.4 server

## Environment Setup

From the repository root:

```powershell
Copy-Item .env.example .env
```

Open `.env` and replace every placeholder password and JWT key. Do not commit `.env`.

The API and EF migration factory automatically load the nearest `.env` file. Existing operating-system environment variables take precedence over values in `.env`.

The connection string in `.env` is composed from the shared `MYSQL_*` values, so the database password is maintained in one place.

## Start MySQL

```powershell
docker compose up -d mysql
docker compose ps
```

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
./scripts/create-initial-migration.ps1
```

To generate and immediately apply the migration to the MySQL database:

```powershell
./scripts/create-initial-migration.ps1 -ApplyDatabase
```

The script refuses to create a duplicate `InitialFoundation` migration and always restores and builds the backend first.

## Run the API

```powershell
dotnet run --project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj
```

Health endpoint:

```text
GET /health
```

## Architecture

- `KaifacSalon.Domain`: business entities and rules
- `KaifacSalon.Application`: use-case contracts
- `KaifacSalon.Infrastructure`: MySQL, EF mappings, migrations, and external integrations
- `KaifacSalon.Api`: HTTP, authentication, and request context

The database is multi-country and multi-branch from the foundation. Country defaults, salon settings, and branch overrides are separate. Module entitlement, module enablement, and user permission are also separate checks.

Branch access must always be validated on the backend before reading or writing branch-owned data. Secrets must never be stored in business tables or committed files.
