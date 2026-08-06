[CmdletBinding()]
param(
    [switch]$Apply,
    [switch]$RemoveIgnoredBuildArtifacts
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Git {
    param([Parameter(Mandatory = $true)][string[]]$Arguments)

    & git @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Replace-Text {
    param(
        [Parameter(Mandatory = $true)][string]$Value,
        [Parameter(Mandatory = $true)][object[]]$Replacements
    )

    $updated = $Value
    foreach ($replacement in $Replacements) {
        $updated = $updated.Replace([string]$replacement.From, [string]$replacement.To)
    }
    return $updated
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw 'Git is required and was not found in PATH.'
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$insideWorkTree = & git -C $repoRoot rev-parse --is-inside-work-tree 2>$null
if ($LASTEXITCODE -ne 0 -or ([string]$insideWorkTree).Trim() -ne 'true') {
    throw "Repository root could not be resolved from script path: $PSScriptRoot"
}
Set-Location $repoRoot

$branchOutput = & git branch --show-current
if ($LASTEXITCODE -ne 0) {
    throw 'Unable to read the current Git branch.'
}
$branch = ([string]($branchOutput | Select-Object -First 1)).Trim()
if ($branch -ne 'development') {
    throw "Switch to the development branch first. Current branch: $branch"
}

Write-Host 'Continue partial rename to generic Salon' -ForegroundColor Cyan
Write-Host 'This script is intended for the current dirty KvlSalon intermediate state.' -ForegroundColor Yellow
Write-Host 'It does not rename the existing SQL Server database.' -ForegroundColor Yellow

if (-not $Apply) {
    Write-Host 'Dry run only. Run with -Apply.' -ForegroundColor Green
    exit 0
}

$pathReplacements = @(
    [pscustomobject]@{ From = 'com/example/kaifac_salon_customer'; To = 'com/salon/customer' }
    [pscustomobject]@{ From = 'com/example/keifac_salon_customer'; To = 'com/salon/customer' }
    [pscustomobject]@{ From = 'com/kvlsalon/customer'; To = 'com/salon/customer' }
    [pscustomobject]@{ From = 'com/example/kaifac_salon_owner'; To = 'com/salon/owner' }
    [pscustomobject]@{ From = 'com/example/keifac_salon_owner'; To = 'com/salon/owner' }
    [pscustomobject]@{ From = 'com/kvlsalon/owner'; To = 'com/salon/owner' }
    [pscustomobject]@{ From = 'KaifacSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KeifacSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KvlSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'kaifac_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kaifac-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl-logo'; To = 'salon-logo' }
    [pscustomobject]@{ From = 'Kaifac'; To = 'Salon' }
    [pscustomobject]@{ From = 'Keifac'; To = 'Salon' }
    [pscustomobject]@{ From = 'KVL'; To = 'SALON' }
    [pscustomobject]@{ From = 'Kvl'; To = 'Salon' }
    [pscustomobject]@{ From = 'kaifac'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl'; To = 'salon' }
)

$contentReplacements = @(
    [pscustomobject]@{ From = 'com.example.kaifacSalonCustomer'; To = 'com.salon.customer' }
    [pscustomobject]@{ From = 'com.example.keifacSalonCustomer'; To = 'com.salon.customer' }
    [pscustomobject]@{ From = 'com.kvlsalon.customer'; To = 'com.salon.customer' }
    [pscustomobject]@{ From = 'com.example.kaifacSalonOwner'; To = 'com.salon.owner' }
    [pscustomobject]@{ From = 'com.example.keifacSalonOwner'; To = 'com.salon.owner' }
    [pscustomobject]@{ From = 'com.kvlsalon.owner'; To = 'com.salon.owner' }
    [pscustomobject]@{ From = 'Kaifac Salon'; To = 'Salon' }
    [pscustomobject]@{ From = 'Keifac Salon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KVL Salon'; To = 'Salon' }
    [pscustomobject]@{ From = 'Kvl Salon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KaifacSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KeifacSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'KvlSalon'; To = 'Salon' }
    [pscustomobject]@{ From = 'kaifac_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl_salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kaifac-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl-salon'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl-logo'; To = 'salon-logo' }
    [pscustomobject]@{ From = 'KAIFAC'; To = 'SALON' }
    [pscustomobject]@{ From = 'KEIFAC'; To = 'SALON' }
    [pscustomobject]@{ From = 'KVL'; To = 'SALON' }
    [pscustomobject]@{ From = 'Kaifac'; To = 'Salon' }
    [pscustomobject]@{ From = 'Keifac'; To = 'Salon' }
    [pscustomobject]@{ From = 'Kvl'; To = 'Salon' }
    [pscustomobject]@{ From = 'kaifac'; To = 'salon' }
    [pscustomobject]@{ From = 'keifac'; To = 'salon' }
    [pscustomobject]@{ From = 'kvl'; To = 'salon' }
    [pscustomobject]@{ From = 'كيفاك'; To = 'Salon' }
    [pscustomobject]@{ From = 'كيفك'; To = 'Salon' }
)

$trackedFiles = @(& git ls-files | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) })
if ($LASTEXITCODE -ne 0) {
    throw 'Unable to list tracked files.'
}

$movePlan = [System.Collections.Generic.List[object]]::new()
foreach ($source in $trackedFiles) {
    $target = Replace-Text -Value ([string]$source) -Replacements $pathReplacements
    if ($target -ne $source) {
        $movePlan.Add([pscustomobject]@{ Source = [string]$source; Target = $target })
    }
}

$duplicateTargets = @($movePlan | Group-Object Target | Where-Object Count -gt 1)
if ($duplicateTargets.Count -gt 0) {
    throw "Rename target collision detected: $(($duplicateTargets.Name) -join ', ')"
}

Write-Host "Renaming $($movePlan.Count) tracked paths..." -ForegroundColor Cyan
foreach ($move in $movePlan) {
    $targetDirectory = Split-Path -Parent $move.Target
    if (-not [string]::IsNullOrWhiteSpace($targetDirectory)) {
        New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
    }
    Invoke-Git -Arguments @('mv', '--', $move.Source, $move.Target)
}

$grepOutput = & git grep -I -l -i `
    -e 'kaifac' `
    -e 'keifac' `
    -e 'kvl' `
    -e 'كيفاك' `
    -e 'كيفك' `
    -- .
$grepExitCode = $LASTEXITCODE
if ($grepExitCode -notin @(0, 1)) {
    throw "git grep failed with exit code $grepExitCode."
}

$helperPaths = @(
    'scripts/rename-technical-identifiers-to-kvl.ps1',
    'scripts/rename-technical-identifiers-to-salon.ps1',
    'scripts/continue-partial-rename-to-salon.ps1'
)

$utf8WithoutBom = [System.Text.UTF8Encoding]::new($false)
$updatedFileCount = 0
foreach ($relativePath in @($grepOutput)) {
    if ([string]::IsNullOrWhiteSpace([string]$relativePath) -or $helperPaths -contains ([string]$relativePath)) {
        continue
    }

    $fullPath = Join-Path $repoRoot ([string]$relativePath)
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullPath)
    $updated = Replace-Text -Value $original -Replacements $contentReplacements
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullPath, $updated, $utf8WithoutBom)
        $updatedFileCount++
    }
}

foreach ($environmentPath in @('.env', 'admin/.env', 'pos/.env')) {
    $fullEnvironmentPath = Join-Path $repoRoot $environmentPath
    if (-not (Test-Path -LiteralPath $fullEnvironmentPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullEnvironmentPath)
    $updated = $original
    $updated = [regex]::Replace($updated, 'Jwt__Issuer=(?:Kaifac|Keifac|Kvl)Salon\.Api', 'Jwt__Issuer=Salon.Api', 'IgnoreCase')
    $updated = [regex]::Replace($updated, 'Jwt__Audience=(?:Kaifac|Keifac|Kvl)Salon\.Clients', 'Jwt__Audience=Salon.Clients', 'IgnoreCase')
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullEnvironmentPath, $updated, $utf8WithoutBom)
    }
}

if ($RemoveIgnoredBuildArtifacts) {
    foreach ($legacyPath in @(
        'apps/kaifac_salon_customer',
        'apps/keifac_salon_customer',
        'apps/kvl_salon_customer',
        'apps/kaifac_salon_owner',
        'apps/keifac_salon_owner',
        'apps/kvl_salon_owner'
    )) {
        $fullLegacyPath = Join-Path $repoRoot $legacyPath
        if (-not (Test-Path -LiteralPath $fullLegacyPath)) {
            continue
        }

        $remainingTrackedFiles = @(& git ls-files -- $legacyPath)
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to verify old folder: $legacyPath"
        }
        if ($remainingTrackedFiles.Count -gt 0) {
            throw "Tracked files still exist under $legacyPath."
        }

        Remove-Item -LiteralPath $fullLegacyPath -Recurse -Force
        Write-Host "Removed ignored artifacts from $legacyPath" -ForegroundColor Green
    }
}

foreach ($helperPath in $helperPaths) {
    & git rm --ignore-unmatch -- $helperPath | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to remove helper: $helperPath"
    }

    $fullHelperPath = Join-Path $repoRoot $helperPath
    if (Test-Path -LiteralPath $fullHelperPath) {
        Remove-Item -LiteralPath $fullHelperPath -Force
    }
}

$remainingPathMatches = @(
    & git ls-files |
        Where-Object { ([string]$_) -match '(?i)(kaifac|keifac|kvl|كيفاك|كيفك)' }
)
if ($LASTEXITCODE -ne 0) {
    throw 'Unable to scan tracked paths.'
}

$remainingContentMatches = @(
    & git grep -n -I -i `
        -e 'kaifac' `
        -e 'keifac' `
        -e 'kvl' `
        -e 'كيفاك' `
        -e 'كيفك' `
        -- .
)
$finalGrepExitCode = $LASTEXITCODE
if ($finalGrepExitCode -notin @(0, 1)) {
    throw "Final legacy scan failed with exit code $finalGrepExitCode."
}

if ($remainingPathMatches.Count -gt 0 -or $remainingContentMatches.Count -gt 0) {
    Write-Host 'Legacy identifiers still remain:' -ForegroundColor Red
    $remainingPathMatches | ForEach-Object { Write-Host "PATH: $_" }
    $remainingContentMatches | ForEach-Object { Write-Host "TEXT: $_" }
    throw 'Salon rename is incomplete.'
}

Write-Host ''
Write-Host "Renamed paths: $($movePlan.Count)" -ForegroundColor Green
Write-Host "Updated tracked text files: $updatedFileCount" -ForegroundColor Green
Write-Host 'PASS: No Kaifac, Keifac or KVL identifier remains in tracked source.' -ForegroundColor Green
Write-Host 'Next: run verification, review git status, then commit.' -ForegroundColor Cyan
