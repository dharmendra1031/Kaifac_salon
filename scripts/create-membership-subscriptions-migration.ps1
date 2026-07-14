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
    throw "Membership Subscriptions requires a committed EF migration baseline. Pull the latest development branch before creating this migration."
}

$snapshotContent = Get-Content $modelSnapshot -Raw
$requiredEntities = @(
    'KaifacSalon\.Domain\.Entities\.Customer',
    'KaifacSalon\.Domain\.Entities\.ServicePackage',
    'KaifacSalon\.Domain\.Entities\.MembershipPlan',
    'KaifacSalon\.Domain\.Entities\.BranchMembershipPlan'
)

$missingEntities = $requiredEntities | Where-Object {
    $snapshotContent -notmatch $_
}

if ($missingEntities.Count -gt 0) {
    throw "The committed EF model snapshot is missing the Membership Plan baseline. Do not generate a combined migration against a database that already contains membership_plans. Restore and commit the Membership Plan migration/model snapshot first, then generate MembershipSubscriptions."
}

& $migrationScript -MigrationName "MembershipSubscriptions" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Membership Subscription migration failed with exit code $LASTEXITCODE."
}
