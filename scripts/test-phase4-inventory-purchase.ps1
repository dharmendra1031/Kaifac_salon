param(
    [string]$BaseUrl = "https://localhost:7001",
    [string]$AccessToken = $env:KAIFAC_SMOKE_ACCESS_TOKEN,
    [string]$BranchId = $env:KAIFAC_SMOKE_BRANCH_ID,
    [switch]$AllowUntrustedCertificate
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$script:ApiBaseUrl = $BaseUrl.TrimEnd("/")
$script:Headers = @{ Authorization = "Bearer $AccessToken"; Accept = "application/json, application/problem+json" }
$script:SupportsSkipCertificateCheck = (Get-Command Invoke-RestMethod).Parameters.ContainsKey("SkipCertificateCheck")
$script:PreviousCertificateValidationCallback = [System.Net.ServicePointManager]::ServerCertificateValidationCallback

function Write-Step([string]$Message) { Write-Host "`n==> $Message" -ForegroundColor Cyan }
function Write-Pass([string]$Message) { Write-Host "PASS: $Message" -ForegroundColor Green }
function Assert-True([bool]$Condition, [string]$Message) { if (-not $Condition) { throw "Assertion failed: $Message" } }

function Invoke-KaifacApi {
    param(
        [ValidateSet("GET", "POST", "PUT", "PATCH", "DELETE")][string]$Method,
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
        $parameters.Body = $Body | ConvertTo-Json -Depth 30 -Compress
    }
    if ($AllowUntrustedCertificate -and $script:SupportsSkipCertificateCheck) {
        $parameters.SkipCertificateCheck = $true
    }
    return Invoke-RestMethod @parameters
}

function Get-Balance {
    param([string]$ResolvedBranchId, [string]$ProductCode)
    $encodedBranch = [Uri]::EscapeDataString($ResolvedBranchId)
    $encodedSearch = [Uri]::EscapeDataString($ProductCode)
    $page = Invoke-KaifacApi -Method GET -Path "/api/inventory/balances?branchId=$encodedBranch&search=$encodedSearch&activeOnly=true&page=1&pageSize=20"
    return @($page.items) | Where-Object { [string]$_.productCode -eq $ProductCode } | Select-Object -First 1
}

function Invoke-PurchaseAction {
    param([object]$Order, [string]$Action, [string]$Reason = $null)
    return Invoke-KaifacApi -Method POST -Path "/api/purchase/orders/$($Order.id)/$Action" -Body @{
        versionNumber = [long]$Order.versionNumber
        reason = $Reason
    }
}

function Invoke-TransferAction {
    param([object]$Transfer, [string]$Action, [string]$IdempotencyKey = $null, [string]$Reason = $null)
    return Invoke-KaifacApi -Method POST -Path "/api/inventory/transfers/$($Transfer.id)/$Action" -Body @{
        versionNumber = [long]$Transfer.versionNumber
        reason = $Reason
        idempotencyKey = $IdempotencyKey
    }
}

try {
    if ([string]::IsNullOrWhiteSpace($AccessToken)) {
        throw "Access token is required. Set `$env:KAIFAC_SMOKE_ACCESS_TOKEN or pass -AccessToken."
    }
    if ($AllowUntrustedCertificate -and -not $script:SupportsSkipCertificateCheck) {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = { $true }
    }

    Write-Step "Checking authenticated session and Phase 4 options"
    $me = Invoke-KaifacApi -Method GET -Path "/api/auth/me"
    $resolvedBranchId = if ([string]::IsNullOrWhiteSpace($BranchId)) { [string]$me.defaultBranchId } else { $BranchId.Trim() }
    Assert-True (-not [string]::IsNullOrWhiteSpace($resolvedBranchId)) "A branch id is required."
    $options = Invoke-KaifacApi -Method GET -Path "/api/inventory/options?branchId=$([Uri]::EscapeDataString($resolvedBranchId))"
    $branch = @($options.branches) | Where-Object { [string]$_.id -eq $resolvedBranchId } | Select-Object -First 1
    Assert-True ($null -ne $branch) "Selected branch must be available in the inventory workspace."
    Assert-True ([bool]$branch.canViewInventory) "Selected branch requires inventory.view access."
    Assert-True ([bool]$branch.canAdjust) "Smoke test requires inventory.adjust access."
    Assert-True ([bool]$branch.canManagePurchases) "Smoke test requires purchase.manage access."
    Assert-True ([bool]$branch.canApprovePurchases) "Smoke test requires purchase.approve access."
    Assert-True ([bool]$branch.canReceivePurchases) "Smoke test requires purchase.receive access."

    $product = @($options.products) | Where-Object { [bool]$_.trackStock } | Select-Object -First 1
    Assert-True ($null -ne $product) "At least one active stock-tracked product is required."
    $baseline = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
    Assert-True ($null -ne $baseline) "A branch stock balance projection is required for the selected product."
    $baselineQuantity = [decimal]$baseline.quantityOnHand
    $unitCost = [decimal]$product.averageUnitCost
    if ($unitCost -le 0) { $unitCost = 1 }
    Write-Pass "Selected product $($product.code) with baseline quantity $baselineQuantity"

    $suffix = [DateTime]::UtcNow.ToString("yyyyMMddHHmmss") + "-" + [Guid]::NewGuid().ToString("N").Substring(0, 6)
    Write-Step "Creating supplier"
    $supplier = Invoke-KaifacApi -Method POST -Path "/api/purchase/suppliers" -Body @{
        code = "SMOKE-$suffix"
        nameEnglish = "Phase 4 Smoke Supplier $suffix"
        # ASCII text keeps this runner parseable in Windows PowerShell 5.1,
        # which treats BOM-less UTF-8 scripts as the active ANSI code page.
        nameArabic = "Phase 4 Smoke Supplier Arabic"
        contactPerson = "Smoke Test"
        mobile = $null
        email = "phase4-$suffix@example.com"
        taxRegistrationNumber = $null
        addressEnglish = "Automated smoke record"
        addressArabic = "Automated Smoke Address Arabic"
        paymentTermsDays = 0
        notes = "Safe to retain as an inactive audit record."
    }
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$supplier.id)) "Supplier id is required."
    Write-Pass "Supplier created"

    Write-Step "Creating idempotent purchase-order draft"
    $poKey = "phase4-po-$suffix"
    $poBody = @{
        branchId = $resolvedBranchId
        supplierId = [string]$supplier.id
        localOrderDate = [string]$options.todayLocalDate
        expectedDeliveryDate = $null
        discountAmount = 0
        taxAmount = 0
        notes = "Phase 4 automated smoke order"
        lines = @(@{
            productId = [string]$product.id
            orderedQuantity = 1
            unitCost = $unitCost
            discountAmount = 0
            taxAmount = 0
            notes = $null
        })
        idempotencyKey = $poKey
    }
    $order = Invoke-KaifacApi -Method POST -Path "/api/purchase/orders" -Body $poBody
    $replayedOrder = Invoke-KaifacApi -Method POST -Path "/api/purchase/orders" -Body $poBody
    Assert-True ([string]$replayedOrder.id -eq [string]$order.id) "Purchase-order idempotency replay must return the original order."
    Assert-True ([string]$order.status -eq "DRAFT") "New purchase order must be DRAFT."
    Write-Pass "Purchase order creation and idempotency replay passed"

    Write-Step "Submitting and approving purchase order"
    $order = Invoke-PurchaseAction -Order $order -Action "submit"
    Assert-True ([string]$order.status -eq "SUBMITTED") "Submitted purchase order must be SUBMITTED."
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$order.purchaseOrderNumber)) "Submitted order requires a document number."
    $order = Invoke-PurchaseAction -Order $order -Action "approve"
    Assert-True ([string]$order.status -eq "APPROVED") "Approved purchase order must be APPROVED."
    Write-Pass "Purchase-order lifecycle passed"

    Write-Step "Creating and posting goods receipt"
    $orderLine = @($order.lines) | Select-Object -First 1
    $receipt = Invoke-KaifacApi -Method POST -Path "/api/purchase/receipts" -Body @{
        purchaseOrderId = [string]$order.id
        localReceiptDate = [string]$options.todayLocalDate
        supplierInvoiceNumber = "SMOKE-INV-$suffix"
        supplierInvoiceDate = [string]$options.todayLocalDate
        notes = "Phase 4 automated smoke receipt"
        lines = @(@{
            purchaseOrderLineId = [string]$orderLine.id
            acceptedQuantity = 1
            rejectedQuantity = 0
            unitCost = $unitCost
            taxAmount = 0
            rejectionReason = $null
            notes = $null
        })
        idempotencyKey = "phase4-grn-$suffix"
    }
    Assert-True ([string]$receipt.status -eq "DRAFT") "New goods receipt must be DRAFT."
    $receipt = Invoke-KaifacApi -Method POST -Path "/api/purchase/receipts/$($receipt.id)/post" -Body @{
        versionNumber = [long]$receipt.versionNumber
        idempotencyKey = "phase4-grn-post-$suffix"
    }
    Assert-True ([string]$receipt.status -eq "POSTED") "Posted receipt must be POSTED."
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$receipt.postedStockTransactionId)) "Posted receipt requires a stock transaction."
    $afterReceipt = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
    Assert-True ([decimal]$afterReceipt.quantityOnHand -eq ($baselineQuantity + 1)) "Receipt posting must increase stock by one."
    Write-Pass "Goods receipt posting updated stock atomically"

    Write-Step "Voiding goods receipt and verifying stock reversal"
    $receipt = Invoke-KaifacApi -Method POST -Path "/api/purchase/receipts/$($receipt.id)/void" -Body @{
        versionNumber = [long]$receipt.versionNumber
        reason = "Automated Phase 4 reversal check"
        idempotencyKey = "phase4-grn-void-$suffix"
    }
    Assert-True ([string]$receipt.status -eq "VOIDED") "Voided receipt must be VOIDED."
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$receipt.reversalStockTransactionId)) "Voided receipt requires a reversal transaction."
    $afterVoid = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
    Assert-True ([decimal]$afterVoid.quantityOnHand -eq $baselineQuantity) "Receipt void must restore the baseline stock quantity."
    Write-Pass "Goods receipt reversal restored stock"

    Write-Step "Testing manual adjustment and damage/wastage reversal"
    $null = Invoke-KaifacApi -Method POST -Path "/api/inventory/adjustments" -Body @{
        branchId = $resolvedBranchId
        localBusinessDate = [string]$options.todayLocalDate
        transactionType = "MANUAL_ADJUSTMENT"
        reason = "Phase 4 smoke count increase"
        lines = @(@{ productId = [string]$product.id; quantityDelta = 1; unitCost = $unitCost; notes = $null })
        idempotencyKey = "phase4-adjust-plus-$suffix"
    }
    $afterIncrease = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
    Assert-True ([decimal]$afterIncrease.quantityOnHand -eq ($baselineQuantity + 1)) "Manual adjustment must increase stock."

    $transferBranches = @($options.branches) | Where-Object {
        [string]$_.id -ne $resolvedBranchId -and [bool]$_.canViewInventory -and [bool]$_.canAdjust -and [bool]$_.canTransfer
    }
    $destination = $transferBranches | Select-Object -First 1
    if ($null -ne $destination -and [bool]$branch.canTransfer) {
        Write-Step "Testing full inter-branch transfer lifecycle"
        $destinationBaseline = Get-Balance -ResolvedBranchId ([string]$destination.id) -ProductCode ([string]$product.code)
        Assert-True ($null -ne $destinationBaseline) "Destination stock balance is required."
        $destinationQuantity = [decimal]$destinationBaseline.quantityOnHand
        $transfer = Invoke-KaifacApi -Method POST -Path "/api/inventory/transfers" -Body @{
            sourceBranchId = $resolvedBranchId
            destinationBranchId = [string]$destination.id
            localTransferDate = [string]$options.todayLocalDate
            notes = "Phase 4 automated transfer"
            lines = @(@{ productId = [string]$product.id; quantity = 1; notes = $null })
            idempotencyKey = "phase4-transfer-$suffix"
        }
        $transfer = Invoke-TransferAction -Transfer $transfer -Action "approve"
        Assert-True ([string]$transfer.status -eq "APPROVED") "Transfer must become APPROVED."
        $transfer = Invoke-TransferAction -Transfer $transfer -Action "ship" -IdempotencyKey "phase4-transfer-ship-$suffix"
        Assert-True ([string]$transfer.status -eq "IN_TRANSIT") "Shipped transfer must become IN_TRANSIT."
        $transfer = Invoke-TransferAction -Transfer $transfer -Action "receive" -IdempotencyKey "phase4-transfer-receive-$suffix"
        Assert-True ([string]$transfer.status -eq "RECEIVED") "Received transfer must become RECEIVED."
        $sourceAfterTransfer = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
        $destinationAfterTransfer = Get-Balance -ResolvedBranchId ([string]$destination.id) -ProductCode ([string]$product.code)
        Assert-True ([decimal]$sourceAfterTransfer.quantityOnHand -eq $baselineQuantity) "Transfer shipment must restore source to its baseline after the smoke adjustment."
        Assert-True ([decimal]$destinationAfterTransfer.quantityOnHand -eq ($destinationQuantity + 1)) "Transfer receipt must increase destination stock."
        $null = Invoke-KaifacApi -Method POST -Path "/api/inventory/adjustments" -Body @{
            branchId = [string]$destination.id
            localBusinessDate = [string]$options.todayLocalDate
            transactionType = "DAMAGE_WASTAGE"
            reason = "Phase 4 smoke transfer cleanup"
            lines = @(@{ productId = [string]$product.id; quantityDelta = -1; unitCost = $null; notes = $null })
            idempotencyKey = "phase4-transfer-cleanup-$suffix"
        }
        $destinationAfterCleanup = Get-Balance -ResolvedBranchId ([string]$destination.id) -ProductCode ([string]$product.code)
        Assert-True ([decimal]$destinationAfterCleanup.quantityOnHand -eq $destinationQuantity) "Destination cleanup must restore its baseline."
        Write-Pass "Transfer approval, shipment, receipt and cleanup passed"
    }
    else {
        $null = Invoke-KaifacApi -Method POST -Path "/api/inventory/adjustments" -Body @{
            branchId = $resolvedBranchId
            localBusinessDate = [string]$options.todayLocalDate
            transactionType = "DAMAGE_WASTAGE"
            reason = "Phase 4 smoke adjustment cleanup"
            lines = @(@{ productId = [string]$product.id; quantityDelta = -1; unitCost = $null; notes = $null })
            idempotencyKey = "phase4-adjust-cleanup-$suffix"
        }
        $afterCleanup = Get-Balance -ResolvedBranchId $resolvedBranchId -ProductCode ([string]$product.code)
        Assert-True ([decimal]$afterCleanup.quantityOnHand -eq $baselineQuantity) "Adjustment cleanup must restore source baseline."
        Write-Pass "Adjustment and damage/wastage flows passed; transfer skipped because no second manageable branch exists"
    }

    if (-not [string]::IsNullOrWhiteSpace([string]$product.primaryBarcode)) {
        Write-Step "Preparing barcode label payload"
        $labels = Invoke-KaifacApi -Method POST -Path "/api/inventory/barcode-labels" -Body @{
            branchId = $resolvedBranchId
            productIds = @([string]$product.id)
            copiesPerProduct = 2
            usePrimaryBarcode = $true
        }
        Assert-True (@($labels).Count -eq 1) "One barcode label result is expected."
        Assert-True ([string]$labels[0].barcode -eq [string]$product.primaryBarcode) "Label must use the product primary barcode."
        Write-Pass "Barcode label data passed"
    }
    else {
        Write-Warning "Barcode label check skipped because the selected stock product has no active primary barcode."
    }

    Write-Step "Cancelling smoke purchase order and deactivating supplier"
    $order = Invoke-KaifacApi -Method GET -Path "/api/purchase/orders/$($order.id)"
    if ([string]$order.status -eq "APPROVED") {
        $order = Invoke-PurchaseAction -Order $order -Action "cancel" -Reason "Phase 4 smoke cleanup"
    }
    Assert-True ([string]$order.status -eq "CANCELLED") "Smoke purchase order must be cancelled after receipt reversal."
    $supplier = Invoke-KaifacApi -Method PATCH -Path "/api/purchase/suppliers/$($supplier.id)/status" -Body @{
        isActive = $false
        versionNumber = [long]$supplier.versionNumber
    }
    Assert-True (-not [bool]$supplier.isActive) "Smoke supplier must be inactive."
    Write-Pass "Cleanup lifecycle passed"

    Write-Host "`nPhase 4 Inventory & Purchase smoke suite passed." -ForegroundColor Green
}
finally {
    if ($AllowUntrustedCertificate -and -not $script:SupportsSkipCertificateCheck) {
        [System.Net.ServicePointManager]::ServerCertificateValidationCallback = $script:PreviousCertificateValidationCallback
    }
}
