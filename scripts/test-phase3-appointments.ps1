param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken = $env:KAIFAC_SMOKE_ACCESS_TOKEN,
    [string]$BranchId = $env:KAIFAC_SMOKE_BRANCH_ID,
    [ValidateRange(1, 31)]
    [int]$SearchDays = 14,
    [switch]$AllowUntrustedCertificate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$script:ApiBaseUrl = $BaseUrl.TrimEnd("/")
$script:Headers = @{
    Authorization = "Bearer $AccessToken"
    Accept = "application/json, application/problem+json"
}
$script:InvokeRestMethodSupportsSkipCertificateCheck =
    (Get-Command Invoke-RestMethod).Parameters.ContainsKey("SkipCertificateCheck")
$script:PreviousCertificateValidationCallback =
    [System.Net.ServicePointManager]::ServerCertificateValidationCallback

function Write-Step {
    param([string]$Message)
    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Write-Pass {
    param([string]$Message)
    Write-Host "PASS: $Message" -ForegroundColor Green
}

function Assert-True {
    param(
        [bool]$Condition,
        [string]$Message
    )
    if (-not $Condition) {
        throw "Assertion failed: $Message"
    }
}

function Get-HttpStatusCode {
    param([System.Management.Automation.ErrorRecord]$ErrorRecord)

    $response = $ErrorRecord.Exception.Response
    if ($null -eq $response) {
        return 0
    }

    try {
        return [int]$response.StatusCode
    }
    catch {
        return 0
    }
}

function Invoke-KaifacApi {
    param(
        [ValidateSet("GET", "POST", "PUT", "PATCH", "DELETE")]
        [string]$Method,
        [string]$Path,
        [object]$Body = $null
    )

    $parameters = @{
        Uri = "$script:ApiBaseUrl$Path"
        Method = $Method
        Headers = $script:Headers
        ErrorAction = "Stop"
    }

    if ($null -ne $Body) {
        $parameters.ContentType = "application/json"
        $parameters.Body = $Body | ConvertTo-Json -Depth 20 -Compress
    }

    if ($AllowUntrustedCertificate -and $script:InvokeRestMethodSupportsSkipCertificateCheck) {
        $parameters.SkipCertificateCheck = $true
    }

    return Invoke-RestMethod @parameters
}

function Assert-ApiStatus {
    param(
        [ValidateSet("GET", "POST", "PUT", "PATCH", "DELETE")]
        [string]$Method,
        [string]$Path,
        [object]$Body,
        [int]$ExpectedStatus
    )

    try {
        $null = Invoke-KaifacApi -Method $Method -Path $Path -Body $Body
    }
    catch {
        $statusCode = Get-HttpStatusCode -ErrorRecord $_
        if ($statusCode -eq $ExpectedStatus) {
            Write-Pass "$Method $Path returned expected HTTP $ExpectedStatus"
            return
        }

        throw
    }

    throw "Expected HTTP $ExpectedStatus from $Method $Path, but the request succeeded."
}

function Normalize-TimeOnly {
    param([string]$Value)

    $trimmed = $Value.Trim()
    if ($trimmed -match '^\d{2}:\d{2}$') {
        return "$trimmed`:00"
    }

    return $trimmed
}

function Invoke-LifecycleAction {
    param(
        [object]$Appointment,
        [string]$Action,
        [string]$ExpectedStatus,
        [string]$Reason = $null
    )

    $body = [ordered]@{
        versionNumber = [long]$Appointment.versionNumber
        reason = $Reason
    }

    $updated = Invoke-KaifacApi `
        -Method POST `
        -Path "/api/appointments/$($Appointment.id)/$Action" `
        -Body $body

    Assert-True `
        -Condition ([string]$updated.status -eq $ExpectedStatus) `
        -Message "Lifecycle action '$Action' should produce status '$ExpectedStatus'."

    Write-Pass "Lifecycle $Action -> $ExpectedStatus"
    return $updated
}

try {
    if ([string]::IsNullOrWhiteSpace($AccessToken)) {
        throw "Access token is required. Set `$env:KAIFAC_SMOKE_ACCESS_TOKEN or pass -AccessToken. The token is never printed."
    }

    if ($AllowUntrustedCertificate -and -not $script:InvokeRestMethodSupportsSkipCertificateCheck) {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    }

    Write-Step "Checking authenticated session"
    $me = Invoke-KaifacApi -Method GET -Path "/api/auth/me"
    Assert-True -Condition ($null -ne $me) -Message "Authenticated session response is required."
    Write-Pass "Authenticated as $($me.fullName)"

    $resolvedBranchId = if ([string]::IsNullOrWhiteSpace($BranchId)) {
        [string]$me.defaultBranchId
    }
    else {
        $BranchId.Trim()
    }

    Assert-True `
        -Condition (-not [string]::IsNullOrWhiteSpace($resolvedBranchId)) `
        -Message "A branch id could not be resolved."

    Write-Step "Loading appointment options"
    $encodedBranchId = [System.Uri]::EscapeDataString($resolvedBranchId)
    $options = Invoke-KaifacApi `
        -Method GET `
        -Path "/api/appointments/options?branchId=$encodedBranchId"

    Assert-True -Condition (@($options.services).Count -gt 0) -Message "At least one active service is required."
    Assert-True -Condition (@($options.employees).Count -gt 0) -Message "At least one bookable employee is required."

    $selectedService = $null
    foreach ($service in @($options.services)) {
        $eligibleEmployee = @($options.employees) |
            Where-Object { @($_.serviceIds) -contains [string]$service.id } |
            Select-Object -First 1

        if ($null -ne $eligibleEmployee) {
            $selectedService = $service
            break
        }
    }

    Assert-True `
        -Condition ($null -ne $selectedService) `
        -Message "No service has an active, bookable, skilled employee in the selected branch."

    Write-Pass "Selected service $($selectedService.code)"

    $today = [DateTime]::ParseExact(
        [string]$options.todayLocalDate,
        "yyyy-MM-dd",
        [System.Globalization.CultureInfo]::InvariantCulture)
    $fromDate = $today.ToString("yyyy-MM-dd")
    $toDate = $today.AddDays($SearchDays - 1).ToString("yyyy-MM-dd")

    Write-Step "Searching available slots"
    $slotSearchBody = [ordered]@{
        branchId = $resolvedBranchId
        from = $fromDate
        to = $toDate
        services = @(
            [ordered]@{
                serviceId = [string]$selectedService.id
                preferredEmployeeId = $null
            }
        )
    }

    $slotSearch = Invoke-KaifacApi `
        -Method POST `
        -Path "/api/appointments/available-slots" `
        -Body $slotSearchBody

    $slot = @($slotSearch.slots) | Select-Object -First 1
    Assert-True `
        -Condition ($null -ne $slot) `
        -Message "No available appointment slot was found. Configure employee availability or shifts before running the smoke test."

    $combination = @($slot.combinations) | Select-Object -First 1
    Assert-True -Condition ($null -ne $combination) -Message "The selected slot has no employee combination."

    $assignment = @($combination.assignments) | Select-Object -First 1
    Assert-True -Condition ($null -ne $assignment) -Message "The selected combination has no employee assignment."

    $slotDate = [string]$slot.date
    $slotTime = Normalize-TimeOnly -Value ([string]$slot.localStartTime)
    Write-Pass "Selected $slotDate $slotTime with employee $($assignment.employeeCode)"

    Write-Step "Resolving an active customer or walk-in fallback"
    $customer = $null
    try {
        $customerPage = Invoke-KaifacApi `
            -Method GET `
            -Path "/api/customers?page=1&pageSize=1&includeInactive=false"
        $customer = @($customerPage.items) | Select-Object -First 1
    }
    catch {
        Write-Warning "Customer lookup was unavailable. The runner will use a customerless walk-in when allowed."
    }

    if ($null -eq $customer -and -not [bool]$options.allowWalkIn) {
        throw "No active customer was found and walk-ins are disabled for this branch."
    }

    $source = if ($null -ne $customer) { "ADMIN" } else { "WALK_IN" }
    $guestName = if ($source -eq "WALK_IN") {
        "Phase 3 Smoke $([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))"
    }
    else {
        $null
    }

    $contributionMethod = ([string]$options.defaultContributionMethod).Trim().ToUpperInvariant()
    $contributionValue = if ($contributionMethod -eq "PERCENTAGE") { 100 } else { $null }
    $idempotencyKey = "phase3-smoke-$([Guid]::NewGuid().ToString('N'))"

    $createBody = [ordered]@{
        branchId = $resolvedBranchId
        customerId = if ($null -ne $customer) { [string]$customer.id } else { $null }
        guestName = $guestName
        guestMobile = $null
        source = $source
        localAppointmentDate = $slotDate
        localStartTime = $slotTime
        notes = "Automated Phase 3 smoke test. Safe to retain as a cancelled audit record."
        customerNotes = $null
        services = @(
            [ordered]@{
                serviceId = [string]$assignment.serviceId
                notes = $null
                employees = @(
                    [ordered]@{
                        employeeId = [string]$assignment.employeeId
                        isPrimary = $true
                        roleCode = $null
                        contributionMethod = $contributionMethod
                        contributionValue = $contributionValue
                    }
                )
            }
        )
        idempotencyKey = $idempotencyKey
        versionNumber = $null
    }

    Write-Step "Creating smoke appointment"
    $created = Invoke-KaifacApi -Method POST -Path "/api/appointments" -Body $createBody
    Assert-True -Condition (-not [string]::IsNullOrWhiteSpace([string]$created.id)) -Message "Created appointment id is required."
    Write-Pass "Created appointment $($created.appointmentNumber) with status $($created.status)"

    Write-Step "Verifying idempotency replay"
    $replayed = Invoke-KaifacApi -Method POST -Path "/api/appointments" -Body $createBody
    Assert-True `
        -Condition ([string]$replayed.id -eq [string]$created.id) `
        -Message "Replaying the same idempotency key must return the same appointment."
    Write-Pass "Idempotency replay returned the original appointment"

    Write-Step "Verifying double-booking protection"
    $conflictBody = $createBody | ConvertTo-Json -Depth 20 | ConvertFrom-Json
    $conflictBody.idempotencyKey = "phase3-conflict-$([Guid]::NewGuid().ToString('N'))"
    if ($source -eq "WALK_IN") {
        $conflictBody.guestName = "$guestName Conflict"
    }
    Assert-ApiStatus `
        -Method POST `
        -Path "/api/appointments" `
        -Body $conflictBody `
        -ExpectedStatus 409

    Write-Step "Verifying detail endpoint"
    $detail = Invoke-KaifacApi -Method GET -Path "/api/appointments/$($created.id)"
    Assert-True `
        -Condition ([string]$detail.appointmentNumber -eq [string]$created.appointmentNumber) `
        -Message "Appointment detail should match the created appointment."
    Assert-True -Condition (@($detail.services).Count -eq 1) -Message "Smoke appointment should contain one service."
    Write-Pass "Appointment detail and service assignment are correct"

    Write-Step "Verifying lifecycle transitions"
    $current = $detail
    if ([string]$current.status -eq "BOOKED") {
        $current = Invoke-LifecycleAction `
            -Appointment $current `
            -Action "confirm" `
            -ExpectedStatus "CONFIRMED"
    }
    if ([string]$current.status -eq "CONFIRMED") {
        $current = Invoke-LifecycleAction `
            -Appointment $current `
            -Action "check-in" `
            -ExpectedStatus "CHECKED_IN"
    }
    if ([string]$current.status -eq "CHECKED_IN") {
        $current = Invoke-LifecycleAction `
            -Appointment $current `
            -Action "start" `
            -ExpectedStatus "IN_SERVICE"
    }
    if ([string]$current.status -eq "IN_SERVICE") {
        $current = Invoke-LifecycleAction `
            -Appointment $current `
            -Action "cancel" `
            -ExpectedStatus "CANCELLED" `
            -Reason "Automated smoke test cleanup"
    }

    Assert-True `
        -Condition ([string]$current.status -eq "CANCELLED") `
        -Message "Smoke appointment must finish in CANCELLED status."

    Write-Step "Verifying list/search endpoint"
    $encodedAppointmentNumber = [System.Uri]::EscapeDataString([string]$current.appointmentNumber)
    $list = Invoke-KaifacApi `
        -Method GET `
        -Path "/api/appointments?branchId=$encodedBranchId&from=$slotDate&to=$slotDate&search=$encodedAppointmentNumber&page=1&pageSize=20"

    $listedAppointment = @($list.items) |
        Where-Object { [string]$_.id -eq [string]$current.id } |
        Select-Object -First 1

    Assert-True -Condition ($null -ne $listedAppointment) -Message "Created appointment should be returned by list/search."
    Assert-True `
        -Condition ([string]$listedAppointment.status -eq "CANCELLED") `
        -Message "List/search should show the final cancelled status."
    Write-Pass "List/search returns the final appointment state"

    $finalDetail = Invoke-KaifacApi -Method GET -Path "/api/appointments/$($current.id)"
    Assert-True `
        -Condition (@($finalDetail.statusHistory).Count -ge 3) `
        -Message "Status history should contain create and lifecycle transitions."

    Write-Host ""
    Write-Host "Phase 3 appointment API smoke test passed." -ForegroundColor Green
    Write-Host "Appointment: $($finalDetail.appointmentNumber)"
    Write-Host "Final status: $($finalDetail.status)"
    Write-Host "Branch: $($finalDetail.branchCode)"
    Write-Host "Slot: $($finalDetail.localAppointmentDate) $($finalDetail.localStartTime)"
}
catch {
    Write-Host ""
    Write-Host "Phase 3 appointment API smoke test failed." -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    exit 1
}
finally {
    if ($AllowUntrustedCertificate -and -not $script:InvokeRestMethodSupportsSkipCertificateCheck) {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback =
            $script:PreviousCertificateValidationCallback
    }
}
