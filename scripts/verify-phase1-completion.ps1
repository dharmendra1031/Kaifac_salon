$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $root 'backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj'
$infrastructureProject = Join-Path $root 'backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj'

function Assert-Command([string]$Name) {
    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

Assert-Command 'dotnet'
Assert-Command 'node'
Assert-Command 'npm'
Assert-Command 'flutter'

Write-Host 'Building ASP.NET Core backend in Release mode...'
dotnet build $apiProject -c Release

Write-Host 'Checking that Phase 1 did not introduce uncommitted EF model changes...'
dotnet ef migrations has-pending-model-changes `
    --project $infrastructureProject `
    --startup-project $apiProject

Write-Host 'Verifying React Web Admin...'
Push-Location (Join-Path $root 'admin')
try {
    npm install
    npm run lint
    npm run build
}
finally {
    Pop-Location
}

Write-Host 'Bootstrapping and verifying POS and Flutter foundations...'
& (Join-Path $PSScriptRoot 'bootstrap-phase1-clients.ps1')

Write-Host 'Phase 1 static build gates completed successfully.'
Write-Host 'Run the API and browser/runtime smoke checklist before merging the pull request.'
