# Phase 4 Inventory and Purchase Implementation Status

## Scope

This milestone implements the approved Phase 4 Inventory and Purchase workflow on `feature/phase4-inventory-purchase`. POS invoices and payments remain Phase 5 and must consume the same stock-ledger service after Phase 4 is merged.

## Non-migration implementation complete

### Backend and application

- supplier master with salon-wide management safety
- purchase-order aggregate, trusted totals and full lifecycle
- goods-receipt draft, posting and void/reversal
- accepted/rejected quantity controls
- append-only stock transactions and movements
- branch balance and weighted-average cost projection
- manual adjustment and damage/wastage
- inter-branch transfer lifecycle
- derived low-stock readers
- barcode-label readers
- branch/salon access services
- validation, concurrency, audit, outbox and idempotency guards

### API

- permission-safe shared workspace options
- supplier CRUD/status
- purchase-order CRUD/lifecycle
- goods-receipt CRUD/post/void
- balances and movement history
- adjustments
- transfers and lifecycle actions
- barcode-label preparation

### Admin

- permission-aware `/inventory` route and navigation
- branch selector
- Stock, Suppliers, Purchase Orders, Goods Receipts, Transfers and Barcode Labels tabs
- low-stock filtering
- append-only movement view
- adjustment and damage/wastage form
- purchase and receiving editors
- transfer direction/lifecycle protections
- dependency-free scannable Code 128 SVG preview/printing
- English/Arabic RTL labels
- responsive desktop/tablet/mobile presentation

### Verification assets

- `backend/http/inventory-purchase.http`
- `scripts/test-phase4-inventory-purchase.ps1`
- `scripts/verify-phase4.ps1`
- `docs/testing/phase-4-browser-regression.md`

## Critical safety decisions

- stock ledger is authoritative; branch balance is only a projection
- posted stock transactions and movements cannot be edited or deleted
- corrections use linked reversal transactions
- receipt posting updates receipt, PO, stock, balance, audit and outbox atomically
- transfer shipment and receipt use separate linked branch transactions
- quantity cannot become negative or move below reserved stock
- stock value cannot become negative
- weighted-average value is preserved for positive and negative movements
- accepted plus rejected receipt quantity cannot exceed PO remaining quantity
- posted receipts block PO cancellation until voided
- closed purchase orders block receipt void
- receipt/transfer create idempotency replays only an identical normalized request
- adjustment replay does not duplicate stock, audit or outbox history
- supplier-master mutation requires purchase-management access across all active branches

## Deferred migration and verification gate

The project owner explicitly requested migration work after the non-migration backend/API/Admin flow. Therefore this branch intentionally does not yet include or claim verification of `Phase4InventoryPurchaseFoundation`.

Still required before merge:

1. local backend Release build
2. Admin lint and production build
3. generate and inspect `Phase4InventoryPurchaseFoundation`
4. apply migration locally
5. foundation seed and OWNER permission synchronization
6. Phase 4 authenticated runtime smoke suite
7. English/Arabic RTL and responsive browser regression
8. permission-role regression
9. EF no-pending-model-change verification

PR #17 must remain draft and unmerged until these gates are recorded.
