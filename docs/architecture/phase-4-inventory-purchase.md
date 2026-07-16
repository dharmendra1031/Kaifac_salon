# Phase 4 — Inventory and Purchase Management Architecture

## Source of truth

This phase follows the approved Keifac Salon scope and diagram document:

- Phase 4: suppliers, purchase orders, stock receiving, stock movements, low-stock alerts and barcode printing
- Phase 5: POS, payments and atomic downstream updates

Product billing remains disabled until the required branch product setting and stock balance exist.

## Objectives

Phase 4 must provide a branch-safe inventory ledger that future POS, purchase, returns, damage, transfers and reports can reuse without redesigning the database.

Core rules:

1. `BranchStockBalance` is a current projection, not the source of truth.
2. `StockTransaction` and `StockMovement` form the append-only inventory ledger.
3. Every stock-changing command writes the ledger and updates the branch balance in the same serializable database transaction.
4. Posted stock movements are never edited or deleted. Corrections create a linked reversal transaction.
5. Purchase receiving is the only Phase 4 operation that increases stock from a supplier.
6. Stock cannot become negative.
7. Weighted average cost is recalculated only for accepted incoming quantity.
8. Low-stock state is derived from available quantity and the branch reorder level; stale duplicate alert rows are not authoritative.
9. All supplier, purchase, receipt, transfer and stock relationships are salon and branch scoped.
10. Future POS uses the same stock transaction service instead of modifying balances directly.

## Existing foundation reused

- `Product`
- `ProductBarcode`
- `BranchProductSetting`
- `BranchStockBalance`
- branch-aware authorization
- document sequences
- audit log
- outbox
- idempotency records
- optimistic concurrency

`BranchStockBalance` receives:

- `AverageUnitCost`
- `LastMovementAtUtc`

Available quantity remains derived:

```text
Available = QuantityOnHand - QuantityReserved
```

## Supplier aggregate

### `Supplier`

Salon-scoped master data:

- supplier code
- English and Arabic name
- contact person
- normalized mobile and email
- tax registration number
- bilingual address
- payment terms
- notes
- active/inactive lifecycle

Supplier deletion is soft only. A supplier referenced by purchase history cannot be physically deleted.

## Purchase order aggregate

### `PurchaseOrder`

Stores:

- salon, branch and supplier
- nullable purchase-order number until submission
- supplier identity snapshots
- branch currency, decimal digits and timezone snapshots
- local order and expected-delivery dates
- subtotal, discount, tax and total
- lifecycle timestamps and reasons
- optimistic concurrency version

### `PurchaseOrderLine`

Stores:

- trusted product reference
- product code, bilingual name and unit snapshots
- ordered quantity
- transactionally maintained received quantity
- unit cost, discount, tax and total snapshots
- display order and notes

### Purchase-order lifecycle

```text
DRAFT -> SUBMITTED -> APPROVED -> PARTIALLY_RECEIVED -> RECEIVED -> CLOSED
                    -> REJECTED
DRAFT/SUBMITTED/APPROVED -> CANCELLED when nothing has been received
```

Rules:

- only `DRAFT` orders are editable
- submission requires at least one valid line and a positive total
- order number is allocated during submission
- approval and rejection require `purchase.approve`
- receiving requires an approved or partially received order
- accepted cumulative quantity cannot exceed ordered quantity
- rejected/damaged receipt quantity does not update stock
- completed receipt quantities move the order to `PARTIALLY_RECEIVED` or `RECEIVED`
- every lifecycle change appends `PurchaseOrderStatusHistory`

## Goods receipt aggregate

### `GoodsReceipt`

A goods receipt belongs to one purchase order, supplier and destination branch.

Statuses:

- `DRAFT`
- `POSTED`
- `VOIDED`

It stores:

- receipt number allocated during posting
- supplier invoice number/date
- receipt date and currency/timezone snapshots
- accepted cost totals
- posted/void timestamps and reason

### `GoodsReceiptLine`

Stores:

- purchase-order line and product
- accepted quantity
- rejected quantity
- unit-cost snapshot
- tax and total
- optional rejection reason

Posting is idempotent. A posted receipt is immutable. Voiding creates a reversal stock transaction and reduces the purchase-order received quantities in the same transaction.

## Stock ledger

### `StockTransaction`

Append-only header that groups one business operation.

Initial types:

- `OPENING_BALANCE`
- `PURCHASE_RECEIPT`
- `PURCHASE_RECEIPT_REVERSAL`
- `MANUAL_ADJUSTMENT`
- `DAMAGE_WASTAGE`
- `TRANSFER_OUT`
- `TRANSFER_IN`
- `SUPPLIER_RETURN`
- `POS_SALE`
- `POS_VOID`
- `CUSTOMER_RETURN`

Phase 4 implements purchase, adjustment, damage/wastage and transfer types. POS types are reserved for Phase 5.

The transaction stores:

- salon and branch
- unique transaction number
- local business date and timezone
- source reference type/id
- optional reversed transaction id
- reason and posting identity/timestamp

### `StockMovement`

One product ledger row per stock transaction line:

- signed quantity delta
- quantity before and after
- unit-cost snapshot
- average cost before and after
- optional source line reference

Required arithmetic:

```text
QuantityAfter = QuantityBefore + QuantityDelta
QuantityAfter >= 0
```

For incoming accepted stock:

```text
NewAverageCost =
  ((OldQuantity * OldAverageCost) + (IncomingQuantity * IncomingUnitCost))
  / (OldQuantity + IncomingQuantity)
```

Outgoing movements preserve the current average cost.

## Inventory transfer aggregate

### `InventoryTransfer`

A transfer connects one source branch and one destination branch in the same salon.

Lifecycle:

```text
DRAFT -> APPROVED -> IN_TRANSIT -> RECEIVED
DRAFT/APPROVED -> CANCELLED
```

Shipping creates `TRANSFER_OUT`. Receiving creates `TRANSFER_IN`. A received transfer cannot be edited or cancelled. Source and destination balances are locked and updated through the stock transaction service.

## Low-stock alerts

Low-stock query:

```text
AvailableQuantity <= ReorderLevel
```

Rules:

- only active, stock-tracked, branch-enabled products are included
- reorder level is branch-specific
- UI always reads the current derived state
- outbox notifications may be emitted only when a movement crosses from above to at/below the threshold
- notification delivery status is not inventory truth

## Barcode printing

Barcode printing reuses `ProductBarcode`.

The API returns printable label data:

- salon/branch name
- product code and bilingual name
- primary or selected barcode
- retail/branch price
- currency
- requested copy count

No print job table is required for the initial release. Printer transport remains a client/integration concern.

## Permissions

Existing permissions reused:

| Permission | Purpose |
|---|---|
| `products.view` | product and barcode label data |
| `inventory.view` | balances, low stock and movement history |
| `inventory.adjust` | adjustment and damage/wastage posting |
| `inventory.transfer` | branch transfer lifecycle |
| `purchase.view` | suppliers, purchase orders and receipts |
| `purchase.manage` | supplier and draft purchase-order management |
| `purchase.approve` | submit approval/rejection actions |

New granular permission:

| Permission | Purpose |
|---|---|
| `purchase.receive` | create, post and reverse goods receipts |

## API surface

### Suppliers

```text
GET    /api/suppliers
GET    /api/suppliers/{id}
POST   /api/suppliers
PUT    /api/suppliers/{id}
POST   /api/suppliers/{id}/status
```

### Purchase orders

```text
GET    /api/purchase-orders/options?branchId=
GET    /api/purchase-orders
GET    /api/purchase-orders/{id}
POST   /api/purchase-orders
PUT    /api/purchase-orders/{id}
POST   /api/purchase-orders/{id}/submit
POST   /api/purchase-orders/{id}/approve
POST   /api/purchase-orders/{id}/reject
POST   /api/purchase-orders/{id}/cancel
POST   /api/purchase-orders/{id}/close
```

### Goods receipts

```text
GET    /api/goods-receipts
GET    /api/goods-receipts/{id}
POST   /api/goods-receipts
PUT    /api/goods-receipts/{id}
POST   /api/goods-receipts/{id}/post
POST   /api/goods-receipts/{id}/void
```

### Inventory

```text
GET    /api/inventory/balances
GET    /api/inventory/low-stock
GET    /api/inventory/movements
POST   /api/inventory/adjustments
POST   /api/inventory/damage-wastage
GET    /api/inventory/barcode-labels
```

### Transfers

```text
GET    /api/inventory/transfers
GET    /api/inventory/transfers/{id}
POST   /api/inventory/transfers
PUT    /api/inventory/transfers/{id}
POST   /api/inventory/transfers/{id}/approve
POST   /api/inventory/transfers/{id}/ship
POST   /api/inventory/transfers/{id}/receive
POST   /api/inventory/transfers/{id}/cancel
```

## Transaction boundaries

### Goods receipt posting

1. authenticate salon and branch access
2. verify `purchase.receive`
3. lock receipt, purchase order, order lines and affected balances
4. validate idempotency, lifecycle and remaining quantities
5. allocate receipt and stock transaction numbers
6. append stock transaction and movement rows
7. update quantity-on-hand and weighted average cost
8. update purchase-order received quantities/status
9. append status history, audit and outbox records
10. commit

Any failure rolls back the complete operation.

### Adjustment posting

1. verify `inventory.adjust`
2. require adjustment reason
3. lock affected balance rows
4. reject any negative resulting balance
5. append transaction/movements
6. update balances
7. append audit/outbox
8. commit

### Transfer shipping/receiving

Shipping and receiving are separate serializable transactions. Source stock decreases only during shipping. Destination stock increases only during receiving. The transfer record preserves in-transit quantity so a network or user failure cannot duplicate stock.

## Database protections

- salon-scoped alternate keys for all cross-table relationships
- branch relationship must belong to the same salon
- unique supplier code per active salon supplier
- unique PO, receipt, transfer and stock transaction numbers per salon
- one active receipt idempotency key per salon/operation
- positive ordered, accepted and rejected quantities
- received quantity cannot exceed ordered quantity
- source and destination transfer branches must differ
- signed stock delta cannot be zero
- quantity-before/after arithmetic constraint
- no negative balance projection
- restrict deletes for transactional relationships
- immutable posted receipt, stock transaction, movement and status-history guards

Cross-row totals, remaining receipt quantity, weighted average cost and transfer state are validated in serializable services because SQL check constraints cannot safely evaluate aggregate collections.

## Deferred to Phase 5 and later

- POS product stock deduction and reversal
- customer returns linked to invoices
- loyalty/package/membership updates
- employee commission
- live printer transport
- purchase accounting/payables
- supplier payment settlement
- full financial ledger

These modules consume Phase 4 posted stock events and never rewrite inventory history.