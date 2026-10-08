[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ApiPublishPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "Required command 'dotnet' was not found in PATH."
}

$publishDirectory = (Resolve-Path -LiteralPath $ApiPublishPath -ErrorAction Stop).Path
$apiAssembly = Join-Path $publishDirectory "Salon.Api.dll"

if (-not (Test-Path -LiteralPath $apiAssembly -PathType Leaf)) {
    throw "Published API assembly was not found: $apiAssembly"
}

Push-Location $publishDirectory

try {
    Write-Host "Synchronizing foundation catalogs and OWNER permissions..." -ForegroundColor Cyan

    & dotnet $apiAssembly --seed-foundation

    if ($LASTEXITCODE -ne 0) {
        throw "Foundation synchronization failed with exit code $LASTEXITCODE."
    }

    Write-Host "PASS: Foundation catalogs and OWNER permissions are synchronized." -ForegroundColor Green
    Write-Host "Sign out and sign in again so the Admin session receives refreshed permissions." -ForegroundColor Yellow
}
finally {
    Pop-Location
}
