# Kaifac Salon Management Software

Enterprise salon-management platform for a single salon deployment with branch-ready, India/Kuwait-aware configuration.

## Applications

- `backend/` — ASP.NET Core 8 API and Entity Framework Core migrations
- `admin/` — React administration portal
- `pos/` — React point-of-sale application
- `apps/kaifac_salon_customer/` — Flutter customer application
- `apps/kaifac_salon_owner/` — Flutter owner application

## Requirements

- .NET SDK 8 or newer
- Node.js 20.19+ or 22.12+
- npm
- Microsoft SQL Server
- Flutter SDK when working on mobile applications

## Local Environment

From the repository root:

```powershell
Copy-Item .env.example .env
Copy-Item admin/.env.example admin/.env
Copy-Item pos/.env.example pos/.env
```

Update the root `.env` with the SQL Server connection, JWT key and one-time setup key. Do not commit real secrets.

## Start Development Servers

```powershell
.\scripts\start-development.ps1
```

This opens separate terminals for:

```text
Backend: https://localhost:7001
Admin:   http://localhost:5173
POS:     http://localhost:5174
```

The root CORS settings must include the Admin and POS origins. The provided `.env.example` already contains the standard local ports.

## Database Setup

Restore the local EF tool and apply all committed migrations:

```powershell
dotnet tool restore
dotnet ef database update `
  --project backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj `
  --startup-project backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj
```

Seed shared foundation catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

The real salon, branch and owner account are created through the one-time setup flow, not by fake seed data.

## Verification

Run the normal development gate:

```powershell
.\scripts\verify-development.ps1
```

It verifies:

- Backend Release build and application tests
- Admin lint, CSS audit and production build
- POS lint and production build

Run browser tests after installing Playwright Chromium in both frontend folders:

```powershell
cd admin
npx playwright install chromium
cd ../pos
npx playwright install chromium
cd ..
.\scripts\verify-development.ps1 -IncludeBrowserTests
```

Include Flutter analysis, available tests and web debug builds:

```powershell
.\scripts\verify-development.ps1 -IncludeFlutter
```

Run every optional gate together:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter
```

## Development Rules

- Audit existing entities, migrations, routes, permissions and UI modules before adding a new feature.
- Keep trusted totals, tax, stock, loyalty, packages, payments and commission rules on the backend.
- Reuse the existing API clients, authentication providers, route guards and design systems.
- Keep generated build outputs, local environment files, logs, screenshots and Playwright artifacts out of Git.
- Never edit or delete committed migrations after they have been applied to a shared database.
