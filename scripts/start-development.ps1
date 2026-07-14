$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$adminPath = Join-Path $repoRoot "admin"
$backendProject = Join-Path $repoRoot "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"

function Resolve-PowerShellExecutable {
    if (Get-Command pwsh -ErrorAction SilentlyContinue) {
        return "pwsh"
    }

    return "powershell"
}

if (-not (Test-Path (Join-Path $repoRoot ".env"))) {
    throw "Missing repository .env file. Copy .env.example to .env and configure SQL Server, JWT, setup key, and CORS settings."
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK 8 or newer is required."
}

if (-not (Get-Command node -ErrorAction SilentlyContinue) -or
    -not (Get-Command npm -ErrorAction SilentlyContinue)) {
    throw "Node.js and npm are required for the admin frontend."
}

$adminEnvironmentFile = Join-Path $adminPath ".env"
if (-not (Test-Path $adminEnvironmentFile)) {
    Copy-Item (Join-Path $adminPath ".env.example") $adminEnvironmentFile
    Write-Host "Created admin/.env from admin/.env.example."
}

$powerShellExecutable = Resolve-PowerShellExecutable
$escapedRepoRoot = $repoRoot.Path.Replace("'", "''")
$escapedAdminPath = $adminPath.Replace("'", "''")
$escapedBackendProject = $backendProject.Replace("'", "''")

$backendCommand = @"
Set-Location '$escapedRepoRoot'
dotnet run --project '$escapedBackendProject' --launch-profile https
"@

$frontendCommand = @"
Set-Location '$escapedAdminPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'Admin dependency installation failed.' }
npm run dev
"@

Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $backendCommand)
Start-Sleep -Seconds 2
Start-Process $powerShellExecutable -ArgumentList @("-NoExit", "-Command", $frontendCommand)

Write-Host "Kaifac development servers started in separate terminals."
Write-Host "Admin:   http://localhost:5173"
Write-Host "Backend: https://localhost:7001"
