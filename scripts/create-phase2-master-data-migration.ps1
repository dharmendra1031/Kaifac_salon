param(
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$migrationScript = Join-Path $PSScriptRoot "create-initial-migration.ps1"
$migrationsDirectory = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations"
$modelSnapshot = Join-Path $migrationsDirectory "KaifacSalonDbContextModelSnapshot.cs"
$migrationName = "Phase2EmployeeProductFoundation"

if (-not (Test-Path $migrationScript)) {
    throw "Migration helper was not found: $migrationScript"
}

if (-not (Test-Path $modelSnapshot)) {
    throw "Phase 2 requires the committed post-loyalty EF migration baseline. Pull the latest development branch before creating this migration."
}

$loyaltyMigration = Get-ChildItem $migrationsDirectory -Filter "*_LoyaltyLedger.cs" |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1

if ($null -eq $loyaltyMigration) {
    throw "Phase 2 requires the committed LoyaltyLedger migration. Pull the latest development branch before generating Phase2EmployeeProductFoundation."
}

$phase2Migration = Get-ChildItem $migrationsDirectory -Filter "*$migrationName.cs" -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1

$snapshotContent = Get-Content $modelSnapshot -Raw
$baselineEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.MembershipSubscription',
    'KaifacSalon\.Domain\.Entities\.LoyaltyAccount',
    'KaifacSalon\.Domain\.Entities\.LoyaltyTransaction'
)

$missingBaselineEntities = $baselineEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingBaselineEntities.Count -gt 0) {
    throw "The committed EF model snapshot is missing the customer-benefits baseline. Do not generate or apply a combined Phase 2 migration. Restore the latest development migrations and snapshot first."
}

$phase2Entities = @(
    'KaifacSalon\.Domain\.Entities\.EmployeeProfile',
    'KaifacSalon\.Domain\.Entities\.EmployeeBranchAssignment',
    'KaifacSalon\.Domain\.Entities\.EmployeeSkill',
    'KaifacSalon\.Domain\.Entities\.EmployeeAvailabilityRule',
    'KaifacSalon\.Domain\.Entities\.EmployeeShift',
    'KaifacSalon\.Domain\.Entities\.Product',
    'KaifacSalon\.Domain\.Entities\.ProductBarcode',
    'KaifacSalon\.Domain\.Entities\.BranchProductSetting',
    'KaifacSalon\.Domain\.Entities\.BranchStockBalance'
)

$presentPhase2Entities = $phase2Entities | Where-Object {
    $snapshotContent -match $_
}

if ($null -ne $phase2Migration) {
    $missingPhase2Entities = $phase2Entities | Where-Object {
        $snapshotContent -notmatch $_
    }

    if ($missingPhase2Entities.Count -gt 0) {
        throw "The Phase 2 migration exists but the model snapshot is incomplete. Restore the committed migration and snapshot before continuing."
    }

    if (-not $ApplyDatabase) {
        throw "Migration '$migrationName' already exists. Review it or rerun this command with -ApplyDatabase to apply committed migrations without generating a duplicate."
    }

    Write-Host "Applying the reviewed $migrationName migration without generating a duplicate..." -ForegroundColor Cyan
    & $migrationScript -MigrationName $migrationName -ApplyDatabase
    if ($LASTEXITCODE -ne 0) {
        throw "Phase 2 database update failed with exit code $LASTEXITCODE."
    }

    Write-Host "Phase 2 database migration update completed." -ForegroundColor Green
    exit 0
}

if ($presentPhase2Entities.Count -gt 0) {
    throw "The model snapshot already contains part of the Phase 2 employee/product model, but the matching migration is missing. Restore a consistent migration baseline before generating another migration."
}

Write-Host "Creating the $migrationName migration from the reviewed post-loyalty baseline..." -ForegroundColor Cyan
& $migrationScript -MigrationName $migrationName -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Phase 2 migration failed with exit code $LASTEXITCODE."
}

Write-Host "Inspect the generated migration, designer and model snapshot before committing." -ForegroundColor Yellow
Write-Host "The migration must contain only employee profiles/branches/skills/availability/shifts and product/barcode/branch-setting/zero-stock-balance tables." -ForegroundColor Yellow
