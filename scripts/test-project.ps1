[CmdletBinding()]
param(
    [ValidateSet("Quick", "Full")]
    [string]$Mode = "Quick",

    [string]$ReportPath = ".artifacts/test-results/latest.json"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$npmExecutable = if (Get-Command "npm.cmd" -ErrorAction SilentlyContinue) { "npm.cmd" } else { "npm" }
$powerShellExecutable = if (Get-Command "pwsh" -ErrorAction SilentlyContinue) { "pwsh" } else { "powershell.exe" }
$checks = New-Object "System.Collections.Generic.List[object]"
$hasFailures = $false

function Invoke-TestStep {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $true)][string[]]$Arguments
    )

    Write-Host ""
    Write-Host "==> $Name" -ForegroundColor Cyan
    $entry = [ordered]@{
        name = $Name
        status = "NOT_TESTED"
        detail = ""
    }

    try {
        # A native tool may write a harmless warning to stderr; its exit code is authoritative.
        $previousErrorAction = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try {
            & $Executable @Arguments
            $exitCode = $LASTEXITCODE
        }
        finally {
            $ErrorActionPreference = $previousErrorAction
        }

        if ($exitCode -ne 0) {
            throw "$Executable exited with code $exitCode."
        }

        $entry.status = "PASS"
        Write-Host "PASS: $Name" -ForegroundColor Green
    }
    catch {
        $entry.status = "FAIL"
        $entry.detail = $_.Exception.Message
        $script:hasFailures = $true
        Write-Host "FAIL: $Name - $($entry.detail)" -ForegroundColor Red
    }

    $script:checks.Add([pscustomobject]$entry)
}

function Add-NotTested {
    param([Parameter(Mandatory = $true)][string]$Name)
    $script:checks.Add([pscustomobject][ordered]@{
        name = $Name
        status = "NOT_TESTED"
        detail = "Not implemented in the current automated test suite."
    })
}

Push-Location $repoRoot
try {
    if ($Mode -eq "Quick") {
        Invoke-TestStep -Name "Code structure audit" -Executable "node" -Arguments @(
            "scripts/audit-code-structure.mjs"
        )

        Invoke-TestStep -Name "Admin unit regression tests" -Executable $npmExecutable -Arguments @(
            "--prefix", (Join-Path $repoRoot "admin"), "run", "test:unit"
        )

        Invoke-TestStep -Name "POS unit regression tests" -Executable $npmExecutable -Arguments @(
            "--prefix", (Join-Path $repoRoot "pos"), "run", "test:unit"
        )

        Add-NotTested "Backend Release build (run -Mode Full)"
        Add-NotTested "Admin and POS production build (run -Mode Full)"
    }
    else {
        Invoke-TestStep -Name "Existing full build, lint, CSS and unit verification" -Executable $powerShellExecutable -Arguments @(
            "-NoProfile", "-ExecutionPolicy", "Bypass", "-File",
            (Join-Path $PSScriptRoot "verify-development.ps1")
        )
    }

    # These must stay NOT_TESTED until a real isolated test environment and suites exist.
    Add-NotTested "Backend API and SQL integration regression"
    Add-NotTested "Admin and POS browser end-to-end regression"
    Add-NotTested "All business workflows and RDLC rendering"
    Add-NotTested "Changed-file impact selection"
}
finally {
    Pop-Location

    $outputPath = if ([System.IO.Path]::IsPathRooted($ReportPath)) {
        $ReportPath
    }
    else {
        Join-Path $repoRoot $ReportPath
    }

    $outputDirectory = Split-Path -Parent $outputPath
    if (-not (Test-Path $outputDirectory)) {
        New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
    }

    $report = [ordered]@{
        generatedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
        mode = $Mode
        scope = "Phase 1 baseline only; this is not full end-to-end regression certification."
        results = @($checks.ToArray())
    }

    $report | ConvertTo-Json -Depth 6 | Set-Content -Path $outputPath -Encoding UTF8

    $passed = @($checks | Where-Object { $_.status -eq "PASS" }).Count
    $failed = @($checks | Where-Object { $_.status -eq "FAIL" }).Count
    $notTested = @($checks | Where-Object { $_.status -eq "NOT_TESTED" }).Count

    Write-Host ""
    Write-Host "Testing report: $outputPath"
    Write-Host "PASS=$passed FAIL=$failed NOT_TESTED=$notTested"
}

if ($hasFailures) {
    exit 1
}
