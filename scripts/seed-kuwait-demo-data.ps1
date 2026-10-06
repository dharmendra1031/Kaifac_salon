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
if ($schemaState.State -notin @("Missing", "Empty", "Numeric")) {
    throw "Database '$($schemaState.DatabaseName)' cannot be used for complete local demo seeding because its schema state is '$($schemaState.State)'."
}

if ($schemaState.State -in @("Missing", "Empty")) {
    Write-Host "KaifacSalon will be created and initialized from committed migrations." -ForegroundColor Yellow
}
else {
    Write-Host "Verified current numeric KaifacSalon schema." -ForegroundColor Green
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

    Write-Host "Bootstrapping complete Kuwait demo business data into KaifacSalon..." -ForegroundColor Cyan
    & dotnet run `
        --project $apiProject `
        --configuration Release `
        --no-build `
        -- `
        --seed-kuwait-demo-local

    if ($LASTEXITCODE -ne 0) {
        throw "Kuwait demo business data seed failed."
    }

    Write-Host "PASS: Complete Kuwait demo business data seeded successfully." -ForegroundColor Green
}
finally {
    Pop-Location
}
