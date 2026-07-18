param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken = $env:KAIFAC_SMOKE_ACCESS_TOKEN,
    [string]$BranchId = $env:KAIFAC_SMOKE_BRANCH_ID,
    [switch]$AllowUntrustedCertificate,
    [switch]$IncludeMigrationCheck,
    [switch]$SkipRuntime
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root 'backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj'
$infrastructureProject = Join-Path $root 'backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj'
$adminDirectory = Join-Path $root 'admin'
$runtimeScript = Join-Path $PSScriptRoot 'test-phase4-inventory-purchase.ps1'

function Assert-Command([string]$Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

function Invoke-Checked(
    [string]$Command,
    [string[]]$Arguments,
    [string]$Description
) {
    Write-Host "`n==> $Description" -ForegroundColor Cyan
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
    Write-Host "PASS: $Description" -ForegroundColor Green
}

function Install-NodeDependencies {
    if (Test-Path 'package-lock.json') {
        Invoke-Checked 'npm' @('ci') 'Admin dependency restore'
    }
    else {
        Invoke-Checked 'npm' @('install') 'Admin dependency restore'
    }
}

Assert-Command 'dotnet'
Assert-Command 'node'
Assert-Command 'npm'

Invoke-Checked 'dotnet' @('build', $apiProject, '--configuration', 'Release') 'Backend Release build'

if ($IncludeMigrationCheck) {
    Invoke-Checked 'dotnet' @('ef', '--version') 'Entity Framework CLI availability check'
    Invoke-Checked 'dotnet' @(
        'ef',
        'migrations',
        'has-pending-model-changes',
        '--configuration',
        'Release',
        '--project',
        $infrastructureProject,
        '--startup-project',
        $apiProject,
        '--context',
        'KaifacSalonDbContext'
    ) 'EF pending-model verification'
}
else {
    Write-Warning 'Migration/model verification was skipped because the Phase 4 migration is intentionally deferred. Use -IncludeMigrationCheck only after the reviewed Phase 4 migration is generated.'
}

Push-Location $adminDirectory
try {
    Install-NodeDependencies
    Invoke-Checked 'npm' @('run', 'lint') 'Admin lint'
    Invoke-Checked 'npm' @('run', 'build') 'Admin production build'
}
finally {
    Pop-Location
}

if ($SkipRuntime) {
    Write-Warning 'Runtime smoke verification was skipped by -SkipRuntime.'
}
elseif ([string]::IsNullOrWhiteSpace($AccessToken)) {
    Write-Warning 'Runtime smoke verification was skipped because no access token was supplied. Set KAIFAC_SMOKE_ACCESS_TOKEN or pass -AccessToken.'
}
else {
    $runtimeArguments = @(
        '-NoProfile',
        '-ExecutionPolicy',
        'Bypass',
        '-File',
        $runtimeScript,
        '-BaseUrl',
        $BaseUrl,
        '-AccessToken',
        $AccessToken
    )
    if (-not [string]::IsNullOrWhiteSpace($BranchId)) {
        $runtimeArguments += @('-BranchId', $BranchId)
    }
    if ($AllowUntrustedCertificate) {
        $runtimeArguments += '-AllowUntrustedCertificate'
    }

    $powerShellHost = (Get-Process -Id $PID).Path
    Invoke-Checked $powerShellHost $runtimeArguments 'Phase 4 runtime smoke suite'
}

Write-Host "`nPhase 4 non-migration verification gates completed." -ForegroundColor Green
Write-Host 'Complete the browser regression checklist before moving the PR out of draft.'
