[CmdletBinding()]
param(
    [switch]$ValidateOnly,
    [switch]$Restart,
    [ValidateRange(1, 65535)][int]$AdminPort = 5173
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
$adminUrl = "http://localhost:$AdminPort"
$posUrl = "http://localhost:5174"
$startedProcesses = @{}

function Resolve-PowerShellExecutable {
    if (Get-Command pwsh -ErrorAction SilentlyContinue) {
        return "pwsh"
    }
    return "powershell"
}

function Test-UrlReady {
    param([Parameter(Mandatory = $true)][string]$Url, [string]$ExpectedTitle)

    try {
        $probeUrl = $Url.Replace('://localhost:', '://127.0.0.1:')
        $response = Invoke-WebRequest -Uri $probeUrl -Method Get -UseBasicParsing -TimeoutSec 2
        return $response.StatusCode -eq 200 -and (-not $ExpectedTitle -or $response.Content.Contains("<title>$ExpectedTitle</title>"))
    }
    catch {
        return $false
    }
}

function Wait-ForUrl {
    param(
        [Parameter(Mandatory = $true)][string]$Url,
        [Parameter(Mandatory = $true)][string]$Name,
        [string]$ExpectedTitle,
        [int]$Attempts = 120
    )

    for ($attempt = 1; $attempt -le $Attempts; $attempt++) {
        if (Test-UrlReady -Url $Url -ExpectedTitle $ExpectedTitle) {
            Write-Host "PASS: $Name is ready." -ForegroundColor Green
            return
        }
        if ($startedProcesses.ContainsKey($Name) -and $startedProcesses[$Name].Process.HasExited) {
            throw "$Name exited during startup. See $($startedProcesses[$Name].LogPath) and $($startedProcesses[$Name].ErrorLogPath)."
        }
        Start-Sleep -Seconds 1
    }

    if ($startedProcesses.ContainsKey($Name)) {
        throw "$Name did not become ready at $Url. See $($startedProcesses[$Name].LogPath) and $($startedProcesses[$Name].ErrorLogPath)."
    }
    throw "$Name did not become ready at $Url. Check the process already listening on that port."
}

function Start-DevelopmentProcess {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$Command
    )

    $logDirectory = Join-Path $repoRoot '.artifacts/development'
    New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null
    $logName = $Name -replace '[^A-Za-z0-9_-]', '-'
    $logPath = Join-Path $logDirectory "$logName.log"
    $errorLogPath = Join-Path $logDirectory "$logName.error.log"
    $encodedCommand = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($Command))
    $process = Start-Process -FilePath $powerShellExecutable -ArgumentList @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encodedCommand
    ) -WindowStyle Hidden -PassThru -RedirectStandardOutput $logPath -RedirectStandardError $errorLogPath
    $startedProcesses[$Name] = [pscustomobject]@{
        Process = $process
        LogPath = $logPath
        ErrorLogPath = $errorLogPath
    }
    Write-Host "Starting $Name (PID $($process.Id)); log: $logPath"
}

function Restart-DevelopmentProcesses {
    $portPaths = @(
        @{ Port = $AdminPort; Path = $adminPath; Name = 'Admin' },
        @{ Port = 5174; Path = $posPath; Name = 'POS' },
        @{ Port = 5001; Path = (Join-Path $repoRoot 'backend/src/Salon.Api'); Name = 'Backend/API' },
        @{ Port = 7001; Path = (Join-Path $repoRoot 'backend/src/Salon.Api'); Name = 'Backend/API' }
    )
    $processesToStop = @{}

    # Validate every listener before stopping anything. Other projects may use these ports.
    foreach ($entry in $portPaths) {
        $listeners = @(Get-NetTCPConnection -LocalPort $entry.Port -State Listen -ErrorAction SilentlyContinue)
        foreach ($listener in $listeners) {
            $process = Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)"
            if (-not $process) {
                throw "Could not identify the process on port $($entry.Port). Restart stopped nothing."
            }
            $commandLine = [string]$process.CommandLine
            $expectedPath = [string]$entry.Path
            $isOwned = $commandLine.IndexOf($expectedPath, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and
                $(if ($entry.Name -eq 'Backend/API') {
                    $process.Name -eq 'Salon.Api.exe'
                } else {
                    $process.Name -eq 'node.exe' -and
                    $commandLine.IndexOf('vite.js', [StringComparison]::OrdinalIgnoreCase) -ge 0
                })
            if (-not $isOwned) {
                throw "Port $($entry.Port) is used by another process (PID $($listener.OwningProcess)). Restart stopped nothing."
            }
            $processesToStop[$process.ProcessId] = $process
        }
    }

    foreach ($process in $processesToStop.Values) {
        Write-Host "Stopping $($process.Name) (PID $($process.ProcessId))"
        Stop-Process -Id $process.ProcessId -ErrorAction Stop
    }

    foreach ($entry in $portPaths) {
        for ($attempt = 0; $attempt -lt 30; $attempt++) {
            if (-not (Get-NetTCPConnection -LocalPort $entry.Port -State Listen -ErrorAction SilentlyContinue)) {
                break
            }
            Start-Sleep -Seconds 1
        }
        if (Get-NetTCPConnection -LocalPort $entry.Port -State Listen -ErrorAction SilentlyContinue) {
            throw "Port $($entry.Port) did not become available after stopping the development process."
        }
    }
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
if (-not $Restart -and $AdminPort -eq 5173 -and
    (Get-NetTCPConnection -LocalPort 5173 -State Listen -ErrorAction SilentlyContinue) -and
    -not (Test-UrlReady -Url $adminUrl -ExpectedTitle "Salon Admin")) {
    $AdminPort = 5180
    $adminUrl = "http://localhost:$AdminPort"
    Write-Host "Port 5173 is occupied but does not serve Admin; using Admin port 5180." -ForegroundColor Yellow
}
if ($AdminPort -ne 5173) {
    $allowedOrigin = "http://localhost:$AdminPort"
    $configuredOrigins = Get-Content (Join-Path $repoRoot ".env") |
        Where-Object { $_ -match '^\s*Cors__AllowedOrigins__\d+\s*=' } |
        ForEach-Object { ($_ -split '=', 2)[1].Trim().Trim('"', "'") }
    if ($allowedOrigin -notin $configuredOrigins) {
        throw "Admin origin $allowedOrigin is not configured in .env. Add it to Cors__AllowedOrigins before using -AdminPort $AdminPort."
    }
}
if ($Restart) {
    Restart-DevelopmentProcesses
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
npm run dev -- --port $AdminPort --strictPort
if (`$LASTEXITCODE -ne 0) { throw 'Admin startup failed.' }
"@

$posCommand = @"
Set-Location '$escapedPosPath'
npm install --prefer-offline --no-audit --no-fund
if (`$LASTEXITCODE -ne 0) { throw 'POS dependency installation failed.' }
npm run dev
if (`$LASTEXITCODE -ne 0) { throw 'POS startup failed.' }
"@

if (Test-UrlReady -Url $adminUrl -ExpectedTitle "Salon Admin") {
    Write-Host "Admin is already running." -ForegroundColor Green
}
else {
    if (Get-NetTCPConnection -LocalPort $AdminPort -State Listen -ErrorAction SilentlyContinue) {
        throw "$adminUrl belongs to another application. Use -AdminPort with an unused port allowed by .env CORS, for example -AdminPort 5180."
    }
    Start-DevelopmentProcess -Name 'Admin' -Command $adminCommand
}

if (Test-UrlReady -Url $posUrl -ExpectedTitle "Salon POS") {
    Write-Host "POS is already running." -ForegroundColor Green
}
else {
    if (Get-NetTCPConnection -LocalPort 5174 -State Listen -ErrorAction SilentlyContinue) {
        throw "$posUrl belongs to another application. Free port 5174 before starting POS."
    }
    Start-DevelopmentProcess -Name 'POS' -Command $posCommand
}

Wait-ForUrl -Url $adminUrl -Name "Admin" -ExpectedTitle "Salon Admin"
Wait-ForUrl -Url $posUrl -Name "POS" -ExpectedTitle "Salon POS"
Start-Process $adminUrl
Start-Process $posUrl

if (Test-UrlReady -Url $backendHealthUrl) {
    Write-Host "Backend is already running and database-ready." -ForegroundColor Green
}
else {
    Start-DevelopmentProcess -Name 'Backend/API' -Command $backendCommand
}

Wait-ForUrl -Url $backendHealthUrl -Name "Backend/API"

Write-Host ""
Write-Host "Salon Admin + POS development stack is ready." -ForegroundColor Green
Write-Host "The visible brand switches to the active salon name/logo stored in the database."
Write-Host "Admin:   $adminUrl"
Write-Host "POS:     $posUrl"
Write-Host "Backend: https://localhost:7001"
Write-Host "Health:  $backendHealthUrl"
