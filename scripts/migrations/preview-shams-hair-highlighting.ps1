#Requires -Version 5.1
<#
.SYNOPSIS
    Isolated, read-only preview of precisely Shams Hair Highlighting 75 -> 7.
.DESCRIPTION
    Does not change the repo, either original salon DB, or the audit clone.
    Inserts a session-local, read-only scope before the existing transaction
    and ALWAYS executes the consolidation with Apply=0 (ROLLBACK).
    A global Apply=1 is forbidden because 12 other Shams groups are blocked.
.EXAMPLE
    .\scripts\migrations\preview-shams-hair-highlighting.ps1
#>
[CmdletBinding()]
param(
    [string]$Server = '(localdb)\MSSQLLocalDB'
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$sourcePath = Join-Path $PSScriptRoot 'consolidate-equivalent-services.sql'
if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) {
    throw "Required migration SQL missing: $sourcePath"
}
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    throw 'sqlcmd is missing from PATH.'
}

$source = Get-Content -LiteralPath $sourcePath -Raw
if (-not $source.Contains("SESSION_CONTEXT(N'SalonMergeTargetServiceId')") -or
    -not $source.Contains("@SelectedMergeTargetId <> 7") -or
    -not $source.Contains('IF @Apply = 0') -or
    -not $source.Contains('    ROLLBACK;') -or
    -not $source.Contains("IF EXISTS (SELECT 1 FROM #Blocked)")) {
    throw 'Scope or rollback guard differs from audited implementation. Refusing to run.'
}

$homeDocs = [Environment]::GetFolderPath('MyDocuments')
if ([string]::IsNullOrWhiteSpace($homeDocs)) {
    $homeDocs = $env:USERPROFILE
}
$outputDir = Join-Path $homeDocs ('SalonShamsHairHighlightingPreview-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$combined = Join-Path $outputDir 'shams-hair-highlighting-preview.sql'
$report = Join-Path $outputDir 'shams-hair-highlighting-preview.txt'

# The scoped SQL targets only Shams 7/75, branch 4; the context value cannot
# be overwritten for the rest of this SQL Server session. No temp DBs are made.
$preamble = @'
:ON ERROR EXIT
EXEC sys.sp_set_session_context
    @key = N'SalonMergeTargetServiceId', @value = 7, @read_only = 1;

'@
$encoding = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($combined, $preamble + $source, $encoding)

# Deliberately no user-supplied Apply parameter and no Apply=1 path.
& sqlcmd -S $Server -d 'saloonshams_Audit_Merge' -E -b -W -w 4096 -i $combined -v 'Apply=0' -o $report
if ($LASTEXITCODE -ne 0) {
    throw "Scoped dry run failed. Inspect the report at $report; do not attempt a migration."
}

$result = Get-Content -LiteralPath $report -Raw
if ($result -notmatch '(?m)^saloonshams_Audit_Merge\s+1\s+0\s+1\s+0\s+0\s+2\s+0\s*$' -or
    $result -notmatch '(?m)^1\s+Hair Highlighting\s+75\s+7\s+4\s+1\.0000\s+1\.0000\s*$') {
    throw "The exact V3 candidate/skill/price results are not reproduced. Inspect $report. No updates were applied."
}

Write-Host 'Verified: Shams Hair Highlighting 75 -> 7, branch 4, two skills, no blockers.' -ForegroundColor Green
Write-Host 'Preview used Apply=0; transaction ROLLBACK completed.' -ForegroundColor Green
Write-Host "Full SQL results: $report"
