[CmdletBinding()]
param(
    [string]$ApiBaseUrl = "https://localhost:7001",
    [switch]$SkipDatabaseCheck,
    [switch]$SkipBuildChecks,
    [switch]$CheckRunningServices,
    [switch]$AllowUntrustedCertificate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$rootEnvironmentFile = Join-Path $repoRoot ".env"
$adminEnvironmentFile = Join-Path $repoRoot "admin/.env"
$posEnvironmentFile = Join-Path $repoRoot "pos/.env"
$seedScript = Join-Path $PSScriptRoot "seed-foundation-data.ps1"
$verificationScript = Join-Path $PSScriptRoot "verify-development.ps1"
$databaseSchemaScript = Join-Path $PSScriptRoot "database-schema.ps1"
. $databaseSchemaScript
$failures = [System.Collections.Generic.List[string]]::new()
$warnings = [System.Collections.Generic.List[string]]::new()

function Write-Pass {
    param([Parameter(Mandatory = $true)][string]$Message)
    Write-Host "PASS: $Message" -ForegroundColor Green
}

function Write-Check {
    param([Parameter(Mandatory = $true)][string]$Message)
    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Add-Failure {
    param([Parameter(Mandatory = $true)][string]$Message)
    $failures.Add($Message)
    Write-Host "FAIL: $Message" -ForegroundColor Red
}

function Add-Warning {
    param([Parameter(Mandatory = $true)][string]$Message)
    $warnings.Add($Message)
    Write-Host "WARN: $Message" -ForegroundColor Yellow
}

function Get-EnvironmentValues {
    param([Parameter(Mandatory = $true)][string]$Path)

    $values = @{}
    if (-not (Test-Path $Path)) { return $values }

    foreach ($rawLine in Get-Content $Path) {
        $line = $rawLine.Trim()
        if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith("#")) { continue }
        $separator = $line.IndexOf("=")
        if ($separator -le 0) { continue }

        $key = $line.Substring(0, $separator).Trim()
        $value = $line.Substring($separator + 1).Trim()
        if ($value.Length -ge 2) {
            $first = $value.Substring(0, 1)
            $last = $value.Substring($value.Length - 1, 1)
            if (($first -eq '"' -and $last -eq '"') -or ($first -eq "'" -and $last -eq "'")) {
                $value = $value.Substring(1, $value.Length - 2)
            }
        }
        if (-not [string]::IsNullOrWhiteSpace($key)) { $values[$key] = $value }
    }
    return $values
}

function Resolve-EnvironmentValue {
    param([string]$Value, [hashtable]$Values)

    $resolved = $Value
    for ($pass = 0; $pass -lt 10; $pass++) {
        $before = $resolved
        foreach ($key in $Values.Keys) {
            $replacement = [Environment]::GetEnvironmentVariable([string]$key)
            if ([string]::IsNullOrWhiteSpace($replacement)) {
                $replacement = [string]$Values[$key]
            }
            $resolved = $resolved.Replace(('${' + [string]$key + '}'), $replacement)
        }
        if ($resolved -eq $before) { break }
    }
    return $resolved
}

function Test-ConfiguredSecret {
    param([string]$Value)
    return -not [string]::IsNullOrWhiteSpace($Value) `
        -and $Value.Length -ge 32 `
        -and $Value -notmatch '(?i)replace_with|placeholder|change_me|example_secret'
}

function Invoke-ApiGet {
    param([Parameter(Mandatory = $true)][string]$Uri)

    if (-not $AllowUntrustedCertificate) {
        return Invoke-RestMethod -Uri $Uri -Method Get -TimeoutSec 15
    }
    if ($PSVersionTable.PSVersion.Major -ge 7) {
        return Invoke-RestMethod -Uri $Uri -Method Get -TimeoutSec 15 -SkipCertificateCheck
    }

    $previousCallback = [System.Net.ServicePointManager]::ServerCertificateValidationCallback
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    try { return Invoke-RestMethod -Uri $Uri -Method Get -TimeoutSec 15 }
    finally { [System.Net.ServicePointManager]::ServerCertificateValidationCallback = $previousCallback }
}

Write-Host "Salon installation validation" -ForegroundColor White
Write-Host "Repository: $repoRoot"

Write-Check "Check required files"
foreach ($requiredFile in @(
    $rootEnvironmentFile,
    $adminEnvironmentFile,
    $posEnvironmentFile,
    $seedScript,
    $verificationScript,
    $databaseSchemaScript
)) {
    if (Test-Path $requiredFile) { Write-Pass "Found $requiredFile" }
    else { Add-Failure "Missing required file: $requiredFile" }
}

Write-Check "Check installed commands"
foreach ($command in @("dotnet", "node", "npm")) {
    if (Get-Command $command -ErrorAction SilentlyContinue) { Write-Pass "$command is available" }
    else { Add-Failure "$command is not available in PATH" }
}

if (Test-Path $rootEnvironmentFile) {
    Write-Check "Validate root environment configuration"
    $values = Get-EnvironmentValues -Path $rootEnvironmentFile

    foreach ($requiredKey in @(
        "ConnectionStrings__DefaultConnection",
        "Jwt__Issuer",
        "Jwt__Audience",
        "Jwt__Key",
        "InitialSetup__Key",
        "Cors__AllowedOrigins__0"
    )) {
        if ($values.ContainsKey($requiredKey) -and -not [string]::IsNullOrWhiteSpace([string]$values[$requiredKey])) {
            Write-Pass "$requiredKey is configured"
        }
        else { Add-Failure "$requiredKey is missing from .env" }
    }

    if ($values.ContainsKey("ConnectionStrings__DefaultConnection")) {
        $connectionString = Resolve-EnvironmentValue `
            -Value ([string]$values["ConnectionStrings__DefaultConnection"]) `
            -Values $values
        if ($connectionString -match '\$\{[A-Za-z_][A-Za-z0-9_]*\}') {
            Add-Failure "The database connection string contains unresolved placeholders"
        }
        elseif ($connectionString -notmatch '(?i)(Server|Data Source)\s*=' -or
                $connectionString -notmatch '(?i)(Database|Initial Catalog)\s*=') {
            Add-Failure "The database connection string must contain Server/Data Source and Database/Initial Catalog"
        }
        else {
            Write-Pass "Database connection string structure is valid"
            if (-not $SkipDatabaseCheck) {
                try {
                    $schemaState = Get-SalonDatabaseSchemaState -ConnectionString $connectionString
                    switch ($schemaState.State) {
                        "Numeric" { Write-Pass "Database uses numeric BIGINT entity IDs" }
                        "Missing" { Add-Warning "Database '$($schemaState.DatabaseName)' does not exist yet; setup will create the numeric schema" }
                        "Empty" { Add-Warning "Database '$($schemaState.DatabaseName)' is empty; setup will create the numeric schema" }
                        "LegacyGuid" { Add-Failure "Database '$($schemaState.DatabaseName)' still uses legacy GUID IDs; back it up and use setup-project.ps1 explicit local recreation switches" }
                        default { Add-Failure "Database '$($schemaState.DatabaseName)' has unsupported salons.id type '$($schemaState.IdDataType)'" }
                    }
                }
                catch { Add-Failure "Database schema compatibility check failed: $($_.Exception.Message)" }
            }
        }
    }

    $jwtKey = if ($values.ContainsKey("Jwt__Key")) { [string]$values["Jwt__Key"] } else { "" }
    if (Test-ConfiguredSecret -Value $jwtKey) { Write-Pass "JWT key is non-placeholder and at least 32 characters" }
    else { Add-Failure "JWT key is missing, too short or still a placeholder" }

    $setupKey = if ($values.ContainsKey("InitialSetup__Key")) { [string]$values["InitialSetup__Key"] } else { "" }
    if (Test-ConfiguredSecret -Value $setupKey) { Write-Pass "Initial setup key is non-placeholder and at least 32 characters" }
    else { Add-Failure "Initial setup key is missing, too short or still a placeholder" }

    if ($jwtKey -eq $setupKey -and -not [string]::IsNullOrWhiteSpace($jwtKey)) {
        Add-Failure "Jwt__Key and InitialSetup__Key must be different"
    }
    else { Write-Pass "JWT and setup keys are different" }
}

foreach ($frontendEnvironment in @(
    @{ Name = "Admin"; Path = $adminEnvironmentFile },
    @{ Name = "POS"; Path = $posEnvironmentFile }
)) {
    if (-not (Test-Path $frontendEnvironment.Path)) { continue }
    $frontendValues = Get-EnvironmentValues -Path $frontendEnvironment.Path
    $apiUrl = [string]$frontendValues["VITE_API_BASE_URL"]
    if ($frontendValues.ContainsKey("VITE_API_BASE_URL") -and
        ($apiUrl -match '^https?://' -or $apiUrl -eq '/')) {
        Write-Pass "$($frontendEnvironment.Name) API URL is configured"
    }
    else { Add-Failure "$($frontendEnvironment.Name) VITE_API_BASE_URL is missing or invalid" }
}

if ($failures.Count -eq 0 -and -not $SkipDatabaseCheck) {
    Write-Check "Apply pending migrations and verify foundation data"
    try {
        & $seedScript
        if ($LASTEXITCODE -ne 0) { throw "Seed command exited with code $LASTEXITCODE." }
        Write-Pass "Database migrations, seed and integrity verification completed"
    }
    catch { Add-Failure "Database validation failed: $($_.Exception.Message)" }
}
elseif ($SkipDatabaseCheck) { Add-Warning "Database migration and seed validation was skipped" }

if ($failures.Count -eq 0 -and -not $SkipBuildChecks) {
    Write-Check "Run Backend, Admin and POS build checks"
    try {
        & $verificationScript
        if ($LASTEXITCODE -ne 0) { throw "Verification command exited with code $LASTEXITCODE." }
        Write-Pass "Development build verification completed"
    }
    catch { Add-Failure "Build verification failed: $($_.Exception.Message)" }
}
elseif ($SkipBuildChecks) { Add-Warning "Backend, Admin and POS build checks were skipped" }

if ($CheckRunningServices) {
    Write-Check "Check running Backend endpoints"
    try {
        $health = Invoke-ApiGet -Uri "$($ApiBaseUrl.TrimEnd('/'))/health"
        if ($null -ne $health) { Write-Pass "Backend health endpoint is reachable" }
        else { Add-Failure "Backend health endpoint returned an empty response" }
    }
    catch { Add-Failure "Backend health endpoint failed: $($_.Exception.Message)" }

    try {
        $setupStatus = Invoke-ApiGet -Uri "$($ApiBaseUrl.TrimEnd('/'))/api/setup/status"
        if ($null -ne $setupStatus -and $setupStatus.PSObject.Properties.Name -contains "isSetupCompleted") {
            Write-Pass "Initial setup status endpoint is reachable"
            Write-Host "Setup completed: $($setupStatus.isSetupCompleted)"
        }
        else { Add-Failure "Setup status endpoint returned an invalid response" }
    }
    catch { Add-Failure "Setup status endpoint failed: $($_.Exception.Message)" }

    try {
        $branding = Invoke-ApiGet -Uri "$($ApiBaseUrl.TrimEnd('/'))/api/public/branding"
        if ($null -ne $branding -and
            $branding.PSObject.Properties.Name -contains "salonName" -and
            -not [string]::IsNullOrWhiteSpace([string]$branding.salonName)) {
            Write-Pass "Database-driven branding endpoint is reachable"
            Write-Host "Active salon brand: $($branding.salonName) [$($branding.salonCode)]"
        }
        else { Add-Failure "Branding endpoint returned an invalid response" }
    }
    catch {
        Add-Warning "Branding endpoint is not available yet. Complete the one-time salon setup if this is a fresh database."
    }
}
else {
    Add-Warning "Running API checks were skipped. Use -CheckRunningServices after starting the project."
}

Write-Host ""
if ($warnings.Count -gt 0) {
    Write-Host "Warnings: $($warnings.Count)" -ForegroundColor Yellow
    foreach ($warning in $warnings) { Write-Host "- $warning" -ForegroundColor Yellow }
}

if ($failures.Count -gt 0) {
    Write-Host ""
    Write-Host "Installation validation failed with $($failures.Count) problem(s):" -ForegroundColor Red
    foreach ($failure in $failures) { Write-Host "- $failure" -ForegroundColor Red }
    exit 1
}

Write-Host ""
Write-Host "Installation validation completed successfully." -ForegroundColor Green
exit 0
