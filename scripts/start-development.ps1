$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$adminPath = Join-Path $repoRoot "admin"
$posPath = Join-Path $repoRoot "pos"
$backendProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$sdkCheckScript = Join-Path $PSScriptRoot "assert-dotnet-sdk.ps1"

function Resolve-PowerShellExecutable {
    if (Get-Command pwsh -ErrorAction SilentlyContinue) {
        return "pwsh"
    }
    return "powershell"
}

if (-not (Test-Path (Join-Path $repoRoot ".env"))) {
    throw "Missing repository .env file. Run .\scripts\setup-project.ps1 first."
}
if (-not (Test-Path $sdkCheckScript)) {
    throw "Missing SDK prerequisite checker: $sdkCheckScript"
}
& $sdkCheckScript -RepositoryRoot $repoRoot.Path | Out-Null
if (-not (Get-Command node -ErrorAction SilentlyContinue) -or
    -not (Get-Command npm -ErrorAction SilentlyContinue)) {
    throw "Node.js and npm are required for the Admin and POS frontends."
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

$backendCommand = @"
Set-Location '$escapedRepoRoot'
dotnet run --project '$escapedBackendProject' --launch-profile https
"@

$adminCommand = @"
Set-Location '$escapedAdminPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'Admin dependency installation failed.' }
npm run dev
"@

$posCommand = @"
Set-Location '$escapedPosPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'POS dependency installation failed.' }
npm run dev
"@

Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $backendCommand)
Start-Sleep -Seconds 2
Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $adminCommand)
Start-Sleep -Seconds 1
Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $posCommand)

Write-Host "Salon development servers started in separate terminals."
Write-Host "The visible brand switches to the active salon name/logo stored in the database."
Write-Host "Admin:   http://localhost:5173"
Write-Host "POS:     http://localhost:5174"
Write-Host "Backend: https://localhost:7001"
