param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken,
    [string]$Login,
    [string]$Password
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$testScriptPath = Join-Path $PSScriptRoot "test-phase2-functions.ps1"
if (-not (Test-Path $testScriptPath)) {
    throw "Phase 2 test script was not found: $testScriptPath"
}

# Windows PowerShell 5.1 treats UTF-8 files without a BOM as the local ANSI
# code page. Load the source explicitly as UTF-8 so bilingual test values are
# preserved and the script can be parsed reliably on every supported shell.
$utf8 = New-Object System.Text.UTF8Encoding($false)
$source = [System.IO.File]::ReadAllText($testScriptPath, $utf8)
$testScript = [ScriptBlock]::Create($source)

$arguments = @{
    BaseUrl = $BaseUrl
}

if (-not [string]::IsNullOrWhiteSpace($AccessToken)) {
    $arguments.AccessToken = $AccessToken
}
if (-not [string]::IsNullOrWhiteSpace($Login)) {
    $arguments.Login = $Login
}
if (-not [string]::IsNullOrWhiteSpace($Password)) {
    $arguments.Password = $Password
}

& $testScript @arguments
$exitCode = $LASTEXITCODE
if ($null -ne $exitCode -and $exitCode -ne 0) {
    exit $exitCode
}
