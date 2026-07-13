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
    throw "Customer Management requires the committed Service Management migration baseline. Generate, apply, commit and pull the ServiceManagement migration before creating CustomerManagement."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$hasServiceCategory = $snapshotContent -match 'KaifacSalon\.Domain\.Entities\.ServiceCategory'
$hasSalonService = $snapshotContent -match 'KaifacSalon\.Domain\.Entities\.SalonService'

if (-not $hasServiceCategory -or -not $hasSalonService) {
    throw "The EF model snapshot does not contain the Service Management tables. First checkout development, run scripts/create-service-management-migration.ps1 -ApplyDatabase, commit and push the generated migration, then update this feature branch."
}

& $migrationScript -MigrationName "CustomerManagement" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Customer management migration failed with exit code $LASTEXITCODE."
}
