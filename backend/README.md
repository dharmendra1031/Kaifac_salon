# Kaifac Salon Backend

## Requirements

- .NET 8 SDK
- Docker Desktop or a local MySQL 8.4 server

## Start MySQL

From the repository root:

```bash
cp .env.example .env
docker compose up -d mysql
```

## Configure the API

Do not commit real credentials. Set the following environment variables:

```text
ConnectionStrings__DefaultConnection=server=localhost;port=3306;database=kaifac_salon;user=kaifac_app;password=YOUR_PASSWORD
Jwt__Issuer=KaifacSalon.Api
Jwt__Audience=KaifacSalon.Clients
Jwt__Key=USE_A_RANDOM_SECRET_WITH_AT_LEAST_32_CHARACTERS
```

PowerShell example:

```powershell
$env:ConnectionStrings__DefaultConnection="server=localhost;port=3306;database=kaifac_salon;user=kaifac_app;password=YOUR_PASSWORD"
$env:Jwt__Issuer="KaifacSalon.Api"
$env:Jwt__Audience="KaifacSalon.Clients"
$env:Jwt__Key="USE_A_RANDOM_SECRET_WITH_AT_LEAST_32_CHARACTERS"
dotnet run --project src/KaifacSalon.Api/KaifacSalon.Api.csproj
```

## Build

```bash
dotnet restore src/KaifacSalon.Api/KaifacSalon.Api.csproj
dotnet build src/KaifacSalon.Api/KaifacSalon.Api.csproj --no-restore
```

## Architecture

- `KaifacSalon.Domain`: business entities and rules
- `KaifacSalon.Application`: use-case contracts
- `KaifacSalon.Infrastructure`: MySQL and external integrations
- `KaifacSalon.Api`: HTTP, authentication, and request context

The database is multi-branch from the foundation. Branch access must always be validated on the backend before reading or writing branch-owned data.
