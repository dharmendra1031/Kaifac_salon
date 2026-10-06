Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$environmentFile = Join-Path $repoRoot ".env"
$databaseSchemaScript = Join-Path $PSScriptRoot "database-schema.ps1"
$sdkCheckScript = Join-Path $PSScriptRoot "assert-dotnet-sdk.ps1"

if (-not (Test-Path $environmentFile)) {
    throw "Missing .env file. Run setup-project.ps1 first."
}
if (-not (Test-Path $databaseSchemaScript)) {
    throw "Missing database schema helper: $databaseSchemaScript"
}

. $databaseSchemaScript

$connectionString = Get-ConnectionStringFromEnvironmentFile -Path $environmentFile
$builder = New-SqlConnectionStringBuilder -ConnectionString $connectionString

if (-not $builder.DataSource.Contains("(localdb)", [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Kuwait demo business data can only be seeded into SQL Server LocalDB."
}
if (-not $builder.InitialCatalog.Equals("KaifacSalon", [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Expected local demo database 'KaifacSalon', but .env points to '$($builder.InitialCatalog)'."
}

$schemaState = Get-SalonDatabaseSchemaState -ConnectionString $connectionString
if ($schemaState.State -ne "Numeric") {
    throw "Database '$($schemaState.DatabaseName)' is not on the current numeric migration lineage. Run setup-project.ps1 first."
}

$connection = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
try {
    $connection.Open()
    $command = $connection.CreateCommand()
    $command.CommandText = @"
SELECT COUNT_BIG(*)
FROM dbo.app_users AS u
INNER JOIN dbo.salons AS s ON s.id = u.salon_id
INNER JOIN dbo.salon_settings AS ss ON ss.salon_id = s.id
WHERE u.user_type = N'OWNER'
  AND u.is_active = 1
  AND u.deleted_at_utc IS NULL
  AND ss.country_code = N'KW';
"@
    $ownerCount = [long]$command.ExecuteScalar()
}
finally {
    $connection.Dispose()
}

if ($ownerCount -lt 1) {
    throw @"
No active Kuwait OWNER exists in KaifacSalon.
Complete the Admin first-time setup wizard first (country Kuwait), then rerun:
  .\scripts\seed-kuwait-demo-data.ps1
"@
}

if (-not (Test-Path $sdkCheckScript)) {
    throw "Missing SDK prerequisite checker: $sdkCheckScript"
}

Push-Location $repoRoot
try {
    $sdkVersion = & $sdkCheckScript -RepositoryRoot $repoRoot.Path | Select-Object -Last 1
    Write-Host "Using .NET SDK $sdkVersion." -ForegroundColor Green

    Write-Host "Building backend..." -ForegroundColor Cyan
    & dotnet build $apiProject --configuration Release
    if ($LASTEXITCODE -ne 0) {
        throw "Backend build failed."
    }

    Write-Host "Seeding Kuwait demo business data into KaifacSalon..." -ForegroundColor Cyan
    & dotnet run `
        --project $apiProject `
        --configuration Release `
        --no-build `
        -- `
        --seed-kuwait-demo-local

    if ($LASTEXITCODE -ne 0) {
        throw "Kuwait demo business data seed failed."
    }

    Write-Host "PASS: Kuwait demo business data seeded successfully." -ForegroundColor Green
}
finally {
    Pop-Location
}
