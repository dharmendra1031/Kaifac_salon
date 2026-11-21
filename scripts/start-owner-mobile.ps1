[CmdletBinding()]
param(
    [string]$DeviceId,
    [string]$ApiBaseUrl
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$ownerAppPath = Join-Path $repoRoot 'apps/salon_owner'

if (-not (Get-Command flutter -ErrorAction SilentlyContinue)) {
    throw 'Flutter is required in PATH.'
}

if ([string]::IsNullOrWhiteSpace($ApiBaseUrl)) {
    $wifiAddresses = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction Stop |
        Where-Object {
            $_.InterfaceAlias -match 'Wi-Fi|Wireless|WLAN' -and
            $_.IPAddress -notlike '169.254.*' -and
            $_.IPAddress -ne '127.0.0.1'
        })
    if ($wifiAddresses.Count -ne 1) {
        throw 'Could not identify one Wi-Fi IPv4 address. Pass -ApiBaseUrl http://YOUR-PC-IP:5001.'
    }
    $ApiBaseUrl = "http://$($wifiAddresses[0].IPAddress):5001"
}

$ApiBaseUrl = $ApiBaseUrl.Trim().TrimEnd('/')
$uri = $null
if (-not [Uri]::TryCreate($ApiBaseUrl, [UriKind]::Absolute, [ref]$uri) -or
    $uri.Scheme -notin @('http', 'https') -or $uri.AbsolutePath -ne '/') {
    throw 'ApiBaseUrl must be an HTTP(S) origin without /api, for example http://192.168.1.10:5001.'
}

try {
    Invoke-WebRequest -Uri "$ApiBaseUrl/health/ready" -UseBasicParsing -TimeoutSec 7 | Out-Null
}
catch {
    throw "Backend is not ready at $ApiBaseUrl. Start the backend and connect the phone to the same Wi-Fi. $($_.Exception.Message)"
}

$flutterArguments = @('run', "--dart-define=API_BASE_URL=$ApiBaseUrl")
if (-not [string]::IsNullOrWhiteSpace($DeviceId)) {
    $flutterArguments += @('-d', $DeviceId.Trim())
}

Write-Host "Owner app API: $ApiBaseUrl"
Push-Location $ownerAppPath
try {
    & flutter @flutterArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Flutter exited with code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
