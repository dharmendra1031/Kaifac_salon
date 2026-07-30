$ErrorActionPreference = "Stop"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$adminPath = Join-Path $repoRoot "admin"
$backendProject = "backend/src/KaifacSalon.Api/KaifacSalon.Api.csproj"

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Executable,
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Executable $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

Push-Location $repoRoot
try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        throw ".NET SDK 8 or newer is required."
    }

    if (-not (Get-Command node -ErrorAction SilentlyContinue) -or
        -not (Get-Command npm -ErrorAction SilentlyContinue)) {
        throw "Node.js and npm are required for frontend verification."
    }

    Write-Host "Restoring and building the backend..."
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @("restore", $backendProject)
    Invoke-CheckedCommand -Executable "dotnet" -Arguments @(
        "build",
        $backendProject,
        "--configuration",
        "Release",
        "--no-restore",
        "--disable-build-servers",
        "--maxcpucount:1",
        "-p:UseSharedCompilation=false"
    )

    Push-Location $adminPath
    try {
        Write-Host "Installing admin dependencies..."
        if (Test-Path "package-lock.json") {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("ci")
        }
        else {
            Invoke-CheckedCommand -Executable "npm" -Arguments @("install")
        }

        Write-Host "Linting and building the admin frontend..."
        Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "lint")
        Invoke-CheckedCommand -Executable "npm" -Arguments @("run", "build")
    }
    finally {
        Pop-Location
    }

    Write-Host "Backend and admin frontend verification completed successfully."
}
finally {
    Pop-Location
}
