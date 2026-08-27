# Developer Handoff: Fresh Database Setup

This guide is the shortest supported path for setting up this project on a new Windows development machine with a new SQL Server database.

For production deployment, backup/restore, Linux, IIS, mobile signing, and detailed troubleshooting, see [INSTALLATION.md](INSTALLATION.md).

## 1. What the developer needs

- Access to the private Git repository
- Git for Windows
- PowerShell 5.1 or PowerShell 7+
- .NET SDK 8 or newer
- Node.js 20.19+ or 22.12+ with npm
- Microsoft SQL Server Database Engine
- Flutter SDK only when working on the customer or owner mobile apps

Confirm the main tools:

```powershell
git --version
dotnet --version
node --version
npm --version
```

SQL Server Management Studio is optional. SQL Server Database Engine must be installed and running.

## 2. Clone the project

```powershell
git clone https://github.com/dharmendra1031/Kaifac_salon.git
cd Kaifac_salon
git checkout development
git pull origin development
```

Do not copy another developer's `.env` files into the repository and do not commit local credentials.

## 3. Choose a new database connection

Use a database name that does not already contain another salon installation.

LocalDB with Windows authentication:

```text
Server=(localdb)\MSSQLLocalDB;Database=KaifacSalon_Dev;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

SQL Express with Windows authentication:

```text
Server=.\SQLEXPRESS;Database=KaifacSalon_Dev;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

SQL authentication:

```text
Server=localhost;Database=KaifacSalon_Dev;User Id=<sql-user>;Password=<sql-password>;TrustServerCertificate=True;MultipleActiveResultSets=True;
```

The SQL identity must be able to connect and create/update the selected database. If it cannot create databases, create an empty database first and grant that identity the required access.

## 4. Run the guided installer

From the repository root:

```powershell
.\scripts\setup-project.ps1
```

When prompted, paste the complete connection string. Avoid passing a SQL password directly on the command line because it may remain in terminal history.

The installer will:

- create local `.env`, `admin/.env`, and `pos/.env` files
- generate separate secure JWT and one-time setup keys
- install Backend, Admin, and POS dependencies
- create the new database when the SQL identity has permission
- apply all committed Entity Framework migrations
- seed and verify foundation catalogs
- run Backend tests and Admin/POS production checks

Installation is successful only when the script ends with:

```text
Installation completed successfully.
```

Keep the printed one-time setup key available for the next step. It can also be read locally from:

```text
.env -> InitialSetup__Key
```

Never send the `.env` file through Git or include it in screenshots.

## 5. Start the applications

```powershell
.\scripts\start-development.ps1
```

This opens separate terminals for:

```text
Backend: https://localhost:7001
Admin:   http://localhost:5173
POS:     http://localhost:5174
```

Wait until the Backend terminal reports that it is listening before completing setup in Admin.

## 6. Initialize the salon and first owner

Open `http://localhost:5173`.

With a fresh database, Admin displays the one-time setup wizard. Enter:

- actual country, salon code, and salon name
- business and main-branch details
- owner name
- owner email or phone
- a new strong owner password
- required languages
- the one-time setup key printed by the installer

Save the owner login in the team's approved password manager. The example account in `backend/http/initial-setup.http` is test documentation and is not the real login unless someone deliberately used those values during initialization.

Salon initialization can run only once for a database. A second attempt is expected to return a conflict. To start over, use a different empty development database; do not delete a shared or customer database.

## 7. Verify the fresh installation

After the servers are running:

```powershell
.\scripts\validate-installation.ps1 `
  -CheckRunningServices `
  -AllowUntrustedCertificate
```

Then confirm manually:

1. Owner can sign in to Admin.
2. The real salon name appears in Admin and POS.
3. The owner has access to the main branch.
4. `https://localhost:7001/health` responds successfully.
5. `https://localhost:7001/api/public/branding` returns the configured salon.

## 8. Daily developer commands

Update code:

```powershell
git checkout development
git pull origin development
```

Start applications:

```powershell
.\scripts\start-development.ps1
```

Run the normal verification gate before pushing changes:

```powershell
.\scripts\verify-development.ps1
```

## 9. Common setup failures

### SQL Server cannot be reached

- Confirm the SQL Server service is running.
- Confirm the instance name in `Server=` is correct.
- For LocalDB, try `(localdb)\MSSQLLocalDB`.
- For SQL Express, try `.\SQLEXPRESS`.

### Login failed or database cannot be created

- Verify Windows/SQL authentication and the connection string.
- Grant the SQL identity permission to the database.
- If database creation is restricted, create an empty database first and rerun the installer.

### HTTPS certificate warning

```powershell
dotnet dev-certs https --clean
dotnet dev-certs https --trust
```

Restart the Backend and browser afterward.

### Setup wizard does not appear

- Check `https://localhost:7001/api/setup/status`.
- Confirm Admin points to `https://localhost:7001` in `admin/.env`.
- If setup is already complete, sign in with the owner account; do not initialize again.

### Frontend cannot call the API

- Confirm Backend is running first.
- Confirm `admin/.env` and `pos/.env` contain `VITE_API_BASE_URL=https://localhost:7001`.
- Restart the affected frontend after changing `.env`.

## 10. Handoff checklist

- Repository access granted to the developer
- `development` branch cloned and up to date
- No `.env` file or real secret committed
- New database connection verified
- Guided installer completed without errors
- Migrations and foundation seed passed
- Backend tests passed
- Admin and POS checks/builds passed
- One-time salon setup completed
- Owner login stored securely and tested
- Salon branding and branch access verified
- Developer knows the start and verification commands

