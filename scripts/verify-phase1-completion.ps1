$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root 'backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj'
$infrastructureProject = Join-Path $root 'backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj'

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
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }
}

function Install-NodeDependencies {
    if (Test-Path 'package-lock.json') {
        Invoke-Checked 'npm' @('ci') 'npm ci'
    }
    else {
        Invoke-Checked 'npm' @('install') 'npm install'
    }
}

Assert-Command 'dotnet'
Assert-Command 'node'
Assert-Command 'npm'
Assert-Command 'flutter'

Invoke-Checked 'dotnet' @('ef', '--version') 'Entity Framework CLI availability check'

Write-Host 'Building ASP.NET Core backend in Release mode...'
Invoke-Checked 'dotnet' @('build', $apiProject, '-c', 'Release') 'Backend Release build'

Write-Host 'Checking that Phase 1 did not introduce uncommitted EF model changes...'
Invoke-Checked 'dotnet' @(
    'ef',
    'migrations',
    'has-pending-model-changes',
    '--project',
    $infrastructureProject,
    '--startup-project',
    $apiProject
) 'EF pending-model check'

Write-Host 'Verifying React Web Admin...'
Push-Location (Join-Path $root 'admin')
try {
    Install-NodeDependencies
    Invoke-Checked 'npm' @('run', 'lint') 'Admin lint'
    Invoke-Checked 'npm' @('run', 'build') 'Admin production build'
}
finally {
    Pop-Location
}

Write-Host 'Bootstrapping and verifying POS and Flutter foundations...'
& (Join-Path $PSScriptRoot 'bootstrap-phase1-clients.ps1')
if ($LASTEXITCODE -ne 0) {
    throw "Client bootstrap verification failed with exit code $LASTEXITCODE."
}

Write-Host 'Phase 1 static build gates completed successfully.'
Write-Host 'Run the API and browser/runtime smoke checklist before merging the pull request.'
