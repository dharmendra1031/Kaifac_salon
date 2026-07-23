param(
    [string]$ApiBaseUrl = "https://localhost:7001",
    [switch]$AllowUntrustedCertificate
)

$ErrorActionPreference = "Stop"
$token = $env:KAIFAC_SMOKE_ACCESS_TOKEN
if ([string]::IsNullOrWhiteSpace($token)) { throw "Set KAIFAC_SMOKE_ACCESS_TOKEN to an authenticated user token with reports.view and reports.export." }
$headers = @{ Authorization = "Bearer $token" }
$requestOptions = @{ Headers = $headers }
if ($AllowUntrustedCertificate -and (Get-Command Invoke-RestMethod).Parameters.ContainsKey("SkipCertificateCheck")) { $requestOptions.SkipCertificateCheck = $true }
$today = Get-Date -Format "yyyy-MM-dd"
$from = (Get-Date).AddDays(-30).ToString("yyyy-MM-dd")
$catalog = Invoke-RestMethod @requestOptions -Uri "$ApiBaseUrl/api/reports/catalog"
$reports = @($catalog | ForEach-Object { $_.reports } | Where-Object { $_.isAvailable })
if ($reports.Count -ne 29) { throw "Expected 29 available reports, found $($reports.Count)." }

$dedicated = @("sales-summary", "branch-performance", "tax-summary", "discount-performance", "payment-reconciliation", "refund-reconciliation", "sales-performance")
foreach ($report in $reports) {
    $key = $report.key
    if ($key -notin $dedicated) {
        $page = Invoke-RestMethod @requestOptions -Uri "$ApiBaseUrl/api/reports/detail/$key`?from=$from&to=$today&page=1&pageSize=25"
        if ($page.reportKey -ne $key -or $page.page -ne 1 -or $page.pageSize -ne 25) { throw "Invalid paged response for $key." }
    }
    $export = Invoke-WebRequest @requestOptions -Uri "$ApiBaseUrl/api/reports/export/$key`?from=$from&to=$today"
    if ($export.StatusCode -ne 200 -or $export.Headers."Content-Type" -notlike "text/csv*") { throw "CSV export failed for $key." }
}

Write-Host "Reports smoke passed: $($reports.Count) catalog reports, paged detail APIs, and report-specific CSV exports."
