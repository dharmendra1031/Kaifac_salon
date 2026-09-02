$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProject = "backend/src/Salon.Api/Salon.Api.csproj"
$databaseSchemaScript = Join-Path $PSScriptRoot "database-schema.ps1"
. $databaseSchemaScript

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & dotnet @Arguments
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $exitCode."
    }
}

Push-Location $repoRoot
try {
    if (-not (Test-Path ".env")) {
        throw "Missing .env file. Copy .env.example to .env and configure SQL Server and JWT settings before seeding."
    }

    $connectionString = Get-ConnectionStringFromEnvironmentFile -Path (Join-Path $repoRoot ".env")
    $schemaState = Get-SalonDatabaseSchemaState -ConnectionString $connectionString
    if ($schemaState.State -eq "LegacyGuid") {
        throw "Database '$($schemaState.DatabaseName)' uses legacy GUID IDs. Run setup-project.ps1 with the explicit local recreation switches after taking any required backup."
    }
    if ($schemaState.State -eq "Unsupported") {
        throw "Database '$($schemaState.DatabaseName)' has unsupported salons.id type '$($schemaState.IdDataType)'. Expected bigint."
    }
    if ($schemaState.State -eq "Numeric") {
        Write-Host "Verified numeric BIGINT database schema: $($schemaState.DatabaseName)"
    }

    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw ".NET SDK 8 or newer is not installed, or dotnet is not available in PATH."
    }

    $sdkVersion = (dotnet --version).Trim()
    $sdkMajorText = ($sdkVersion -split '\.')[0]
    $sdkMajor = 0
    if (-not [int]::TryParse($sdkMajorText, [ref]$sdkMajor) -or $sdkMajor -lt 8) {
        throw "This project requires .NET SDK 8 or newer. Detected SDK version: $sdkVersion"
    }

    Write-Host "Using .NET SDK $sdkVersion to seed the net8.0 project."

    Write-Host "Restoring backend packages..."
    Invoke-DotNet -Arguments @("restore", $apiProject)

    Write-Host "Building backend..."
    Invoke-DotNet -Arguments @("build", $apiProject, "--configuration", "Release", "--no-restore")

    Write-Host "Applying pending migrations, seeding catalogs, and verifying integrity..."
    Invoke-DotNet -Arguments @(
        "run",
        "--project", $apiProject,
        "--configuration", "Release",
        "--no-build",
        "--",
        "--seed-foundation"
    )

    Write-Host "Foundation seed and integrity verification completed successfully. The command is safe to run again."
}
finally {
    Pop-Location
}
