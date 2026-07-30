[CmdletBinding()]
param(
    [switch]$ApplyDatabase,
    [switch]$ConfirmDatabaseApply,
    [string]$ExpectedDatabaseName
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProject = Join-Path $repoRoot "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"
$infrastructureProject = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj"
$migrationsDirectory = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/Persistence/Migrations"
$modelSnapshot = Join-Path $migrationsDirectory "KaifacSalonDbContextModelSnapshot.cs"
$environmentFile = Join-Path $repoRoot ".env"
$phase5MigrationSuffix = "Phase5PosPaymentFoundation"

function Assert-Command {
    param([Parameter(Mandatory = $true)][string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found in PATH."
    }
}

function Invoke-Checked {
    param(
        [Parameter(Mandatory = $true)][string]$Command,
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$Description
    )

    Write-Host ""
    Write-Host "==> $Description" -ForegroundColor Cyan
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Description failed with exit code $LASTEXITCODE."
    }

    Write-Host "PASS: $Description" -ForegroundColor Green
}

function Get-EnvironmentFileValues {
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

        if ($line.StartsWith("export ", [System.StringComparison]::OrdinalIgnoreCase)) {
            $line = $line.Substring(7).Trim()
        }

        $separatorIndex = $line.IndexOf("=")
        if ($separatorIndex -le 0) {
            continue
        }

        $key = $line.Substring(0, $separatorIndex).Trim()
        $value = $line.Substring($separatorIndex + 1).Trim()
        if ($value.Length -ge 2) {
            $firstCharacter = $value.Substring(0, 1)
            $lastCharacter = $value.Substring($value.Length - 1, 1)
            if (($firstCharacter -eq '"' -and $lastCharacter -eq '"') -or
                ($firstCharacter -eq "'" -and $lastCharacter -eq "'")) {
                $value = $value.Substring(1, $value.Length - 2)
            }
        }

        if (-not [string]::IsNullOrWhiteSpace($key)) {
            $values[$key] = $value
        }
    }

    return $values
}

function Get-ConfiguredConnectionString {
    $configured = [Environment]::GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    if (-not [string]::IsNullOrWhiteSpace($configured)) {
        return $configured
    }

    $values = Get-EnvironmentFileValues -Path $environmentFile
    if (-not $values.ContainsKey("ConnectionStrings__DefaultConnection")) {
        throw "ConnectionStrings__DefaultConnection is not configured in the process environment or .env file."
    }

    $configured = [string]$values["ConnectionStrings__DefaultConnection"]
    for ($pass = 0; $pass -lt 10; $pass++) {
        $before = $configured
        foreach ($key in $values.Keys) {
            $replacement = [Environment]::GetEnvironmentVariable([string]$key)
            if ([string]::IsNullOrWhiteSpace($replacement)) {
                $replacement = [string]$values[$key]
            }

            $configured = $configured.Replace(('${' + [string]$key + '}'), $replacement)
        }

        if ($configured -eq $before) {
            break
        }
    }

    if ($configured -match '\$\{[A-Za-z_][A-Za-z0-9_]*\}') {
        throw "The configured SQL Server connection string contains unresolved environment placeholders."
    }

    return $configured
}

function Get-ConfiguredDatabaseName {
    $connectionString = Get-ConfiguredConnectionString
    try {
        $builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder $connectionString
    }
    catch {
        throw "The configured SQL Server connection string could not be parsed."
    }

    if ([string]::IsNullOrWhiteSpace($builder.InitialCatalog)) {
        throw "The configured SQL Server connection string does not contain a database name."
    }

    return $builder.InitialCatalog
}

function Assert-Phase5MigrationArtifacts {
    if (-not (Test-Path $migrationsDirectory)) {
        throw "EF migrations directory was not found: $migrationsDirectory"
    }

    if (-not (Test-Path $modelSnapshot)) {
        throw "The EF model snapshot is missing: $modelSnapshot"
    }

    $migrationFiles = @(
        Get-ChildItem $migrationsDirectory -Filter "*_$phase5MigrationSuffix.cs" |
            Where-Object { $_.Name -notlike "*.Designer.cs" }
    )
    if ($migrationFiles.Count -ne 1) {
        throw "Expected exactly one '$phase5MigrationSuffix' migration, but found $($migrationFiles.Count)."
    }

    $migration = $migrationFiles[0]
    $migrationBaseName = [System.IO.Path]::GetFileNameWithoutExtension($migration.Name)
    $designer = Join-Path $migrationsDirectory ($migrationBaseName + ".Designer.cs")
    if (-not (Test-Path $designer)) {
        throw "The Phase 5 migration designer is missing: $designer"
    }

    $expectedTables = @(
        "salon_invoices",
        "invoice_lines",
        "invoice_adjustments",
        "invoice_adjustment_allocations",
        "invoice_line_employees",
        "invoice_line_tax_components",
        "invoice_payments",
        "invoice_payment_status_history",
        "invoice_status_history",
        "sales_returns",
        "sales_return_lines",
        "sales_return_status_history",
        "customer_packages",
        "customer_package_balances",
        "customer_package_usage_transactions"
    )
    $migrationContent = Get-Content $migration.FullName -Raw
    $missingTables = @(
        $expectedTables | Where-Object {
            $migrationContent -notmatch ('name:\s*"' + [regex]::Escape($_) + '"')
        }
    )
    if ($missingTables.Count -gt 0) {
        throw "The Phase 5 migration is missing expected tables: $($missingTables -join ', ')."
    }

    $expectedSnapshotEntities = @(
        "SalonInvoice",
        "InvoiceLine",
        "InvoicePayment",
        "SalesReturn",
        "CustomerPackage",
        "CustomerPackageUsageTransaction"
    )
    $snapshotContent = Get-Content $modelSnapshot -Raw
    $missingSnapshotEntities = @(
        $expectedSnapshotEntities | Where-Object {
            $snapshotContent -notmatch ('KaifacSalon\.Domain\.Entities\.' + [regex]::Escape($_) + '"')
        }
    )
    if ($missingSnapshotEntities.Count -gt 0) {
        throw "The EF model snapshot is missing Phase 5 entities: $($missingSnapshotEntities -join ', ')."
    }

    Write-Host "PASS: Found migration $($migration.Name), its designer, the model snapshot, and all 15 Phase 5 tables." -ForegroundColor Green
}

Assert-Command -Name "dotnet"

if ($ConfirmDatabaseApply -and -not $ApplyDatabase) {
    throw "-ConfirmDatabaseApply is valid only together with -ApplyDatabase."
}

if (-not $ApplyDatabase -and -not [string]::IsNullOrWhiteSpace($ExpectedDatabaseName)) {
    throw "-ExpectedDatabaseName is valid only together with -ApplyDatabase."
}

if ($ApplyDatabase) {
    if (-not $ConfirmDatabaseApply) {
        throw "Database updates require both -ApplyDatabase and -ConfirmDatabaseApply."
    }

    if ([string]::IsNullOrWhiteSpace($ExpectedDatabaseName)) {
        throw "Database updates require -ExpectedDatabaseName so the configured target can be verified before EF runs."
    }
}

Push-Location $repoRoot
try {
    Write-Host "==> Validating Phase 5 migration artifacts" -ForegroundColor Cyan
    Assert-Phase5MigrationArtifacts

    Invoke-Checked -Command "dotnet" -Arguments @(
        "build",
        $apiProject,
        "--configuration", "Release",
        "--no-restore",
        "--disable-build-servers",
        "--maxcpucount:1",
        "-p:UseSharedCompilation=false"
    ) -Description "Backend Release build"

    Invoke-Checked -Command "dotnet" -Arguments @(
        "ef", "--version"
    ) -Description "Entity Framework CLI availability check"

    Invoke-Checked -Command "dotnet" -Arguments @(
        "ef",
        "migrations",
        "has-pending-model-changes",
        "--configuration", "Release",
        "--project", $infrastructureProject,
        "--startup-project", $apiProject,
        "--context", "KaifacSalonDbContext",
        "--no-build"
    ) -Description "EF pending-model verification"

    if ($ApplyDatabase) {
        $configuredDatabaseName = Get-ConfiguredDatabaseName
        if (-not [string]::Equals(
                $configuredDatabaseName,
                $ExpectedDatabaseName.Trim(),
                [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Configured database '$configuredDatabaseName' does not match expected database '$ExpectedDatabaseName'. No migration was applied."
        }

        $systemDatabases = @("master", "model", "msdb", "tempdb")
        if ($systemDatabases -contains $configuredDatabaseName.ToLowerInvariant()) {
            throw "Refusing to apply application migrations to SQL Server system database '$configuredDatabaseName'."
        }

        Write-Host ""
        Write-Host "Verified migration target database: $configuredDatabaseName" -ForegroundColor Yellow
        Write-Host "The script will run a forward update to the latest committed migration. It never supplies a downgrade target." -ForegroundColor Yellow
        Invoke-Checked -Command "dotnet" -Arguments @(
            "ef",
            "database",
            "update",
            "--configuration", "Release",
            "--project", $infrastructureProject,
            "--startup-project", $apiProject,
            "--context", "KaifacSalonDbContext",
            "--no-build"
        ) -Description "Forward database migration update"
    }
    else {
        Write-Warning "Database apply was skipped. No database was created, updated, rolled back, or dropped."
    }

    Write-Host ""
    Write-Host "Phase 5 database verification gates passed." -ForegroundColor Green
}
finally {
    Pop-Location
}
