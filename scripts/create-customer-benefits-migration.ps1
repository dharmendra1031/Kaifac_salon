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
    throw "Customer Benefits requires the committed Customer Management and Service Packages migration baseline. Pull the latest development branch before creating this migration."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.ServicePackage',
    'KaifacSalon\.Domain\.Entities\.BranchServicePackage'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The EF model snapshot is missing the Customer/Service Packages baseline. Checkout development, pull the latest migrations, then recreate feature/customer-benefits from development or merge development into it."
}

& $migrationScript -MigrationName "MembershipPlans" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Membership Plans migration failed with exit code $LASTEXITCODE."
}
