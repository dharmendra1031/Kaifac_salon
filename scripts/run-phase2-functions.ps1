param(
    [string]$BaseUrl = "",
    [string]$AccessToken,
    [string]$Login,
    [string]$Password
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

Add-Type -AssemblyName System.Net.Http

$testScriptPath = Join-Path $PSScriptRoot "test-phase2-functions.ps1"
if (-not (Test-Path $testScriptPath)) {
    throw "Phase 2 test script was not found: $testScriptPath"
}

function Get-ExceptionMessage {
    param([Parameter(Mandatory = $true)][Exception]$Exception)

    $messages = [System.Collections.Generic.List[string]]::new()
    $current = $Exception
    while ($null -ne $current) {
        if (-not [string]::IsNullOrWhiteSpace($current.Message)) {
            $messages.Add($current.Message)
        }
        $current = $current.InnerException
    }

    return ($messages | Select-Object -Unique) -join " -> "
}

function Test-Phase2Api {
    param([Parameter(Mandatory = $true)][string]$CandidateUrl)

    $handler = [System.Net.Http.HttpClientHandler]::new()
    if ($handler.PSObject.Properties.Name -contains "ServerCertificateCustomValidationCallback") {
        $handler.ServerCertificateCustomValidationCallback = {
            param($requestMessage, $certificate, $chain, $sslPolicyErrors)
            return $true
        }
    }
    else {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    }

    $probeClient = [System.Net.Http.HttpClient]::new($handler)
    $probeClient.Timeout = [TimeSpan]::FromSeconds(8)
    try {
        $response = $probeClient.GetAsync("$($CandidateUrl.TrimEnd('/'))/health").GetAwaiter().GetResult()
        return [pscustomobject]@{
            Url = $CandidateUrl.TrimEnd('/')
            Reachable = $true
            StatusCode = [int]$response.StatusCode
            Error = $null
        }
    }
    catch {
        return [pscustomobject]@{
            Url = $CandidateUrl.TrimEnd('/')
            Reachable = $false
            StatusCode = 0
            Error = Get-ExceptionMessage -Exception $_.Exception
        }
    }
    finally {
        $probeClient.Dispose()
        $handler.Dispose()
    }
}

$candidates = [System.Collections.Generic.List[string]]::new()
if (-not [string]::IsNullOrWhiteSpace($BaseUrl)) {
    $candidates.Add($BaseUrl.TrimEnd('/'))
}

# The API launch profile exposes both URLs. Keep the supplied URL first, then
# fall back to the other local endpoint to avoid development-certificate issues.
foreach ($candidate in @("https://localhost:7001", "http://localhost:5001")) {
    if (-not $candidates.Contains($candidate)) {
        $candidates.Add($candidate)
    }
}

$selectedUrl = $null
$probeFailures = [System.Collections.Generic.List[string]]::new()
foreach ($candidate in $candidates) {
    Write-Host "Checking API health at $candidate/health ..." -ForegroundColor Cyan
    $probe = Test-Phase2Api -CandidateUrl $candidate
    if ($probe.Reachable) {
        $selectedUrl = $probe.Url
        Write-Host "API is reachable at $selectedUrl (HTTP $($probe.StatusCode))." -ForegroundColor Green
        break
    }

    $probeFailures.Add("$candidate -> $($probe.Error)")
    Write-Host "API is not reachable at $candidate." -ForegroundColor Yellow
}

if ([string]::IsNullOrWhiteSpace($selectedUrl)) {
    $failureText = $probeFailures -join [Environment]::NewLine
    throw @"
The Kaifac Salon API is not reachable on the configured development URLs.

Start it in another PowerShell window:
  dotnet run --project .\backend\src\KaifacSalon.Api

Wait for one of these messages:
  Now listening on: https://localhost:7001
  Now listening on: http://localhost:5001

Connection details:
$failureText
"@
}

# Windows PowerShell 5.1 treats UTF-8 files without a BOM as the local ANSI
# code page. Load the source explicitly as UTF-8 so bilingual test values are
# preserved and the script can be parsed reliably on every supported shell.
$utf8 = New-Object System.Text.UTF8Encoding($false)
$source = [System.IO.File]::ReadAllText($testScriptPath, $utf8)

# Windows PowerShell 5.1 does not support `return if (...)` as an expression.
# Normalize the helper before compiling the UTF-8 test source. PowerShell 7
# also accepts the compatible form, so the same runner works in both shells.
$legacyReturnExpression = 'return if ($null -eq $property) { $null } else { $property.Value }'
$compatibleReturnExpression = @'
if ($null -eq $property) {
        return $null
    }

    return $property.Value
'@
$source = $source.Replace($legacyReturnExpression, $compatibleReturnExpression)

# `[ordered]@{}` creates an OrderedDictionary in Windows PowerShell 5.1 and it
# has no Clone() method. Inject a shallow-copy helper and rewrite every payload
# clone call before compiling the test source. Phase 2 payload copies contain
# scalar values only, so a shallow ordered copy is sufficient and intentional.
$copyHelper = @'
function Copy-Phase2Payload {
    param([Parameter(Mandatory = $true)][System.Collections.IDictionary]$Payload)

    $copy = [ordered]@{}
    foreach ($key in $Payload.Keys) {
        $copy[$key] = $Payload[$key]
    }

    return $copy
}
'@
$source = $source.Replace(
    'Add-Type -AssemblyName System.Net.Http',
    "Add-Type -AssemblyName System.Net.Http`r`n`r`n$copyHelper")
$source = $source -replace '(\$[A-Za-z_][A-Za-z0-9_]*)\.Clone\(\)', '(Copy-Phase2Payload -Payload $1)'

# Status checks must use the latest persisted id/version after update,
# concurrency and immutable-reference requests. Reload both records immediately
# before status changes so a stale local test reference cannot create a false 404.
$statusMarker = '    $deactivateAvailabilityResponse = Invoke-Api -Method PATCH -Path "/api/employee-availability/$availabilityId/status" -Token $AccessToken -Body @{'
$statusReplacement = @'
    $availabilityRefreshResponse = Invoke-Api -Method GET -Path "/api/employees/$employeeOneId/availability?includeInactive=true" -Token $AccessToken
    Assert-Status -Name "Refresh availability before status change" -Response $availabilityRefreshResponse -ExpectedStatus 200 -Required | Out-Null
    $freshAvailability = @($availabilityRefreshResponse.Json | Where-Object {
        $_.employeeId -eq $employeeOneId -and
        $_.branchId -eq $branchId -and
        $_.dayOfWeek -eq [int]$today.DayOfWeek -and
        ([string]$_.startTime).StartsWith("08:30") -and
        ([string]$_.endTime).StartsWith("17:30")
    } | Select-Object -First 1)
    Assert-True -Name "Updated availability remains addressable" -Condition ($freshAvailability.Count -eq 1) -Detail "Resolved the persisted availability id before status update" -Required | Out-Null
    $availabilityId = [string]$freshAvailability[0].id
    $availabilityVersion = [long]$freshAvailability[0].versionNumber

    $shiftRefreshResponse = Invoke-Api -Method GET -Path "/api/employee-shifts?employeeId=$employeeOneId&from=$effectiveFrom&to=$($today.AddDays(30).ToString('yyyy-MM-dd'))&includeInactive=true" -Token $AccessToken
    Assert-Status -Name "Refresh shift before status change" -Response $shiftRefreshResponse -ExpectedStatus 200 -Required | Out-Null
    $freshShift = @($shiftRefreshResponse.Json | Where-Object {
        $_.employeeId -eq $employeeOneId -and
        $_.branchId -eq $branchId -and
        $_.shiftDate -eq $shiftDate -and
        ([string]$_.startTime).StartsWith("08:30") -and
        ([string]$_.endTime).StartsWith("17:30")
    } | Select-Object -First 1)
    Assert-True -Name "Updated shift remains addressable" -Condition ($freshShift.Count -eq 1) -Detail "Resolved the persisted shift id before status update" -Required | Out-Null
    $shiftId = [string]$freshShift[0].id
    $shiftVersion = [long]$freshShift[0].versionNumber

    $deactivateAvailabilityResponse = Invoke-Api -Method PATCH -Path "/api/employee-availability/$availabilityId/status" -Token $AccessToken -Body @{
'@
if (-not $source.Contains($statusMarker)) {
    throw "Phase 2 status-test marker was not found in the test source."
}
$source = $source.Replace($statusMarker, $statusReplacement)

$testScript = [ScriptBlock]::Create($source)

$arguments = @{
    BaseUrl = $selectedUrl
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
