# Phase 4 Inventory and Purchase Browser Regression

## Purpose

Use this checklist after the Phase 4 backend Release build, Admin lint/build and authenticated runtime smoke suite pass. Migration generation remains deferred until the project owner starts that gate; runtime/database checks can begin only after the reviewed migration is applied.

## Prerequisites

- Phase 4 inventory/purchase migration is generated, reviewed and applied locally.
- Foundation seed and OWNER permission synchronization have completed.
- At least one active branch and one active stock-tracked product exist.
- Product has a branch setting and stock balance projection.
- For transfer testing, a second active branch exists and the user has access to both branches.
- Backend API and Admin Vite application are running.
- Test roles cover read-only, adjustment, transfer, purchase management, approval and receiving permissions.

## Automated gate

```powershell
$env:KAIFAC_SMOKE_ACCESS_TOKEN = '<temporary-access-token>'
$env:KAIFAC_SMOKE_BRANCH_ID = '<branch-id>'
.\scripts\verify-phase4.ps1 -AllowUntrustedCertificate
```

The runner must pass:

- backend Release build
- Admin lint
- Admin production build
- supplier creation and status lifecycle
- purchase-order creation and idempotency replay
- submit and approve lifecycle
- goods-receipt posting and stock increase
- receipt void and stock reversal
- manual adjustment and damage/wastage
- transfer lifecycle when a second manageable branch exists
- barcode-label data preparation when a primary barcode exists

## Workspace and branch selector

1. Sign in and open **Inventory & Purchase**.
2. Confirm only tabs allowed by the current user permissions are visible.
3. Change the working branch and confirm balances, suppliers, orders, receipts and transfers reload correctly.
4. Confirm branch-scoped users cannot infer or open inaccessible branch records.
5. Confirm API failures show a retryable alert and do not leave an infinite spinner.

## Stock balances and low-stock alerts

1. Search by product code, English/Arabic name and barcode.
2. Enable **Low stock only** and verify the result is derived from `available quantity <= reorder level`.
3. Verify on-hand, reserved, available, average cost and stock value values.
4. Post a positive manual adjustment and verify one append-only movement appears.
5. Post damage/wastage and verify the movement is negative.
6. Attempt to reduce stock below zero or below reserved quantity and expect HTTP 409.
7. Replay an adjustment idempotency key and verify no duplicate movement, audit or outbox event is created.

## Suppliers

1. Create a bilingual supplier.
2. Verify duplicate supplier code, mobile, email and tax registration conflicts.
3. Update contact, payment terms, addresses and notes.
4. Deactivate and reactivate the supplier.
5. Confirm branch-only purchase managers without all-active-branch access cannot mutate the salon-wide supplier master.

## Purchase orders

1. Create a draft with multiple products.
2. Verify totals are calculated server-side using salon currency precision.
3. Edit lines while the order is `DRAFT`.
4. Submit and confirm a branch-scoped PO number is allocated once.
5. Approve with an approval-capable role.
6. Reject a separate submitted order with a required reason.
7. Cancel a draft/submitted/approved order that has no posted receipt.
8. Confirm an order with a posted receipt cannot be cancelled until the receipt is voided.
9. Confirm stale versions return HTTP 409.
10. Verify lifecycle history is append-only after refresh.

## Goods receiving

1. Create a receipt only against an approved or partially received order.
2. Verify accepted plus rejected quantity cannot exceed the remaining ordered quantity.
3. Require a rejection reason when rejected quantity is greater than zero.
4. Post the receipt and verify:
   - receipt number is allocated
   - stock transaction is created
   - on-hand quantity increases
   - weighted average cost updates
   - PO received quantity/status updates
5. Void the receipt and verify the linked reversal restores quantity and value.
6. Confirm void is blocked when reversal would produce negative stock/value or when the PO is closed.
7. Replay receipt creation/post/void idempotency keys and verify no duplicate financial or stock history.

## Branch transfers

1. Create a transfer from source to a different destination branch.
2. Verify a destination-only workspace cannot rewrite source/destination direction.
3. Approve the transfer and verify its document number.
4. Ship and verify source stock decreases at current weighted average cost.
5. Receive and verify destination stock increases at the shipped unit cost.
6. Confirm transfer line shipped/received snapshots persist after refresh.
7. Attempt shipment with insufficient/unavailable stock and expect HTTP 409.
8. Cancel a draft or approved transfer with a reason.
9. Confirm in-transit/received transfers cannot be cancelled or edited.

## Barcode labels

1. Select one or more products with active ASCII barcodes.
2. Generate multiple copies.
3. Verify label name, code, branch, barcode value and effective branch price.
4. Scan the generated Code 128 SVG with a barcode scanner or mobile scanner.
5. Print on A4/label paper and verify no clipping or overlap.
6. Confirm products without a required primary barcode return a clear conflict instead of a fake label.

## Permission regression

Verify at minimum:

- `inventory.view`: balances/movements only
- `inventory.adjust`: adjustment action only for authorized branches
- `inventory.transfer`: transfer lifecycle across both authorized branches
- `purchase.view`: supplier/order/receipt read only
- `purchase.manage`: supplier and PO draft/lifecycle management
- `purchase.approve`: approve/reject only
- `purchase.receive`: receipt create/update/post/void only
- `products.view`: barcode label preparation

## Arabic RTL and responsive checks

Test English and Arabic at approximately:

- 1440 × 900 desktop
- 1024 × 768 tablet landscape
- 768 × 1024 tablet portrait
- 390 × 844 mobile

Verify:

- `dir="rtl"` is applied in Arabic
- tab bar remains scrollable and readable
- tables scroll inside their panels without full-page horizontal overflow
- document editors stack correctly on mobile
- Arabic supplier/product names and labels are readable
- buttons, alerts and status badges remain visible
- keyboard focus is visible
- no uncaught browser-console errors occur

## Sign-off record

Record in PR #17:

- backend build result
- Admin lint/build result
- runtime smoke result
- browser/OS
- English desktop result
- Arabic RTL result
- mobile result
- permission-role results
- migration name and reviewed/apply status
- remaining defects with reproduction steps
