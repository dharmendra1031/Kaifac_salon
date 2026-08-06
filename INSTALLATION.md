# Kaifac Salon Installation and Handover Guide

This guide explains how to install, configure, verify, run, transfer and maintain the Kaifac Salon project.

The recommended local installation requires only:

1. Install the required software.
2. Clone the repository.
3. Run the guided setup script.
4. Start the project.
5. Complete the one-time salon setup in the Admin browser.

---

## 1. Applications in This Repository

| Folder | Application | Local URL |
|---|---|---|
| `backend/` | ASP.NET Core API | `https://localhost:7001` |
| `admin/` | React Admin portal | `http://localhost:5173` |
| `pos/` | React Point of Sale | `http://localhost:5174` |
| `apps/kaifac_salon_customer/` | Flutter customer app | Mobile/Web development |
| `apps/kaifac_salon_owner/` | Flutter owner app | Mobile/Web development |

The Flutter SDK is not required when the person only needs the Backend, Admin and POS applications.

---

## 2. Required Software

Install these tools before running the project:

- Git
- PowerShell 7 recommended; Windows PowerShell also works
- .NET SDK 8 or newer
- Node.js `20.19+` or `22.12+`
- npm
- Microsoft SQL Server
- SQL Server Management Studio, Azure Data Studio or another SQL client
- Flutter SDK only for mobile application work

Check the installed tools:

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
cd Kaifac_salon
git checkout development
git pull origin development
```

For a customer handover, use the approved release branch or release tag instead of an active development branch.

---

## 4. Recommended One-Command Installation

Run this command from the repository root:

```powershell
.\scripts\setup-project.ps1
```

The script asks for the SQL Server connection string. Paste the connection string and press Enter.

The installer will:

- check .NET, Node.js and npm
- create the root `.env` file when missing
- create `admin/.env` and `pos/.env` when missing
- store the configured SQL Server connection string
- generate a secure random JWT key
- generate a different secure one-time setup key
- configure local Admin and POS CORS origins
- configure the frontend API URLs
- trust the ASP.NET Core development HTTPS certificate when possible
- restore the local .NET tools
- install Admin and POS packages
- apply all committed Entity Framework migrations
- create the database when the SQL login has permission
- seed and verify the shared foundation catalogs
- run Backend tests
- run Admin lint, CSS audit and production build
- run POS lint and production build
- display the one-time salon setup key

The setup script is repeat-safe. Existing valid JWT and setup keys are preserved, migrations are not duplicated, and the foundation seed is idempotent.

### Pass the connection string directly

```powershell
.\scripts\setup-project.ps1 `
  -ConnectionString "Server=localhost;Database=KaifacSalon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;"
```

Do not pass a SQL password directly on a shared computer because the command may remain in terminal history. Run the script without `-ConnectionString` and paste it into the interactive prompt instead.

### Install and immediately start the project

```powershell
.\scripts\setup-project.ps1 -StartServers
```

### Useful setup switches

```powershell
# Skip package installation only when packages already exist.
.\scripts\setup-project.ps1 -SkipDependencyInstall

# Skip tests/build checks for a temporary quick setup.
.\scripts\setup-project.ps1 -SkipVerification

# Skip the HTTPS trust command.
.\scripts\setup-project.ps1 -SkipHttpsTrust
```

A customer handover should not use `-SkipVerification` for the final installation.

---

## 5. SQL Server Connection String Examples

### Local SQL Server with Windows Authentication

```text
Server=localhost;Database=KaifacSalon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### SQL Server Express with Windows Authentication

```text
Server=.\SQLEXPRESS;Database=KaifacSalon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### LocalDB with Windows Authentication

```text
Server=(localdb)\MSSQLLocalDB;Database=KaifacSalon;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### SQL Authentication

```text
Server=localhost;Database=KaifacSalon;User Id=kaifac_app;Password=<strong-password>;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

### Remote SQL Server

```text
Server=192.168.1.25,1433;Database=KaifacSalon;User Id=kaifac_app;Password=<strong-password>;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

For production, use `Encrypt=True` and a trusted server certificate. `TrustServerCertificate=True` is suitable for controlled local development but should be reviewed before production deployment.

### SQL login permissions

The installation login needs permission to:

- connect to the SQL Server instance
- create the database when it does not exist, or access a pre-created database
- create and alter tables, keys and indexes through migrations
- read and write application data

For production, use a restricted deployment login for migrations and a separate restricted runtime login when the deployment policy requires it.

---

## 6. Environment Files

Real environment files contain secrets and are ignored by Git.

```text
.env
admin/.env
pos/.env
```

Templates committed to Git:

```text
.env.example
admin/.env.example
pos/.env.example
```

### Important root `.env` values

```env
ConnectionStrings__DefaultConnection=<complete SQL Server connection string>
Jwt__Issuer=KaifacSalon.Api
Jwt__Audience=KaifacSalon.Clients
Jwt__Key=<random secret at least 32 characters>
Jwt__AccessTokenMinutes=60
InitialSetup__Key=<different random secret at least 32 characters>
Cors__AllowedOrigins__0=http://localhost:5173
Cors__AllowedOrigins__2=http://localhost:5174
ASPNETCORE_ENVIRONMENT=Development
```

Rules:

- Never commit `.env` files.
- JWT and setup keys must be different.
- Both keys must be at least 32 characters.
- Do not keep example or placeholder secrets.
- Do not send production secrets through chat, email or source control.
- Operating-system environment variables override values loaded from `.env`.

### Admin and POS environment values

```env
VITE_API_BASE_URL=https://localhost:7001
```

Change this URL when the Backend is deployed to another hostname.

---

## 7. Manual Installation Fallback

Use these steps only when the guided installer cannot be used.

### Create environment files

```powershell
Copy-Item .env.example .env
Copy-Item admin/.env.example admin/.env
Copy-Item pos/.env.example pos/.env
```

Edit `.env` and replace:

- SQL Server connection string
- `Jwt__Key`
- `InitialSetup__Key`
- CORS origins when the frontend ports/domains are different

Generate a development HTTPS certificate:

```powershell
dotnet dev-certs https --trust
```

Restore .NET tools:

```powershell
dotnet tool restore
```

Install frontend packages:

```powershell
cd admin
npm ci
cd ../pos
npm ci
cd ..
```

Apply migrations and seed the database:

```powershell
.\scripts\seed-foundation-data.ps1
```

This command applies all pending committed migrations, seeds shared catalogs and verifies seed integrity.

Verify the code:

```powershell
.\scripts\verify-development.ps1
```

---

## 8. Start the Project

From the repository root:

```powershell
.\scripts\start-development.ps1
```

The script opens separate terminal windows:

```text
Backend: https://localhost:7001
Admin:   http://localhost:5173
POS:     http://localhost:5174
```

Open the Admin portal:

```text
http://localhost:5173
```

To stop the local project, press `Ctrl+C` in each Backend, Admin and POS terminal, or close those terminal windows.

---

## 9. One-Time Salon and Owner Setup

On a fresh database, the Admin portal opens the secure setup wizard.

The installer prints the one-time setup key. The same value is stored locally in:

```text
.env -> InitialSetup__Key
```

Enter these details in the wizard:

- country
- salon code and name
- salon contact details
- main branch code and name
- branch address and contact details
- owner name
- owner email
- owner phone
- strong owner password
- enabled languages
- one-time setup key

The setup transaction creates:

- the real salon
- the main branch
- country-based settings
- enabled languages
- module entitlements
- supported payment methods
- OWNER role and permissions
- first owner account
- owner branch access
- document sequences
- setup audit record

The operation is transactional. Validation or database failure rolls back the full setup.

A second salon cannot be created after setup is complete.

After successful setup:

1. Sign in with the owner email/phone and password.
2. Confirm the Admin dashboard opens.
3. Open the POS application.
4. Confirm the owner can access the configured branch.
5. Store the setup key securely and do not share it unnecessarily.

---

## 10. Validate the Installation

Run the complete configuration, database and build validation:

```powershell
.\scripts\validate-installation.ps1
```

The validator checks:

- required environment files
- .NET, Node.js and npm availability
- SQL connection string structure
- required Backend settings
- non-placeholder JWT and setup keys
- different JWT and setup keys
- Admin/POS API URLs
- database migrations
- foundation seed and integrity
- Backend application tests
- Admin lint, CSS audit and production build
- POS lint and production build

After starting the servers, also validate live Backend endpoints:

```powershell
.\scripts\validate-installation.ps1 `
  -CheckRunningServices `
  -AllowUntrustedCertificate
```

Useful validation switches:

```powershell
.\scripts\validate-installation.ps1 -SkipDatabaseCheck
.\scripts\validate-installation.ps1 -SkipBuildChecks
```

Do not skip database or build checks during a final handover.

---

## 11. Optional Browser and Flutter Verification

Install Playwright Chromium:

```powershell
cd admin
npx playwright install chromium
cd ../pos
npx playwright install chromium
cd ..
```

Run browser tests:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests
```

Run Flutter analysis, tests and web debug builds:

```powershell
.\scripts\verify-development.ps1 -IncludeFlutter
```

Run all optional checks:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter
```

---

## 12. Daily Development Use

Update the branch:

```powershell
git checkout development
git pull origin development
```

Start the project:

```powershell
.\scripts\start-development.ps1
```

Before pushing code:

```powershell
.\scripts\verify-development.ps1
```

Check changes:

```powershell
git status
git diff
```

Do not commit:

- `.env` files
- SQL passwords
- JWT or setup keys
- `node_modules`
- `bin` or `obj`
- `dist` or Flutter build output
- logs
- screenshots
- Playwright reports

---

## 13. Database Migration Rules

Committed migrations are the database history.

Rules:

- Never delete a committed migration applied to a shared database.
- Never rename an applied migration.
- Never manually edit an applied migration.
- Create a new migration for an intentional reviewed model change.
- Take a database backup before production migration.
- Review the generated migration, designer and model snapshot.

Apply committed migrations and seed catalogs:

```powershell
.\scripts\seed-foundation-data.ps1
```

Create a new development migration only for a reviewed model change:

```powershell
.\scripts\create-initial-migration.ps1 -MigrationName "DescriptiveMigrationName"
```

The filename is historical; the `-MigrationName` argument must describe the new change.

---

## 14. Fresh Database Reset for Development Only

Do not use this process on production or any database containing real customer data.

1. Stop the Backend.
2. Confirm the configured database name.
3. Delete the development database in SQL Server Management Studio.
4. Run:

```powershell
.\scripts\seed-foundation-data.ps1
```

5. Start the project.
6. Complete the one-time salon setup again.

Never delete a database unless its identity and backup status are confirmed.

---

## 15. Transfer the Project to Another Computer

On the old computer:

1. Commit and push approved source-code changes.
2. Take a SQL Server database backup when existing business data must move.
3. Back up uploaded media or external storage used by the installation.
4. Record the application domains, ports and deployment settings.
5. Transfer secrets through an approved secure channel, not Git.

On the new computer:

1. Install all required software.
2. Clone the repository.
3. Restore the SQL database when existing data is required.
4. Run `setup-project.ps1` with the new connection string.
5. Configure Admin/POS API URLs and CORS domains.
6. Run `validate-installation.ps1`.
7. Start the project.
8. Confirm login, branch access, POS and reports.

When restoring an existing configured database, do not run the salon setup wizard again. The setup-status endpoint will redirect users to login.

---

## 16. SQL Server Backup and Restore

### Backup before handover or deployment

In SQL Server Management Studio:

1. Right-click the `KaifacSalon` database.
2. Select **Tasks > Back Up**.
3. Choose **Full** backup.
4. Select a protected `.bak` destination.
5. Complete the backup and verify the file exists.

Example T-SQL:

```sql
BACKUP DATABASE [KaifacSalon]
TO DISK = N'D:\SqlBackups\KaifacSalon_full.bak'
WITH INIT, COMPRESSION, CHECKSUM, STATS = 10;
```

Verify the backup:

```sql
RESTORE VERIFYONLY
FROM DISK = N'D:\SqlBackups\KaifacSalon_full.bak'
WITH CHECKSUM;
```

### Restore on another SQL Server

```sql
RESTORE DATABASE [KaifacSalon]
FROM DISK = N'D:\SqlBackups\KaifacSalon_full.bak'
WITH RECOVERY, STATS = 10;
```

File relocation may be required when the destination SQL Server uses different data directories. Use SSMS restore options or `WITH MOVE`.

After restore:

1. Update the connection string.
2. Run `seed-foundation-data.ps1` to apply newer pending migrations and synchronize catalogs.
3. Run `validate-installation.ps1`.
4. Confirm owner login and branch access.

Store backups securely. Salon backups may contain personal, financial and operational data.

---

## 17. Local Ports and CORS

Default ports:

```text
Backend HTTPS: 7001
Backend HTTP:  5001
Admin:         5173
POS:           5174
```

The Backend CORS list must contain the exact Admin and POS origins.

Example:

```env
Cors__AllowedOrigins__0=http://localhost:5173
Cors__AllowedOrigins__2=http://localhost:5174
```

Common CORS causes:

- frontend URL missing from Backend `.env`
- wrong HTTP/HTTPS scheme
- different port
- trailing path added to an origin
- Backend not restarted after changing `.env`

CORS origins contain only scheme, hostname and port. Do not include `/api` or another path.

---

## 18. Production Deployment Checklist

Local development scripts are not a production hosting solution.

Before production deployment, prepare:

- production SQL Server
- restricted SQL logins
- strong production JWT key
- different production setup key
- real API hostname
- real Admin hostname
- real POS hostname
- trusted TLS certificate
- reverse proxy or IIS configuration
- production CORS origins
- persistent media storage
- application logs
- database backup schedule
- monitoring and health checks
- firewall rules
- secret-management process

Production environment example:

```env
ConnectionStrings__DefaultConnection=Server=<server>;Database=KaifacSalon;User Id=<runtime-user>;Password=<secret>;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=True;
Jwt__Issuer=https://api.example.com
Jwt__Audience=KaifacSalon.Clients
Jwt__Key=<production-secret>
InitialSetup__Key=<different-production-secret>
Cors__AllowedOrigins__0=https://admin.example.com
Cors__AllowedOrigins__1=https://pos.example.com
ASPNETCORE_ENVIRONMENT=Production
```

Admin and POS production build environment:

```env
VITE_API_BASE_URL=https://api.example.com
```

Build frontends:

```powershell
cd admin
npm ci
npm run check
cd ../pos
npm ci
npm run check
cd ..
```

Build Backend:

```powershell
dotnet publish backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj `
  --configuration Release `
  --output .artifacts/backend
```

Apply production migrations through a controlled deployment process after taking a verified backup.

Do not expose the Backend directly without HTTPS, access controls, logging and a reverse proxy/hosting configuration appropriate for the environment.

---

## 19. Common Problems

### `dotnet` is not recognized

Install .NET SDK 8 or newer and reopen PowerShell.

### `node` or `npm` is not recognized

Install a supported Node.js version and reopen PowerShell.

### SQL Server connection failed

Check:

- SQL Server service is running
- instance name is correct
- SQL authentication mode is enabled when using a SQL login
- username and password are correct
- TCP/IP is enabled for remote SQL Server
- firewall allows the SQL Server port
- configured database/login permissions are sufficient
- connection string is complete

### Login failed for user

For Windows Authentication, run PowerShell under a Windows account that SQL Server accepts.

For SQL Authentication, verify the SQL login is enabled and mapped to the database.

### Certificate warning in the browser

Run:

```powershell
dotnet dev-certs https --clean
dotnet dev-certs https --trust
```

Restart the Backend and browser.

### Port already in use

Find the process:

```powershell
Get-NetTCPConnection -LocalPort 7001,5173,5174 -ErrorAction SilentlyContinue |
  Select-Object LocalPort, State, OwningProcess
```

Stop the old process or change the configured port and corresponding API/CORS values.

### Admin or POS cannot reach Backend

Check:

- Backend terminal is running
- `VITE_API_BASE_URL` is correct
- Backend CORS origins match the frontend URLs
- browser accepts the local HTTPS certificate
- Backend health URL opens

### Database migration failed

Do not delete migration files. Read the complete error, confirm the configured database, restore permissions or repair the environment, then rerun:

```powershell
.\scripts\seed-foundation-data.ps1
```

### Setup form says setup already completed

The database already contains a salon. Use the owner login page. Do not delete production data to reopen setup.

### Setup key is rejected

Confirm the entered value exactly matches:

```text
.env -> InitialSetup__Key
```

Restart the Backend after changing the key.

### Owner password is forgotten

Do not manually edit password hashes. Use an approved password-reset feature or a reviewed administrative recovery process.

### `npm ci` fails

Check the Node.js version, network/proxy settings and package-lock consistency. Do not delete the lockfile as a first response.

### Validation fails after setup

Run:

```powershell
.\scripts\validate-installation.ps1
```

Fix the first reported failure, then rerun the command.

---

## 20. Security Checklist

Before handing the project to another person:

- no `.env` file is committed
- no SQL password is committed
- no JWT key is committed
- no setup key is committed
- no real customer export is committed
- no database backup is placed in the repository
- production database has a verified backup
- production uses HTTPS
- production CORS contains only approved domains
- SQL login permissions follow least privilege
- owner uses a strong unique password
- setup key is shared through a secure channel
- logs and media storage have correct access permissions

Check tracked environment files:

```powershell
git ls-files | Select-String -Pattern '(^|/)\.env($|\.)'
```

Only environment templates such as `.env.example` should be tracked.

---

## 21. Final Handover Checklist

Run and record the result:

```powershell
.\scripts\validate-installation.ps1
```

After servers are running:

```powershell
.\scripts\validate-installation.ps1 `
  -CheckRunningServices `
  -AllowUntrustedCertificate
```

Confirm manually:

- Backend health endpoint works
- Admin opens
- POS opens
- setup wizard completes on a new database, or existing owner login works after restore
- owner can switch/access the expected branch
- services and products load
- customer creation works
- appointment workflow opens
- POS can create a test transaction in a non-production test environment
- reports open
- database backup has been tested
- installation owner has the source repository, database access and secure environment settings

Recommended commands for a fresh installation:

```powershell
git clone <repository-url>
cd Kaifac_salon
.\scripts\setup-project.ps1
.\scripts\start-development.ps1
```

Then open:

```text
http://localhost:5173
```
