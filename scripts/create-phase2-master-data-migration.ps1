param(
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$migrationScript = Join-Path $PSScriptRoot "create-initial-migration.ps1"
$migrationsDirectory = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations"
$modelSnapshot = Join-Path $migrationsDirectory "KaifacSalonDbContextModelSnapshot.cs"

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

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.MembershipSubscription',
    'KaifacSalon\.Domain\.Entities\.LoyaltyAccount',
    'KaifacSalon\.Domain\.Entities\.LoyaltyTransaction'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The committed EF model snapshot is missing the customer-benefits baseline. Do not generate a combined Phase 2 migration. Restore the latest development migrations and snapshot first."
}

$unexpectedPhase2Entities = @(
    'KaifacSalon\.Domain\.Entities\.EmployeeProfile',
    'KaifacSalon\.Domain\.Entities\.Product',
    'KaifacSalon\.Domain\.Entities\.BranchStockBalance'
) | Where-Object { $snapshotContent -match $_ }

if ($unexpectedPhase2Entities.Count -gt 0) {
    throw "The current model snapshot already contains Phase 2 employee/product entities. Inspect existing migrations before creating another Phase 2 migration."
}

Write-Host "Creating the Phase2EmployeeProductFoundation migration from the reviewed post-loyalty baseline..." -ForegroundColor Cyan
& $migrationScript -MigrationName "Phase2EmployeeProductFoundation" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Phase 2 migration failed with exit code $LASTEXITCODE."
}

Write-Host "Inspect the generated migration, designer and model snapshot before committing." -ForegroundColor Yellow
Write-Host "The migration must contain only employee profiles/branches/skills/availability/shifts and product/barcode/branch-setting/zero-stock-balance tables." -ForegroundColor Yellow
