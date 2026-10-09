[CmdletBinding()]
param(
    [switch]$IncludeBrowserTests,
    [switch]$IncludeFlutter
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$backendProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$adminPath = Join-Path $repoRoot "admin"
$posPath = Join-Path $repoRoot "pos"
$npmExecutable = if (Get-Command "npm.cmd" -ErrorAction SilentlyContinue) { "npm.cmd" } else { "npm" }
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
    # Native tools such as npm can write non-fatal warnings to stderr. Their exit
    # code, rather than the output stream used, determines whether the step failed.
    $nativeErrorPreferenceWasSet = Test-Path variable:PSNativeCommandUseErrorActionPreference
    $previousErrorPreference = $ErrorActionPreference
    if ($nativeErrorPreferenceWasSet) {
        $previousNativeErrorPreference = $PSNativeCommandUseErrorActionPreference
        $PSNativeCommandUseErrorActionPreference = $false
    }

    try {
        $ErrorActionPreference = "Continue"
        & $Executable @Arguments
        $nativeExitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousErrorPreference
        if ($nativeErrorPreferenceWasSet) {
            $PSNativeCommandUseErrorActionPreference = $previousNativeErrorPreference
        }
    }

    if ($nativeExitCode -ne 0) {
        throw "$Description failed with exit code $nativeExitCode."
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
        if (Test-Path "node_modules") {
            Invoke-CheckedCommand -Executable $npmExecutable -Arguments @(
                "install", "--prefer-offline", "--no-audit", "--no-fund"
            ) -Description "$Name dependency check"
        }
        elseif (Test-Path "package-lock.json") {
            Invoke-CheckedCommand -Executable $npmExecutable -Arguments @("ci") -Description "$Name dependency install"
        }
        else {
            Invoke-CheckedCommand -Executable $npmExecutable -Arguments @("install") -Description "$Name dependency install"
        }

        Invoke-CheckedCommand -Executable $npmExecutable -Arguments @("run", "check") -Description "$Name lint and production build"
        Invoke-CheckedCommand -Executable $npmExecutable -Arguments @("run", "test:unit") -Description "$Name unit regression tests"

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
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @(
        "build",
        $backendProject,
        "--configuration", "Release",
        "--no-restore",
        "--disable-build-servers",
        "--maxcpucount:1",
        "-p:UseSharedCompilation=false"
    ) -Description "Backend Release build"
    Invoke-FrontendVerification -Path $adminPath -Name "Admin"
    Invoke-FrontendVerification -Path $posPath -Name "POS"

    if ($IncludeBrowserTests) {
        Write-Host ""
        Write-Warning "Automated Playwright suites are not configured in Admin or POS yet. Run the documented manual browser smoke checklist after starting the stack."
    }

    if ($IncludeFlutter) {
        Invoke-FlutterVerification
    }

    Write-Host ""
    Write-Host "Development verification completed successfully." -ForegroundColor Green
    if (-not $IncludeFlutter) {
        Write-Host "Flutter verification was skipped. Use -IncludeFlutter to run it." -ForegroundColor Yellow
    }
}
finally {
    Pop-Location
}
