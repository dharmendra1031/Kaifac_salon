param(
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$migrationScript = Join-Path $PSScriptRoot "create-initial-migration.ps1"

if (-not (Test-Path $migrationScript)) {
    throw "Migration helper was not found: $migrationScript"
}

& $migrationScript -MigrationName "ServiceManagement" -ApplyDatabase:$ApplyDatabase
if ($LASTEXITCODE -ne 0) {
    throw "Service management migration failed with exit code $LASTEXITCODE."
}
