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

Replace both secret placeholders with different random values of at least 32 characters:

```text
Jwt__Key=...
InitialSetup__Key=...
```

The default access token lifetime is 60 minutes and can be changed between 5 and 1440 minutes:

```text
Jwt__AccessTokenMinutes=60
```

Do not commit `.env`. `InitialSetup__Key` is used only in the `X-Setup-Key` header while initializing the salon.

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

It intentionally does not create a fake salon, branch, user, role, tax percentage, or business transaction. The single real salon is created through the one-time Initial Setup API.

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

## One-Time Initial Salon Setup

This project is deployed for one client and one salon. The API never exposes general salon registration and blocks a second salon after setup is complete.

Check setup status:

```http
GET /api/setup/status
```

Initialize the salon once:

```http
POST /api/setup/initialize
X-Setup-Key: <InitialSetup__Key value>
Content-Type: application/json
```

Example request:

```json
{
  "countryCode": "KW",
  "salonCode": "KAIFAC",
  "salonName": "Kaifac Salon",
  "businessPhone": "55555555",
  "businessEmail": "salon@example.com",
  "branchCode": "MAIN",
  "branchName": "Main Branch",
  "branchPhone": "55555555",
  "branchEmail": "salon@example.com",
  "addressLine1": "Primary salon address",
  "addressLine2": null,
  "locality": "Kuwait City",
  "administrativeArea": "Al Asimah",
  "postalCode": null,
  "ownerName": "Salon Owner",
  "ownerEmail": "owner@example.com",
  "ownerPhone": "55555555",
  "password": "Strong@Password1",
  "enabledLanguageCodes": ["ar", "en"]
}
```

The setup use case runs inside one SQL Server serializable transaction and creates:

- one salon and one main branch
- salon and branch settings from the selected country profile
- enabled languages
- all module entitlements, with only core modules enabled initially
- country-supported salon payment methods
- the OWNER role with all seeded permissions
- the first owner account with PBKDF2-SHA256 password hashing
- owner branch access and salon-scoped role assignment
- default document sequences
- an initial setup audit record

A validation error rolls back the full transaction. If any salon already exists, the endpoint returns `409 Conflict` and creates nothing.

## Owner Login and JWT Authentication

Login with the owner email or phone created during Initial Setup:

```http
POST /api/auth/login
Content-Type: application/json

{
  "login": "owner@example.com",
  "password": "Strong@Password1"
}
```

The login flow:

- accepts normalized email or local/international phone input
- verifies the PBKDF2 password in constant time
- checks the user, salon, branch access, role assignment, and permissions
- updates `last_login_at_utc`
- writes a successful-login audit record
- returns a signed JWT access token

The token contains raw claims for:

- `sub`: user ID
- `salon_id`: salon ID
- `branch_id`: active/default branch ID
- `user_type`
- `role`
- `permission`

Read the currently authenticated user from live database state:

```http
GET /api/auth/me
Authorization: Bearer <access-token>
```

The project currently uses access tokens only. Refresh tokens are intentionally not added until session persistence and revocation requirements are approved.

Smoke request files:

```text
backend/http/initial-setup.http
backend/http/authentication.http
```

## Clean Architecture Structure

```text
backend/src/
├── KaifacSalon.Domain/
│   └── Entities/                         # business entities only
├── KaifacSalon.Application/
│   ├── Common/Security/                  # framework-independent security abstractions
│   └── Features/
│       ├── Authentication/               # login contracts and validation
│       └── InitialSetup/                 # setup contracts and validation
├── KaifacSalon.Infrastructure/
│   ├── Features/
│   │   ├── Authentication/               # EF Core login/session implementation
│   │   └── InitialSetup/                 # EF Core transactional setup implementation
│   ├── Persistence/                      # DbContext, mappings, migrations, seed data
│   └── Security/                         # PBKDF2 password implementation
└── KaifacSalon.Api/
    ├── Authentication/                   # JWT generator and HTTP request user context
    ├── Configuration/                    # API option models
    ├── Endpoints/Authentication/         # login and current-user HTTP routes
    ├── Endpoints/Setup/                  # setup HTTP contracts and routes
    ├── Endpoints/System/                 # health and context routes
    └── Program.cs                        # composition root only
```

Dependency direction:

```text
Domain ← Application ← Infrastructure
              ↑              ↑
              └────── API ───┘
```

- `KaifacSalon.Domain`: business entities and rules
- `KaifacSalon.Application`: use-case contracts, validation, and framework-independent abstractions
- `KaifacSalon.Infrastructure`: SQL Server, EF mappings, migrations, seeding, password hashing, and use-case implementations
- `KaifacSalon.Api`: HTTP contracts, JWT handling, endpoint mapping, request context, and dependency composition

The database is multi-country and multi-branch capable, but this deployment intentionally permits only one salon. Country defaults, salon settings, and branch overrides remain separate. Module entitlement, module enablement, branch override, and user permission are also separate checks.

Branch access must always be validated on the backend before reading or writing branch-owned data. Secrets must never be stored in business tables or committed files.
