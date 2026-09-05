param(
    [string]$RepositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is not installed or dotnet is not available in PATH."
}

$globalJsonPath = Join-Path $RepositoryRoot "global.json"
if (-not (Test-Path $globalJsonPath)) {
    throw "global.json was not found at '$globalJsonPath'."
}

$globalJson = Get-Content $globalJsonPath -Raw | ConvertFrom-Json
$requiredVersion = [string]$globalJson.sdk.version
$rollForward = [string]$globalJson.sdk.rollForward

Push-Location $RepositoryRoot
try {
    $selectedOutput = @(& dotnet --version 2>&1)
    $selectedExitCode = $LASTEXITCODE
    if ($selectedExitCode -ne 0) {
        $installed = @(& dotnet --list-sdks 2>&1)
        $installedText = if ($installed.Count -gt 0) { $installed -join "; " } else { "none detected" }
        throw "This repository is pinned by global.json to .NET SDK $requiredVersion (rollForward=$rollForward). Install a compatible SDK. Installed SDKs: $installedText"
    }

    $selectedVersion = ($selectedOutput | Select-Object -First 1).Trim()
    if ([string]::IsNullOrWhiteSpace($selectedVersion)) {
        throw "dotnet did not report a selected SDK version. global.json requires $requiredVersion."
    }

    Write-Host "Using compatible .NET SDK $selectedVersion (global.json baseline $requiredVersion, rollForward=$rollForward)." -ForegroundColor Green
    return $selectedVersion
}
finally {
    Pop-Location
}
