[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$OutputPath)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$output = if ([System.IO.Path]::IsPathRooted($OutputPath)) {
    [System.IO.Path]::GetFullPath($OutputPath)
} else {
    [System.IO.Path]::GetFullPath((Join-Path $repoRoot $OutputPath))
}
if ((Test-Path -LiteralPath $output) -and
    (Get-ChildItem -LiteralPath $output -Force | Select-Object -First 1)) {
    throw "Output folder must be empty: $output"
}

$previousApiUrl = [Environment]::GetEnvironmentVariable('VITE_API_BASE_URL')
$previousPosBase = [Environment]::GetEnvironmentVariable('POS_BASE_PATH')

function Invoke-Build([string]$directory) {
    Push-Location (Join-Path $repoRoot $directory)
    try {
        if (-not (Test-Path -LiteralPath 'node_modules')) {
            & npm ci
            if ($LASTEXITCODE -ne 0) { throw "$directory dependency install failed." }
        }
        & npm run build
        if ($LASTEXITCODE -ne 0) { throw "$directory build failed." }
    }
    finally { Pop-Location }
}

try {
    $env:VITE_API_BASE_URL = '/'
    Invoke-Build 'admin'

    $env:POS_BASE_PATH = '/pos/'
    Invoke-Build 'pos'

    & dotnet publish (Join-Path $repoRoot 'backend/src/Salon.Api/Salon.Api.csproj') `
        --configuration Release --output $output
    if ($LASTEXITCODE -ne 0) { throw 'Backend publish failed.' }

    $webRoot = Join-Path $output 'wwwroot'
    $posRoot = Join-Path $webRoot 'pos'
    New-Item -ItemType Directory -Path $webRoot, $posRoot -Force | Out-Null
    Copy-Item -Path (Join-Path $repoRoot 'admin/dist/*') -Destination $webRoot -Recurse
    Copy-Item -Path (Join-Path $repoRoot 'pos/dist/*') -Destination $posRoot -Recurse

    foreach ($required in @('web.config', 'Salon.Api.dll', 'wwwroot/index.html', 'wwwroot/pos/index.html', 'wwwroot/developer/index.html', 'wwwroot/developer/console.css', 'wwwroot/developer/console.js')) {
        if (-not (Test-Path -LiteralPath (Join-Path $output $required))) {
            throw "Publish output is missing $required."
        }
    }
    if (Test-Path -LiteralPath (Join-Path $webRoot 'uploads')) {
        throw 'Publish output unexpectedly contains uploads.'
    }
    if (Test-Path -LiteralPath (Join-Path $output '.env')) {
        throw 'Publish output unexpectedly contains .env.'
    }

    Write-Host "Single-site package ready: $output"
}
finally {
    [Environment]::SetEnvironmentVariable('VITE_API_BASE_URL', $previousApiUrl)
    [Environment]::SetEnvironmentVariable('POS_BASE_PATH', $previousPosBase)
}
