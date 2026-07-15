param(
    [switch]$SkipDatabaseMigrationCheck
)

$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$apiProject = Join-Path $repoRoot "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"
$infrastructureProject = Join-Path $repoRoot "backend/src/KaifacSalon.Infrastructure/KaifacSalon.Infrastructure.csproj"
$adminDirectory = Join-Path $repoRoot "admin"

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)][string]$Label,
        [Parameter(Mandatory = $true)][scriptblock]$Command
    )

    Write-Host "`n==> $Label" -ForegroundColor Cyan
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Label failed with exit code $LASTEXITCODE."
    }
}

if (-not (Test-Path $apiProject)) {
    throw "API project was not found: $apiProject"
}

if (-not (Test-Path $adminDirectory)) {
    throw "Admin project was not found: $adminDirectory"
}

Push-Location $repoRoot
try {
    Invoke-CheckedCommand "Restore backend" {
        dotnet restore $apiProject
    }
    Invoke-CheckedCommand "Build backend in Release mode" {
        dotnet build $apiProject --configuration Release --no-restore
    }

    if (-not $SkipDatabaseMigrationCheck) {
        Invoke-CheckedCommand "Verify EF model matches the committed Phase 2 migration" {
            dotnet ef migrations has-pending-model-changes `
                --project $infrastructureProject `
                --startup-project $apiProject `
                --configuration Release
        }
    }

    Push-Location $adminDirectory
    try {
        if (Test-Path (Join-Path $adminDirectory "package-lock.json")) {
            Invoke-CheckedCommand "Install locked Admin dependencies" { npm ci }
        }
        else {
            Invoke-CheckedCommand "Install Admin dependencies" { npm install }
        }
        Invoke-CheckedCommand "Lint Admin" { npm run lint }
        Invoke-CheckedCommand "Build Admin" { npm run build }
    }
    finally {
        Pop-Location
    }
}
finally {
    Pop-Location
}

Write-Host "`nPhase 2 static gates completed successfully." -ForegroundColor Green
Write-Host "Run backend/http/employees.http and backend/http/products.http plus desktop/mobile English/Arabic browser smoke tests before marking Phase 2 complete." -ForegroundColor Yellow
