param(
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$migrationScript = Join-Path $PSScriptRoot "create-initial-migration.ps1"
$modelSnapshot = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations/KaifacSalonDbContextModelSnapshot.cs"

if (-not (Test-Path $migrationScript)) {
    throw "Migration helper was not found: $migrationScript"
}

if (-not (Test-Path $modelSnapshot)) {
    throw "Service Packages requires the committed Service and Customer Management migration baseline. Pull the latest development branch before creating this migration."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.ServiceCategory',
    'KaifacSalon\.Domain\.Entities\.SalonService',
    'KaifacSalon\.Domain\.Entities\.Customer'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The EF model snapshot is missing the Service/Customer baseline. Checkout development, pull the latest migrations, then recreate feature/service-packages from development or merge development into it."
}

& $migrationScript -MigrationName "ServicePackages" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Service Packages migration failed with exit code $LASTEXITCODE."
}
