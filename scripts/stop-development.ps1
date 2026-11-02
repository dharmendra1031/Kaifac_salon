[CmdletBinding()]
param(
    [ValidateRange(1, 65535)][int]$AdminPort = 5173
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

$services = @(
    @{ Name = 'Admin'; Port = $AdminPort; Path = (Join-Path $repoRoot 'admin'); ProcessName = 'node.exe' },
    @{ Name = 'POS'; Port = 5174; Path = (Join-Path $repoRoot 'pos'); ProcessName = 'node.exe' },
    @{ Name = 'Backend/API'; Port = 5001; Path = (Join-Path $repoRoot 'backend/src/Salon.Api'); ProcessName = 'Salon.Api.exe' },
    @{ Name = 'Backend/API'; Port = 7001; Path = (Join-Path $repoRoot 'backend/src/Salon.Api'); ProcessName = 'Salon.Api.exe' }
)

$processesToStop = @{}
foreach ($service in $services) {
    $listeners = @(Get-NetTCPConnection -LocalPort $service.Port -State Listen -ErrorAction SilentlyContinue)
    foreach ($listener in $listeners) {
        $process = Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)"
        if (-not $process) {
            throw "Could not identify the process on port $($service.Port). Nothing was stopped."
        }

        $commandLine = [string]$process.CommandLine
        $isOwned = $process.Name -eq $service.ProcessName -and
            $commandLine.IndexOf($service.Path, [StringComparison]::OrdinalIgnoreCase) -ge 0
        if ($service.ProcessName -eq 'node.exe') {
            $isOwned = $isOwned -and
                $commandLine.IndexOf('vite.js', [StringComparison]::OrdinalIgnoreCase) -ge 0
        }
        if (-not $isOwned) {
            throw "Port $($service.Port) is used by another process (PID $($listener.OwningProcess)). Nothing was stopped."
        }

        $processesToStop[$process.ProcessId] = $process
    }
}

if ($processesToStop.Count -eq 0) {
    Write-Host 'Admin, POS and Backend/API are already stopped.' -ForegroundColor Green
    return
}

foreach ($process in $processesToStop.Values) {
    Write-Host "Stopping $($process.Name) (PID $($process.ProcessId))"
    Stop-Process -Id $process.ProcessId -ErrorAction Stop
}

foreach ($service in $services) {
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        if (-not (Get-NetTCPConnection -LocalPort $service.Port -State Listen -ErrorAction SilentlyContinue)) {
            break
        }
        Start-Sleep -Seconds 1
    }
    if (Get-NetTCPConnection -LocalPort $service.Port -State Listen -ErrorAction SilentlyContinue) {
        throw "Port $($service.Port) is still listening after stopping the development process."
    }
}

Write-Host 'Admin, POS and Backend/API are stopped.' -ForegroundColor Green
