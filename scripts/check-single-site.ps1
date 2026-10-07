[CmdletBinding()]
param([Parameter(Mandatory = $true)][string]$BaseUrl)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$origin = $BaseUrl.TrimEnd('/')
$uri = $null
if (-not [Uri]::TryCreate($origin, [UriKind]::Absolute, [ref]$uri) -or
    $uri.Scheme -ne 'https' -or $uri.AbsolutePath -ne '/') {
    throw 'BaseUrl must be the HTTPS site origin, for example https://salon.example.com.'
}

function Get-Page([string]$path, [string]$title) {
    $response = Invoke-WebRequest -Uri "$origin$path" -UseBasicParsing -TimeoutSec 15
    if ($response.StatusCode -ne 200 -or $response.Content -notmatch "<title>$title</title>") {
        throw "$path did not serve $title."
    }
    Write-Host "PASS $path ($title)"
    return $response.Content
}

$adminHtml = Get-Page '/' 'Salon Admin'
$posHtml = Get-Page '/pos/' 'Salon POS'
if ($adminHtml -notmatch '/assets/' -or $posHtml -notmatch '/pos/assets/') {
    throw 'Admin or POS asset paths are missing from the pages.'
}

$assets = [regex]::Matches($adminHtml + $posHtml, '(?:src|href)="(/(?:pos/)?assets/[^"]+)"')
foreach ($asset in $assets) {
    $path = $asset.Groups[1].Value
    $response = Invoke-WebRequest -Uri "$origin$path" -Method Head -UseBasicParsing -TimeoutSec 15
    if ($response.StatusCode -ne 200) { throw "Asset failed: $path" }
    Write-Host "PASS $path"
}

$health = Invoke-RestMethod -Uri "$origin/health/ready" -TimeoutSec 15
if ($health.status -ne 'healthy' -or $health.database -ne 'sqlserver-connected') {
    throw '/health/ready did not confirm SQL connectivity.'
}
Write-Host 'PASS /health/ready (SQL connected)'

$setup = Invoke-RestMethod -Uri "$origin/api/setup/status" -TimeoutSec 15
if ($setup.isSetupCompleted -isnot [bool]) { throw '/api/setup/status returned an invalid response.' }
Write-Host "PASS /api/setup/status (completed: $($setup.isSetupCompleted))"
