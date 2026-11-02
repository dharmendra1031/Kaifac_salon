[CmdletBinding()]
param(
    [ValidateRange(1, 65535)][int]$AdminPort = 5182,
    [ValidateRange(1, 65535)][int]$PosPort = 5183
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$healthUrl = 'http://127.0.0.1:5001/health/ready'

try {
    $health = Invoke-WebRequest -Uri $healthUrl -UseBasicParsing -TimeoutSec 3
    if ($health.StatusCode -ne 200) { throw 'Backend is not ready.' }
} catch {
    throw "Start the backend first, then retry. Health check failed at $healthUrl."
}

$wifiAddresses = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
    Where-Object { $_.InterfaceAlias -match 'Wi-Fi|Wireless|WLAN' -and
        $_.IPAddress -notmatch '^(127\.|169\.254\.)' })
if ($wifiAddresses.Count -ne 1) {
    throw 'Expected one active Wi-Fi IPv4 address. Check Get-NetIPAddress and select the Wi-Fi adapter.'
}
$wifiIp = $wifiAddresses[0].IPAddress
$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }
$logDirectory = Join-Path $repoRoot '.artifacts/wifi-testing'
New-Item -ItemType Directory -Force -Path $logDirectory | Out-Null

function Start-WifiFrontend {
    param([string]$Name, [string]$Path, [int]$Port)
    $url = "http://${wifiIp}:$Port"
    if (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue) {
        try {
            $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 3
            if ($response.StatusCode -eq 200 -and $response.Content.Contains("<title>Salon $Name</title>")) {
                Write-Host "$Name already available: $url" -ForegroundColor Green
                return
            }
        } catch { }
        throw "Port $Port is occupied by another application."
    }

    $escapedPath = $Path.Replace("'", "''")
    $command = @"
Set-Location '$escapedPath'
`$env:SALON_LAN_TEST = '1'
`$env:VITE_API_BASE_URL = '/'
npm run dev -- --port $Port --strictPort
if (`$LASTEXITCODE -ne 0) { throw '$Name Wi-Fi server exited.' }
"@
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    $process = Start-Process -FilePath $shell -ArgumentList @(
        '-NoProfile', '-ExecutionPolicy', 'Bypass', '-EncodedCommand', $encoded
    ) -WindowStyle Hidden -PassThru `
      -RedirectStandardOutput (Join-Path $logDirectory "$Name.log") `
      -RedirectStandardError (Join-Path $logDirectory "$Name.error.log")

    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        if ($process.HasExited) { throw "$Name server exited; check $logDirectory." }
        try {
            $response = Invoke-WebRequest -Uri $url -UseBasicParsing -TimeoutSec 2
            if ($response.StatusCode -eq 200 -and $response.Content.Contains("<title>Salon $Name</title>")) {
                Write-Host "${Name}: $url" -ForegroundColor Green
                return
            }
        } catch { }
        Start-Sleep -Seconds 1
    }
    throw "$Name did not become ready; check $logDirectory."
}

Start-WifiFrontend -Name 'Admin' -Path (Join-Path $repoRoot 'admin') -Port $AdminPort
Start-WifiFrontend -Name 'POS' -Path (Join-Path $repoRoot 'pos') -Port $PosPort
Write-Host 'Open these links on devices connected to the same Wi-Fi.' -ForegroundColor Cyan
