# Salon Installation and Handover Guide

This guide explains how to install, configure, verify, run, transfer, back up and deploy the salon-management project.

`Salon` is the neutral fallback product name. During the one-time Admin setup, the installer enters the real salon name, salon code and salon details. After setup, Admin, POS and mobile applications load the active salon name and logo from the database through `/api/public/branding`.

Technical folder names, C# namespaces, project filenames and migration identities containing `Salon` or `salon` are intentionally preserved for build and migration compatibility. They are not customer-facing branding and must not be renamed casually.

---

## 1. Applications

| Folder | Application | Default local URL |
|---|---|---|
| `backend/` | ASP.NET Core API | `https://localhost:7001` |
| `admin/` | React Admin portal | `http://localhost:5173` |
| `pos/` | React Point of Sale | `http://localhost:5174` |
| `apps/salon_customer/` | Flutter customer app | Mobile/Web development |
| `apps/salon_owner/` | Flutter owner app | Mobile/Web development |

The Flutter SDK is not required when only Backend, Admin and POS are needed.

---

## 2. Required Software

Install:

- Git
- PowerShell 7 recommended; Windows PowerShell also works
- .NET SDK 8 or newer
- Node.js `20.19+` or `22.12+`
- npm
- Microsoft SQL Server LocalDB (zero-configuration default), SQL Express or SQL Server Database Engine
- SQL Server Management Studio, Azure Data Studio or another SQL client
- Flutter SDK only for mobile application work

Check versions:

```powershell
git --version
pwsh --version
dotnet --version
node --version
npm --version
```

SQL Server Management Studio is only a management tool. A SQL Server Database Engine instance must also be installed and running.

Common SQL Server instance names:

```text
localhost
.\SQLEXPRESS
(localdb)\MSSQLLocalDB
SERVER-NAME\INSTANCE-NAME
```

---

## 3. Clone the Repository

```powershell
git clone <repository-url>
cd salon
git checkout development
git pull origin development
```

For customer delivery, use an approved release branch or release tag instead of an active development branch.

---

## 4. Recommended Guided Installation

From the repository root:

```powershell
.\scripts\setup-project.ps1
```

The installer uses the tracked LocalDB development default (or an existing/explicit connection string) and then:

- checks .NET, Node.js and npm
- creates `.env` from `.env.example` when missing
- creates `admin/.env` and `pos/.env` when missing
- stores the SQL Server connection string locally
- generates a secure JWT key when needed
- generates a different one-time setup key when needed
- configures local CORS origins
- configures Admin and POS API URLs
- trusts the development HTTPS certificate when possible
- restores local .NET tools
- installs Admin and POS dependencies
- applies committed Entity Framework migrations
- creates the database when the SQL login has permission
- seeds and verifies shared foundation catalogs
- runs the Backend Release build (the repository currently has no Backend test project)
- runs Admin lint, CSS audit and production build
- runs POS lint and production build
- prints the one-time salon setup key

The script is repeat-safe. Existing valid secrets are preserved, migrations are not duplicated and foundation seeding is idempotent.

### What happens when the database already exists?

The configured database is inspected before any schema operation:

| Detected state | Setup behavior |
|---|---|
| Database missing | EF creates it from committed migrations. |
| Database exists but is empty | EF creates the application schema in that database. |
| Compatible `BIGINT` application database | EF reads `__EFMigrationsHistory` and applies only pending forward migrations. Existing application data is retained. |
| Legacy `uniqueidentifier` database | Setup stops without changing it. Local recreation is allowed only with both explicit recreation switches after backup. |
| Unsupported schema | Setup stops without changing it; prepare a reviewed migration plan. |

Running `setup-project.ps1` again does not create a second compatible database, rerun applied migrations, regenerate valid secrets or recreate the salon. The database named in the supplied/current connection string remains the target.

### Pass the connection string directly

```powershell
.\scripts\setup-project.ps1 `
  -ConnectionString "Server=localhost;Database=Salon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
```

On a shared computer, avoid placing a SQL password in terminal history. Use `-PromptForConnectionString` and paste it into the prompt.

### Install and start immediately

```powershell
.\scripts\setup-project.ps1 -StartServers
```

### Optional switches

```powershell
# Use only when node_modules already exists.
.\scripts\setup-project.ps1 -SkipDependencyInstall

# Temporary quick setup; do not use for final handover.
.\scripts\setup-project.ps1 -SkipVerification

# Skip development HTTPS trust.
.\scripts\setup-project.ps1 -SkipHttpsTrust

# Prompt for a custom SQL Server connection without storing it in shell history.
.\scripts\setup-project.ps1 -PromptForConnectionString
```

---

## 5. SQL Server Connection Strings

### Windows Authentication

```text
Server=localhost;Database=Salon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### SQL Server Express

```text
Server=.\SQLEXPRESS;Database=Salon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### LocalDB

```text
Server=(localdb)\MSSQLLocalDB;Database=Salon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### SQL Authentication

```text
Server=localhost;Database=Salon;User Id=salon_app;Password=<strong-password>;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### Remote SQL Server

```text
Server=192.168.1.25,1433;Database=Salon;User Id=salon_app;Password=<strong-password>;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=True;
```

`Data Source=` and `Initial Catalog=` are also accepted:

```text
Data Source=localhost;Initial Catalog=Salon;Integrated Security=True;TrustServerCertificate=True;
```

For production, use encrypted SQL connections and a trusted server certificate.

### Required SQL permissions

The deployment login must be able to:

- connect to the SQL Server instance
- create the database, or access a pre-created database
- create and alter tables, indexes and constraints through migrations
- read and write application data

A stricter production deployment may use one privileged migration login and a separate restricted runtime login.

---

## 6. Environment Files

Local secret files:

```text
.env
admin/.env
pos/.env
```

These files are generated automatically and remain gitignored. The corresponding `.env.example` files are committed, so a developer does not need to create environment files manually. Real database passwords and generated JWT/setup keys are never committed.

Committed templates:

```text
.env.example
admin/.env.example
pos/.env.example
```

Important root `.env` values:

```env
ConnectionStrings__DefaultConnection=<complete SQL Server connection string>
Jwt__Issuer=Salon.Api
Jwt__Audience=Salon.Clients
Jwt__Key=<random secret at least 32 characters>
Jwt__AccessTokenMinutes=60
InitialSetup__Key=<different random secret at least 32 characters>
Cors__AllowedOrigins__0=http://localhost:5173
Cors__AllowedOrigins__2=http://localhost:5174
ASPNETCORE_ENVIRONMENT=Development
```

Admin and POS:

```env
VITE_API_BASE_URL=https://localhost:7001
```

Rules:

- Never commit `.env` files.
- JWT and setup keys must be different.
- Both keys must be at least 32 characters.
- Replace all placeholder secrets.
- Do not send production secrets through source control, normal email or chat.
- Operating-system environment variables override `.env` values.
- Restart the Backend after changing Backend environment values.
- Restart the frontend development server after changing `VITE_API_BASE_URL`.

---

## 7. Manual Installation Fallback

Use this only when the guided installer cannot be used.

```powershell
Copy-Item .env.example .env
Copy-Item admin/.env.example admin/.env
Copy-Item pos/.env.example pos/.env
```

Edit `.env` and configure:

- database connection string
- `Jwt__Key`
- `InitialSetup__Key`
- CORS origins

Trust the development certificate:

```powershell
dotnet dev-certs https --trust
```

Restore tools and packages:

```powershell
dotnet tool restore

cd admin
npm ci
cd ../pos
npm ci
cd ..
```

Apply migrations and seed catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

Verify code:

```powershell
.\scripts\verify-development.ps1
```

---

## 8. Start the Project

```powershell
.\scripts\start-development.ps1
```

Default URLs:

```text
Backend: https://localhost:7001
Admin:   http://localhost:5173
POS:     http://localhost:5174
```

To stop local development, press `Ctrl+C` in each Backend, Admin and POS terminal or close those terminal windows.

---

## 9. One-Time Salon Setup

Open:

```text
http://localhost:5173
```

On a fresh database, the Admin portal opens the setup wizard. The guided installer prints the setup key; it is also stored locally as:

```text
.env -> InitialSetup__Key
```

Enter the real customer information:

- country
- salon code
- salon name
- business contact details
- main branch code and name
- branch address and contact details
- owner name
- owner email or phone
- strong owner password
- enabled languages
- one-time setup key

Do not use `SALON` as the customer salon code unless that is genuinely the customer’s chosen code. The setup form intentionally starts with blank salon name/code fields.

The setup transaction creates:

- the real salon record
- the main branch
- country-based settings
- enabled languages
- module entitlements
- supported payment methods
- OWNER role and permissions
- first owner account
- branch access
- document sequences
- setup audit record

A second salon cannot be created after setup is completed.

### Database-driven branding

Before setup, the neutral fallback is:

```text
Salon
```

After setup, these clients call `/api/public/branding` and display the active salon name/logo stored in the database:

- Admin browser title, login and navigation brand
- POS browser title, login and navigation brand
- Owner mobile app title and branding
- Customer mobile app title and branding
- printable barcode-label title

The public branding endpoint no longer assumes a hardcoded salon code.

---

## 10. Validate the Installation

```powershell
.\scripts\validate-installation.ps1
```

This checks:

- required environment files
- .NET, Node.js and npm
- database connection-string structure
- required JWT/setup/CORS settings
- non-placeholder secrets
- Admin/POS API URLs
- migrations and foundation seed
- Backend Release build
- Admin checks and build
- POS checks and build

After starting the servers:

```powershell
.\scripts\validate-installation.ps1 `
  -CheckRunningServices `
  -AllowUntrustedCertificate
```

Live checks include:

- `/health`
- `/api/setup/status`
- `/api/public/branding`

When setup is complete, the validator prints the active salon name and code returned by the database.

Optional temporary switches:

```powershell
.\scripts\validate-installation.ps1 -SkipDatabaseCheck
.\scripts\validate-installation.ps1 -SkipBuildChecks
```

Do not skip database or build checks during final handover.

---

## 11. Browser and Flutter Verification

Admin and POS do not currently contain a committed automated Playwright suite. The compatibility switch below is accepted, but prints a warning and does not claim browser coverage:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests
```

Until browser tests are committed, start the stack and manually verify at minimum:

- Admin login, branch selection and navigation;
- create/edit/save validation plus success/error popup behavior;
- appointment creation and update;
- POS login, cart, held bill, payment and receipt flows;
- another branch cannot read or mutate scoped records; and
- desktop and narrow/mobile layouts do not overflow.

Flutter analysis, tests and web builds:

```powershell
.\scripts\verify-development.ps1 -IncludeFlutter
```

Browser-suite warning plus Flutter checks:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter
```

---

## 12. Daily Development

```powershell
git checkout development
git pull origin development
.\scripts\start-development.ps1
```

Before pushing:

```powershell
.\scripts\verify-development.ps1
git status
git diff
```

The verification script uses locked `npm ci` installation on a clean checkout. If `node_modules` already exists, it uses a non-destructive dependency check so Windows does not try to unlink a native Vite/Rolldown module held by a running frontend process.

`npm run format:check` is available in each frontend for formatting cleanup, but is not part of the required production gate while existing formatting debt is resolved. Lint, CSS audit and production build remain required.

Do not commit:

- `.env` files
- SQL passwords
- JWT/setup keys
- real customer data
- `node_modules`
- `bin`, `obj`, `dist` or Flutter build output
- logs, screenshots or Playwright reports

Do not hardcode a customer salon name/code in UI or API requests. Use the salon record and `/api/public/branding`.

---

## 13. Migration Rules

Committed migrations are database history.

- Never delete or rename a migration applied to a shared database.
- Never edit an applied migration.
- Create a new migration for an intentional model change.
- Review the migration, designer and model snapshot.
- Back up production before applying migrations.

Apply committed migrations and synchronize foundation catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

Use that command for an existing compatible database after pulling new code. It builds the Backend, runs EF Core's forward migration update, synchronizes foundation catalogs and verifies catalog integrity. EF uses `__EFMigrationsHistory`, so migrations already recorded there are skipped. Salon, branch, employee, customer, appointment, inventory, invoice and POS business rows are not recreated by this workflow.

Create a reviewed development migration:

```powershell
.\scripts\create-initial-migration.ps1 -MigrationName "DescriptiveMigrationName"
```

The script filename is historical. Technical EF project and namespace names are intentionally preserved.

After generating a migration:

1. inspect its `Up` and `Down` methods;
2. inspect the designer and `SalonDbContextModelSnapshot.cs`;
3. check nullability/defaults, indexes, constraints, foreign keys and data backfills;
4. build and run `dotnet ef migrations has-pending-model-changes`;
5. back up any shared or production database;
6. apply using a migration-authorized identity; and
7. run installation validation and feature smoke checks.

Do not use `setup-project.ps1` recreation switches for an ordinary existing database. They exist only for a confirmed local legacy GUID database and require both:

```powershell
.\scripts\setup-project.ps1 `
  -RecreateLegacyGuidDatabase `
  -ConfirmDatabaseRecreation
```

This destructive path is rejected for remote SQL Server targets and system databases.

---

## 14. Development Database Reset

Never use this on production or a database containing real data.

1. Stop the Backend.
2. Confirm the configured server and database.
3. Take a backup when anything must be retained.
4. Delete only the confirmed development database.
5. Run:

```powershell
.\scripts\seed-foundation-data.ps1
```

6. Start the project.
7. Complete the one-time salon setup again.

---

## 15. Transfer to Another Computer

Old computer:

1. Push approved source changes.
2. Back up the SQL database when business data must move.
3. Back up uploaded media/external storage.
4. Record domains, ports and environment settings.
5. Transfer secrets through a secure channel.

New computer:

1. Install required software.
2. Clone the approved release.
3. Restore the SQL backup when existing data is required.
4. Run `setup-project.ps1` with the new connection string.
5. Configure frontend API URLs and Backend CORS.
6. Run `validate-installation.ps1`.
7. Start the project.
8. Confirm branding, owner login, branch access, POS and reports.

When restoring an existing configured database, do not run the salon setup wizard again.

---

## 16. Backup and Restore

### Full backup

Example using the default generic database name:

```sql
BACKUP DATABASE [Salon]
TO DISK = N'D:\SqlBackups\Salon_full.bak'
WITH INIT, COMPRESSION, CHECKSUM, STATS = 10;
```

Verify:

```sql
RESTORE VERIFYONLY
FROM DISK = N'D:\SqlBackups\Salon_full.bak'
WITH CHECKSUM;
```

Restore:

```sql
RESTORE DATABASE [Salon]
FROM DISK = N'D:\SqlBackups\Salon_full.bak'
WITH RECOVERY, STATS = 10;
```

`WITH MOVE` may be required when destination data-file paths differ.

After restore:

```powershell
.\scripts\seed-foundation-data.ps1
.\scripts\validate-installation.ps1
```

Confirm the active salon name/logo returned by `/api/public/branding` and confirm owner login.

Store backups securely because they may contain personal, financial and operational data.

---

## 17. Ports and CORS

Default ports:

```text
Backend HTTPS: 7001
Backend HTTP:  5001
Admin:         5173
POS:           5174
```

CORS origins contain only scheme, hostname and port:

```env
Cors__AllowedOrigins__0=http://localhost:5173
Cors__AllowedOrigins__2=http://localhost:5174
```

Do not include a path such as `/login`.

Common CORS causes:

- frontend origin missing from Backend configuration
- wrong HTTP/HTTPS scheme
- different port
- Backend not restarted after environment changes

---

## 18. Production Deployment Checklist

Before production:

- use an approved release/tag
- use `ASPNETCORE_ENVIRONMENT=Production`
- use strong external secrets
- use production SQL Server credentials
- use encrypted SQL connections
- configure exact HTTPS CORS origins
- build Admin and POS with the production API URL
- configure a trusted HTTPS certificate
- configure IIS/reverse proxy/service management
- map the public `/uploads/` path to the Backend `wwwroot/uploads/` directory;
  the Admin/POS SPA fallback must not serve `index.html` for image URLs. On an
  IIS VPS, run `scripts/configure-iis-uploads.ps1` in an elevated PowerShell
  session with the public IIS site name and Backend web-root path. A known
  `/uploads/...png` URL must return `image/png`, not `text/html`.
- configure persistent media storage
- take a verified database backup
- apply migrations through a controlled deployment step
- run health and branding checks
- configure log retention and monitoring
- configure scheduled backups and restore testing

Example frontend production value:

```env
VITE_API_BASE_URL=https://api.example.com
```

Example Backend production values:

```env
ConnectionStrings__DefaultConnection=<production SQL connection>
Jwt__Issuer=Salon.Api
Jwt__Audience=Salon.Clients
Jwt__Key=<production secret>
InitialSetup__Key=<different production secret>
Cors__AllowedOrigins__0=https://admin.example.com
Cors__AllowedOrigins__1=https://pos.example.com
ASPNETCORE_ENVIRONMENT=Production
```

---

## 19. Common Problems

### PowerShell blocks scripts

```powershell
Set-ExecutionPolicy -Scope Process Bypass
```

Then rerun the script in the same terminal.

### SQL Server cannot connect

Check:

- SQL Server service is running
- instance name is correct
- authentication mode matches the connection string
- login/password is correct
- TCP/IP/firewall is configured for remote SQL
- database/login permissions are sufficient

### Development HTTPS warning

```powershell
dotnet dev-certs https --clean
dotnet dev-certs https --trust
```

Restart the browser and Backend.

### Port already in use

```powershell
Get-NetTCPConnection -LocalPort 7001,5173,5174 -ErrorAction SilentlyContinue
```

Stop the old process or configure different ports and matching CORS/API URLs.

### Admin/POS cannot reach API

Check:

```text
admin/.env -> VITE_API_BASE_URL
pos/.env   -> VITE_API_BASE_URL
```

Restart frontend processes after changing these files.

### `Invalid object name` after pulling code

The running code expects a migration that the configured database has not applied. Stop the old Backend, then run:

```powershell
.\scripts\seed-foundation-data.ps1
.\scripts\start-development.ps1
```

Do not manually create the missing table and do not edit the committed migration.

### Branding still shows Salon

This means public branding has not loaded. Check:

1. one-time salon setup is completed
2. Backend is running
3. database contains one active non-deleted salon
4. `/api/public/branding` returns the real salon name
5. frontend API URL is correct
6. CORS allows the frontend origin

Test:

```powershell
Invoke-RestMethod https://localhost:7001/api/public/branding -SkipCertificateCheck
```

### Setup key rejected

Confirm the entered value exactly matches:

```text
.env -> InitialSetup__Key
```

Restart the Backend after changing the key.

### Setup already completed

Expected for an existing database. Use the owner login instead of attempting to create another salon.

---

## 20. Final Handover Checklist

Before delivery confirm:

- approved source revision/tag recorded
- installation guide included
- no real secrets committed
- database connection verified
- migrations and seed passed
- Backend Release build passed
- Admin checks/build passed
- POS checks/build passed
- optional browser/Flutter checks completed when included in scope
- real salon name/code saved in database
- real salon branding visible in Admin/POS/mobile apps
- owner login verified
- branch access verified
- backup created and verified
- production domains, CORS and HTTPS configured
- recipient knows how to start, stop, validate and back up the system

Recommended final commands:

```powershell
.\scripts\validate-installation.ps1
.\scripts\start-development.ps1
.\scripts\validate-installation.ps1 -CheckRunningServices -AllowUntrustedCertificate
```
