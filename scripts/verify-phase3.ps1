param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken = $env:KAIFAC_SMOKE_ACCESS_TOKEN,
    [string]$BranchId = $env:KAIFAC_SMOKE_BRANCH_ID,
    [ValidateRange(1, 31)]
    [int]$SearchDays = 14,
    [switch]$AllowUntrustedCertificate,
    [switch]$SkipBackendBuild,
    [switch]$SkipAdminBuild,
    [switch]$SkipApiSmoke
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$backendProject = Join-Path $repoRoot "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"
$adminDirectory = Join-Path $repoRoot "admin"
$apiSmokeScript = Join-Path $PSScriptRoot "test-phase3-appointments.ps1"

function Invoke-CheckedCommand {
    param(
        [string]$Label,
        [scriptblock]$Command
    )

    Write-Host ""
    Write-Host "==> $Label" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Label failed with exit code $LASTEXITCODE."
    }
    Write-Host "PASS: $Label" -ForegroundColor Green
}

try {
    if (-not $SkipBackendBuild) {
        Invoke-CheckedCommand -Label "Backend Release build" -Command {
            dotnet build $backendProject --configuration Release
        }
    }

    if (-not $SkipAdminBuild) {
        Push-Location $adminDirectory
        try {
            Invoke-CheckedCommand -Label "Admin production build" -Command {
                npm run build
            }
        }
        finally {
            Pop-Location
        }
    }

    if (-not $SkipApiSmoke) {
        if (-not (Test-Path $apiSmokeScript)) {
            throw "API smoke runner was not found: $apiSmokeScript"
        }

        $smokeParameters = @{
            BaseUrl = $BaseUrl
            AccessToken = $AccessToken
            SearchDays = $SearchDays
        }
        if (-not [string]::IsNullOrWhiteSpace($BranchId)) {
            $smokeParameters.BranchId = $BranchId
        }
        if ($AllowUntrustedCertificate) {
            $smokeParameters.AllowUntrustedCertificate = $true
        }

        & $apiSmokeScript @smokeParameters
        if ($LASTEXITCODE -ne 0) {
            throw "Phase 3 API smoke runner failed with exit code $LASTEXITCODE."
        }
    }

    Write-Host ""
    Write-Host "Phase 3 verification passed." -ForegroundColor Green
}
catch {
    Write-Host ""
    Write-Host "Phase 3 verification failed." -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
