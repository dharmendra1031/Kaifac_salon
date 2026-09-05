[CmdletBinding()]
param(
    [switch]$ValidateOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$adminPath = Join-Path $repoRoot "admin"
$posPath = Join-Path $repoRoot "pos"
$backendProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$infrastructureProject = Join-Path $repoRoot "backend/src/Salon.Infrastructure/Salon.Infrastructure.csproj"
$sdkCheckScript = Join-Path $PSScriptRoot "assert-dotnet-sdk.ps1"
$setupScript = Join-Path $PSScriptRoot "setup-project.ps1"
$backendHealthUrl = "http://localhost:5001/health/ready"
$adminUrl = "http://localhost:5173"
$posUrl = "http://localhost:5174"

function Resolve-PowerShellExecutable {
    if (Get-Command pwsh -ErrorAction SilentlyContinue) {
        return "pwsh"
    }
    return "powershell"
}

function Test-UrlReady {
    param([Parameter(Mandatory = $true)][string]$Url)

    try {
        $response = Invoke-WebRequest -Uri $Url -Method Get -TimeoutSec 2
        return $response.StatusCode -ge 200 -and $response.StatusCode -lt 500
    }
    catch {
        return $false
    }
}

function Wait-ForUrl {
    param(
        [Parameter(Mandatory = $true)][string]$Url,
        [Parameter(Mandatory = $true)][string]$Name,
        [int]$Attempts = 45
    )

    for ($attempt = 1; $attempt -le $Attempts; $attempt++) {
        if (Test-UrlReady -Url $Url) {
            Write-Host "PASS: $Name is ready." -ForegroundColor Green
            return
        }
        Start-Sleep -Seconds 1
    }

    throw "$Name did not become ready. Check its terminal for the first startup error."
}

foreach ($requiredPath in @(
    $backendProject,
    $infrastructureProject,
    $sdkCheckScript,
    $setupScript,
    (Join-Path $adminPath "package.json"),
    (Join-Path $posPath "package.json")
)) {
    if (-not (Test-Path $requiredPath)) {
        throw "Required development file was not found: $requiredPath"
    }
}

foreach ($requiredCommand in @("dotnet", "node", "npm")) {
    if (-not (Get-Command $requiredCommand -ErrorAction SilentlyContinue)) {
        throw "Required command '$requiredCommand' was not found in PATH."
    }
}

& $sdkCheckScript -RepositoryRoot $repoRoot.Path | Out-Null

if ($ValidateOnly) {
    Write-Host "PASS: Development startup prerequisites are valid." -ForegroundColor Green
    return
}

if (-not (Test-Path (Join-Path $repoRoot ".env"))) {
    Write-Host "Fresh checkout detected. Running the one-time developer setup first." -ForegroundColor Cyan
    & $setupScript
}
$adminEnvironmentFile = Join-Path $adminPath ".env"
if (-not (Test-Path $adminEnvironmentFile)) {
    Copy-Item (Join-Path $adminPath ".env.example") $adminEnvironmentFile
    Write-Host "Created admin/.env from admin/.env.example."
}

$posEnvironmentFile = Join-Path $posPath ".env"
if (-not (Test-Path $posEnvironmentFile)) {
    Copy-Item (Join-Path $posPath ".env.example") $posEnvironmentFile
    Write-Host "Created pos/.env from pos/.env.example."
}

$powerShellExecutable = Resolve-PowerShellExecutable
$escapedRepoRoot = $repoRoot.Path.Replace("'", "''")
$escapedAdminPath = $adminPath.Replace("'", "''")
$escapedPosPath = $posPath.Replace("'", "''")
$escapedBackendProject = $backendProject.Replace("'", "''")
$escapedInfrastructureProject = $infrastructureProject.Replace("'", "''")

$backendCommand = @"
Set-Location '$escapedRepoRoot'
dotnet ef database update --project '$escapedInfrastructureProject' --startup-project '$escapedBackendProject'
if (`$LASTEXITCODE -ne 0) { throw 'Database migration failed.' }
dotnet run --project '$escapedBackendProject' --launch-profile https
if (`$LASTEXITCODE -ne 0) { throw 'Backend startup failed.' }
"@

$adminCommand = @"
Set-Location '$escapedAdminPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'Admin dependency installation failed.' }
npm run dev
if (`$LASTEXITCODE -ne 0) { throw 'Admin startup failed.' }
"@

$posCommand = @"
Set-Location '$escapedPosPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'POS dependency installation failed.' }
npm run dev
if (`$LASTEXITCODE -ne 0) { throw 'POS startup failed.' }
"@

if (Test-UrlReady -Url $backendHealthUrl) {
    Write-Host "Backend is already running and database-ready." -ForegroundColor Green
}
else {
    Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $backendCommand)
    Wait-ForUrl -Url $backendHealthUrl -Name "Backend/API"
}

if (Test-UrlReady -Url $adminUrl) {
    Write-Host "Admin is already running." -ForegroundColor Green
}
else {
    Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $adminCommand)
}

if (Test-UrlReady -Url $posUrl) {
    Write-Host "POS is already running." -ForegroundColor Green
}
else {
    Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $posCommand)
}

Wait-ForUrl -Url $adminUrl -Name "Admin"
Wait-ForUrl -Url $posUrl -Name "POS"

Write-Host ""
Write-Host "Salon Admin + POS development stack is ready." -ForegroundColor Green
Write-Host "The visible brand switches to the active salon name/logo stored in the database."
Write-Host "Admin:   $adminUrl"
Write-Host "POS:     $posUrl"
Write-Host "Backend: https://localhost:7001"
Write-Host "Health:  $backendHealthUrl"
