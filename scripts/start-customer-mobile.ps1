param(
    [string]$ApiBaseUrl,
    [string]$DeviceId,
    [switch]$EnableNetworkLogs,
    [switch]$AndroidEmulator
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$customerAppPath = Join-Path $repoRoot "apps/salon_customer"

if (-not (Get-Command flutter -ErrorAction SilentlyContinue)) {
    throw "Flutter is required and must be available in PATH."
}

function Get-PreferredLanIPv4 {
    try {
        $interfaces = [System.Net.NetworkInformation.NetworkInterface]::GetAllNetworkInterfaces() |
            Where-Object {
                $_.OperationalStatus -eq [System.Net.NetworkInformation.OperationalStatus]::Up -and
                $_.NetworkInterfaceType -ne [System.Net.NetworkInformation.NetworkInterfaceType]::Loopback -and
                $_.NetworkInterfaceType -ne [System.Net.NetworkInformation.NetworkInterfaceType]::Tunnel
            }

        foreach ($interface in $interfaces) {
            $properties = $interface.GetIPProperties()
            $hasGateway = $properties.GatewayAddresses.Count -gt 0
            if (-not $hasGateway) { continue }

            foreach ($address in $properties.UnicastAddresses) {
                if ($address.Address.AddressFamily -ne [System.Net.Sockets.AddressFamily]::InterNetwork) {
                    continue
                }

                $ip = $address.Address.IPAddressToString
                if ($ip -and $ip -ne "127.0.0.1" -and -not $ip.StartsWith("169.254.")) {
                    return $ip
                }
            }
        }
    }
    catch {
        return $null
    }

    return $null
}

if ([string]::IsNullOrWhiteSpace($ApiBaseUrl)) {
    if ($AndroidEmulator.IsPresent) {
        $ApiBaseUrl = "http://10.0.2.2:5001"
    }
    else {
        $lanIp = Get-PreferredLanIPv4
        if ([string]::IsNullOrWhiteSpace($lanIp)) {
            throw "Unable to detect the PC LAN IPv4 address. Pass -ApiBaseUrl http://YOUR-PC-IP:5001 explicitly."
        }

        $ApiBaseUrl = "http://${lanIp}:5001"
    }
}

$ApiBaseUrl = $ApiBaseUrl.Trim().TrimEnd('/')
$parsedApiBaseUrl = $null
if (-not [Uri]::TryCreate($ApiBaseUrl, [UriKind]::Absolute, [ref]$parsedApiBaseUrl) -or
    $parsedApiBaseUrl.Scheme -notin @("http", "https")) {
    throw "ApiBaseUrl must be an absolute HTTP or HTTPS URL, for example http://192.168.1.13:5001."
}

if ($parsedApiBaseUrl.AbsolutePath -ne "/") {
    throw "ApiBaseUrl must contain only the backend origin and must not include /api or another path."
}

Write-Host "Checking backend connectivity..." -ForegroundColor Cyan
try {
    $setupStatus = Invoke-RestMethod \
        -Uri "$ApiBaseUrl/api/setup/status" \
        -Method Get \
        -TimeoutSec 7

    Write-Host "Backend reachable: $ApiBaseUrl" -ForegroundColor Green
    if ($null -ne $setupStatus.isSetupCompleted) {
        Write-Host "Salon setup completed: $($setupStatus.isSetupCompleted)"
    }
}
catch {
    Write-Host "Backend preflight failed: $ApiBaseUrl" -ForegroundColor Red
    Write-Host "Make sure Salon.Api is running on http://0.0.0.0:5001 and the phone/PC use the same Wi-Fi." -ForegroundColor Yellow
    throw
}

$flutterArguments = @(
    "run",
    "--dart-define=API_BASE_URL=$ApiBaseUrl",
    "--dart-define=ENABLE_NETWORK_LOGS=$($EnableNetworkLogs.IsPresent.ToString().ToLowerInvariant())"
)

if (-not [string]::IsNullOrWhiteSpace($DeviceId)) {
    $flutterArguments += @("-d", $DeviceId.Trim())
}

Push-Location $customerAppPath
try {
    & flutter pub get
    if ($LASTEXITCODE -ne 0) {
        throw "Flutter dependency installation failed with exit code $LASTEXITCODE."
    }

    Write-Host ""
    Write-Host "Starting customer app." -ForegroundColor Cyan
    Write-Host "API: $ApiBaseUrl"
    if ($AndroidEmulator.IsPresent) {
        Write-Host "Target mode: Android emulator"
    }
    else {
        Write-Host "Target mode: Physical device / LAN"
    }

    if ([string]::IsNullOrWhiteSpace($DeviceId)) {
        Write-Host "Device: Flutter default/interactive selection"
    }
    else {
        Write-Host "Device: $($DeviceId.Trim())"
    }

    Write-Host "Network logs: $($EnableNetworkLogs.IsPresent)"
    Write-Host ""

    & flutter @flutterArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Flutter run failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
