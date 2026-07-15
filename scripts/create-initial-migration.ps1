param(
    [string]$MigrationName = "InitialFoundation",
    [switch]$ApplyDatabase
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProject = "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"
$infrastructureProject = "backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj"
$migrationsDirectory = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations"
$buildConfiguration = "Release"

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
        throw "Missing .env file. Copy .env.example to .env and configure the SQL Server connection and JWT secret before running this script."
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

    Write-Host "Using .NET SDK $sdkVersion to build the net8.0 project."

    $existingMigration = @()
    if (Test-Path $migrationsDirectory) {
        $existingMigration = @(
            Get-ChildItem $migrationsDirectory -Filter "*$MigrationName*.cs" -ErrorAction SilentlyContinue |
                Where-Object { $_.Name -notlike "*.Designer.cs" }
        )
    }

    if ($existingMigration.Count -gt 0 -and -not $ApplyDatabase) {
        throw "Migration '$MigrationName' already exists. Review the existing migration or use -ApplyDatabase to apply it without generating a duplicate."
    }

    Write-Host "Restoring local .NET tools..."
    Invoke-DotNet -Arguments @("tool", "restore")

    Write-Host "Restoring backend packages..."
    Invoke-DotNet -Arguments @("restore", $apiProject)

    Write-Host "Building backend in $buildConfiguration configuration..."
    Invoke-DotNet -Arguments @("build", $apiProject, "--configuration", $buildConfiguration, "--no-restore")

    if ($existingMigration.Count -eq 0) {
        Write-Host "Generating SQL Server EF Core migration '$MigrationName' from the verified $buildConfiguration build..."
        Invoke-DotNet -Arguments @(
            "ef", "migrations", "add", $MigrationName,
            "--project", $infrastructureProject,
            "--startup-project", $apiProject,
            "--output-dir", "Persistence/Migrations",
            "--configuration", $buildConfiguration,
            "--no-build"
        )
        Write-Host "Migration generated successfully. Review the migration, designer and model snapshot before applying it."
    }
    else {
        Write-Host "Migration '$MigrationName' already exists. Skipping duplicate generation."
    }

    if ($ApplyDatabase) {
        Write-Host "Applying committed migrations to the configured SQL Server database..."
        Invoke-DotNet -Arguments @(
            "ef", "database", "update",
            "--project", $infrastructureProject,
            "--startup-project", $apiProject,
            "--configuration", $buildConfiguration,
            "--no-build"
        )
        Write-Host "Database migration update completed successfully."
    }
}
finally {
    Pop-Location
}
