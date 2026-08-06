# Kaifac Salon Backend

ASP.NET Core 8 Web API using Entity Framework Core 8 and Microsoft SQL Server.

## Requirements

- .NET SDK 8 or newer
- Microsoft SQL Server Database Engine
- SQL Server Management Studio or another SQL client for database inspection

SSMS is a management tool; a SQL Server instance must also be installed and running.

## Environment

From the repository root:

```powershell
Copy-Item .env.example .env
```

Set the correct SQL Server instance and replace both secret placeholders:

```env
SQLSERVER_SERVER=(localdb)\MSSQLLocalDB
SQLSERVER_DATABASE=KaifacSalon
Jwt__Key=<random-secret-at-least-32-characters>
InitialSetup__Key=<different-random-secret-at-least-32-characters>
```

Do not commit `.env`. Operating-system environment variables override values loaded from the file.

## Restore, Build and Test

```powershell
dotnet tool restore
dotnet restore backend/tests/KaifacSalon.Application.Tests/KaifacSalon.Application.Tests.csproj
dotnet build backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj --configuration Release --no-restore
dotnet test backend/tests/KaifacSalon.Application.Tests/KaifacSalon.Application.Tests.csproj --configuration Release --no-restore
```

The repository-level verification command also runs the frontend checks:

```powershell
.\scripts\verify-development.ps1
```

## Apply Committed Migrations

Apply the existing migration chain to the configured database:

```powershell
dotnet ef database update `
  --project backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj `
  --startup-project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj
```

The database is created automatically when the configured login has permission. Never delete, rename or edit a committed migration after it has been applied to a shared database.

Create a new migration only for an intentional reviewed model change:

```powershell
.\scripts\create-initial-migration.ps1 -MigrationName "DescriptiveMigrationName"
```

Review the generated migration, designer and model snapshot before applying or committing it.

## Seed Shared Catalogs

```powershell
.\scripts\seed-foundation-data.ps1
```

The seed is idempotent. It synchronizes shared country, language, module, payment-method, permission and setting catalogs. It does not create a fake salon, branch, owner or business transaction.

## Run the API

```powershell
dotnet run --project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj --launch-profile https
```

Health check:

```text
GET https://localhost:7001/health
```

A successful database connection reports `sqlserver-connected`.

## One-Time Salon Setup

The deployment allows one real salon. General public salon registration is not exposed, and a second setup request is rejected.

Use the checked-in request files for focused local testing:

```text
backend/http/initial-setup.http
backend/http/authentication.http
```

Setup flow:

```text
GET /api/setup/status
POST /api/setup/initialize with X-Setup-Key
POST /api/auth/login
GET /api/auth/me with Bearer token
```

The setup transaction creates the salon, main branch, settings, enabled languages, payment methods, owner role, owner account, access assignments, document sequences and audit record together.

## Project Structure

```text
backend/
├── src/
│   ├── KaifacSalon.Domain/          business entities and rules
│   ├── KaifacSalon.Application/     contracts, validation and abstractions
│   ├── KaifacSalon.Infrastructure/  EF Core, SQL Server and implementations
│   └── KaifacSalon.Api/             HTTP endpoints, JWT and composition root
├── tests/                           application test projects
└── http/                            focused local API requests
```

Dependency direction:

```text
Domain <- Application <- Infrastructure
              ^                ^
              +------ API -----+
```

All salon and branch access must be enforced on the backend. Secrets must never be stored in business tables or committed files.
