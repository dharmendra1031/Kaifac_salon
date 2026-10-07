# Windows VPS: one HTTPS origin

Use this layout when Admin, POS, and API share one domain:

| URL path | Serve from |
| --- | --- |
| `/` and Admin routes | `admin/dist` with SPA fallback to `index.html` |
| `/pos/` | `pos/dist` (built with `POS_BASE_PATH=/pos/`) |
| `/api/` and `/health/` | Published ASP.NET Core API, without stripping the path prefix |
| `/uploads/` | API `wwwroot/uploads` |

Do not mount the API as an IIS `/api` application if IIS adds `/api` to its existing `/api/*` routes. Route the original path to the API. Keep `/api/`, `/health/`, `/uploads/`, and `/pos/` out of the Admin SPA fallback. A request for a missing image must return 404, never Admin HTML.

## Before copying files

1. Use a dedicated database for this site. Back up an existing database before applying migrations. Confirm it uses the current numeric migration lineage.
2. Configure the API with `ASPNETCORE_ENVIRONMENT=Production`, a production SQL connection, distinct strong `Jwt__Key` and `InitialSetup__Key`, `Jwt__AccessTokenMinutes=21600`, and `Cors__AllowedOrigins__0=https://YOUR-DOMAIN` (origin only, no trailing path). Keep secrets outside the public site folders.
3. Install the .NET 8 Hosting Bundle on the Windows server if IIS hosts the API. Give the API identity write access to `wwwroot/uploads`, and keep that directory across releases. The reports read the logo from this same physical directory.
4. Build both frontends for the single origin. The repository root `.env` is currently local development configuration; do not deploy its default frontend builds or copy its secrets.

```powershell
$env:VITE_API_BASE_URL = '/'
Push-Location admin; npm ci; npm run build; Pop-Location
$env:POS_BASE_PATH = '/pos/'
Push-Location pos; npm ci; npm run build; Pop-Location
dotnet publish backend/src/Salon.Api/Salon.Api.csproj -c Release -o <private-api-publish-folder>
```

Run the controlled database migration/foundation seed against the verified site database before opening the site. Do not run the local development startup or demo seed on production.

## Handover checks on the server

- `/health/ready` returns healthy and SQL connected; `/api/setup/status` responds from the API.
- Admin root and a refreshed Admin subroute return the Admin app; `/pos/` returns POS assets from `/pos/assets/`.
- Browser network requests for Admin and POS go to the same HTTPS origin `/api/`; no localhost request appears.
- Upload a salon logo in Settings, save, and check Admin, POS, browser favicon, one RDLC PDF, and the image URL under `/uploads/`.
- Create a service image, then verify it still loads after an application recycle/redeployment.
