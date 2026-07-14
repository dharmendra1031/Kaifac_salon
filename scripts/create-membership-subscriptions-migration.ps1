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
    throw "Membership Subscriptions requires the committed Customer and Service Package migration baseline. Pull the latest development branch before creating this migration."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.ServicePackage'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The EF model snapshot is missing the Customer/Service Package baseline. Checkout development, pull the latest migrations, then recreate feature/membership-subscriptions from development or merge development into it."
}

$hasMembershipPlanMigration =
    $snapshotContent -match 'KaifacSalon\.Domain\.Entities\.MembershipPlan'
$migrationName = if ($hasMembershipPlanMigration) {
    "MembershipSubscriptions"
} else {
    Write-Warning "Membership Plan entities are not present in the committed model snapshot. The generated migration will include both Membership Plan and Membership Subscription tables."
    "MembershipPlansAndSubscriptions"
}

& $migrationScript -MigrationName $migrationName -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Membership Subscription migration failed with exit code $LASTEXITCODE."
}
