# Phase 4.1 — Invoice, Billing and Payment Architecture

## Objective

Phase 4.1 introduces the commercial document foundation used by the salon POS. The design must support appointment billing, walk-in sales, service and product lines, split/partial payments, trusted tax and discount calculation, immutable posted documents, payment reversals and future stock, loyalty, package and commission integration.

This phase locks the aggregate, lifecycle, constraints, permission model and API contracts before EF configuration and migration generation.

## Core decisions

1. `SalonInvoice` is the aggregate root.
2. Draft invoices are editable. Posted, paid and voided invoices are immutable except through explicit lifecycle/payment commands.
3. Invoice numbers are assigned only when posting, not when creating a draft, to avoid consuming legal document numbers for abandoned drafts.
4. One appointment can have at most one active non-voided invoice.
5. A sale may use a saved customer or a guest identity. Guest name is required when no customer is selected.
6. Service/product names, prices, tax, currency, customer identity and employee attribution are snapshotted so later master-data changes do not rewrite history.
7. Server-side trusted catalog, branch, tax and permission rules calculate totals. Client totals are never authoritative.
8. Payments are append-only financial entries. Successful payments are not edited or deleted; corrections use linked refund/reversal entries.
9. Invoice lifecycle and settlement lifecycle are tracked separately.
10. Direct database deletion of invoices, lines, successful payments and history is not supported.

## Aggregate

### `SalonInvoice`

The root stores:

- salon and branch scope
- optional appointment link
- optional saved customer link
- customer/guest snapshots
- nullable legal invoice number until posting
- local business date, timezone and currency snapshots
- commercial status and payment status
- subtotal, discounts, tax, rounding, grand total, paid, refunded, tip and balance totals
- notes and lifecycle timestamps
- optimistic concurrency version from `AuditableEntity`

Child collections:

- `InvoiceLine`
- `InvoicePayment`
- `InvoiceStatusHistory`

### Invoice number

Format remains sequence-service controlled and branch-ready. Recommended pattern:

```text
INV-{BRANCH_CODE}-{YYYY}-{SEQUENCE}
```

The database stores the final value; generation must run inside the posting transaction with serializable sequence protection.

## Invoice lines

### `InvoiceLine`

Supported initial types:

- `SERVICE`
- `PRODUCT`

A line stores exactly one trusted catalog reference according to its type:

- service line: `ServiceId` required, `ProductId` null
- product line: `ProductId` required, `ServiceId` null

Optional `AppointmentServiceId` links a service line imported from an appointment.

Immutable snapshots include:

- item code
- English and Arabic names
- unit of measure
- quantity
- unit price
- gross amount
- line discount
- tax amount
- net amount
- display order

### `InvoiceLineEmployee`

Employee attribution is snapshotted per service line to preserve future commission/reporting correctness:

- employee id and code/name snapshots
- primary flag
- contribution method/value snapshot

This phase does not calculate commission.

### `InvoiceLineTaxComponent`

Each applied tax component is snapshotted per line:

- tax scheme/component ids where available
- code and bilingual name snapshots
- rate snapshot
- taxable amount
- tax amount

The client cannot submit trusted tax amounts.

## Discounts and totals

Supported discount methods:

- `AMOUNT`
- `PERCENTAGE`

Line and invoice discounts are separate. The server calculates totals in this order:

```text
Gross line amount = Quantity × Unit price
Line taxable base = Gross line amount − Line discount
Invoice taxable base = Sum(line taxable base) − Allocated invoice discount
Tax total = Sum(trusted tax components)
Grand total = Taxable base + Tax total + Rounding adjustment
Balance due = Grand total − Successful payments + Successful refunds
```

Rules:

- no negative quantities or prices
- discount cannot exceed its applicable base
- percentage must be between 0 and 100
- totals use salon currency decimal digits and rounding settings
- direct client-provided totals are rejected/ignored

## Payment relationship

### `InvoicePayment`

Payments belong to one invoice and branch. Entries use:

Directions:

- `PAYMENT`
- `REFUND`

Statuses:

- `PENDING`
- `SUCCEEDED`
- `FAILED`
- `CANCELLED`

Important rules:

- amount is always positive; direction provides the sign
- a refund must reference a successful parent payment
- cumulative successful refunds cannot exceed the successful parent payment amount
- successful payment entries are immutable
- provider/external reference and idempotency key are preserved
- cash, card, KNET and future methods use the same aggregate boundary
- tip amount is payment-side and remains separate from invoice receivable

Settlement status is derived/synchronized from successful entries:

- `UNPAID`
- `PARTIALLY_PAID`
- `PAID`
- `PARTIALLY_REFUNDED`
- `REFUNDED`

## Invoice lifecycle

Commercial statuses:

- `DRAFT`
- `POSTED`
- `PAID`
- `VOIDED`

Allowed transitions:

```text
DRAFT  -> POSTED
DRAFT  -> VOIDED
POSTED -> PAID
POSTED -> VOIDED
PAID   -> VOIDED only after all successful payment value is reversed/refunded
```

Lifecycle rules:

- only draft lines/customer/discount data can be edited
- posting requires at least one valid line and positive grand total
- posting assigns invoice number and freezes snapshots/totals
- payment collection requires `POSTED` or partially settled state
- invoice becomes `PAID` when balance reaches zero within currency precision
- void requires a reason
- paid invoice cannot be directly voided while net settled value remains
- void does not delete financial history
- appointment-to-invoice duplicate prevention applies to all statuses except `VOIDED`

Every transition creates `InvoiceStatusHistory` with user, branch, timestamp, reason and optional metadata.

## Database constraints and indexes

Required persistence rules:

1. Composite salon-scoped alternate keys for invoice and child references.
2. Unique filtered index on `(SalonId, InvoiceNumber)` where invoice number is not null.
3. Unique filtered index on `(SalonId, AppointmentId)` for non-voided appointment invoices.
4. Invoice status and payment status check constraints.
5. Draft must not have posted/paid timestamps; posted/paid statuses require corresponding timestamps.
6. Posted/paid invoice requires non-empty invoice number.
7. Customer identity constraint: `CustomerId` or non-empty guest name.
8. Currency code length 3; decimal digits between 0 and 4.
9. All monetary totals non-negative except rounding adjustment, which may be signed within configured bounds.
10. `PaidAmount - RefundedAmount + BalanceDueAmount = GrandTotalAmount` within currency precision, enforced primarily by service transaction logic.
11. Line type/reference check: exactly one service/product reference matching line type.
12. Quantity greater than zero; monetary values non-negative.
13. `DiscountAmount <= GrossAmount` and `NetAmount >= 0`.
14. Unique active display order per invoice.
15. One primary employee attribution per invoice line.
16. Payment amount greater than zero; tip amount non-negative.
17. Payment direction/status/provider code check constraints.
18. Refund requires `ParentPaymentId`; payment direction forbids parent id.
19. Unique payment idempotency key per salon when present.
20. Indexes for branch/business date/status, customer/date, appointment, invoice number and payment provider reference.
21. Restrict deletes for all invoice relationships.

Cross-row constraints such as refund caps, trusted totals and state immutability are enforced in serializable application transactions because SQL check constraints cannot safely evaluate aggregate collections.

## Required permissions

All permissions are salon/branch scoped through existing role assignments.

| Permission | Purpose |
|---|---|
| `invoices.view` | View invoice lists/details/receipts |
| `invoices.create` | Create draft invoice |
| `invoices.manage_draft` | Edit draft customer, lines and notes |
| `invoices.apply_discount` | Apply line/invoice discount or price override |
| `invoices.post` | Post/finalize draft and assign invoice number |
| `payments.collect` | Record cash/card/KNET payment |
| `payments.refund` | Create linked refund/reversal entry |
| `invoices.void` | Void eligible invoice with reason |
| `invoices.print` | Generate/reprint receipt |

`pos.view` remains the shell-entry permission; invoice/payment permissions control actions inside POS.

## API contract

Base route:

```text
/api/invoices
```

### Queries

| Method | Route | Permission |
|---|---|---|
| `GET` | `/api/invoices/options?branchId=` | `invoices.view` or `invoices.create` |
| `GET` | `/api/invoices` | `invoices.view` |
| `GET` | `/api/invoices/{id}` | `invoices.view` |
| `GET` | `/api/invoices/{id}/receipt` | `invoices.print` |

List filters:

- branch
- local business date range
- commercial status
- payment status
- customer
- appointment
- invoice number/search
- paging

### Commands

| Method | Route | Permission | Notes |
|---|---|---|---|
| `POST` | `/api/invoices` | `invoices.create` | Create draft; supports idempotency key |
| `PUT` | `/api/invoices/{id}` | `invoices.manage_draft` | Draft only; version required |
| `POST` | `/api/invoices/{id}/post` | `invoices.post` | Trusted recalc, number assignment, snapshot freeze |
| `POST` | `/api/invoices/{id}/payments` | `payments.collect` | Partial/split payment; idempotent |
| `POST` | `/api/invoices/{id}/payments/{paymentId}/refund` | `payments.refund` | Linked refund; cannot exceed remaining refundable amount |
| `POST` | `/api/invoices/{id}/void` | `invoices.void` | Reason and version required |

### Concurrency and idempotency

- draft updates, post and void require `VersionNumber`
- create draft and collect payment accept an idempotency key
- duplicate idempotent request returns the original result
- conflicting payload with reused key returns `409 Conflict`
- stale version returns `409 Conflict`

### Response behavior

- `400` validation failure
- `401` unauthenticated
- `404` hides inaccessible salon/branch resources
- `409` lifecycle, duplicate appointment invoice, idempotency or concurrency conflict
- `422` may be used for gateway/provider settlement rejection where request syntax is valid

## Transaction boundaries

Posting transaction:

1. lock/reload draft and version
2. validate branch/customer/appointment/catalog access
3. prevent active duplicate appointment invoice
4. resolve trusted prices, discounts, tax, currency and rounding
5. snapshot lines, tax components and employee attribution
6. allocate legal invoice number serializably
7. set `POSTED`, totals and timestamp
8. append status history, audit and outbox event
9. commit

Payment transaction:

1. lock invoice/payment aggregate
2. validate lifecycle, permission, method and idempotency
3. append payment/refund
4. recalculate settlement totals/status
5. transition invoice to `PAID` where appropriate
6. append history/audit/outbox
7. commit

## Deferred from Phase 4.1

The architecture reserves clean integration points but does not yet implement:

- stock deduction/reversal
- package or membership consumption
- loyalty earn/redeem
- employee commission calculation
- gateway provider SDK/webhook settlement
- receipt printer transport
- refund credit notes required by a future jurisdiction-specific compliance rule
- full POS React screen

Those features must consume posted invoice/payment events rather than mutating invoice history directly.
