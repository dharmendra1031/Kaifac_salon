[CmdletBinding()]
param(
    [switch]$IncludeBrowserTests,
    [switch]$IncludeFlutter
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$backendProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$backendTestProject = Join-Path $repoRoot "backend/tests/Salon.Application.Tests/Salon.Application.Tests.csproj"
$adminPath = Join-Path $repoRoot "admin"
$posPath = Join-Path $repoRoot "pos"
$flutterApps = @(
    (Join-Path $repoRoot "apps/salon_customer"),
    (Join-Path $repoRoot "apps/salon_owner")
)

function Assert-Command {
    param([Parameter(Mandatory = $true)][string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Description
    )

    Write-Host ""
    Write-Host "==> $Description" -ForegroundColor Cyan
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }

    Write-Host "PASS: $Description" -ForegroundColor Green
}

function Invoke-FrontendVerification {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Name
    )

    Push-Location $Path
    try {
        if (Test-Path "package-lock.json") {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("ci") -Description "$Name dependency install"
        }
        else {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("install") -Description "$Name dependency install"
        }

        Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "check") -Description "$Name lint and production build"

        if ($IncludeBrowserTests) {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "test:e2e") -Description "$Name Playwright tests"
        }
    }
    finally {
        Pop-Location
    }
}

function Invoke-FlutterVerification {
    Assert-Command -Name "flutter"

    foreach ($appPath in $flutterApps) {
        $appName = Split-Path $appPath -Leaf
        Push-Location $appPath
        try {
            Invoke-CheckedCommand -Executable "flutter" -Arguments @("pub", "get") -Description "$appName package restore"
            Invoke-CheckedCommand -Executable "flutter" -Arguments @("analyze") -Description "$appName static analysis"

            $testFiles = @(
                Get-ChildItem -Path "test" -Filter "*.dart" -Recurse -ErrorAction SilentlyContinue
            )
            if ($testFiles.Count -gt 0) {
                Invoke-CheckedCommand -Executable "flutter" -Arguments @("test") -Description "$appName tests"
            }

            Invoke-CheckedCommand -Executable "flutter" -Arguments @("build", "web", "--debug") -Description "$appName web debug build"
        }
        finally {
            Pop-Location
        }
    }
}

Assert-Command -Name "dotnet"
Assert-Command -Name "node"
Assert-Command -Name "npm"

Push-Location $repoRoot
try {
    Invoke-CheckedCommand -Executable "node" -Arguments @("scripts/audit-code-structure.mjs") -Description "Code structure audit"
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @("restore", $backendProject) -Description "Backend API package restore"
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @("restore", $backendTestProject) -Description "Backend test package restore"
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @(
        "build",
        $backendProject,
        "--configuration", "Release",
        "--no-restore",
        "--disable-build-servers",
        "--maxcpucount:1",
        "-p:UseSharedCompilation=false"
    ) -Description "Backend Release build"
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @(
        "test",
        $backendTestProject,
        "--configuration", "Release",
        "--no-restore"
    ) -Description "Backend application tests"

    Invoke-FrontendVerification -Path $adminPath -Name "Admin"
    Invoke-FrontendVerification -Path $posPath -Name "POS"

    if ($IncludeFlutter) {
        Invoke-FlutterVerification
    }

    Write-Host ""
    Write-Host "Development verification completed successfully." -ForegroundColor Green
    if (-not $IncludeBrowserTests) {
        Write-Host "Playwright tests were skipped. Use -IncludeBrowserTests to run them." -ForegroundColor Yellow
    }
    if (-not $IncludeFlutter) {
        Write-Host "Flutter verification was skipped. Use -IncludeFlutter to run it." -ForegroundColor Yellow
    }
}
finally {
    Pop-Location
}
