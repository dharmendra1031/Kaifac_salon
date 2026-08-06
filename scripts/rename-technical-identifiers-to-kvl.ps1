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

function Replace-LegacyText {
    param(
        [Parameter(Mandatory = $true)][string]$Value,
        [Parameter(Mandatory = $true)][object[]]$Replacements
    )

    $updated = $Value
    foreach ($replacement in $Replacements) {
        $updated = [regex]::Replace(
            $updated,
            [regex]::Escape([string]$replacement.From),
            [string]$replacement.To,
            [System.Text.RegularExpressions.RegexOptions]::IgnoreCase
        )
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
    [pscustomobject]@{ From = 'com/example/kaifac_salon_customer'; To = 'com/kvlsalon/customer' }
    [pscustomobject]@{ From = 'com/example/keifac_salon_customer'; To = 'com/kvlsalon/customer' }
    [pscustomobject]@{ From = 'com/example/kaifac_salon_owner'; To = 'com/kvlsalon/owner' }
    [pscustomobject]@{ From = 'com/example/keifac_salon_owner'; To = 'com/kvlsalon/owner' }
    [pscustomobject]@{ From = 'KaifacSalon'; To = 'KvlSalon' }
    [pscustomobject]@{ From = 'KeifacSalon'; To = 'KvlSalon' }
    [pscustomobject]@{ From = 'kaifac_salon'; To = 'kvl_salon' }
    [pscustomobject]@{ From = 'keifac_salon'; To = 'kvl_salon' }
    [pscustomobject]@{ From = 'kaifac-salon'; To = 'kvl-salon' }
    [pscustomobject]@{ From = 'keifac-salon'; To = 'kvl-salon' }
    [pscustomobject]@{ From = 'kaifac'; To = 'kvl' }
    [pscustomobject]@{ From = 'keifac'; To = 'kvl' }
)

$contentReplacements = @(
    [pscustomobject]@{ From = 'com.example.kaifacSalonCustomer'; To = 'com.kvlsalon.customer' }
    [pscustomobject]@{ From = 'com.example.keifacSalonCustomer'; To = 'com.kvlsalon.customer' }
    [pscustomobject]@{ From = 'com.example.kaifacSalonOwner'; To = 'com.kvlsalon.owner' }
    [pscustomobject]@{ From = 'com.example.keifacSalonOwner'; To = 'com.kvlsalon.owner' }
    [pscustomobject]@{ From = 'com.example.kaifac_salon_customer'; To = 'com.kvlsalon.customer' }
    [pscustomobject]@{ From = 'com.example.keifac_salon_customer'; To = 'com.kvlsalon.customer' }
    [pscustomobject]@{ From = 'com.example.kaifac_salon_owner'; To = 'com.kvlsalon.owner' }
    [pscustomobject]@{ From = 'com.example.keifac_salon_owner'; To = 'com.kvlsalon.owner' }
    [pscustomobject]@{ From = 'KaifacSalon'; To = 'KvlSalon' }
    [pscustomobject]@{ From = 'KeifacSalon'; To = 'KvlSalon' }
    [pscustomobject]@{ From = 'kaifac_salon'; To = 'kvl_salon' }
    [pscustomobject]@{ From = 'keifac_salon'; To = 'kvl_salon' }
    [pscustomobject]@{ From = 'kaifac-salon'; To = 'kvl-salon' }
    [pscustomobject]@{ From = 'keifac-salon'; To = 'kvl-salon' }
    [pscustomobject]@{ From = 'Kaifac Salon'; To = 'KVL Salon' }
    [pscustomobject]@{ From = 'Keifac Salon'; To = 'KVL Salon' }
    [pscustomobject]@{ From = 'kaifac'; To = 'kvl' }
    [pscustomobject]@{ From = 'keifac'; To = 'kvl' }
    [pscustomobject]@{ From = 'كيفاك'; To = 'KVL Salon' }
    [pscustomobject]@{ From = 'كيفك'; To = 'KVL Salon' }
)

Write-Host 'KVL complete technical rename' -ForegroundColor Cyan
Write-Host "Repository: $repoRoot"
Write-Host 'All Kaifac/Keifac spelling and case variants will be removed from tracked source.'
Write-Host 'The existing SQL Server database itself is not renamed by this script.' -ForegroundColor Yellow

if (-not $Apply) {
    Write-Host ''
    Write-Host 'Dry run only. No files were changed.' -ForegroundColor Green
    Write-Host 'Run:'
    Write-Host '.\scripts\rename-technical-identifiers-to-kvl.ps1 -Apply -RemoveIgnoredBuildArtifacts'
    exit 0
}

$trackedFiles = @(
    Invoke-Git -Arguments @('ls-files') -CaptureOutput |
        Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
)

$movePlan = [System.Collections.Generic.List[object]]::new()
foreach ($source in $trackedFiles) {
    $target = Replace-LegacyText -Value ([string]$source) -Replacements $pathReplacements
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

$legacyPatterns = @('kaifac', 'keifac', 'كيفاك', 'كيفك')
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

$matchedFiles = @(
    $grepOutput | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
)
$utf8WithoutBom = [System.Text.UTF8Encoding]::new($false)
$updatedFileCount = 0

foreach ($relativePath in $matchedFiles) {
    $fullPath = Join-Path $repoRoot ([string]$relativePath)
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullPath)
    $updated = Replace-LegacyText -Value $original -Replacements $contentReplacements
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullPath, $updated, $utf8WithoutBom)
        $updatedFileCount++
    }
}

# Update ignored local environment identifiers but preserve the existing database name.
foreach ($environmentPath in @('.env', 'admin/.env', 'pos/.env')) {
    $fullEnvironmentPath = Join-Path $repoRoot $environmentPath
    if (-not (Test-Path -LiteralPath $fullEnvironmentPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullEnvironmentPath)
    $updated = $original
    $updated = [regex]::Replace($updated, 'Jwt__Issuer=(?:Kaifac|Keifac)Salon\.Api', 'Jwt__Issuer=KvlSalon.Api', 'IgnoreCase')
    $updated = [regex]::Replace($updated, 'Jwt__Audience=(?:Kaifac|Keifac)Salon\.Clients', 'Jwt__Audience=KvlSalon.Clients', 'IgnoreCase')
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullEnvironmentPath, $updated, $utf8WithoutBom)
    }
}

if ($RemoveIgnoredBuildArtifacts) {
    foreach ($legacyPath in @(
        'apps/kaifac_salon_customer',
        'apps/keifac_salon_customer',
        'apps/kaifac_salon_owner',
        'apps/keifac_salon_owner'
    )) {
        $fullLegacyPath = Join-Path $repoRoot $legacyPath
        if (-not (Test-Path -LiteralPath $fullLegacyPath)) {
            continue
        }

        $remainingTrackedFiles = @(& git ls-files -- $legacyPath)
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to verify old folder: $legacyPath"
        }
        if (@($remainingTrackedFiles | Where-Object { $_ }).Count -gt 0) {
            throw "Tracked files still exist under $legacyPath."
        }

        Remove-Item -LiteralPath $fullLegacyPath -Recurse -Force
        Write-Host "Removed ignored artifacts: $legacyPath" -ForegroundColor Green
    }
}

# Remove this one-time migration helper before the final zero-match verification.
$selfPath = 'scripts/rename-technical-identifiers-to-kvl.ps1'
if (Test-Path -LiteralPath (Join-Path $repoRoot $selfPath)) {
    Invoke-Git -Arguments @('rm', '--', $selfPath)
}

$legacyNameMatches = @(
    Invoke-Git -Arguments @('ls-files') -CaptureOutput |
        Select-String -Pattern '(?i)kaifac|keifac|كيفاك|كيفك'
)

$finalGrepArguments = [System.Collections.Generic.List[string]]::new()
$finalGrepArguments.AddRange([string[]]@('grep', '-n', '-I', '-i'))
foreach ($pattern in $legacyPatterns) {
    $finalGrepArguments.Add('-e')
    $finalGrepArguments.Add($pattern)
}
$finalGrepArguments.Add('--')
$finalGrepArguments.Add('.')

$legacyContentMatches = @(& git @finalGrepArguments)
$finalGrepExitCode = $LASTEXITCODE
if ($finalGrepExitCode -notin @(0, 1)) {
    throw "Final git grep failed with exit code $finalGrepExitCode."
}

if ($legacyNameMatches.Count -gt 0 -or $legacyContentMatches.Count -gt 0) {
    Write-Host 'Legacy names still found:' -ForegroundColor Red
    $legacyNameMatches | ForEach-Object { Write-Host $_ }
    $legacyContentMatches | ForEach-Object { Write-Host $_ }
    throw 'Complete legacy-name removal did not finish. Review the matches above.'
}

Write-Host ''
Write-Host "Renamed tracked paths: $($movePlan.Count)" -ForegroundColor Green
Write-Host "Updated tracked text files: $updatedFileCount" -ForegroundColor Green
Write-Host 'PASS: No Kaifac, Keifac or Arabic legacy brand remains in tracked source.' -ForegroundColor Green
Write-Host ''
Write-Host 'Next:' -ForegroundColor Cyan
Write-Host '.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter'
Write-Host 'git status'
Write-Host 'git diff --stat'
Write-Host 'git add -A'
Write-Host 'git commit -m "Rename all technical identifiers to KvlSalon"'
Write-Host 'git push origin development'
