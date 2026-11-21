#Requires -Version 5.1
<#
.SYNOPSIS
    Read-only rehearsal of service/employee-skill consolidation on BOTH local audit copies.
.DESCRIPTION
    Runs with Apply=0 only. SQLCMD script exits via ROLLBACK.
    Does not connect to KeifacSalonDB, saloonshams, or any VPS database.
    Writes diagnostic logs outside the Git repository.
.EXAMPLE
    .\scripts\migrations\run-service-merge-dryrun.ps1
#>
[CmdletBinding()]
param(
    [string]$Server = '(localdb)\MSSQLLocalDB',
    [string]$OutputRoot = ''
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$mergeScript = Join-Path $PSScriptRoot 'consolidate-equivalent-services.sql'
$diagnosticScript = Join-Path $PSScriptRoot 'diagnose-service-merge-blockers.sql'
$categoryAuditScript = Join-Path $PSScriptRoot 'audit-service-category-mappings.sql'
if (-not (Test-Path -LiteralPath $mergeScript -PathType Leaf)) {
    throw "Migration source script not found: $mergeScript. Fetch development first."
}
if (-not (Test-Path -LiteralPath $diagnosticScript -PathType Leaf)) {
    throw "Missing read-only POS/service diagnostic: $diagnosticScript. Export all three scripts from development."
}
if (-not (Test-Path -LiteralPath $categoryAuditScript -PathType Leaf)) {
    throw "Missing service-category master audit: $categoryAuditScript. Fetch development first."
}
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    throw 'sqlcmd not found. Install SQL Server Command Line Utilities or add sqlcmd to PATH.'
}

# Fail closed if the migration source no longer contains its explicit dry-run rollback.
$source = Get-Content -LiteralPath $mergeScript -Raw
if ($source -notmatch 'DECLARE\s+@Apply\s+int\s*=\s*\$\(Apply\)' -or
    $source -notmatch 'IF\s+@Apply\s*=\s*0' -or
    $source -notmatch '(?is)IF\s+@Apply\s*=\s*0\s+BEGIN\s+ROLLBACK\s*;') {
    throw 'Migration script no longer has the expected Apply=0 rollback guard. Aborting.'
}
if ($source -notmatch "KeifacSalonDB_Audit_Merge" -or $source -notmatch "saloonshams_Audit_Merge") {
    throw 'Migration does not explicitly restrict the target databases. Aborting.'
}

if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $documents = [Environment]::GetFolderPath('MyDocuments')
    if ([string]::IsNullOrWhiteSpace($documents)) {
        $documents = $env:USERPROFILE
    }
    $OutputRoot = Join-Path $documents 'SalonServiceMergeDryRuns'
}
$runDirectory = Join-Path $OutputRoot (Get-Date -Format 'yyyyMMdd-HHmmss')
New-Item -ItemType Directory -Path $runDirectory -Force | Out-Null

$databases = @('KeifacSalonDB_Audit_Merge', 'saloonshams_Audit_Merge')
$failures = @()
$report = @(
    'Service & employee skill mapping rehearsal (Apply=0 only)'
    "Local SQL Server: $Server"
    "Output: $runDirectory"
    "Script: $mergeScript"
    "Timestamp: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')"
    ''
)

# No dynamic SQL or user-specified target database: each invocation is pinned
# to one of the two already restored audit databases.
$preflight = @'
SET NOCOUNT ON;
IF DB_NAME() NOT IN (N'KeifacSalonDB_Audit_Merge', N'saloonshams_Audit_Merge')
    THROW 51090, 'This runner only works on the local Audit_Merge clones.', 1;
IF OBJECT_ID(N'dbo.service_report_aliases', N'U') IS NULL
    THROW 51091, 'Report aliases are missing; do not run the merge.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51092, 'EF migration history is missing.', 1;
IF NOT EXISTS (
    SELECT 1 FROM dbo.__EFMigrationsHistory
    WHERE MigrationId = N'20261121120000_AddServiceReportAliases'
)
    THROW 51093, 'Required EF report alias migration has not been applied.', 1;
SELECT DB_NAME() AS DatabaseName, N'PREFLIGHT_OK' AS Result;
'@

# A compact, deterministic no-write sanity check. This is not a substitute
# for row-by-row historical comparison after an approved rehearsal.
$counts = @'
SET NOCOUNT ON;
SELECT CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.services)) + N'|' +
       CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.services WHERE is_active = 1 AND deleted_at_utc IS NULL)) + N'|' +
       CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.branch_service_availability)) + N'|' +
       CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.employee_skills)) + N'|' +
       CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.service_report_aliases)) + N'|' +
       CONVERT(varchar(30), (SELECT COUNT_BIG(*) FROM dbo.invoice_lines));
'@

foreach ($database in $databases) {
    Write-Host ""
    Write-Host "Auditing $database (Apply=0 / rollback only)" -ForegroundColor Cyan

    $checkFile = Join-Path $runDirectory "$database-preflight.txt"
    $beforeFile = Join-Path $runDirectory "$database-counts-before.txt"
    $afterFile = Join-Path $runDirectory "$database-counts-after.txt"
    $outputFile = Join-Path $runDirectory "$database-employee-skills-dryrun.txt"
    $blockersFile = Join-Path $runDirectory "$database-blocker-details.txt"
    $categoryAuditFile = Join-Path $runDirectory "$database-category-master-mappings.txt"

    & sqlcmd -S $Server -d $database -E -b -W -w 4096 -Q $preflight -o $checkFile
    if ($LASTEXITCODE -ne 0) {
        $failures += "$database : prerequisite check failed (see $checkFile)"
        continue
    }
    & sqlcmd -S $Server -d $database -E -b -W -h -1 -Q $counts -o $beforeFile
    if ($LASTEXITCODE -ne 0) {
        $failures += "$database : before-counts check failed (see $beforeFile)"
        continue
    }

    # IMPORTANT: Apply is hard-coded to 0. Never expose an Apply switch here.
    & sqlcmd -S $Server -d $database -E -b -W -w 4096 -i $mergeScript -v 'Apply=0' -o $outputFile
    $dryRunExitCode = $LASTEXITCODE

    & sqlcmd -S $Server -d $database -E -b -W -w 4096 -i $diagnosticScript -o $blockersFile
    $diagnosticExitCode = $LASTEXITCODE

    & sqlcmd -S $Server -d $database -E -b -W -w 4096 -i $categoryAuditScript -o $categoryAuditFile
    $categoryAuditExitCode = $LASTEXITCODE

    & sqlcmd -S $Server -d $database -E -b -W -h -1 -Q $counts -o $afterFile
    $afterExitCode = $LASTEXITCODE

    if ($dryRunExitCode -ne 0 -or $diagnosticExitCode -ne 0 -or $categoryAuditExitCode -ne 0 -or $afterExitCode -ne 0) {
        $failures += "$database : SQL error (dry-run=$dryRunExitCode, details=$diagnosticExitCode, category-mapping=$categoryAuditExitCode, post-counts=$afterExitCode). Check output."
        continue
    }
    $before = (Get-Content -LiteralPath $beforeFile -Raw).Trim()
    $after = (Get-Content -LiteralPath $afterFile -Raw).Trim()
    if ($before -ne $after) {
        $failures += "$database : counts changed during dry-run. STOP and investigate."
        continue
    }

    $report += "$database : DRY RUN OK, six storage counts unchanged"
    $report += "  Employee skill mapping, WOULD_GAIN/WOULD_LOSE, blockers and image selection: $outputFile"
    $report += "  Service attribute, branch, employee skill and POS blocker details: $blockersFile"
    $report += "  Salon category master and per-service category/duration mismatches: $categoryAuditFile"
    Write-Host "  Completed without changing row counts." -ForegroundColor Green
    Write-Host "  Full report: $outputFile"
    Write-Host "  Diagnostic details: $blockersFile"
    Write-Host "  Category master mappings: $categoryAuditFile"
}

$report += ''
$report += "Failures: $($failures.Count)"
$report += $failures
$summaryFile = Join-Path $runDirectory 'SUMMARY.txt'
$report | Set-Content -LiteralPath $summaryFile -Encoding UTF8

Write-Host ""
Write-Host "Reports folder: $runDirectory" -ForegroundColor Cyan
Write-Host "Summary: $summaryFile"

if ($failures.Count -ne 0) {
    throw "One or both dry runs could not be verified. Share SUMMARY.txt and the relevant database report. Never run Apply=1."
}
Write-Host 'Both database dry-run checks completed. Review all blockers before approving ANY actual migration.' -ForegroundColor Green
