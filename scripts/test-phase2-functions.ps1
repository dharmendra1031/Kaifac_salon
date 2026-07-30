param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken,
    [string]$Login,
    [string]$Password
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

Add-Type -AssemblyName System.Net.Http

$BaseUrl = $BaseUrl.TrimEnd('/')
$results = [System.Collections.Generic.List[object]]::new()
$runId = [DateTimeOffset]::UtcNow.ToString("yyyyMMddHHmmss")
$invariantCulture = [System.Globalization.CultureInfo]::InvariantCulture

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

$client = [System.Net.Http.HttpClient]::new($handler)
$client.Timeout = [TimeSpan]::FromSeconds(45)

function Convert-SecureStringToPlainText {
    param([Parameter(Mandatory = $true)][Security.SecureString]$SecureValue)

    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($SecureValue)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

function Invoke-Api {
    param(
        [Parameter(Mandatory = $true)][string]$Method,
        [Parameter(Mandatory = $true)][string]$Path,
        [object]$Body,
        [string]$Token
    )

    $request = [System.Net.Http.HttpRequestMessage]::new(
        [System.Net.Http.HttpMethod]::new($Method.ToUpperInvariant()),
        "$BaseUrl$Path")

    if (-not [string]::IsNullOrWhiteSpace($Token)) {
        $request.Headers.Authorization =
            [System.Net.Http.Headers.AuthenticationHeaderValue]::new("Bearer", $Token)
    }

    if ($null -ne $Body) {
        $jsonBody = $Body | ConvertTo-Json -Depth 20 -Compress
        $request.Content = [System.Net.Http.StringContent]::new(
            $jsonBody,
            [Text.Encoding]::UTF8,
            "application/json")
    }

    try {
        $response = $client.SendAsync($request).GetAwaiter().GetResult()
        $responseText = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $parsedJson = $null

        if (-not [string]::IsNullOrWhiteSpace($responseText)) {
            try {
                $parsedJson = $responseText | ConvertFrom-Json
            }
            catch {
                $parsedJson = $null
            }
        }

        return [pscustomobject]@{
            StatusCode = [int]$response.StatusCode
            Body = $responseText
            Json = $parsedJson
        }
    }
    finally {
        $request.Dispose()
    }
}

function Add-TestResult {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Passed,
        [Parameter(Mandatory = $true)][string]$Detail
    )

    $results.Add([pscustomobject]@{
        Test = $Name
        Result = if ($Passed) { "PASS" } else { "FAIL" }
        Detail = $Detail
    })

    $prefix = if ($Passed) { "[PASS]" } else { "[FAIL]" }
    Write-Host "$prefix $Name - $Detail" -ForegroundColor $(if ($Passed) { "Green" } else { "Red" })
}

function Assert-Status {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)]$Response,
        [Parameter(Mandatory = $true)][int[]]$ExpectedStatus,
        [switch]$Required
    )

    $passed = $ExpectedStatus -contains $Response.StatusCode
    $detail = "HTTP $($Response.StatusCode); expected $($ExpectedStatus -join ', ')"
    if (-not $passed -and -not [string]::IsNullOrWhiteSpace($Response.Body)) {
        $detail += "; body: $($Response.Body)"
    }

    Add-TestResult -Name $Name -Passed $passed -Detail $detail
    if (-not $passed -and $Required) {
        throw "Required test '$Name' failed."
    }

    return $passed
}

function Assert-True {
    param(
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][bool]$Condition,
        [Parameter(Mandatory = $true)][string]$Detail,
        [switch]$Required
    )

    Add-TestResult -Name $Name -Passed $Condition -Detail $Detail
    if (-not $Condition -and $Required) {
        throw "Required test '$Name' failed."
    }

    return $Condition
}

function Get-PropertyValue {
    param(
        [object]$Object,
        [Parameter(Mandatory = $true)][string]$Name
    )

    if ($null -eq $Object) {
        return $null
    }

    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property) {
        return $null
    }

    return $property.Value
}

function Copy-Dictionary {
    param([Parameter(Mandatory = $true)][System.Collections.IDictionary]$Source)

    $copy = [ordered]@{}
    foreach ($key in $Source.Keys) {
        $copy[$key] = $Source[$key]
    }
    return $copy
}

function New-EmployeePayload {
    param(
        [Parameter(Mandatory = $true)][string]$Code,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][string]$ArabicName,
        [Parameter(Mandatory = $true)][string]$Mobile,
        [Parameter(Mandatory = $true)][string]$Email,
        [Parameter(Mandatory = $true)][string]$BranchId,
        [Parameter(Mandatory = $true)][string]$ServiceId,
        [long]$VersionNumber = 0
    )

    $payload = [ordered]@{
        code = $Code
        nameEnglish = $Name
        nameArabic = $ArabicName
        mobile = $Mobile
        email = $Email
        jobTitleEnglish = "Phase 2 Tester"
        # Keep the smoke runner ASCII-compatible because Windows PowerShell 5.1
        # decodes UTF-8 scripts without a BOM using the active ANSI code page.
        jobTitleArabic = "Phase 2 Tester Arabic"
        hireDate = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        isBookable = $true
        notes = "Automated Phase 2 function smoke test $runId"
        branches = @(
            [ordered]@{
                branchId = $BranchId
                isPrimary = $true
            }
        )
        skills = @(
            [ordered]@{
                serviceId = $ServiceId
                proficiencyLevel = 4
                customDurationMinutes = $null
                isBookable = $true
            }
        )
    }

    if ($VersionNumber -gt 0) {
        $payload.versionNumber = $VersionNumber
    }

    return $payload
}

function New-ProductPayload {
    param(
        [Parameter(Mandatory = $true)][string]$Code,
        [Parameter(Mandatory = $true)][string]$Name,
        [Parameter(Mandatory = $true)][decimal]$CostPrice,
        [Parameter(Mandatory = $true)][decimal]$RetailPrice,
        [long]$VersionNumber = 0
    )

    $payload = [ordered]@{
        code = $Code
        nameEnglish = $Name
        nameArabic = "Phase 2 Test Product Arabic"
        descriptionEnglish = "Automated Phase 2 smoke test product"
        descriptionArabic = "Automated Phase 2 Test Product Arabic"
        brand = "Keifac Test"
        unitOfMeasure = "PCS"
        costPrice = $CostPrice
        retailPrice = $RetailPrice
        displayOrder = 10
        trackStock = $true
    }

    if ($VersionNumber -gt 0) {
        $payload.versionNumber = $VersionNumber
    }

    return $payload
}

try {
    Write-Host "Running Phase 2 API function smoke tests against $BaseUrl" -ForegroundColor Cyan

    if ([string]::IsNullOrWhiteSpace($AccessToken)) {
        if ([string]::IsNullOrWhiteSpace($Login)) {
            $Login = Read-Host "Owner login email or phone"
        }
        if ([string]::IsNullOrWhiteSpace($Password)) {
            $Password = Convert-SecureStringToPlainText (Read-Host "Owner password" -AsSecureString)
        }

        $loginResponse = Invoke-Api -Method POST -Path "/api/auth/login" -Body @{
            login = $Login
            password = $Password
        }
        Assert-Status -Name "Authentication login" -Response $loginResponse -ExpectedStatus 200 -Required | Out-Null
        $AccessToken = [string](Get-PropertyValue -Object $loginResponse.Json -Name "accessToken")
        Assert-True -Name "Login returns access token" -Condition (-not [string]::IsNullOrWhiteSpace($AccessToken)) -Detail "Access token is present" -Required | Out-Null
    }

    $meResponse = Invoke-Api -Method GET -Path "/api/auth/me" -Token $AccessToken
    Assert-Status -Name "Authenticated user profile" -Response $meResponse -ExpectedStatus 200 -Required | Out-Null

    $employeeOptionsResponse = Invoke-Api -Method GET -Path "/api/employees/options" -Token $AccessToken
    Assert-Status -Name "Employee options" -Response $employeeOptionsResponse -ExpectedStatus 200 -Required | Out-Null
    $employeeBranches = @(Get-PropertyValue -Object $employeeOptionsResponse.Json -Name "branches")
    $services = @(Get-PropertyValue -Object $employeeOptionsResponse.Json -Name "services")
    $manageableEmployeeBranches = @($employeeBranches | Where-Object { $_.canManage -eq $true })
    Assert-True -Name "Manageable employee branch exists" -Condition ($manageableEmployeeBranches.Count -gt 0) -Detail "$($manageableEmployeeBranches.Count) manageable branch(es)" -Required | Out-Null
    Assert-True -Name "Active service option exists" -Condition ($services.Count -gt 0) -Detail "$($services.Count) active service(s)" -Required | Out-Null

    $branchId = [string]$manageableEmployeeBranches[0].id
    $secondBranchId = if ($manageableEmployeeBranches.Count -gt 1) { [string]$manageableEmployeeBranches[1].id } else { $branchId }
    $serviceId = [string]$services[0].id

    $employeeListResponse = Invoke-Api -Method GET -Path "/api/employees?includeInactive=true" -Token $AccessToken
    Assert-Status -Name "List employees" -Response $employeeListResponse -ExpectedStatus 200 | Out-Null

    $nullArraysResponse = Invoke-Api -Method POST -Path "/api/employees" -Token $AccessToken -Body @{
        code = "EMP-NULL-$runId"
        nameEnglish = "Null Arrays"
        nameArabic = "Empty Arrays Arabic"
        mobile = $null
        email = $null
        jobTitleEnglish = $null
        jobTitleArabic = $null
        hireDate = [DateTime]::UtcNow.ToString("yyyy-MM-dd")
        isBookable = $true
        notes = $null
        branches = $null
        skills = $null
    }
    Assert-Status -Name "Null employee arrays return validation" -Response $nullArraysResponse -ExpectedStatus 400 | Out-Null

    $noPrimaryPayload = New-EmployeePayload -Code "EMP-NP-$runId" -Name "No Primary" -ArabicName "No Primary Arabic" -Mobile "+919100000001" -Email "no-primary-$runId@example.com" -BranchId $branchId -ServiceId $serviceId
    $noPrimaryPayload.branches[0].isPrimary = $false
    $noPrimaryResponse = Invoke-Api -Method POST -Path "/api/employees" -Token $AccessToken -Body $noPrimaryPayload
    Assert-Status -Name "Employee requires exactly one primary branch" -Response $noPrimaryResponse -ExpectedStatus 400 | Out-Null

    $mobileOne = "+919" + (Get-Random -Minimum 100000000 -Maximum 999999999)
    $employeeOneCode = "EMP-A-$runId"
    $employeeOnePayload = New-EmployeePayload -Code $employeeOneCode -Name "Phase 2 Employee A" -ArabicName "Phase 2 Employee A Arabic" -Mobile $mobileOne -Email "employee-a-$runId@example.com" -BranchId $branchId -ServiceId $serviceId
    $createEmployeeOneResponse = Invoke-Api -Method POST -Path "/api/employees" -Token $AccessToken -Body $employeeOnePayload
    Assert-Status -Name "Create employee" -Response $createEmployeeOneResponse -ExpectedStatus 201 -Required | Out-Null
    $employeeOne = $createEmployeeOneResponse.Json
    $employeeOneId = [string]$employeeOne.id
    $employeeOneVersion = [long]$employeeOne.versionNumber

    $duplicateEmployeeResponse = Invoke-Api -Method POST -Path "/api/employees" -Token $AccessToken -Body $employeeOnePayload
    Assert-Status -Name "Duplicate employee identity rejected" -Response $duplicateEmployeeResponse -ExpectedStatus 409 | Out-Null

    $getEmployeeResponse = Invoke-Api -Method GET -Path "/api/employees/$employeeOneId" -Token $AccessToken
    Assert-Status -Name "Get employee detail" -Response $getEmployeeResponse -ExpectedStatus 200 | Out-Null

    $employeeUpdatePayload = New-EmployeePayload -Code $employeeOneCode -Name "Phase 2 Employee A Updated" -ArabicName "Phase 2 Employee A Updated Arabic" -Mobile $mobileOne -Email "employee-a-$runId@example.com" -BranchId $branchId -ServiceId $serviceId -VersionNumber $employeeOneVersion
    $employeeUpdatePayload.skills[0].proficiencyLevel = 5
    $employeeUpdatePayload.skills[0].customDurationMinutes = 45
    $updateEmployeeResponse = Invoke-Api -Method PUT -Path "/api/employees/$employeeOneId" -Token $AccessToken -Body $employeeUpdatePayload
    Assert-Status -Name "Update employee" -Response $updateEmployeeResponse -ExpectedStatus 200 -Required | Out-Null
    $employeeOne = $updateEmployeeResponse.Json
    $employeeOneVersion = [long]$employeeOne.versionNumber

    $staleEmployeeResponse = Invoke-Api -Method PUT -Path "/api/employees/$employeeOneId" -Token $AccessToken -Body $employeeUpdatePayload
    Assert-Status -Name "Stale employee update rejected" -Response $staleEmployeeResponse -ExpectedStatus 409 | Out-Null

    $mobileTwo = "+918" + (Get-Random -Minimum 100000000 -Maximum 999999999)
    $employeeTwoPayload = New-EmployeePayload -Code "EMP-B-$runId" -Name "Phase 2 Employee B" -ArabicName "Phase 2 Employee B Arabic" -Mobile $mobileTwo -Email "employee-b-$runId@example.com" -BranchId $branchId -ServiceId $serviceId
    $createEmployeeTwoResponse = Invoke-Api -Method POST -Path "/api/employees" -Token $AccessToken -Body $employeeTwoPayload
    Assert-Status -Name "Create second employee" -Response $createEmployeeTwoResponse -ExpectedStatus 201 -Required | Out-Null
    $employeeTwoId = [string]$createEmployeeTwoResponse.Json.id

    $today = [DateTime]::UtcNow.Date
    $effectiveFrom = $today.ToString("yyyy-MM-dd")
    $availabilityPayload = [ordered]@{
        employeeId = $employeeOneId
        branchId = $branchId
        dayOfWeek = [int]$today.DayOfWeek
        startTime = "09:00:00"
        endTime = "18:00:00"
        effectiveFrom = $effectiveFrom
        effectiveTo = $null
        isAvailable = $true
    }
    $createAvailabilityResponse = Invoke-Api -Method POST -Path "/api/employee-availability" -Token $AccessToken -Body $availabilityPayload
    Assert-Status -Name "Create availability rule" -Response $createAvailabilityResponse -ExpectedStatus 201 -Required | Out-Null
    $availability = $createAvailabilityResponse.Json
    $availabilityId = [string]$availability.id
    $availabilityVersion = [long]$availability.versionNumber

    $overlapAvailabilityPayload = Copy-Dictionary $availabilityPayload
    $overlapAvailabilityPayload.startTime = "12:00:00"
    $overlapAvailabilityPayload.endTime = "20:00:00"
    $overlapAvailabilityResponse = Invoke-Api -Method POST -Path "/api/employee-availability" -Token $AccessToken -Body $overlapAvailabilityPayload
    Assert-Status -Name "Overlapping availability rejected" -Response $overlapAvailabilityResponse -ExpectedStatus 409 | Out-Null

    $availabilityListResponse = Invoke-Api -Method GET -Path "/api/employees/$employeeOneId/availability?includeInactive=true" -Token $AccessToken
    Assert-Status -Name "List employee availability" -Response $availabilityListResponse -ExpectedStatus 200 | Out-Null

    $availabilityUpdatePayload = Copy-Dictionary $availabilityPayload
    $availabilityUpdatePayload.startTime = "08:30:00"
    $availabilityUpdatePayload.endTime = "17:30:00"
    $availabilityUpdatePayload.versionNumber = $availabilityVersion
    $updateAvailabilityResponse = Invoke-Api -Method PUT -Path "/api/employee-availability/$availabilityId" -Token $AccessToken -Body $availabilityUpdatePayload
    Assert-Status -Name "Update availability rule" -Response $updateAvailabilityResponse -ExpectedStatus 200 -Required | Out-Null
    $availability = $updateAvailabilityResponse.Json
    $availabilityVersion = [long]$availability.versionNumber

    $staleAvailabilityResponse = Invoke-Api -Method PUT -Path "/api/employee-availability/$availabilityId" -Token $AccessToken -Body $availabilityUpdatePayload
    Assert-Status -Name "Stale availability update rejected" -Response $staleAvailabilityResponse -ExpectedStatus 409 | Out-Null

    $changeAvailabilityEmployeePayload = Copy-Dictionary $availabilityUpdatePayload
    $changeAvailabilityEmployeePayload.employeeId = $employeeTwoId
    $changeAvailabilityEmployeePayload.versionNumber = $availabilityVersion
    $changeAvailabilityEmployeeResponse = Invoke-Api -Method PUT -Path "/api/employee-availability/$availabilityId" -Token $AccessToken -Body $changeAvailabilityEmployeePayload
    Assert-Status -Name "Availability employee cannot be changed" -Response $changeAvailabilityEmployeeResponse -ExpectedStatus 409 | Out-Null

    $shiftDate = $today.AddDays(7).ToString("yyyy-MM-dd")
    $shiftPayload = [ordered]@{
        employeeId = $employeeOneId
        branchId = $branchId
        shiftDate = $shiftDate
        startTime = "09:00:00"
        endTime = "18:00:00"
        breakMinutes = 60
    }
    $createShiftResponse = Invoke-Api -Method POST -Path "/api/employee-shifts" -Token $AccessToken -Body $shiftPayload
    Assert-Status -Name "Create employee shift" -Response $createShiftResponse -ExpectedStatus 201 -Required | Out-Null
    $shift = $createShiftResponse.Json
    $shiftId = [string]$shift.id
    $shiftVersion = [long]$shift.versionNumber

    $overlapShiftPayload = Copy-Dictionary $shiftPayload
    $overlapShiftPayload.branchId = $secondBranchId
    $overlapShiftPayload.startTime = "12:00:00"
    $overlapShiftPayload.endTime = "20:00:00"
    $overlapShiftPayload.breakMinutes = 30
    $overlapShiftResponse = Invoke-Api -Method POST -Path "/api/employee-shifts" -Token $AccessToken -Body $overlapShiftPayload
    Assert-Status -Name "Overlapping employee shift rejected" -Response $overlapShiftResponse -ExpectedStatus 409 | Out-Null

    $shiftListResponse = Invoke-Api -Method GET -Path "/api/employee-shifts?employeeId=$employeeOneId&from=$effectiveFrom&to=$($today.AddDays(30).ToString('yyyy-MM-dd'))&includeInactive=true" -Token $AccessToken
    Assert-Status -Name "List employee shifts" -Response $shiftListResponse -ExpectedStatus 200 | Out-Null

    $changeShiftEmployeePayload = Copy-Dictionary $shiftPayload
    $changeShiftEmployeePayload.employeeId = $employeeTwoId
    $changeShiftEmployeePayload.versionNumber = $shiftVersion
    $changeShiftEmployeeResponse = Invoke-Api -Method PUT -Path "/api/employee-shifts/$shiftId" -Token $AccessToken -Body $changeShiftEmployeePayload
    Assert-Status -Name "Existing shift employee cannot be changed" -Response $changeShiftEmployeeResponse -ExpectedStatus 409 | Out-Null

    $shiftUpdatePayload = Copy-Dictionary $shiftPayload
    $shiftUpdatePayload.startTime = "08:30:00"
    $shiftUpdatePayload.endTime = "17:30:00"
    $shiftUpdatePayload.breakMinutes = 45
    $shiftUpdatePayload.versionNumber = $shiftVersion
    $updateShiftResponse = Invoke-Api -Method PUT -Path "/api/employee-shifts/$shiftId" -Token $AccessToken -Body $shiftUpdatePayload
    Assert-Status -Name "Update employee shift" -Response $updateShiftResponse -ExpectedStatus 200 -Required | Out-Null
    $shift = $updateShiftResponse.Json
    $shiftVersion = [long]$shift.versionNumber

    $staleShiftResponse = Invoke-Api -Method PUT -Path "/api/employee-shifts/$shiftId" -Token $AccessToken -Body $shiftUpdatePayload
    Assert-Status -Name "Stale shift update rejected" -Response $staleShiftResponse -ExpectedStatus 409 | Out-Null

    $deactivateAvailabilityResponse = Invoke-Api -Method PATCH -Path "/api/employee-availability/$availabilityId/status" -Token $AccessToken -Body @{
        isActive = $false
        versionNumber = $availabilityVersion
    }
    Assert-Status -Name "Deactivate availability" -Response $deactivateAvailabilityResponse -ExpectedStatus 200 -Required | Out-Null
    $availabilityVersion = [long]$deactivateAvailabilityResponse.Json.versionNumber

    $deactivateShiftResponse = Invoke-Api -Method PATCH -Path "/api/employee-shifts/$shiftId/status" -Token $AccessToken -Body @{
        isActive = $false
        versionNumber = $shiftVersion
    }
    Assert-Status -Name "Deactivate shift" -Response $deactivateShiftResponse -ExpectedStatus 200 -Required | Out-Null
    $shiftVersion = [long]$deactivateShiftResponse.Json.versionNumber

    $deactivateEmployeeResponse = Invoke-Api -Method PATCH -Path "/api/employees/$employeeOneId/status" -Token $AccessToken -Body @{
        isActive = $false
        versionNumber = $employeeOneVersion
    }
    Assert-Status -Name "Deactivate employee" -Response $deactivateEmployeeResponse -ExpectedStatus 200 -Required | Out-Null

    $reactivateAvailabilityResponse = Invoke-Api -Method PATCH -Path "/api/employee-availability/$availabilityId/status" -Token $AccessToken -Body @{
        isActive = $true
        versionNumber = $availabilityVersion
    }
    Assert-Status -Name "Inactive employee availability reactivation rejected" -Response $reactivateAvailabilityResponse -ExpectedStatus 409 | Out-Null

    $reactivateShiftResponse = Invoke-Api -Method PATCH -Path "/api/employee-shifts/$shiftId/status" -Token $AccessToken -Body @{
        isActive = $true
        versionNumber = $shiftVersion
    }
    Assert-Status -Name "Inactive employee shift reactivation rejected" -Response $reactivateShiftResponse -ExpectedStatus 409 | Out-Null

    $productOptionsResponse = Invoke-Api -Method GET -Path "/api/products/options" -Token $AccessToken
    Assert-Status -Name "Product options" -Response $productOptionsResponse -ExpectedStatus 200 -Required | Out-Null
    $productBranches = @(Get-PropertyValue -Object $productOptionsResponse.Json -Name "branches")
    $manageableProductBranches = @($productBranches | Where-Object { $_.canManage -eq $true })
    Assert-True -Name "Manageable product branch exists" -Condition ($manageableProductBranches.Count -gt 0) -Detail "$($manageableProductBranches.Count) manageable branch(es)" -Required | Out-Null
    $productBranchId = [string]$manageableProductBranches[0].id
    $currencyDigits = [int](Get-PropertyValue -Object $productOptionsResponse.Json -Name "currencyDecimalDigits")

    $productListResponse = Invoke-Api -Method GET -Path "/api/products?includeInactive=true" -Token $AccessToken
    Assert-Status -Name "List products" -Response $productListResponse -ExpectedStatus 200 | Out-Null

    $badFraction = "1." + ("0" * $currencyDigits) + "1"
    $badPrecisionPrice = [decimal]::Parse($badFraction, $invariantCulture)
    $badPrecisionPayload = New-ProductPayload -Code "PROD-PREC-$runId" -Name "Invalid Precision Product" -CostPrice 1 -RetailPrice $badPrecisionPrice
    $badPrecisionResponse = Invoke-Api -Method POST -Path "/api/products" -Token $AccessToken -Body $badPrecisionPayload
    Assert-Status -Name "Currency precision validation" -Response $badPrecisionResponse -ExpectedStatus 400 | Out-Null

    $productCode = "PROD-$runId"
    $productPayload = New-ProductPayload -Code $productCode -Name "Phase 2 Product" -CostPrice 2.5 -RetailPrice 4.5
    $createProductResponse = Invoke-Api -Method POST -Path "/api/products" -Token $AccessToken -Body $productPayload
    Assert-Status -Name "Create product" -Response $createProductResponse -ExpectedStatus 201 -Required | Out-Null
    $product = $createProductResponse.Json
    $productId = [string]$product.id
    $productVersion = [long]$product.versionNumber

    $duplicateProductResponse = Invoke-Api -Method POST -Path "/api/products" -Token $AccessToken -Body $productPayload
    Assert-Status -Name "Duplicate product code rejected" -Response $duplicateProductResponse -ExpectedStatus 409 | Out-Null

    $getProductResponse = Invoke-Api -Method GET -Path "/api/products/$productId" -Token $AccessToken
    Assert-Status -Name "Get product detail" -Response $getProductResponse -ExpectedStatus 200 | Out-Null

    $productUpdatePayload = New-ProductPayload -Code $productCode -Name "Phase 2 Product Updated" -CostPrice 2.75 -RetailPrice 5 -VersionNumber $productVersion
    $updateProductResponse = Invoke-Api -Method PUT -Path "/api/products/$productId" -Token $AccessToken -Body $productUpdatePayload
    Assert-Status -Name "Update product" -Response $updateProductResponse -ExpectedStatus 200 -Required | Out-Null
    $product = $updateProductResponse.Json
    $productVersion = [long]$product.versionNumber

    $staleProductResponse = Invoke-Api -Method PUT -Path "/api/products/$productId" -Token $AccessToken -Body $productUpdatePayload
    Assert-Status -Name "Stale product update rejected" -Response $staleProductResponse -ExpectedStatus 409 | Out-Null

    $barcodeOneValue = "BC-A-$runId"
    $createBarcodeOneResponse = Invoke-Api -Method POST -Path "/api/products/$productId/barcodes" -Token $AccessToken -Body @{
        barcode = $barcodeOneValue
        barcodeType = "SKU"
        isPrimary = $true
    }
    Assert-Status -Name "Create primary barcode" -Response $createBarcodeOneResponse -ExpectedStatus 201 -Required | Out-Null
    $barcodeOne = $createBarcodeOneResponse.Json
    $barcodeOneId = [string]$barcodeOne.id
    $barcodeOneVersion = [long]$barcodeOne.versionNumber

    $barcodeTwoValue = "BC-B-$runId"
    $createBarcodeTwoResponse = Invoke-Api -Method POST -Path "/api/products/$productId/barcodes" -Token $AccessToken -Body @{
        barcode = $barcodeTwoValue
        barcodeType = "SKU"
        isPrimary = $true
    }
    Assert-Status -Name "Create alternate and switch primary barcode" -Response $createBarcodeTwoResponse -ExpectedStatus 201 -Required | Out-Null
    $barcodeTwo = $createBarcodeTwoResponse.Json

    $barcodeSwitchDetailResponse = Invoke-Api -Method GET -Path "/api/products/$productId" -Token $AccessToken
    Assert-Status -Name "Read product after primary switch" -Response $barcodeSwitchDetailResponse -ExpectedStatus 200 -Required | Out-Null
    $activePrimaryBarcodes = @($barcodeSwitchDetailResponse.Json.barcodes | Where-Object { $_.isActive -eq $true -and $_.isPrimary -eq $true })
    Assert-True -Name "Exactly one active primary barcode" -Condition ($activePrimaryBarcodes.Count -eq 1 -and $activePrimaryBarcodes[0].barcode -eq $barcodeTwoValue) -Detail "$($activePrimaryBarcodes.Count) active primary barcode(s)" | Out-Null

    $duplicateBarcodeResponse = Invoke-Api -Method POST -Path "/api/products/$productId/barcodes" -Token $AccessToken -Body @{
        barcode = $barcodeOneValue
        barcodeType = "SKU"
        isPrimary = $false
    }
    Assert-Status -Name "Duplicate active barcode rejected" -Response $duplicateBarcodeResponse -ExpectedStatus 409 | Out-Null

    $barcodeOneFresh = @($barcodeSwitchDetailResponse.Json.barcodes | Where-Object { $_.id -eq $barcodeOneId })[0]
    $barcodeOneVersion = [long]$barcodeOneFresh.versionNumber
    $makeBarcodeOnePrimaryResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/barcodes/$barcodeOneId" -Token $AccessToken -Body @{
        barcode = $barcodeOneValue
        barcodeType = "SKU"
        isPrimary = $true
        versionNumber = $barcodeOneVersion
    }
    Assert-Status -Name "Update barcode and switch primary" -Response $makeBarcodeOnePrimaryResponse -ExpectedStatus 200 -Required | Out-Null
    $barcodeOneVersion = [long]$makeBarcodeOnePrimaryResponse.Json.versionNumber

    $disableBarcodeOneResponse = Invoke-Api -Method PATCH -Path "/api/products/$productId/barcodes/$barcodeOneId/status" -Token $AccessToken -Body @{
        isActive = $false
        versionNumber = $barcodeOneVersion
    }
    Assert-Status -Name "Disable barcode" -Response $disableBarcodeOneResponse -ExpectedStatus 200 -Required | Out-Null
    $barcodeOneVersion = [long]$disableBarcodeOneResponse.Json.versionNumber

    $noPrimaryListResponse = Invoke-Api -Method GET -Path "/api/products?includeInactive=true&search=$productCode" -Token $AccessToken
    Assert-Status -Name "List product without primary barcode" -Response $noPrimaryListResponse -ExpectedStatus 200 -Required | Out-Null
    $listedProduct = @($noPrimaryListResponse.Json | Where-Object { $_.id -eq $productId })[0]
    Assert-True -Name "Alternate barcode is not projected as primary" -Condition ($null -eq $listedProduct.primaryBarcode) -Detail "primaryBarcode is null when no active primary exists" | Out-Null

    $inactivePrimaryResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/barcodes/$barcodeOneId" -Token $AccessToken -Body @{
        barcode = $barcodeOneValue
        barcodeType = "SKU"
        isPrimary = $true
        versionNumber = $barcodeOneVersion
    }
    Assert-Status -Name "Inactive barcode cannot become primary" -Response $inactivePrimaryResponse -ExpectedStatus 409 | Out-Null

    $reactivateBarcodeResponse = Invoke-Api -Method PATCH -Path "/api/products/$productId/barcodes/$barcodeOneId/status" -Token $AccessToken -Body @{
        isActive = $true
        versionNumber = $barcodeOneVersion
    }
    Assert-Status -Name "Reactivate barcode" -Response $reactivateBarcodeResponse -ExpectedStatus 200 -Required | Out-Null
    $barcodeOneVersion = [long]$reactivateBarcodeResponse.Json.versionNumber

    $restorePrimaryResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/barcodes/$barcodeOneId" -Token $AccessToken -Body @{
        barcode = $barcodeOneValue
        barcodeType = "SKU"
        isPrimary = $true
        versionNumber = $barcodeOneVersion
    }
    Assert-Status -Name "Restore active primary barcode" -Response $restorePrimaryResponse -ExpectedStatus 200 | Out-Null

    $createBranchSettingResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/branches/$productBranchId" -Token $AccessToken -Body @{
        overridePrice = 4.25
        reorderLevel = 5
        isAvailableForSale = $true
        isActive = $true
        versionNumber = $null
    }
    Assert-Status -Name "Create branch product setting" -Response $createBranchSettingResponse -ExpectedStatus 200 -Required | Out-Null
    $branchSettingVersion = [long]$createBranchSettingResponse.Json.versionNumber

    $stockDetailResponse = Invoke-Api -Method GET -Path "/api/products/$productId" -Token $AccessToken
    Assert-Status -Name "Read product stock foundation" -Response $stockDetailResponse -ExpectedStatus 200 -Required | Out-Null
    $stockBalance = @($stockDetailResponse.Json.stockBalances | Where-Object { $_.branchId -eq $productBranchId })[0]
    $zeroStock = $null -ne $stockBalance -and
        [decimal]$stockBalance.quantityOnHand -eq 0 -and
        [decimal]$stockBalance.quantityReserved -eq 0 -and
        [decimal]$stockBalance.availableQuantity -eq 0
    Assert-True -Name "Branch stock initializes at zero" -Condition $zeroStock -Detail "On hand, reserved and available quantities are zero" | Out-Null

    $updateBranchSettingResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/branches/$productBranchId" -Token $AccessToken -Body @{
        overridePrice = 4.5
        reorderLevel = 7
        isAvailableForSale = $true
        isActive = $true
        versionNumber = $branchSettingVersion
    }
    Assert-Status -Name "Update branch product setting" -Response $updateBranchSettingResponse -ExpectedStatus 200 -Required | Out-Null

    $staleBranchSettingResponse = Invoke-Api -Method PUT -Path "/api/products/$productId/branches/$productBranchId" -Token $AccessToken -Body @{
        overridePrice = 4.75
        reorderLevel = 8
        isAvailableForSale = $true
        isActive = $true
        versionNumber = $branchSettingVersion
    }
    Assert-Status -Name "Stale branch setting update rejected" -Response $staleBranchSettingResponse -ExpectedStatus 409 | Out-Null

    $deactivateProductResponse = Invoke-Api -Method PATCH -Path "/api/products/$productId/status" -Token $AccessToken -Body @{
        isActive = $false
        versionNumber = $productVersion
    }
    Assert-Status -Name "Deactivate product" -Response $deactivateProductResponse -ExpectedStatus 200 | Out-Null
}
catch {
    Add-TestResult -Name "Smoke suite execution" -Passed $false -Detail $_.Exception.Message
}
finally {
    $client.Dispose()

    Write-Host ""
    Write-Host "Phase 2 function test summary" -ForegroundColor Cyan
    $results | Format-Table -AutoSize

    $failed = @($results | Where-Object { $_.Result -eq "FAIL" })
    Write-Host "Passed: $($results.Count - $failed.Count); Failed: $($failed.Count); Total: $($results.Count)" -ForegroundColor $(if ($failed.Count -eq 0) { "Green" } else { "Red" })

    if ($failed.Count -gt 0) {
        exit 1
    }
}
