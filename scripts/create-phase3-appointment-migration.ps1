param(
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$migrationScript = Join-Path $PSScriptRoot "create-initial-migration.ps1"
$migrationsDirectory = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations"
$modelSnapshot = Join-Path $migrationsDirectory "KaifacSalonDbContextModelSnapshot.cs"
$migrationName = "Phase3AppointmentScheduling"

if (-not (Test-Path $migrationScript)) {
    throw "Migration helper was not found: $migrationScript"
}

if (-not (Test-Path $modelSnapshot)) {
    throw "Phase 3 requires the committed Phase 2 EF model snapshot. Pull the latest development branch before creating this migration."
}

$phase2Migration = Get-ChildItem $migrationsDirectory -Filter "*_Phase2EmployeeProductFoundation.cs" |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1

if ($null -eq $phase2Migration) {
    throw "Phase 3 requires the committed Phase2EmployeeProductFoundation migration. Pull the latest development branch first."
}

$phase3Migration = Get-ChildItem $migrationsDirectory -Filter "*$migrationName.cs" -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1

$snapshotContent = Get-Content $modelSnapshot -Raw
$phase2Entities = @(
    'KaifacSalon\.Domain\.Entities\.EmployeeProfile',
    'KaifacSalon\.Domain\.Entities\.EmployeeAvailabilityRule',
    'KaifacSalon\.Domain\.Entities\.EmployeeShift',
    'KaifacSalon\.Domain\.Entities\.Product',
    'KaifacSalon\.Domain\.Entities\.BranchStockBalance'
)

$missingPhase2Entities = $phase2Entities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingPhase2Entities.Count -gt 0) {
    throw "The EF model snapshot is missing the Phase 2 employee/product baseline. Do not generate a combined Phase 3 migration."
}

$phase3Entities = @(
    'KaifacSalon\.Domain\.Entities\.SalonAppointment',
    'KaifacSalon\.Domain\.Entities\.AppointmentService',
    'KaifacSalon\.Domain\.Entities\.AppointmentServiceEmployee',
    'KaifacSalon\.Domain\.Entities\.AppointmentStatusHistory'
)

if ($null -ne $phase3Migration) {
    $missingPhase3Entities = $phase3Entities | Where-Object {
        $snapshotContent -notmatch $_
    }

    if ($missingPhase3Entities.Count -gt 0) {
        throw "The Phase 3 migration exists but the model snapshot is incomplete. Restore the reviewed migration and snapshot before continuing."
    }

    if (-not $ApplyDatabase) {
        throw "Migration '$migrationName' already exists. Review it or rerun with -ApplyDatabase to apply committed migrations without generating a duplicate."
    }

    Write-Host "Applying the reviewed $migrationName migration without generating a duplicate..." -ForegroundColor Cyan
    & $migrationScript -MigrationName $migrationName -ApplyDatabase
    if ($LASTEXITCODE -ne 0) {
        throw "Phase 3 database update failed with exit code $LASTEXITCODE."
    }

    Write-Host "Phase 3 database migration update completed." -ForegroundColor Green
    exit 0
}

$presentPhase3Entities = $phase3Entities | Where-Object {
    $snapshotContent -match $_
}

if ($presentPhase3Entities.Count -gt 0) {
    throw "The model snapshot already contains part of the Phase 3 appointment model, but the matching migration is missing. Restore a consistent migration baseline first."
}

Write-Host "Creating the $migrationName migration from the reviewed Phase 2 baseline..." -ForegroundColor Cyan
& $migrationScript -MigrationName $migrationName -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Phase 3 migration failed with exit code $LASTEXITCODE."
}

Write-Host "Inspect the generated migration, designer and model snapshot before committing." -ForegroundColor Yellow
Write-Host "The migration must contain only appointment headers, service lines, employee assignments, status history, keys, constraints and indexes." -ForegroundColor Yellow
