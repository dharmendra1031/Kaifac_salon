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
    throw "Loyalty Ledger requires a committed EF migration baseline. Pull the latest development branch before creating this migration."
}

$membershipMigration = Get-ChildItem $migrationsDirectory -Filter "*_MembershipSubscriptions.cs" |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1
$securityMigration = Get-ChildItem $migrationsDirectory -Filter "*_SecurityIntegrityHardening.cs" |
    Where-Object { $_.Name -notlike "*.Designer.cs" } |
    Select-Object -First 1

if ($null -eq $membershipMigration -or $null -eq $securityMigration) {
    throw "Loyalty Ledger requires the committed MembershipSubscriptions and SecurityIntegrityHardening migrations. Pull the latest development branch before generating LoyaltyLedger."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.MembershipSubscription',
    'KaifacSalon\.Domain\.Entities\.AppUser',
    'KaifacSalon\.Domain\.Entities\.UserRoleAssignment'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The committed EF model snapshot is missing the post-membership security baseline. Do not generate a combined loyalty migration. Restore the latest development migrations and snapshot first."
}

& $migrationScript -MigrationName "LoyaltyLedger" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Loyalty Ledger migration failed with exit code $LASTEXITCODE."
}
