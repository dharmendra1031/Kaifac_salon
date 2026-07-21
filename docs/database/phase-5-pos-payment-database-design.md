# Phase 5 — POS and Payment Database Design

**Status:** Design review complete; implementation and migration not started  
**Branch:** `feature/phase5-pos-payments`  
**Database:** SQL Server / EF Core 8  
**Scope:** POS billing, payment recording, discounts, tax snapshots, inventory integration, customer history, loyalty, memberships, packages, returns and future commission/reporting handoff.

## 1. Purpose

This document freezes the physical database direction for Phase 5 before entities, EF Core configurations, APIs or migrations are created.

The design must:

- reuse the existing customer, appointment, product, inventory, tax, payment-configuration, loyalty, membership, audit, outbox, sequence and idempotency foundations;
- avoid duplicate stock, customer-history, reporting or reliability tables;
- preserve salon and branch isolation;
- support India and Kuwait using branch-effective country, currency, time-zone, tax and payment rules;
- support one combined invoice containing services, products, membership purchases and package purchases;
- support split payment;
- record cash tendered and cash change returned without treating change as invoice payment or refund;
- preserve immutable financial, stock, loyalty and package history;
- provide stable source records for later commission, reports, multi-branch dashboards, marketing and mobile APIs.

## 2. Approved Payment Rules

Payment availability is resolved using the transaction branch's effective country.

| Branch country | Allowed methods |
|---|---|
| India (`IN`) | `CASH`, `CARD`, `UPI` |
| Kuwait (`KW`) | `CASH`, `CARD`, `WAMD` |

Global catalog support:

| Code | Supported countries |
|---|---|
| `CASH` | `IN`, `KW` |
| `CARD` | `IN`, `KW` |
| `UPI` | `IN` |
| `WAMD` | `KW` |

Legacy catalog methods may remain for migration safety, but they must not be enabled for a salon or branch unless separately approved.

A payment method is usable only when all conditions pass:

1. catalog method is active;
2. branch effective country is supported;
3. salon payment method is enabled;
4. branch override does not disable it;
5. user has `pos.create_sale` or the required refund permission;
6. method-specific validation succeeds.

### 2.1 Split payment

A completed manual POS sale may use one or multiple allowed methods. The sum of successful applied payment amounts must equal the invoice grand total after approved rounding.

Examples:

- India: Cash + Card, Cash + UPI, Card + UPI, Cash + Card + UPI.
- Kuwait: Cash + Card, Cash + WAMD, Card + WAMD, Cash + Card + WAMD.

Phase 5 does not introduce customer credit or an intentionally outstanding receivable. Partial rows may be assembled inside the completion transaction, but a successfully completed manual sale must finish fully paid.

### 2.2 Cash tender and change

For a cash payment:

```text
applied_amount = amount applied to the invoice
cash_tendered_amount = physical cash received
cash_change_returned_amount = cash returned immediately
cash_change_returned_amount = cash_tendered_amount - applied_amount
```

Example:

```text
invoice amount = 60
cash tendered = 100
change returned = 40
applied payment = 60
```

Change returned:

- is not a refund;
- does not increase `refunded_amount`;
- does not affect stock;
- is included in receipt and cash-handling audit data.

For `CARD`, `UPI`, `WAMD`, and every refund entry, cash tender and change columns must be null.

## 3. Existing Tables Reused

Phase 5 must reuse these existing areas rather than creating alternatives:

- organization: salons, salon settings, branches and branch settings;
- customers;
- services and branch service price overrides;
- service packages and package items;
- membership plans and membership subscriptions;
- loyalty accounts and immutable loyalty transactions;
- employees and appointment employee assignments;
- appointments, appointment services and status history;
- products, barcodes, branch product settings and branch stock balances;
- stock transactions and stock movements;
- payment method catalog, salon payment methods and branch payment overrides;
- tax schemes, components and effective-dated rates;
- document sequences;
- audit logs;
- outbox messages;
- idempotency records.

## 4. New Tables

Phase 5 introduces the following tables:

1. `salon_invoices`
2. `invoice_lines`
3. `invoice_adjustments`
4. `invoice_line_employees`
5. `invoice_line_tax_components`
6. `invoice_payments`
7. `invoice_payment_status_history`
8. `invoice_status_history`
9. `sales_returns`
10. `sales_return_lines`
11. `sales_return_status_history`
12. `customer_packages`
13. `customer_package_balances`
14. `customer_package_usage_transactions`

No separate customer-history table, invoice-stock link table, report table, or second idempotency system is added.

## 5. Existing Table Changes

### 5.1 Payment method catalog

- Add `WAMD` with Kuwait support.
- Update `CARD` to support India and Kuwait.
- Keep `UPI` India-only.
- Keep `CASH` India/Kuwait.
- Seed/integrity verification must reject an unsupported country mapping.

### 5.2 Membership subscriptions

Add nullable source links so a membership sold through POS remains connected to its commercial record:

- `purchase_invoice_id`
- `purchase_invoice_line_id`

A subscription created from a POS membership line must reference the same salon/customer and the posted invoice line.

### 5.3 Loyalty transactions

Keep the existing generic reference fields for compatibility, and add nullable typed references for integrity and reporting:

- `invoice_id`
- `invoice_line_id`
- `sales_return_id`

Every POS-generated loyalty transaction must have an idempotency key and a typed invoice or return reference.

## 6. `salon_invoices`

Aggregate root for one combined commercial bill.

### 6.1 Identity and scope

- `id uniqueidentifier PK`
- `salon_id uniqueidentifier NOT NULL`
- `branch_id uniqueidentifier NOT NULL`
- `appointment_id uniqueidentifier NULL`
- `customer_id uniqueidentifier NULL`
- `invoice_number nvarchar(60) NULL` until posting
- `source nvarchar(30) NOT NULL`: `POS`, `APPOINTMENT`
- `completion_idempotency_key nvarchar(160) NULL`

### 6.2 Historical snapshots

- `country_code_snapshot nvarchar(2) NOT NULL`
- `currency_code_snapshot nvarchar(3) NOT NULL`
- `currency_decimal_digits_snapshot int NOT NULL`
- `time_zone_id_snapshot nvarchar(100) NOT NULL`
- `customer_code_snapshot nvarchar(50) NULL`
- `customer_name_snapshot nvarchar(200) NULL`
- `customer_mobile_snapshot nvarchar(30) NULL`
- `guest_name nvarchar(160) NULL`
- `guest_mobile_normalized nvarchar(30) NULL`

A saved customer or a non-empty guest name is required.

### 6.3 Business date and lifecycle

- `local_business_date date NOT NULL`
- `status nvarchar(30) NOT NULL`
- `settlement_status nvarchar(30) NOT NULL`
- `posted_at_utc datetime2(6) NULL`
- `voided_at_utc datetime2(6) NULL`
- `void_reason nvarchar(1000) NULL`
- `notes nvarchar(2000) NULL`

Commercial statuses:

- `DRAFT`
- `POSTED`
- `VOIDED`

Settlement statuses:

- `UNPAID`
- `PAID`
- `PARTIALLY_REFUNDED`
- `REFUNDED`

Commercial and settlement status remain separate. `PAID` is not a commercial status.

### 6.4 Totals

All money columns use `decimal(19,4)`:

- `gross_amount`
- `line_adjustment_amount`
- `invoice_adjustment_amount`
- `taxable_amount`
- `tax_amount`
- `rounding_amount`
- `grand_total_amount`
- `paid_amount`
- `refunded_amount`
- `balance_due_amount`

Required equations are validated in the application transaction and, where row-local, with SQL check constraints:

```text
grand_total_amount >= 0
paid_amount >= 0
refunded_amount >= 0
refunded_amount <= paid_amount
balance_due_amount = grand_total_amount - paid_amount
```

For a completed manual sale:

```text
status = POSTED
settlement_status = PAID
paid_amount = grand_total_amount
balance_due_amount = 0
```

### 6.5 Indexes and uniqueness

- unique filtered `(salon_id, invoice_number)` where invoice number is not null;
- unique filtered `(salon_id, appointment_id)` where appointment is not null and invoice is not voided;
- unique filtered `(salon_id, completion_idempotency_key)` where key is not null;
- reporting index `(salon_id, branch_id, local_business_date, status)`;
- customer history index `(salon_id, customer_id, local_business_date)`;
- settlement index `(salon_id, branch_id, settlement_status, local_business_date)`.

## 7. `invoice_lines`

Each line represents one billed item.

### 7.1 Supported line types

- `SERVICE`
- `PRODUCT`
- `MEMBERSHIP`
- `PACKAGE`

Exactly one catalog reference must match the line type:

- `service_id`
- `product_id`
- `membership_plan_id`
- `service_package_id`

`appointment_service_id` is allowed only for a service line belonging to the invoice appointment.

### 7.2 Columns

- scope: `salon_id`, `invoice_id`
- catalog references listed above
- `appointment_service_id`
- item code/name snapshots in English and Arabic
- unit-of-measure snapshot
- `quantity decimal(19,4)`
- `catalog_unit_price_snapshot decimal(19,4)`
- `charged_unit_price_snapshot decimal(19,4)`
- `price_override_reason nvarchar(1000) NULL`
- `unit_cost_snapshot decimal(19,4) NULL`
- `cost_total_snapshot decimal(19,4) NULL`
- `gross_amount decimal(19,4)`
- `line_adjustment_amount decimal(19,4)`
- `allocated_invoice_adjustment_amount decimal(19,4)`
- `discounted_amount decimal(19,4)`
- `taxable_base_amount decimal(19,4)`
- `tax_amount decimal(19,4)`
- `line_total_amount decimal(19,4)`
- `prices_include_tax_snapshot bit`
- `display_order int`
- `notes nvarchar(1000) NULL`

Product cost snapshots are required for product lines. They use the trusted branch average cost at posting time, with controlled fallback for non-stock-tracked products. These fields provide stable cost-of-goods data for the approved profit-and-loss report.

### 7.3 Amount rules

```text
gross_amount = quantity × charged_unit_price_snapshot
discounted_amount = gross_amount - line_adjustment_amount - allocated_invoice_adjustment_amount
```

Tax-exclusive:

```text
taxable_base_amount = discounted_amount
line_total_amount = discounted_amount + tax_amount
```

Tax-inclusive:

```text
line_total_amount = discounted_amount
taxable_base_amount = discounted_amount - tax_amount
```

The server calculates every amount. Client totals are ignored or rejected.

## 8. `invoice_adjustments`

Stores an auditable list of discounts or benefit value applied to the invoice.

Columns:

- `salon_id`
- `invoice_id`
- `invoice_line_id NULL`
- `scope`: `INVOICE`, `LINE`
- `adjustment_type`: `MANUAL_DISCOUNT`, `MEMBERSHIP_DISCOUNT`, `LOYALTY_REDEMPTION`, `PACKAGE_CREDIT`, with future `PROMOTION` support
- `calculation_method`: `AMOUNT`, `PERCENTAGE`
- `requested_value`
- `calculated_amount`
- `allocated_amount`
- `reason`
- optional source references: membership subscription, loyalty transaction, customer package
- `display_order`

Manual discount and price override require `pos.apply_discount` and a reason according to configured policy.

Invoice-level adjustment is allocated across eligible lines using a deterministic rounding algorithm. Allocated line amounts must sum exactly to the invoice adjustment amount.

## 9. `invoice_line_employees`

Snapshots service delivery attribution for future commission and employee reports.

Columns:

- `salon_id`
- `invoice_line_id`
- `employee_id`
- employee code/name snapshots
- `is_primary`
- contribution method snapshot
- contribution value snapshot
- `commission_eligible_amount_snapshot`

Rules:

- only service lines accept employee attribution;
- at most one primary employee per line;
- duplicate employee assignment per line is blocked;
- percentage contribution must total 100 when percentage mode is used;
- completed appointment assignment is copied and validated at posting time.

Phase 5 stores trusted commission inputs. Phase 6 owns commission rule calculation and the immutable commission ledger; it must consume these snapshots without changing invoice history.

## 10. `invoice_line_tax_components`

Stores historical line-level tax components:

- `salon_id`
- `invoice_line_id`
- optional `tax_scheme_id`, `tax_component_id`
- tax code and bilingual name snapshots
- `prices_include_tax_snapshot`
- `rate_snapshot decimal(7,4)`
- `taxable_amount decimal(19,4)`
- `tax_amount decimal(19,4)`
- `calculation_order`
- `display_order`

The resolver uses branch-specific active rate for the business date, then falls back to the salon rate. Tax configuration must match the effective branch country.

## 11. `invoice_payments`

Append-oriented payment and refund records.

### 11.1 Columns

- `id`
- `salon_id`
- `branch_id`
- `invoice_id`
- `sales_return_id NULL`
- `parent_payment_id NULL`
- `payment_number`
- `salon_payment_method_id`
- payment method catalog id/code/name snapshots
- provider code snapshot
- `direction`: `PAYMENT`, `REFUND`
- `status`: `PENDING`, `SUCCEEDED`, `FAILED`, `CANCELLED`
- `amount decimal(19,4)`
- `cash_tendered_amount decimal(19,4) NULL`
- `cash_change_returned_amount decimal(19,4) NULL`
- currency snapshot
- `external_reference NULL`
- `authorization_code NULL`
- `card_brand_snapshot NULL`
- `masked_account_reference NULL`
- `idempotency_key NULL`
- `request_hash NULL`
- `received_at_utc`
- `settled_at_utc NULL`
- `reason NULL`
- `failure_reason NULL`
- `metadata_json NULL`

Raw card PAN, CVV, online banking credentials, UPI PIN, WAMD credentials or payment secrets must never be stored.

### 11.2 Cash constraints

For successful cash payment direction:

```text
cash_tendered_amount >= amount
cash_change_returned_amount = cash_tendered_amount - amount
```

For non-cash methods and refund direction:

```text
cash_tendered_amount IS NULL
cash_change_returned_amount IS NULL
```

### 11.3 Financial protections

- amount is positive;
- refund requires a successful parent payment from the same salon, branch and invoice;
- cumulative successful refunds cannot exceed the parent payment amount;
- payment number is salon-unique;
- idempotency key is salon-unique when present;
- provider/external reference is unique when both are present;
- successful applied payments cannot exceed invoice grand total;
- failed payment requires failure reason;
- successful payment requires settlement time;
- terminal payment identity, amount, method and ownership are immutable.

## 12. Payment and Invoice Status History

### `invoice_payment_status_history`

Append-only history for provider/manual payment lifecycle:

- payment
- previous status
- new status
- changed time/user
- reason
- metadata

### `invoice_status_history`

Append-only commercial lifecycle history:

- invoice
- previous status
- new status
- branch snapshot
- changed time/user
- reason
- metadata

History records cannot be updated or deleted.

## 13. Sales Returns

Payment refund and item return are different concepts. A return identifies what commercial value is reversed; a refund records money returned.

### 13.1 `sales_returns`

- `salon_id`, `branch_id`, `invoice_id`, `customer_id`
- return number
- local business date and country/currency/time-zone snapshots
- status: `DRAFT`, `POSTED`, `VOIDED`
- subtotal, adjustment, tax and total refund values
- reason
- idempotency key
- posted/voided timestamps

### 13.2 `sales_return_lines`

- return and original invoice line
- returned quantity
- gross, adjustment, tax and final return amounts
- `restock_quantity`
- `stock_disposition`: `RESTOCK`, `DAMAGED`, `NO_STOCK_EFFECT`
- reason

Returned cumulative quantity cannot exceed the original invoice quantity.

### 13.3 `sales_return_status_history`

Immutable lifecycle events for returns.

A posted return atomically:

1. validates refundable line quantity/value;
2. appends refund payment entries;
3. posts `CUSTOMER_RETURN` stock movements for approved restock quantity;
4. reverses related loyalty/package transactions;
5. updates invoice refunded amount and settlement status;
6. appends audit/outbox/history records.

A full invoice reversal without prior partial return may use controlled `POS_VOID` stock reversal and linked full refund. An invoice with partial returns cannot be silently voided; remaining value must be returned explicitly.

## 14. Customer Packages

The existing service package tables are master definitions. Customer ownership and usage require transactional tables.

### 14.1 `customer_packages`

- salon/customer/package
- purchase branch
- purchase invoice and invoice line
- package code/name/price/validity snapshots
- purchase, start and expiry dates
- status: `ACTIVE`, `CONSUMED`, `EXPIRED`, `CANCELLED`
- cancellation metadata

### 14.2 `customer_package_balances`

One row per purchased package item/service:

- customer package
- package item and service
- allowed quantity snapshot
- consumed quantity
- remaining quantity
- last transaction time
- concurrency version

### 14.3 `customer_package_usage_transactions`

Immutable ledger:

- customer package and balance
- branch/customer/service
- invoice and invoice line
- sales return reference when reversing
- transaction type: `OPENING`, `CONSUME`, `REVERSAL`, `EXPIRE`, `CANCEL`
- quantity delta
- balance before/after
- reverses transaction id
- idempotency key and request hash
- occurred time and reason

Package balance is updated inside the same serializable transaction as the immutable usage row.

## 15. Membership Integration

Membership purchase is represented by a `MEMBERSHIP` invoice line. Posting creates or renews the existing membership subscription and links it to the purchase invoice line.

Membership discount application:

- requires an active, non-cancelled subscription valid for the business date;
- is represented by `invoice_adjustments` referencing the subscription;
- snapshots the applied rule and calculated value;
- is reversed by a related sales return where required.

No duplicate membership balance table is created because the current membership model is validity/discount based rather than quantity based.

## 16. Loyalty Integration

- redemption is validated before invoice completion;
- earn/redeem rows use the existing immutable loyalty ledger;
- invoice and return typed references are saved;
- each operation is idempotent;
- full/partial returns append reversal transactions rather than editing prior loyalty rows;
- loyalty balance cannot become negative.

## 17. Customer History

A separate mutable `customer_history` copy is not created.

Authoritative customer history is queried from:

- posted invoices and invoice lines;
- invoice payments and returns;
- appointments and appointment services;
- loyalty transactions;
- membership subscriptions;
- customer package usage.

`Customer.LastVisitAtUtc` remains a denormalized convenience value. It is updated after a completed customer invoice. If the latest sale is fully reversed, the service recalculates it from the latest remaining posted customer invoice.

## 18. Inventory Integration

The existing Phase 4 ledger is authoritative.

Invoice posting for stock-tracked products creates:

```text
transaction_type = POS_SALE
source_reference_type = INVOICE
source_reference_id = invoice.id
source_reference_number = invoice.invoice_number
stock_movement.source_line_id = invoice_line.id
quantity_delta = -invoice_line.quantity
```

Product sale is rejected when available branch stock is insufficient or movement would fall below reserved quantity.

Return/void uses existing ledger types:

- `CUSTOMER_RETURN` for approved returned quantity;
- `POS_VOID` for controlled full reversal.

No direct edit of branch stock balance, stock transaction or stock movement is allowed.

## 19. Appointment Integration

- invoice appointment and branch must match;
- appointment service line must belong to the selected appointment;
- one appointment has at most one active non-voided invoice;
- service/employee snapshots are copied from trusted appointment records;
- appointment completion and invoice posting occur in the approved atomic workflow;
- cancelled/no-show appointments cannot be billed without an explicitly permitted walk-in correction flow.

## 20. Atomic Completion Transaction

A completed manual sale runs in one serializable database transaction:

1. load and lock draft invoice and version;
2. validate salon, branch, customer/guest and appointment scope;
3. resolve trusted service, product, membership and package prices;
4. resolve branch country, currency, time-zone, rounding and tax rules;
5. validate price override and discount permission;
6. calculate line adjustments and allocate invoice adjustments;
7. calculate inclusive/exclusive line tax and totals;
8. validate product availability and cost snapshots;
9. validate India/Kuwait payment methods;
10. validate split totals and cash tender/change;
11. allocate invoice and payment numbers;
12. save/freeze invoice, lines, employees, adjustments and tax components;
13. append successful payment rows;
14. post `POS_SALE` stock transaction;
15. append loyalty and customer package transactions;
16. create/renew membership or customer package when purchased;
17. complete the appointment;
18. update customer last visit;
19. append status history, audit and outbox records;
20. commit.

Any required failure rolls back the complete transaction. No partial invoice, wrong stock, duplicate payment, wrong loyalty/package balance or incomplete appointment update may remain.

## 21. Delete, Mutation and Concurrency Rules

- invoice/return drafts may be edited with `version_number`;
- posted invoices and posted return commercial fields are immutable;
- posted lines, adjustments, employee snapshots and tax components are immutable;
- payment and refund records cannot be deleted;
- terminal payment identity/amount/method cannot be edited;
- history, stock, loyalty and package usage rows are append-only;
- transaction tables use `DeleteBehavior.Restrict`;
- DbContext guards reject prohibited modification/deletion even if application code is incorrect;
- stale version produces `409 Conflict`;
- idempotent equivalent retry returns the original result;
- reused idempotency key with a different request hash produces `409 Conflict`.

## 22. Reporting and Future Modules

The design provides source data for:

- daily/monthly and branch sales from invoices;
- payment totals and cash change from invoice payments;
- tax/VAT from line tax components;
- product revenue and cost of goods from invoice line snapshots plus stock movements;
- profit-and-loss from invoices, purchases, payroll/commission and recorded costs;
- employee service contribution from invoice line employees;
- Phase 6 commission ledger from immutable invoice employee snapshots;
- customer history and marketing segments from posted customer transactions;
- owner dashboard and mobile APIs using branch-scoped read models.

No reporting summary table is added until measured performance requires one.

## 23. Required Database Verification Before API/UI Work

1. Backend Release build passes.
2. EF model builds with no relationship ambiguity.
3. Migration SQL is generated and manually reviewed.
4. Every table, column, precision, index, filtered index, FK and delete behavior is reviewed.
5. Migration applies to a clean database.
6. Migration applies to the current Phase 4 database without data loss.
7. `dotnet ef migrations has-pending-model-changes` returns clean.
8. India payment tests pass: Cash/Card/UPI accepted; WAMD rejected.
9. Kuwait payment tests pass: Cash/Card/WAMD accepted; UPI rejected.
10. Cash tender/change constraints pass.
11. Split-payment exact-total and idempotency tests pass.
12. Inclusive/exclusive tax and rounding tests pass for INR and KWD.
13. Duplicate appointment invoice is blocked.
14. Insufficient and reserved stock tests roll back the full sale.
15. Return/refund/stock/loyalty/package reversals reconcile.
16. Cross-salon and cross-branch FK/access tests fail safely.
17. Posted financial/history/ledger mutation tests are rejected.
18. Report reconciliation queries match invoice, payment, tax, cost and stock totals.

## 24. Design Freeze Decision

Implementation may start only after this document is reviewed. The first implementation commit should add domain entities and EF configurations without generating a migration. The migration is generated only after the EF model builds and the schema diff is reviewed.
