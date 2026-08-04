param(
    [string]$ApiBaseUrl = "http://10.0.2.2:5001",
    [string]$DeviceId,
    [switch]$EnableNetworkLogs
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$customerAppPath = Join-Path $repoRoot "apps/kaifac_salon_customer"

if (-not (Get-Command flutter -ErrorAction SilentlyContinue)) {
    throw "Flutter is required and must be available in PATH."
}

$parsedApiBaseUrl = $null
if (-not [Uri]::TryCreate($ApiBaseUrl, [UriKind]::Absolute, [ref]$parsedApiBaseUrl) -or
    $parsedApiBaseUrl.Scheme -notin @("http", "https")) {
    throw "ApiBaseUrl must be an absolute HTTP or HTTPS URL, for example http://192.168.1.13:5001."
}

if ($parsedApiBaseUrl.AbsolutePath -ne "/") {
    throw "ApiBaseUrl must contain only the backend origin and must not include /api or another path."
}

$flutterArguments = @(
    "run",
    "--dart-define=API_BASE_URL=$($ApiBaseUrl.TrimEnd('/'))",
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

    Write-Host "Starting customer app."
    Write-Host "API: $($ApiBaseUrl.TrimEnd('/'))"
    if ([string]::IsNullOrWhiteSpace($DeviceId)) {
        Write-Host "Device: Flutter default/interactive selection"
    }
    else {
        Write-Host "Device: $($DeviceId.Trim())"
    }

    & flutter @flutterArguments
    if ($LASTEXITCODE -ne 0) {
        throw "Flutter run failed with exit code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
