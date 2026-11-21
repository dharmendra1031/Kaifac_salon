[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$BackupPath
)

# This deliberately NEVER connects to the original KeifacSalonDB to write.
# Two fresh audit databases are restored from one already verified backup.
# Retain both databases and reports for manual inspection after the rehearsal.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$backupFile = Get-Item -LiteralPath $BackupPath -ErrorAction Stop
if ($backupFile.PSIsContainer -or $backupFile.Extension -ne '.bak') {
    throw 'BackupPath must be an existing SQL Server .bak file.'
}

$server = '(localdb)\MSSQLLocalDB'
$runId = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$before = "KeifacSalonDB_Before_Audit_$runId"
$after = "KeifacSalonDB_Merge_Audit_$runId"
$reportDir = Join-Path $HOME "Documents\SalonServiceMergeRehearsals\$runId"
[void](New-Item -ItemType Directory -Path $reportDir -Force)

$restoreScript = Join-Path $PSScriptRoot 'restore-local-salon-backup.ps1'
$mergeScript = Join-Path $PSScriptRoot 'consolidate-equivalent-services.sql'
$historyScript = Join-Path $PSScriptRoot 'compare-salon-history.sql'
$branchScript = Join-Path $PSScriptRoot 'compare-service-branch-behavior.sql'

function Invoke-LoggedSqlcmd {
    param(
        [Parameter(Mandatory)][string]$Database,
        [Parameter(Mandatory)][string]$OutputName,
        [Parameter(Mandatory)][string[]]$SqlArguments
    )
    $outputFile = Join-Path $reportDir $OutputName
    & sqlcmd -S $server -d $Database -E -b -W -w 400 @SqlArguments -o $outputFile
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        Write-Host "FAILED: $outputFile" -ForegroundColor Red
        if (Test-Path -LiteralPath $outputFile) {
            Get-Content -LiteralPath $outputFile -Tail 55
        }
        throw "sqlcmd failed on $Database, exit code $code."
    }
    Write-Host "PASS: $outputFile"
}

Write-Host "Backup: $($backupFile.FullName)"
Write-Host "Baseline: $before"
Write-Host "Merge candidate: $after"
Write-Host "Reports: $reportDir"

# The restore helper checks DB-name validity, refuses existing names,
# verifies the backup and creates unique data/log files.
& $restoreScript -BackupPath $backupFile.FullName -Database $before
& $restoreScript -BackupPath $backupFile.FullName -Database $after

$preflight = @'
SET NOCOUNT ON;
IF DB_NAME() NOT LIKE N'KeifacSalonDB_Merge_Audit[_]%'
    THROW 51220, 'Wrong rehearsal candidate database.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51221, 'EF history missing.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory
               WHERE MigrationId = N'20261121120000_AddServiceReportAliases')
    THROW 51222, 'Matching EF alias migration missing in backup.', 1;
IF OBJECT_ID(N'dbo.service_report_aliases', N'U') IS NULL
    THROW 51223, 'Report alias table missing.', 1;
IF EXISTS (SELECT 1 FROM dbo.invoice_lines_temp)
    THROW 51224, 'Open POS drafts present in backup; stop and review.', 1;
IF EXISTS (SELECT 1 FROM dbo.pos_held_bills WHERE status = N'ACTIVE')
    THROW 51225, 'Active held bills present in backup; stop and review.', 1;
SELECT DB_NAME() AS candidate, N'PREFLIGHT_OK' AS status;
'@

Invoke-LoggedSqlcmd -Database $after -OutputName '01_preflight.txt' -SqlArguments @('-Q', $preflight)

# Preview again on the exact clone that will be modified (rollback only).
Invoke-LoggedSqlcmd -Database $after -OutputName '02_merge_preview.txt' -SqlArguments @(
    '-v', 'Apply=0', '-i', $mergeScript
)

# Write mode is allowed ONLY because the generic SQL itself checks the
# strictly named isolated audit database. The original database is excluded.
Invoke-LoggedSqlcmd -Database $after -OutputName '03_merge_rehearsal_apply.txt' -SqlArguments @(
    '-v', 'Apply=1', '-i', $mergeScript
)

# Financial and operational comparisons use the untouched restored baseline.
Invoke-LoggedSqlcmd -Database 'master' -OutputName '04_history_comparison.txt' -SqlArguments @(
    '-i', $historyScript, '-v', "BeforeDatabase=$before", "AfterDatabase=$after"
)
Invoke-LoggedSqlcmd -Database 'master' -OutputName '05_branch_behavior_comparison.txt' -SqlArguments @(
    '-i', $branchScript, '-v', "BeforeDatabase=$before", "AfterDatabase=$after"
)

$readback = @'
SET NOCOUNT ON;
SELECT DB_NAME() AS database_name,
       (SELECT COUNT_BIG(*) FROM dbo.service_report_aliases) AS service_report_alias_rows,
       (SELECT COUNT_BIG(*) FROM dbo.services WHERE is_active=1 AND deleted_at_utc IS NULL) AS active_service_masters,
       (SELECT COUNT_BIG(*) FROM dbo.branch_service_availability WHERE is_active=1 AND deleted_at_utc IS NULL) AS active_branch_service_assignments,
       (SELECT COUNT_BIG(*) FROM dbo.invoice_lines_temp) AS unposted_drafts,
       (SELECT COUNT_BIG(*) FROM dbo.pos_held_bills WHERE status=N'ACTIVE') AS active_held_bills;
'@
Invoke-LoggedSqlcmd -Database $after -OutputName '06_candidate_readback.txt' -SqlArguments @('-Q', $readback)

$summary = @"
REHEARSAL PASSED ALL AUTOMATED SQL CHECKS
Backup: $($backupFile.FullName)
Untouched baseline: $before
Merged candidate: $after
Reports: $reportDir

NOTE: No writes were made to original KeifacSalonDB.
NEXT GATE: review all reports and test Admin/POS/booking/report flows
against the isolated candidate before an independently approved production cutover.
"@
$summary | Set-Content -LiteralPath (Join-Path $reportDir 'SUMMARY.txt') -Encoding UTF8
Write-Host $summary -ForegroundColor Green
