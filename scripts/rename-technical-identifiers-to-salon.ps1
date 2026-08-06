[CmdletBinding()]
param(
    [switch]$Apply,
    [switch]$RemoveIgnoredBuildArtifacts
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [switch]$CaptureOutput
    )

    $output = & git @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }

    if ($CaptureOutput) {
        return $output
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

$repoRootLine = Invoke-Git -Arguments @('rev-parse', '--show-toplevel') -CaptureOutput | Select-Object -First 1
$repoRoot = ([string]$repoRootLine).Trim()
if ([string]::IsNullOrWhiteSpace($repoRoot)) {
    throw 'Run this script inside the repository.'
}

Set-Location $repoRoot

$branchLine = Invoke-Git -Arguments @('branch', '--show-current') -CaptureOutput | Select-Object -First 1
$branch = ([string]$branchLine).Trim()
if ($branch -ne 'development') {
    throw "Switch to the development branch first. Current branch: $branch"
}

$status = @(
    Invoke-Git -Arguments @('status', '--porcelain') -CaptureOutput |
        Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
)
if ($status.Count -gt 0) {
    throw 'The Git working tree must be clean before this rename.'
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

Write-Host 'Generic Salon technical rename' -ForegroundColor Cyan
Write-Host "Repository: $repoRoot"
Write-Host 'All Kaifac, Keifac and KVL source identifiers will become Salon.'
Write-Host 'The existing SQL Server database itself is not renamed by this script.' -ForegroundColor Yellow

if (-not $Apply) {
    Write-Host ''
    Write-Host 'Dry run only. No files were changed.' -ForegroundColor Green
    Write-Host 'Run:'
    Write-Host '.\scripts\rename-technical-identifiers-to-salon.ps1 -Apply -RemoveIgnoredBuildArtifacts'
    exit 0
}

$trackedFiles = @(
    Invoke-Git -Arguments @('ls-files') -CaptureOutput |
        Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
)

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

$legacyPatterns = @('kaifac', 'keifac', 'kvl', 'كيفاك', 'كيفك')
$grepArguments = [System.Collections.Generic.List[string]]::new()
$grepArguments.AddRange([string[]]@('grep', '-I', '-l', '-i'))
foreach ($pattern in $legacyPatterns) {
    $grepArguments.Add('-e')
    $grepArguments.Add($pattern)
}
$grepArguments.Add('--')
$grepArguments.Add('.')

$grepOutput = & git @grepArguments
$grepExitCode = $LASTEXITCODE
if ($grepExitCode -notin @(0, 1)) {
    throw "git grep failed with exit code $grepExitCode."
}

$selfPath = 'scripts/rename-technical-identifiers-to-salon.ps1'
$matchedFiles = @(
    $grepOutput |
        Where-Object {
            -not [string]::IsNullOrWhiteSpace([string]$_) -and
            ([string]$_) -ne $selfPath
        }
)

$utf8WithoutBom = [System.Text.UTF8Encoding]::new($false)
$updatedFileCount = 0
foreach ($relativePath in $matchedFiles) {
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

# Update ignored local environment identifiers, but preserve the existing database name.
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

        $remainingTrackedFiles = @(
            & git ls-files -- $legacyPath |
                Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
        )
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

# Remove both one-time rename helpers before the final scan.
foreach ($helperPath in @(
    'scripts/rename-technical-identifiers-to-kvl.ps1',
    'scripts/rename-technical-identifiers-to-salon.ps1'
)) {
    if (Test-Path -LiteralPath (Join-Path $repoRoot $helperPath)) {
        Invoke-Git -Arguments @('rm', '--', $helperPath)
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
    Write-Host ''
    Write-Host 'Legacy identifiers still remain:' -ForegroundColor Red
    $remainingPathMatches | ForEach-Object { Write-Host "PATH: $_" }
    $remainingContentMatches | ForEach-Object { Write-Host "TEXT: $_" }
    throw 'Salon rename is incomplete. Review the matches above.'
}

Write-Host ''
Write-Host "Renamed paths: $($movePlan.Count)" -ForegroundColor Green
Write-Host "Updated tracked text files: $updatedFileCount" -ForegroundColor Green
Write-Host 'PASS: No Kaifac, Keifac or KVL identifier remains in tracked source.' -ForegroundColor Green
Write-Host ''
Write-Host 'Next commands:' -ForegroundColor Cyan
Write-Host '.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter'
Write-Host 'git status'
Write-Host 'git diff --stat'
Write-Host ''
Write-Host 'Do not commit until verification passes.' -ForegroundColor Yellow
