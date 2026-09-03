param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken = $env:SALON_SMOKE_ACCESS_TOKEN,
    [switch]$AllowUntrustedCertificate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$apiBaseUrl = $BaseUrl.TrimEnd("/")
$supportsSkipCertificateCheck = (Get-Command Invoke-RestMethod).Parameters.ContainsKey("SkipCertificateCheck")
$previousCallback = [System.Net.ServicePointManager]::ServerCertificateValidationCallback

function Invoke-Api {
    param([string]$Method, [string]$Path, [string]$Token, [object]$Body = $null)
    $parameters = @{
        Uri = "$apiBaseUrl$Path"
        Method = $Method
        Headers = @{ Authorization = "Bearer $Token"; Accept = "application/json, application/problem+json" }
        ErrorAction = "Stop"
    }
    if ($null -ne $Body) {
        $parameters.ContentType = "application/json"
        $parameters.Body = $Body | ConvertTo-Json -Depth 10 -Compress
    }
    if ($AllowUntrustedCertificate -and $supportsSkipCertificateCheck) {
        $parameters.SkipCertificateCheck = $true
    }
    Invoke-RestMethod @parameters
}

function Assert-True([bool]$Condition, [string]$Message) {
    if (-not $Condition) { throw "Assertion failed: $Message" }
    Write-Host "PASS: $Message" -ForegroundColor Green
}

try {
    if ([string]::IsNullOrWhiteSpace($AccessToken)) {
        throw "Set SALON_SMOKE_ACCESS_TOKEN or pass -AccessToken. The token is never printed."
    }
    if ($AllowUntrustedCertificate -and -not $supportsSkipCertificateCheck) {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    }

    $me = Invoke-Api GET "/api/auth/me" $AccessToken
    $branches = @($me.branches)
    Assert-True ($branches.Count -ge 2) "Account has at least two assigned active branches"
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$me.currentBranchId)) "Session exposes currentBranchId"
    Assert-True ($branches.branchId -contains $me.currentBranchId) "Current branch belongs to accessible branches"

    $target = $branches | Where-Object { $_.branchId -ne $me.currentBranchId } | Select-Object -First 1
    $switched = Invoke-Api POST "/api/auth/switch-branch" $AccessToken @{ branchId = $target.branchId }
    Assert-True ($switched.user.currentBranchId -eq $target.branchId) "Switch response selects requested branch"
    Assert-True ($switched.user.defaultBranchId -eq $me.defaultBranchId) "Branch switch preserves the configured default branch"
    Assert-True ($switched.accessToken -ne $AccessToken) "Branch switch rotates the access token"

    $switchedMe = Invoke-Api GET "/api/auth/me" $switched.accessToken
    Assert-True ($switchedMe.currentBranchId -eq $target.branchId) "New token preserves selected branch"
    Assert-True (@($switchedMe.branches).Count -eq $branches.Count) "Accessible branch list remains stable"

    $context = Invoke-Api GET "/api/context" $switched.accessToken
    Assert-True ($context.branchId -eq $target.branchId) "Protected API context uses selected branch"

    # Numeric BIGINT IDs replaced the old GUID identifiers. Use a valid numeric ID
    # that is extremely unlikely to exist so this verifies authorization, not model binding.
    $unassignedBranchId = [long]::MaxValue
    try {
        $null = Invoke-Api POST "/api/auth/switch-branch" $switched.accessToken @{ branchId = $unassignedBranchId }
        throw "Unauthorized numeric branch switch unexpectedly succeeded."
    }
    catch {
        $status = try { [int]$_.Exception.Response.StatusCode } catch { 0 }
        Assert-True ($status -eq 403) "Unassigned branch switch is rejected with HTTP 403"
    }

    Write-Host "Multi-branch authentication and context smoke verification completed successfully." -ForegroundColor Cyan
}
finally {
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback = $previousCallback
}
