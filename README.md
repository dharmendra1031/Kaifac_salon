# Salon Management Software

Generic salon-management platform for a single salon deployment with branch-ready, India/Kuwait-aware configuration. The visible salon name and logo are loaded from the configured salon record in the database.

## Applications

- `backend/` — ASP.NET Core 8 API and Entity Framework Core migrations
- `admin/` — React administration portal
- `pos/` — React point-of-sale application
- `apps/salon_customer/` — Flutter customer application
- `apps/salon_owner/` — Flutter owner application

The existing technical folder and project names are preserved for build and migration compatibility. They are not used as the customer-facing salon brand.

## Requirements

- .NET SDK 8 or newer
- Node.js 20.19+ or 22.12+
- npm
- Microsoft SQL Server
- Flutter SDK only when working on mobile applications

## Fresh Installation

The complete installation, handover, database, backup, production and troubleshooting instructions are in:

```text
INSTALLATION.md
```

For a concise developer handoff using a fresh SQL Server database, use:

```text
DEVELOPER_HANDOFF.md
```

Recommended fresh setup from the repository root:

```powershell
.\scripts\setup-project.ps1
.\scripts\start-development.ps1
```

The guided installer asks for the SQL Server connection string, creates local environment files, generates secure keys, installs packages, applies migrations, seeds catalogs and verifies the Backend, Admin and POS applications.

After startup, open:

```text
Admin:   http://localhost:5173
POS:     http://localhost:5174
Backend: https://localhost:7001
```

On a new database, use the Admin setup wizard to enter the real salon name/code, create the main branch and create the first owner account. After setup, Admin, POS and mobile apps use the salon name and logo stored in the database. Before setup, the neutral fallback brand is `Salon`.

## Validate an Installation

```powershell
.\scripts\validate-installation.ps1
```

After the servers are running:

```powershell
.\scripts\validate-installation.ps1 `
  -CheckRunningServices `
  -AllowUntrustedCertificate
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
- Keep trusted totals, tax, stock, loyalty, packages, payments and commission rules on the Backend.
- Reuse the existing API clients, authentication providers, route guards and design systems.
- Keep generated build outputs, local environment files, logs, screenshots and Playwright artifacts out of Git.
- Never edit or delete committed migrations after they have been applied to a shared database.
- Never commit SQL passwords, JWT keys, setup keys or real customer data.
- Do not hardcode a customer salon name/code in UI or API requests; load public branding from `/api/public/branding`.
