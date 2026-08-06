[CmdletBinding()]
param(
    [switch]$Apply,
    [switch]$RemoveIgnoredBuildArtifacts
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-Git {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments,
        [switch]$CaptureOutput
    )

    if ($CaptureOutput) {
        $output = & git @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
        }
        return $output
    }

    & git @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "git $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Replace-OrderedText {
    param(
        [Parameter(Mandatory = $true)][string]$Value,
        [Parameter(Mandatory = $true)][System.Collections.Specialized.OrderedDictionary]$Replacements
    )

    $updated = $Value
    foreach ($key in $Replacements.Keys) {
        $updated = $updated.Replace([string]$key, [string]$Replacements[$key])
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
    throw 'The Git working tree must be clean before this rename. Commit, stash, or discard current changes first.'
}

$pathReplacements = [ordered]@{
    'com/example/kaifac_salon_customer' = 'com/kvlsalon/customer'
    'com/example/kaifac_salon_owner'    = 'com/kvlsalon/owner'
    'KaifacSalon'                       = 'KvlSalon'
    'kaifac_salon'                      = 'kvl_salon'
    'kaifac-salon'                      = 'kvl-salon'
    'keifac'                            = 'kvl'
    'kaifac'                            = 'kvl'
    'Keifac'                            = 'Kvl'
    'Kaifac'                            = 'Kvl'
}

$contentReplacements = [ordered]@{
    'com.example.kaifacSalonCustomer'   = 'com.kvlsalon.customer'
    'com.example.kaifacSalonOwner'      = 'com.kvlsalon.owner'
    'com.example.kaifac_salon_customer' = 'com.kvlsalon.customer'
    'com.example.kaifac_salon_owner'    = 'com.kvlsalon.owner'
    'KaifacSalon'                       = 'KvlSalon'
    'kaifac_salon'                      = 'kvl_salon'
    'kaifac-salon'                      = 'kvl-salon'
    'Kaifac Salon'                      = 'KVL Salon'
    'Keifac Salon'                      = 'KVL Salon'
    'kaifac.'                           = 'kvl.'
    'keifac.'                           = 'kvl.'
    'Kaifac'                            = 'Kvl'
    'Keifac'                            = 'Kvl'
    'kaifac'                            = 'kvl'
    'keifac'                            = 'kvl'
    'كيفاك'                             = 'KVL Salon'
    'كيفك'                              = 'KVL Salon'
}

Write-Host 'KVL technical rename plan' -ForegroundColor Cyan
Write-Host "Repository: $repoRoot"
Write-Host ''
Write-Host 'This operation will rename tracked technical paths and identifiers, including:'
Write-Host '- backend/KaifacSalon.sln -> backend/KvlSalon.sln'
Write-Host '- backend/src/KaifacSalon.* -> backend/src/KvlSalon.*'
Write-Host '- backend/tests/KaifacSalon.* -> backend/tests/KvlSalon.*'
Write-Host '- apps/kaifac_salon_customer -> apps/kvl_salon_customer'
Write-Host '- apps/kaifac_salon_owner -> apps/kvl_salon_owner'
Write-Host '- C# namespaces, project references, scripts, package names and storage keys'
Write-Host '- Android/iOS/macOS/Windows/Web technical app identifiers'
Write-Host ''
Write-Host 'The existing SQL Server database name and data will NOT be renamed.' -ForegroundColor Yellow
Write-Host 'Existing browser/mobile sessions will be signed out because local storage keys change.' -ForegroundColor Yellow

if (-not $Apply) {
    Write-Host ''
    Write-Host 'Dry run only. No files were changed.' -ForegroundColor Green
    Write-Host 'Run again with:'
    Write-Host '.\scripts\rename-technical-identifiers-to-kvl.ps1 -Apply'
    Write-Host ''
    Write-Host 'To also remove ignored Flutter/build artifacts left inside old app folders:'
    Write-Host '.\scripts\rename-technical-identifiers-to-kvl.ps1 -Apply -RemoveIgnoredBuildArtifacts'
    exit 0
}

$trackedFiles = @(
    Invoke-Git -Arguments @('ls-files') -CaptureOutput |
        Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
)
$movePlan = [System.Collections.Generic.List[object]]::new()

foreach ($source in $trackedFiles) {
    $target = Replace-OrderedText -Value $source -Replacements $pathReplacements
    if ($target -ne $source) {
        $movePlan.Add([pscustomobject]@{ Source = $source; Target = $target })
    }
}

$duplicateTargets = @($movePlan | Group-Object Target | Where-Object Count -gt 1)
if ($duplicateTargets.Count -gt 0) {
    $details = ($duplicateTargets | ForEach-Object Name) -join ', '
    throw "Rename target collision detected: $details"
}

Write-Host ''
Write-Host "Renaming $($movePlan.Count) tracked paths..." -ForegroundColor Cyan
foreach ($move in $movePlan) {
    $targetDirectory = Split-Path -Parent $move.Target
    if (-not [string]::IsNullOrWhiteSpace($targetDirectory)) {
        New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
    }
    Invoke-Git -Arguments @('mv', '--', $move.Source, $move.Target)
}

$patterns = @(
    'KaifacSalon', 'kaifac_salon', 'kaifac-salon',
    'Kaifac', 'kaifac', 'Keifac', 'keifac', 'كيفاك', 'كيفك'
)
$grepArguments = [System.Collections.Generic.List[string]]::new()
$grepArguments.AddRange([string[]]@('grep', '-I', '-l'))
foreach ($pattern in $patterns) {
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
    $fullPath = Join-Path $repoRoot $relativePath
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullPath)
    $updated = Replace-OrderedText -Value $original -Replacements $contentReplacements
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullPath, $updated, $utf8WithoutBom)
        $updatedFileCount++
    }
}

# Update local ignored environment files only for issuer/audience identifiers.
# The SQL database name is intentionally preserved so an existing database keeps working.
foreach ($environmentPath in @('.env', 'admin/.env', 'pos/.env')) {
    $fullEnvironmentPath = Join-Path $repoRoot $environmentPath
    if (-not (Test-Path -LiteralPath $fullEnvironmentPath -PathType Leaf)) {
        continue
    }

    $original = [System.IO.File]::ReadAllText($fullEnvironmentPath)
    $updated = $original.Replace('Jwt__Issuer=KaifacSalon.Api', 'Jwt__Issuer=KvlSalon.Api')
    $updated = $updated.Replace('Jwt__Audience=KaifacSalon.Clients', 'Jwt__Audience=KvlSalon.Clients')
    if ($updated -ne $original) {
        [System.IO.File]::WriteAllText($fullEnvironmentPath, $updated, $utf8WithoutBom)
    }
}

if ($RemoveIgnoredBuildArtifacts) {
    foreach ($legacyPath in @('apps/kaifac_salon_customer', 'apps/kaifac_salon_owner')) {
        $fullLegacyPath = Join-Path $repoRoot $legacyPath
        if (-not (Test-Path -LiteralPath $fullLegacyPath)) {
            continue
        }

        $remainingTrackedFiles = @(
            & git ls-files -- $legacyPath |
                Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) }
        )
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to verify the old folder before removal: $legacyPath"
        }
        if ($remainingTrackedFiles.Count -gt 0) {
            throw "Tracked files still exist under $legacyPath; refusing to remove it."
        }

        Remove-Item -LiteralPath $fullLegacyPath -Recurse -Force
        Write-Host "Removed ignored build artifacts from $legacyPath" -ForegroundColor Green
    }
}

# This migration helper intentionally contains the legacy names it searches for.
# Remove it from the final renamed project so no legacy technical identifiers remain.
$selfPath = 'scripts/rename-technical-identifiers-to-kvl.ps1'
if (Test-Path -LiteralPath (Join-Path $repoRoot $selfPath)) {
    Invoke-Git -Arguments @('rm', '--', $selfPath)
}

Write-Host ''
Write-Host "Renamed paths: $($movePlan.Count)" -ForegroundColor Green
Write-Host "Updated tracked text files: $updatedFileCount" -ForegroundColor Green
Write-Host ''
Write-Host 'Next required commands:' -ForegroundColor Cyan
Write-Host '.\scripts\verify-development.ps1 -IncludeBrowserTests -IncludeFlutter'
Write-Host 'git status'
Write-Host 'git diff --stat'
Write-Host ''
Write-Host 'Do not commit until all builds and tests pass.' -ForegroundColor Yellow
Write-Host 'To discard the tracked rename before committing:'
Write-Host 'git reset --hard HEAD'
Write-Host ''
Write-Host 'Note: ignored .env issuer/audience values are not reverted by git reset.' -ForegroundColor Yellow
Write-Host 'The local repository folder and GitHub repository name are outside tracked source files.' -ForegroundColor Yellow
Write-Host 'After committing, stop all servers, leave this directory, and rename the local folder manually if required.'
