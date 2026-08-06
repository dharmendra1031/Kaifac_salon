[CmdletBinding()]
param(
    [string]$ConnectionString,
    [string]$ApiBaseUrl = "https://localhost:7001",
    [string]$AdminOrigin = "http://localhost:5173",
    [string]$PosOrigin = "http://localhost:5174",
    [switch]$SkipDependencyInstall,
    [switch]$SkipVerification,
    [switch]$SkipHttpsTrust,
    [switch]$StartServers
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$rootEnvironmentFile = Join-Path $repoRoot ".env"
$rootEnvironmentExample = Join-Path $repoRoot ".env.example"
$adminPath = Join-Path $repoRoot "admin"
$posPath = Join-Path $repoRoot "pos"
$adminEnvironmentFile = Join-Path $adminPath ".env"
$posEnvironmentFile = Join-Path $posPath ".env"
$apiProject = Join-Path $repoRoot "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"
$testProject = Join-Path $repoRoot "backend/tests/KaifacSalon.Application.Tests/KaifacSalon.Application.Tests.csproj"
$seedScript = Join-Path $PSScriptRoot "seed-foundation-data.ps1"
$startScript = Join-Path $PSScriptRoot "start-development.ps1"

function Write-Step {
    param([Parameter(Mandatory = $true)][string]$Message)

    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Assert-Command {
    param([Parameter(Mandatory = $true)][string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH. See INSTALLATION.md for prerequisites."
    }
}

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Description
    )

    Write-Step $Description
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }

    Write-Host "PASS: $Description" -ForegroundColor Green
}

function Get-EnvironmentValues {
    param([Parameter(Mandatory = $true)][string]$Path)

    $values = @{}
    if (-not (Test-Path $Path)) {
        return $values
    }

    foreach ($rawLine in Get-Content $Path) {
        $line = $rawLine.Trim()
        if ([string]::IsNullOrWhiteSpace($line) -or $line.StartsWith("#")) {
            continue
        }

        $separator = $line.IndexOf("=")
        if ($separator -le 0) {
            continue
        }

        $key = $line.Substring(0, $separator).Trim()
        $value = $line.Substring($separator + 1).Trim()
        if ($value.Length -ge 2) {
            $first = $value.Substring(0, 1)
            $last = $value.Substring($value.Length - 1, 1)
            if (($first -eq '"' -and $last -eq '"') -or ($first -eq "'" -and $last -eq "'")) {
                $value = $value.Substring(1, $value.Length - 2)
            }
        }

        if (-not [string]::IsNullOrWhiteSpace($key)) {
            $values[$key] = $value
        }
    }

    return $values
}

function Resolve-EnvironmentValue {
    param(
        [string]$Value,
        [hashtable]$Values
    )

    if ([string]::IsNullOrWhiteSpace($Value)) {
        return $Value
    }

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
        if ($resolved -eq $before) {
            break
        }
    }

    return $resolved
}

function Set-EnvironmentValue {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Key,
        [AllowEmptyString()][string]$Value
    )

    if ($Value -match "[\r\n]") {
        throw "Environment value '$Key' cannot contain a new line."
    }

    $lines = [System.Collections.Generic.List[string]]::new()
    if (Test-Path $Path) {
        foreach ($line in Get-Content $Path) {
            $lines.Add($line)
        }
    }

    $pattern = '^\s*' + [Regex]::Escape($Key) + '\s*='
    $replacement = "$Key=$Value"
    $updated = $false

    for ($index = 0; $index -lt $lines.Count; $index++) {
        if ($lines[$index] -match $pattern) {
            $lines[$index] = $replacement
            $updated = $true
            break
        }
    }

    if (-not $updated) {
        if ($lines.Count -gt 0 -and -not [string]::IsNullOrWhiteSpace($lines[$lines.Count - 1])) {
            $lines.Add("")
        }
        $lines.Add($replacement)
    }

    [System.IO.File]::WriteAllLines(
        $Path,
        $lines,
        [System.Text.UTF8Encoding]::new($false)
    )
}

function New-RandomSecret {
    $bytes = New-Object byte[] 48
    $generator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $generator.GetBytes($bytes)
    }
    finally {
        $generator.Dispose()
    }

    return [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

function Test-ConfiguredSecret {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value) -or $Value.Length -lt 32) {
        return $false
    }

    return $Value -notmatch '(?i)replace_with|placeholder|change_me|example_secret'
}

function Install-NodeDependencies {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Name
    )

    Push-Location $Path
    try {
        if (Test-Path "package-lock.json") {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("ci") -Description "$Name dependency installation"
        }
        else {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("install") -Description "$Name dependency installation"
        }
    }
    finally {
        Pop-Location
    }
}

Write-Host "Kaifac Salon guided installation" -ForegroundColor White
Write-Host "Repository: $repoRoot"

Assert-Command -Name "dotnet"
Assert-Command -Name "node"
Assert-Command -Name "npm"

if (-not (Test-Path $rootEnvironmentExample)) {
    throw "Environment template was not found: $rootEnvironmentExample"
}

if (-not (Test-Path $rootEnvironmentFile)) {
    Copy-Item $rootEnvironmentExample $rootEnvironmentFile
    Write-Host "Created .env from .env.example." -ForegroundColor Green
}

$environmentValues = Get-EnvironmentValues -Path $rootEnvironmentFile
$currentConnectionString = $null
if ($environmentValues.ContainsKey("ConnectionStrings__DefaultConnection")) {
    $currentConnectionString = Resolve-EnvironmentValue `
        -Value ([string]$environmentValues["ConnectionStrings__DefaultConnection"]) `
        -Values $environmentValues
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    if (-not [string]::IsNullOrWhiteSpace($currentConnectionString)) {
        Write-Host "A connection string already exists in .env. Press Enter to keep it." -ForegroundColor Yellow
    }
    $enteredConnectionString = Read-Host "Paste the SQL Server connection string"
    if (-not [string]::IsNullOrWhiteSpace($enteredConnectionString)) {
        $ConnectionString = $enteredConnectionString.Trim()
    }
    else {
        $ConnectionString = $currentConnectionString
    }
}

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw "A SQL Server connection string is required. See INSTALLATION.md for examples."
}
if ($ConnectionString -match '\$\{[A-Za-z_][A-Za-z0-9_]*\}') {
    throw "The connection string contains unresolved environment placeholders. Supply a complete connection string."
}
if ($ConnectionString -notmatch '(?i)Server\s*=' -or $ConnectionString -notmatch '(?i)Database\s*=|Initial Catalog\s*=') {
    throw "The connection string must include Server and Database (or Initial Catalog)."
}

Set-EnvironmentValue -Path $rootEnvironmentFile -Key "ConnectionStrings__DefaultConnection" -Value $ConnectionString
Set-EnvironmentValue -Path $rootEnvironmentFile -Key "Cors__AllowedOrigins__0" -Value $AdminOrigin.TrimEnd('/')
Set-EnvironmentValue -Path $rootEnvironmentFile -Key "Cors__AllowedOrigins__2" -Value $PosOrigin.TrimEnd('/')
Set-EnvironmentValue -Path $rootEnvironmentFile -Key "ASPNETCORE_ENVIRONMENT" -Value "Development"

$environmentValues = Get-EnvironmentValues -Path $rootEnvironmentFile
$jwtKey = if ($environmentValues.ContainsKey("Jwt__Key")) { [string]$environmentValues["Jwt__Key"] } else { "" }
if (-not (Test-ConfiguredSecret -Value $jwtKey)) {
    $jwtKey = New-RandomSecret
    Set-EnvironmentValue -Path $rootEnvironmentFile -Key "Jwt__Key" -Value $jwtKey
    Write-Host "Generated a secure JWT key." -ForegroundColor Green
}
else {
    Write-Host "Kept the existing configured JWT key." -ForegroundColor Green
}

$environmentValues = Get-EnvironmentValues -Path $rootEnvironmentFile
$setupKey = if ($environmentValues.ContainsKey("InitialSetup__Key")) { [string]$environmentValues["InitialSetup__Key"] } else { "" }
if (-not (Test-ConfiguredSecret -Value $setupKey)) {
    $setupKey = New-RandomSecret
    Set-EnvironmentValue -Path $rootEnvironmentFile -Key "InitialSetup__Key" -Value $setupKey
    Write-Host "Generated a secure one-time salon setup key." -ForegroundColor Green
}
else {
    Write-Host "Kept the existing configured setup key." -ForegroundColor Green
}

foreach ($frontend in @(
    @{ Path = $adminEnvironmentFile; Example = (Join-Path $adminPath ".env.example"); Name = "Admin" },
    @{ Path = $posEnvironmentFile; Example = (Join-Path $posPath ".env.example"); Name = "POS" }
)) {
    if (-not (Test-Path $frontend.Path)) {
        if (-not (Test-Path $frontend.Example)) {
            throw "$($frontend.Name) environment template was not found: $($frontend.Example)"
        }
        Copy-Item $frontend.Example $frontend.Path
        Write-Host "Created $($frontend.Name) .env file." -ForegroundColor Green
    }
    Set-EnvironmentValue -Path $frontend.Path -Key "VITE_API_BASE_URL" -Value $ApiBaseUrl.TrimEnd('/')
}

if (-not $SkipHttpsTrust) {
    try {
        Invoke-CheckedCommand -Executable "dotnet" -Arguments @("dev-certs", "https", "--trust") -Description "Trust ASP.NET Core development HTTPS certificate"
    }
    catch {
        Write-Warning "HTTPS certificate trust did not complete. Continue with the browser certificate warning, or rerun: dotnet dev-certs https --trust"
    }
}

Invoke-CheckedCommand -Executable "dotnet" -Arguments @("tool", "restore") -Description "Restore local .NET tools"

if (-not $SkipDependencyInstall) {
    Install-NodeDependencies -Path $adminPath -Name "Admin"
    Install-NodeDependencies -Path $posPath -Name "POS"
}
else {
    Write-Warning "Frontend dependency installation was skipped."
}

Write-Step "Apply database migrations and seed foundation catalogs"
& $seedScript
Write-Host "PASS: Database migrations and foundation seed" -ForegroundColor Green

if (-not $SkipVerification) {
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @("restore", $testProject) -Description "Restore Backend test packages"
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @("test", $testProject, "--configuration", "Release", "--no-restore") -Description "Run Backend application tests"

    if ($SkipDependencyInstall) {
        Install-NodeDependencies -Path $adminPath -Name "Admin"
        Install-NodeDependencies -Path $posPath -Name "POS"
    }

    Push-Location $adminPath
    try {
        Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "check") -Description "Verify Admin lint, CSS and production build"
    }
    finally {
        Pop-Location
    }

    Push-Location $posPath
    try {
        Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "check") -Description "Verify POS lint and production build"
    }
    finally {
        Pop-Location
    }
}
else {
    Write-Warning "Build and test verification was skipped."
}

Write-Host ""
Write-Host "Installation completed successfully." -ForegroundColor Green
Write-Host "Admin:   $($AdminOrigin.TrimEnd('/'))"
Write-Host "POS:     $($PosOrigin.TrimEnd('/'))"
Write-Host "Backend: $($ApiBaseUrl.TrimEnd('/'))"
Write-Host ""
Write-Host "One-time salon setup key:" -ForegroundColor Yellow
Write-Host $setupKey -ForegroundColor White
Write-Host "Use this value in the Admin setup wizard. It is also stored in the local .env file." -ForegroundColor Yellow
Write-Host ""
Write-Host "Next command:" -ForegroundColor Cyan
Write-Host ".\scripts\start-development.ps1"

if ($StartServers) {
    Write-Step "Start development servers"
    & $startScript
}
