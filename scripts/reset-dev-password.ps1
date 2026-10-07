[CmdletBinding()]
param(
    [string]$Login
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$backendProject = Join-Path $repoRoot "backend/src/Salon.Api/Salon.Api.csproj"
$environmentFile = Join-Path $repoRoot ".env"
$toolOutputPath = Join-Path $repoRoot "backend/.artifacts/dev-password-reset"
$toolAssembly = Join-Path $toolOutputPath "Salon.Api.dll"

function Convert-SecureStringToPlainText {
    param(
        [Parameter(Mandatory = $true)]
        [Security.SecureString]$Value
    )

    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)

    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "Required command 'dotnet' was not found in PATH."
}

if (-not (Test-Path $backendProject)) {
    throw "Backend project was not found: $backendProject"
}

if (-not (Test-Path $environmentFile)) {
    throw "Local .env file was not found. Run .\scripts\setup-project.ps1 first."
}

if ([string]::IsNullOrWhiteSpace($Login)) {
    $Login = Read-Host "Login email or normalized phone"
}

$Login = $Login.Trim()

if ([string]::IsNullOrWhiteSpace($Login)) {
    throw "Login is required."
}

$securePassword = Read-Host "New password" -AsSecureString
$secureConfirmation = Read-Host "Confirm new password" -AsSecureString
$password = Convert-SecureStringToPlainText -Value $securePassword
$confirmation = Convert-SecureStringToPlainText -Value $secureConfirmation

if ($password -cne $confirmation) {
    throw "Passwords do not match."
}

if ($password.Length -lt 10) {
    throw "New password must contain at least 10 characters."
}

$previousPassword = [Environment]::GetEnvironmentVariable(
    "SALON_DEV_RESET_PASSWORD",
    [EnvironmentVariableTarget]::Process
)

Push-Location $repoRoot

try {
    [Environment]::SetEnvironmentVariable(
        "SALON_DEV_RESET_PASSWORD",
        $password,
        [EnvironmentVariableTarget]::Process
    )

    # Build into an isolated output folder so a running Salon.Api process
    # never locks the files required by this development utility.
    New-Item -ItemType Directory -Force -Path $toolOutputPath | Out-Null

    & dotnet build $backendProject --output $toolOutputPath --nologo

    if ($LASTEXITCODE -ne 0) {
        throw "Development password reset build failed with exit code $LASTEXITCODE."
    }

    if (-not (Test-Path $toolAssembly)) {
        throw "Development password reset assembly was not created: $toolAssembly"
    }

    & dotnet $toolAssembly --reset-dev-password --login $Login

    if ($LASTEXITCODE -ne 0) {
        throw "Development password reset failed with exit code $LASTEXITCODE."
    }
}
finally {
    [Environment]::SetEnvironmentVariable(
        "SALON_DEV_RESET_PASSWORD",
        $previousPassword,
        [EnvironmentVariableTarget]::Process
    )

    $password = $null
    $confirmation = $null
    Pop-Location
}
