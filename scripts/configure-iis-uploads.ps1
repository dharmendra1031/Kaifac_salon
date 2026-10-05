[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$SiteName,
    [Parameter(Mandatory = $true)][string]$ApiWebRoot
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Import-Module WebAdministration

$site = Get-Website -Name $SiteName -ErrorAction Stop
$webRoot = (Resolve-Path -LiteralPath $ApiWebRoot -ErrorAction Stop).Path
$uploads = Join-Path $webRoot 'uploads'

if (-not (Test-Path -LiteralPath $uploads -PathType Container)) {
    throw "Backend uploads directory does not exist: $uploads"
}

$existing = Get-WebVirtualDirectory -Site $site.Name -Name 'uploads' -ErrorAction SilentlyContinue
if ($existing) {
    $currentPath = [Environment]::ExpandEnvironmentVariables($existing.PhysicalPath).TrimEnd('\')
    if ($currentPath -ine $uploads.TrimEnd('\')) {
        throw "IIS /uploads already points to '$currentPath'. No change made."
    }
    Write-Host "IIS /uploads already points to $uploads"
    return
}

New-WebVirtualDirectory -Site $site.Name -Name 'uploads' -PhysicalPath $uploads | Out-Null
Write-Host "Mapped $($site.Name)/uploads to $uploads"
Write-Host 'Test a known image URL. It must return image/png, image/jpeg or image/webp, not text/html.'
