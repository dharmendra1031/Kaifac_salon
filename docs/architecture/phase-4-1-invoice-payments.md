# Phase 4.1 — Invoice, Billing and Payment Architecture

## Objective

Phase 4.1 introduces the commercial document foundation used by the salon POS. The design supports appointment billing, walk-in sales, service and product lines, split/partial payments, trusted tax and discount calculation, immutable posted documents, payment reversals and future stock, loyalty, package and commission integration.

This phase locks the aggregate, lifecycle, constraints, permission model and API contracts before migration generation and endpoint implementation.

## Core decisions

1. `SalonInvoice` is the aggregate root.
2. Draft invoices are editable. Posted, paid and voided invoices are immutable except through explicit lifecycle/payment commands.
3. Invoice numbers are assigned only when posting, not when creating a draft.
4. One appointment can have at most one active non-voided invoice.
5. A sale may use a saved customer or a guest identity. Guest name is required when no customer is selected.
6. Catalog price and actual charged price are stored separately so price overrides remain auditable.
7. Discount method, requested value, calculated amount and reason are snapshotted.
8. Service/product names, tax mode, currency, customer identity and employee attribution are snapshotted so later master-data changes do not rewrite history.
9. Server-side trusted catalog, branch, tax, currency, rounding and permission rules calculate totals. Client totals are never authoritative.
10. Payments are append-only financial entries. A terminal payment is never edited or deleted; corrections use a linked refund entry.
11. Invoice commercial lifecycle and settlement lifecycle are tracked separately.
12. Existing `pos.*` permissions are reused. Duplicate `invoices.*` or `payments.*` permission records must not be introduced.
13. Direct database deletion of an invoice, payment or lifecycle history is prohibited.

## Aggregate

### `SalonInvoice`

The root stores:

- salon and branch scope
- derived source: `POS` or `APPOINTMENT`
- optional appointment link
- optional saved customer link
- customer/guest snapshots
- nullable legal invoice number until posting
- local business date, timezone and currency snapshots
- commercial and settlement statuses
- line and invoice discount snapshots
- subtotal, discount, tax, rounding, grand total, paid, refunded, tip and balance totals
- notes and lifecycle timestamps
- optimistic concurrency version from `AuditableEntity`

Child collections:

- `InvoiceLine`
- `InvoicePayment`
- `InvoiceStatusHistory`

### Invoice number

Recommended sequence-controlled format:

```text
INV-{BRANCH_CODE}-{YYYY}-{SEQUENCE}
```

Generation runs inside the posting transaction with serializable sequence protection. A draft voided before posting does not consume an invoice number.

## Invoice lines

Supported initial types:

- `SERVICE`
- `PRODUCT`

A line stores exactly one catalog reference matching its type:

- service line: `ServiceId` required, `ProductId` null
- product line: `ProductId` required, `ServiceId` null

Optional `AppointmentServiceId` links a service line imported from the selected appointment. The service layer validates that the appointment service belongs to the invoice appointment and branch.

Immutable line snapshots include:

- item code and bilingual names
- unit of measure
- quantity
- trusted catalog price
- actual charged price
- price override reason when prices differ
- gross amount
- discount method/value/reason and calculated amount
- applied tax amount
- net amount
- display order

### Employee attribution

`InvoiceLineEmployee` preserves future commission/reporting inputs without calculating commission in this phase:

- employee id and code/name snapshots
- primary flag
- contribution method/value snapshot

Service lines require valid employee attribution according to salon rules. Product lines do not accept service employee attribution unless a future approved product-commission rule explicitly enables it.

### Tax snapshots

`InvoiceLineTaxComponent` stores:

- optional source tax scheme/component ids
- tax code and bilingual name snapshots
- inclusive/exclusive price mode snapshot
- rate snapshot
- taxable amount
- tax amount

The client cannot submit trusted tax amounts. The service validates that a selected component belongs to the selected scheme and salon before snapshotting.

## Discounts, totals and settlement

Supported discount methods:

- `AMOUNT`
- `PERCENTAGE`

Line and invoice discounts are separate. Calculation order:

```text
Gross line amount = Quantity × Charged unit price
Line taxable base = Gross line amount − Line discount
Invoice taxable base = Sum(line taxable base) − Allocated invoice discount
Tax total = Sum(trusted tax components)
Grand total = Invoice taxable base + Tax total + Rounding adjustment
Balance due = Grand total − Successful payment amount
```

Refunds do not reopen receivable balance. They are tracked separately through `RefundedAmount` and settlement status. This avoids showing a fully paid invoice as customer debt after a refund.

Rules:

- quantity must be greater than zero
- prices and calculated amounts cannot be negative
- discounts cannot exceed their applicable base
- percentage values must be between 0 and 100
- charged price differing from catalog price requires a reason
- `PaidAmount <= GrandTotalAmount`
- `RefundedAmount <= PaidAmount`
- `BalanceDueAmount = GrandTotalAmount - PaidAmount`
- totals use salon currency decimal digits and configured rounding
- client-provided totals are rejected or ignored

## Payment relationship

`InvoicePayment` belongs to one invoice and the same branch. Directions:

- `PAYMENT`
- `REFUND`

Statuses:

- `PENDING`
- `SUCCEEDED`
- `FAILED`
- `CANCELLED`

Rules:

- amount is always positive; direction provides the financial meaning
- a refund requires a successful parent payment from the same invoice
- refund reason is mandatory
- cumulative successful refunds cannot exceed the refundable parent amount
- tip is allowed only on payment entries, not refund entries
- payment number is salon-unique
- idempotency key is salon-unique when present
- provider code plus external reference is unique when both are present
- pending provider attempts may transition to a terminal status
- payment identity, amount, method, direction and ownership fields never change after creation
- terminal payments cannot be modified or deleted

Settlement status is synchronized from successful entries:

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
PAID   -> VOIDED only after all successful payment value is refunded/reversed
```

Lifecycle rules:

- only draft customer, appointment, lines, discount and note data can be edited
- posting requires at least one valid line and positive grand total
- posting assigns invoice number and freezes trusted snapshots/totals
- payment collection is allowed only while commercial status is `POSTED`
- invoice becomes `PAID` when balance reaches zero within currency precision
- refunds are allowed only against a paid invoice and a successful parent payment
- void requires a reason
- paid invoice cannot be voided while net settled value remains
- void never deletes financial history
- duplicate appointment invoice prevention applies to all statuses except `VOIDED`

Every transition appends `InvoiceStatusHistory` with user, branch, timestamp, reason and optional metadata.

## Persistence rules

Implemented/required database protections:

1. Salon-scoped alternate keys for aggregate child references.
2. Same-branch composite invoice/payment relationship.
3. Unique filtered `(SalonId, InvoiceNumber)` where invoice number is not null.
4. Unique filtered `(SalonId, AppointmentId)` for non-voided appointment invoices.
5. Source, commercial status and settlement status constraints.
6. Source-to-appointment consistency constraint.
7. Customer id or non-empty guest name requirement.
8. Draft, posted, paid and void lifecycle timestamp constraints.
9. Currency code length and decimal-digit validation.
10. Non-negative totals, discount caps, paid/refund caps and balance equation.
11. Line type/reference consistency.
12. Catalog/charged price snapshots and mandatory override reason.
13. Discount method/value consistency.
14. Unique display order per invoice and tax component list.
15. At most one primary employee per invoice line.
16. Payment direction/status/parent/reason/settlement constraints.
17. Unique payment number, idempotency key and provider reference protections.
18. Restrict deletes for aggregate relationships.
19. DbContext guard against invoice deletion, payment deletion, terminal payment edits and lifecycle history edits.

Cross-row rules such as aggregate totals, employee requirements, appointment-line ownership and cumulative refund caps run inside serializable application transactions because SQL check constraints cannot safely evaluate aggregate collections.

## Permission model

The repository already seeds the approved POS permissions. Phase 4 reuses them:

| Existing permission | Phase 4 usage |
|---|---|
| `pos.view` | Open POS, view invoices/details and print/reprint receipts |
| `pos.create_sale` | Create/update/post a draft and collect payment |
| `pos.apply_discount` | Apply line/invoice discounts or price overrides |
| `pos.refund` | Create a linked payment refund |
| `pos.void` | Void an eligible invoice with reason |

All permissions remain salon/branch scoped through existing role assignments. No new permission seed is required for Phase 4.1.

## API contract

Base route:

```text
/api/invoices
```

### Queries

| Method | Route | Permission |
|---|---|---|
| `GET` | `/api/invoices/options?branchId=` | `pos.view` or `pos.create_sale` |
| `GET` | `/api/invoices` | `pos.view` |
| `GET` | `/api/invoices/{id}` | `pos.view` |
| `GET` | `/api/invoices/{id}/receipt` | `pos.view` |

List filters:

- branch
- local business date range
- commercial status
- settlement status
- customer
- appointment
- invoice number/search
- paging

### Commands

| Method | Route | Permission | Notes |
|---|---|---|---|
| `POST` | `/api/invoices` | `pos.create_sale` | Create draft; supports idempotency key |
| `PUT` | `/api/invoices/{id}` | `pos.create_sale` | Draft only; version required |
| `POST` | `/api/invoices/{id}/post` | `pos.create_sale` | Trusted recalc, number assignment and freeze |
| `POST` | `/api/invoices/{id}/payments` | `pos.create_sale` | Partial/split payment; idempotent |
| `POST` | `/api/invoices/{id}/payments/{paymentId}/refund` | `pos.refund` | Linked refund; bounded by refundable value |
| `POST` | `/api/invoices/{id}/void` | `pos.void` | Reason and version required |

Discount or price override fields additionally require `pos.apply_discount`.

### Concurrency and idempotency

- draft updates, post and void require `VersionNumber`
- create draft, collect payment and refund accept an idempotency key
- duplicate equivalent request returns the original result
- conflicting payload with reused key returns `409 Conflict`
- stale version returns `409 Conflict`

### Response behavior

- `400` validation failure
- `401` unauthenticated
- `404` hides inaccessible salon/branch resources
- `409` lifecycle, duplicate appointment invoice, idempotency or concurrency conflict
- `422` provider settlement rejection where request syntax is valid

## Transaction boundaries

Posting transaction:

1. lock/reload draft and version
2. validate branch/customer/appointment/catalog access
3. prevent active duplicate appointment invoice
4. resolve trusted catalog and charged prices
5. validate discount permission/reasons and calculate discounts
6. resolve trusted tax, currency and rounding
7. snapshot lines, tax mode/components and employee attribution
8. allocate legal invoice number serializably
9. set `POSTED`, totals and timestamp
10. append status history, audit and outbox event
11. commit

Payment/refund transaction:

1. lock invoice/payment aggregate
2. validate lifecycle, branch permission, method and idempotency
3. validate payment limit or refundable parent balance
4. append payment/refund or settle a pending provider attempt
5. recalculate settlement totals/status
6. transition invoice to `PAID` where appropriate
7. append history/audit/outbox
8. commit

## Deferred from Phase 4.1

The architecture reserves integration points but does not yet implement:

- stock deduction/reversal
- package or membership consumption
- loyalty earn/redeem
- employee commission calculation
- gateway SDK/webhook settlement transport
- receipt printer transport
- jurisdiction-specific credit notes
- full POS React screen

Deferred modules must consume posted invoice/payment events instead of mutating invoice history directly.
