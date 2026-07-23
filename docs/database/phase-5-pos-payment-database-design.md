# Phase 5 — POS and Payment Database Design

**Status:** Design review hardened; implementation and migration not started  
**Branch:** `feature/phase5-pos-payments`  
**Database:** SQL Server / EF Core 8  
**Scope:** POS billing, payments, discounts, tax snapshots, stock integration, customer history, loyalty, memberships, packages, returns and future commission/reporting handoff.

## 1. Design goals

Phase 5 must reuse the existing Phase 1–4 foundations and must not create duplicate stock, customer-history, reporting, sequence, audit, outbox or idempotency systems.

The schema must:

- preserve salon and branch isolation with composite foreign keys;
- support India and Kuwait through one effective branch-runtime resolver;
- support combined invoices containing services, products, membership purchases and package purchases;
- support zero-total invoices when approved benefits fully cover the bill;
- support exact split payment;
- record cash tendered and change returned without treating change as payment or refund;
- preserve immutable posted financial, stock, loyalty and package history;
- separate commercial status, settlement status, payment status and return status;
- support deterministic partial returns and benefit reversals;
- provide stable source data for Phase 6 commission, Phase 7 reports, Phase 8 multi-branch, Phase 9 marketing and Phase 10 mobile APIs.

## 2. Effective branch runtime

All posting, payment-option and return operations use one centralized `PosBranchRuntimeResolver`.

Precedence is fixed as follows:

```text
effective country = Branch.CountryCode when non-empty
                    otherwise SalonSettings.CountryCode

effective currency = BranchSettings.CurrencyCode when non-empty
                     otherwise SalonSettings.CurrencyCode

effective currency digits = BranchSettings.CurrencyDecimalDigits
                            otherwise SalonSettings.CurrencyDecimalDigits

effective timezone = BranchSettings.TimeZoneId when non-empty
                     otherwise Branch.TimeZoneId when non-empty
                     otherwise SalonSettings.TimeZoneId

effective rounding mode/digits = BranchSettings override
                                 otherwise SalonSettings value
```

Country codes, currency codes and payment codes are normalized to uppercase. Unsupported or internally inconsistent runtime configuration causes a conflict before any commercial data is saved.

## 3. Approved payment methods

| Effective branch country | Allowed new-payment methods |
|---|---|
| India (`IN`) | `CASH`, `CARD`, `UPI` |
| Kuwait (`KW`) | `CASH`, `CARD`, `WAMD` |

Global catalog mapping:

| Code | Supported countries |
|---|---|
| `CASH` | `IN`, `KW` |
| `CARD` | `IN`, `KW` |
| `UPI` | `IN` |
| `WAMD` | `KW` |

Legacy catalog rows may remain for migration safety but are not enabled automatically.

A **new payment** is allowed only when:

1. the catalog method is active;
2. the effective branch country is supported;
3. the salon payment method is enabled;
4. the branch override does not disable it;
5. the user has `pos.create_sale`;
6. method-specific validation succeeds.

A **refund** inherits the method and snapshots of its successful parent payment. A later configuration change, branch-country change or method disable must not block a legitimate refund of historical payment value. Refund authorization still requires `pos.refund` and provider-specific refund capability where applicable.

## 4. Split payment and cash change

For a completed manual POS sale:

```text
sum(successful PAYMENT amounts) = invoice grand total
```

A zero-total invoice is valid when approved membership, loyalty or package benefits fully cover it. Such an invoice posts with no payment rows and settlement status `PAID`.

For successful cash payment direction:

```text
applied amount = value applied to invoice
cash tendered amount >= applied amount
cash change returned amount = cash tendered amount - applied amount
```

Example:

```text
invoice total = 60
cash tendered = 100
change returned = 40
applied payment = 60
```

Change returned is not a refund, does not increase invoice refunded amount and has no stock effect.

For `CARD`, `UPI`, `WAMD`, every refund direction and every non-successful payment attempt, cash tender/change values are null.

Manual `CASH` entries are created directly as `SUCCEEDED`; invalid cash collection is rejected before a payment row is inserted.

## 5. Existing foundations reused

- salons, salon settings, branches and branch settings;
- customers;
- services and branch service prices;
- membership plans and subscriptions;
- service-package masters and branch availability;
- loyalty accounts and immutable loyalty transactions;
- employees and appointment assignments;
- appointments, services and status history;
- products, barcodes, branch product settings and branch stock balances;
- stock transactions and movements;
- payment catalog, salon methods and branch overrides;
- tax schemes, components and effective-dated rates;
- document sequences;
- audit logs, outbox messages and idempotency records.

No separate customer-history table, invoice-stock link table, report table or second reliability framework is added.

## 6. New tables

1. `salon_invoices`
2. `invoice_lines`
3. `invoice_adjustments`
4. `invoice_adjustment_allocations`
5. `invoice_line_employees`
6. `invoice_line_tax_components`
7. `invoice_payments`
8. `invoice_payment_status_history`
9. `invoice_status_history`
10. `sales_returns`
11. `sales_return_lines`
12. `sales_return_status_history`
13. `customer_packages`
14. `customer_package_balances`
15. `customer_package_usage_transactions`

## 7. Existing-table changes

### 7.1 Payment configuration

- add `WAMD` with `KW` support;
- update `CARD` to support `IN` and `KW`;
- retain `UPI` as `IN` only;
- retain `CASH` as `IN` and `KW`;
- add an alternate key on `SalonPaymentMethod` for `(Id, SalonId, PaymentMethodId)` so invoice-payment FKs cannot cross salons or catalog methods;
- seed-integrity verification rejects unsupported country mappings.

### 7.2 Membership subscriptions

Add nullable typed source links:

- `purchase_invoice_id`;
- `purchase_invoice_line_id`.

A POS-created subscription must reference the same salon, customer and posted membership invoice line. `purchase_invoice_line_id` is unique when present, preventing duplicate subscription creation during retries.

### 7.3 Loyalty transactions

Retain existing generic references and add nullable typed references:

- `invoice_id`;
- `invoice_line_id`;
- `sales_return_id`.

Every POS-generated loyalty row has an idempotency key, request hash and typed invoice or return reference.

## 8. Composite-key isolation rule

Every new transactional relationship uses a same-salon composite FK. Branch-owned relationships also use the same branch.

Examples:

```text
invoice -> branch: (branch_id, salon_id)
payment -> invoice: (invoice_id, salon_id, branch_id)
refund -> parent payment: (parent_payment_id, salon_id, branch_id, invoice_id)
return -> invoice: (invoice_id, salon_id, branch_id)
line -> invoice: (invoice_id, salon_id)
adjustment allocation -> adjustment and line of the same invoice
package usage -> package, balance, customer, branch and invoice in the same salon
```

All transactional deletes use `DeleteBehavior.Restrict`.

## 9. `salon_invoices`

### 9.1 Core columns

- `id uniqueidentifier PK`;
- `salon_id`, `branch_id`;
- nullable `appointment_id`, `customer_id`;
- nullable `invoice_number` until posting;
- `source`: `POS`, `APPOINTMENT`;
- nullable `completion_idempotency_key` and `completion_request_hash`;
- country, currency, currency-digit and timezone snapshots;
- customer code/name/mobile snapshots;
- guest name/mobile;
- local business date;
- commercial and settlement statuses;
- totals, notes and lifecycle timestamps;
- standard audit and `version_number` fields.

### 9.2 Identity rules

A draft may be incomplete. Posting requires either:

- a valid saved customer with required customer snapshots; or
- a non-empty guest name, including the approved generic walk-in identity.

Membership purchase, package purchase, membership discount, loyalty earn/redemption and package usage require a saved customer. They are never allowed on a guest invoice.

### 9.3 Statuses

Commercial status:

- `DRAFT`;
- `POSTED`;
- `VOIDED`.

Settlement status:

- `UNPAID`;
- `PAID`;
- `PARTIALLY_REFUNDED`;
- `REFUNDED`.

Rules:

- `DRAFT` is `UNPAID` and has no successful payment/refund rows;
- a completed posted invoice is fully settled, including a valid zero-total invoice;
- refunds do not reopen customer debt;
- `paid_amount` remains the original successful payment value;
- `refunded_amount` is tracked separately;
- `balance_due_amount = grand_total_amount - paid_amount`;
- posted/voided invoices therefore have zero balance due.

### 9.4 Totals

All monetary columns use `decimal(19,4)`:

- `gross_amount`;
- `line_adjustment_amount`;
- `invoice_adjustment_amount`;
- `taxable_amount`;
- `tax_amount`;
- `rounding_amount`;
- `grand_total_amount`;
- `paid_amount`;
- `refunded_amount`;
- `balance_due_amount`.

Values are stored rounded to the effective currency digits even though SQL precision retains four decimal places.

### 9.5 Indexes

- filtered unique `(salon_id, invoice_number)` when non-null;
- filtered unique `(salon_id, appointment_id)` when non-null and commercial status is not `VOIDED`;
- filtered unique `(salon_id, completion_idempotency_key)` when non-null;
- `(salon_id, branch_id, local_business_date, status)`;
- `(salon_id, customer_id, local_business_date)`;
- `(salon_id, branch_id, settlement_status, local_business_date)`.

## 10. `invoice_lines`

Supported types:

- `SERVICE`;
- `PRODUCT`;
- `MEMBERSHIP`;
- `PACKAGE`.

Exactly one matching catalog reference is present:

- service line -> `service_id`;
- product line -> `product_id`;
- membership line -> `membership_plan_id`;
- package line -> `service_package_id`.

Rules:

- quantity is positive;
- membership and package purchase quantity equals exactly `1`;
- `appointment_service_id` is allowed only for a service belonging to the invoice appointment;
- product cost snapshots are required only for product lines and are null for other line types;
- membership/package lines require invoice customer ID;
- item code, bilingual names and unit snapshots are immutable after posting.

Monetary columns:

- catalog and charged unit price snapshots;
- optional price-override reason;
- product unit-cost and total-cost snapshots;
- gross amount;
- line-adjustment amount;
- allocated invoice-adjustment amount;
- discounted amount;
- taxable-base amount;
- tax amount;
- line-total amount;
- inclusive-tax snapshot.

Formulas:

```text
gross = quantity × charged unit price
discounted = gross - line adjustments - allocated invoice adjustments
```

Tax-exclusive:

```text
taxable base = discounted
line total = discounted + tax
```

Tax-inclusive:

```text
line total = discounted
taxable base = discounted - tax
```

The server calculates all amounts. Discounts cannot exceed their eligible base and line totals cannot become negative.

Product cost uses the trusted branch average cost immediately before the `POS_SALE` movement. For non-stock-tracked products, the controlled fallback is the product cost master snapshot.

## 11. `invoice_adjustments`

Each row records one approved value reduction.

Supported types in Phase 5:

- `MANUAL_DISCOUNT`;
- `MEMBERSHIP_DISCOUNT`;
- `LOYALTY_REDEMPTION`;
- `PACKAGE_CREDIT`.

Fields include:

- salon, invoice and optional line;
- scope: `INVOICE`, `LINE`;
- type and calculation method: `AMOUNT`, `PERCENTAGE`;
- requested and calculated amounts;
- reason;
- typed membership, loyalty or customer-package source;
- optional loyalty-points snapshot and conversion-rate snapshot;
- optional package-covered quantity snapshot;
- display order.

Scope consistency:

```text
LINE scope -> invoice_line_id required
INVOICE scope -> invoice_line_id null
```

Manual discount and price override require `pos.apply_discount` and the configured reason policy.

Phase 9 promotions are not enabled by Phase 5. A later approved migration may add a promotion adjustment type.

## 12. `invoice_adjustment_allocations`

Invoice-level adjustments require normalized per-line allocation. A single amount on the parent adjustment is not sufficient for partial returns, tax reconstruction or benefit reversal.

Fields:

- `salon_id`, `invoice_id`;
- `invoice_adjustment_id`;
- `invoice_line_id`;
- `allocated_amount decimal(19,4)`;
- display order.

Rules:

- adjustment and line must belong to the same invoice and salon;
- only invoice-scope adjustments accept allocation rows;
- one allocation per adjustment/line;
- allocated amounts are non-negative;
- allocations for one adjustment sum exactly to its calculated amount;
- each line's `allocated_invoice_adjustment_amount` equals the sum of its allocation rows;
- deterministic rounding residual is assigned to the final eligible line by stable display order.

## 13. `invoice_line_employees`

Stores service-delivery attribution only:

- invoice line and employee;
- employee code/name snapshots;
- primary flag;
- contribution method/value snapshots.

Rules:

- only service lines accept employees;
- duplicate employee per line is blocked;
- at most one primary employee per line;
- percentage contributions total exactly 100 when percentage mode is used;
- appointment assignments are copied and revalidated at posting.

Phase 5 does not calculate commission or store a premature commission-eligible amount. Phase 6 uses immutable invoice-line gross, adjustment, taxable-base and tax snapshots plus employee contribution snapshots, so commission policy can choose the approved pre/post-discount basis without changing Phase 5 history.

## 14. `invoice_line_tax_components`

Stores historical component-level tax:

- salon and invoice line;
- optional source scheme/component IDs;
- code and bilingual-name snapshots;
- inclusive-tax snapshot;
- rate, taxable amount and tax amount;
- calculation/display order.

The resolver selects an active branch rate for the business date, then salon fallback. Source IDs are validated through their scheme so a tax component from another salon cannot be attached.

Line/component rounding follows effective currency and rounding settings. Component totals must reconcile exactly to the line tax amount, and line totals must reconcile to invoice tax amount.

## 15. `invoice_payments`

Append-oriented payment/refund rows include:

- salon, branch and invoice;
- optional sales-return ID;
- optional parent-payment ID;
- payment number;
- `salon_payment_method_id` and catalog ID;
- method code/name/provider snapshots;
- direction: `PAYMENT`, `REFUND`;
- status: `PENDING`, `SUCCEEDED`, `FAILED`, `CANCELLED`;
- positive amount;
- optional cash tender/change;
- currency snapshot;
- external/provider references and safe masked display data;
- idempotency key and request hash;
- lifecycle times, reason, failure reason and sanitized metadata.

No PAN, CVV, UPI PIN, WAMD credentials, banking credentials or secrets are stored. Metadata is created from a server-side whitelist.

Relationship rules:

```text
PAYMENT -> parent_payment_id null, sales_return_id null
REFUND  -> successful parent payment required from same salon/branch/invoice
```

Every refund has a commercial source:

- a posted `sales_return`; or
- a controlled full `INVOICE_VOID` operation.

Cumulative successful refunds cannot exceed the parent payment amount. Successful payments cannot exceed the invoice grand total. Payment number is salon-unique. Idempotency and provider references have filtered unique indexes appropriate to their operation scope.

Pending payment attempts are allowed only for non-cash provider methods. Terminal identity, amount, method and ownership fields are immutable.

## 16. Status history

### `invoice_payment_status_history`

Append-only `null/PENDING -> SUCCEEDED/FAILED/CANCELLED` provider/manual lifecycle events.

### `invoice_status_history`

Tracks both invoice dimensions using `event_type`:

- `COMMERCIAL` with previous/new commercial status;
- `SETTLEMENT` with previous/new settlement status.

This ensures refund transitions such as `PAID -> PARTIALLY_REFUNDED -> REFUNDED` are audited even though the commercial invoice remains `POSTED`.

History rows cannot be modified or deleted.

## 17. Sales returns

A return identifies reversed commercial value. A refund identifies money returned.

### 17.1 `sales_returns`

Fields include:

- salon, branch and original invoice;
- return number;
- local business date and country/currency/timezone snapshots;
- status: `DRAFT`, `POSTED`, `VOIDED`;
- gross, adjustment, tax and return-total amounts;
- reason, idempotency key and request hash;
- posted/voided timestamps and standard audit/version fields.

Customer is derived from the original invoice; no duplicate mutable return customer ID is stored.

Lifecycle:

```text
DRAFT -> POSTED
DRAFT -> VOIDED
POSTED -> terminal
```

A posted return is never edited or voided because its refund, stock and benefit ledgers are already committed. Correction requires a separately approved compensating process; Phase 5 does not silently reverse posted return history.

### 17.2 `sales_return_lines`

Fields include:

- return and original invoice line;
- returned quantity;
- proportional gross, adjustment-allocation, tax and final return amounts;
- restock quantity;
- disposition: `RESTOCK`, `DAMAGED`, `NO_STOCK_EFFECT`;
- reason.

Rules:

- cumulative posted returned quantity cannot exceed original quantity;
- return values cannot exceed remaining refundable line value;
- restock quantity is between zero and returned quantity;
- only product lines may have stock effect;
- service, membership and package lines use `NO_STOCK_EFFECT`;
- membership/package purchase returns are full-line only because purchase quantity is one;
- return calculations reuse original immutable allocations and tax snapshots with deterministic rounding.

### 17.3 Posting a return

A posted return atomically:

1. validates remaining returnable quantity/value;
2. validates exact successful refund value;
3. appends refund payment rows against original successful payments;
4. posts `CUSTOMER_RETURN` stock movement for approved restock quantity;
5. reverses loyalty/package effects;
6. updates invoice refunded amount and settlement status;
7. appends history, audit and outbox rows.

Because customer credit is not introduced, the successful refund sum for a posted return equals the return total.

A full invoice void is allowed only when there is no prior partial return. It requires full successful refund, `POS_VOID` stock reversal and benefit reversals before commercial status changes to `VOIDED`.

## 18. Customer packages

### 18.1 `customer_packages`

Stores salon/customer/package ownership, purchase branch and invoice line, package snapshots, purchase/start/expiry dates, lifecycle status and cancellation data.

Statuses:

- `ACTIVE`;
- `CONSUMED`;
- `EXPIRED`;
- `CANCELLED`.

Purchase invoice line is unique, making retries idempotent.

### 18.2 `customer_package_balances`

One row per purchased package item:

- customer package, package item and service;
- allowed quantity snapshot;
- consumed quantity;
- expired quantity;
- cancelled quantity;
- remaining quantity;
- last transaction time and version.

Invariant:

```text
allowed = consumed + expired + cancelled + remaining
```

All values are non-negative.

### 18.3 `customer_package_usage_transactions`

Immutable ledger fields:

- salon, customer package and balance;
- branch, customer and service;
- invoice/invoice-line and optional sales-return reference;
- type: `OPENING`, `CONSUME`, `REVERSAL`, `EXPIRE`, `CANCEL`;
- signed quantity delta;
- balance before/after;
- optional reversed transaction ID;
- idempotency key/request hash;
- occurred time and reason.

Protections:

- unique idempotency key in package-usage scope;
- one reversal per original transaction;
- balance update and immutable ledger row commit together under serializable isolation;
- package cannot consume below zero;
- package status is synchronized from all balance rows.

Returning a package purchase is blocked while any consumption remains unreversed. Once all usage is reversed, the full package purchase return cancels remaining balances atomically.

## 19. Membership integration

A `MEMBERSHIP` invoice line creates or renews the existing subscription and links it to the purchase invoice line.

Membership discount:

- requires an active non-cancelled subscription valid on business date;
- requires the same customer and salon;
- is recorded as an adjustment with source subscription and applied-rule snapshot;
- is allocated per line when invoice scoped;
- is reversed through related returns where required.

Returning a membership purchase is full-line only and is blocked when:

- a later renewal depends on the subscription; or
- a posted, non-reversed membership discount has already used it.

This avoids refunding a benefit after it has been consumed without a defined compensating policy.

## 20. Loyalty integration

- loyalty requires a saved customer;
- redemption validates points and monetary conversion before completion;
- redemption adjustment stores points and conversion snapshots;
- earn/redeem rows use the existing immutable ledger;
- typed invoice/return references and idempotency are mandatory;
- returns append reversal rows rather than editing prior entries;
- balance cannot become negative.

## 21. Inventory integration

The existing Phase 4 stock ledger remains authoritative.

Posting stock-tracked product lines creates one `POS_SALE` transaction:

```text
source_reference_type = INVOICE
source_reference_id = invoice.id
source_reference_number = invoice.invoice_number
stock_movement.source_line_id = invoice_line.id
quantity_delta = -invoice_line.quantity
```

Insufficient or reserved stock rejects and rolls back the entire sale.

Returns/voids use existing types:

- `CUSTOMER_RETURN` for posted return restock quantity;
- `POS_VOID` for controlled full reversal.

Branch balances and posted stock rows are never edited directly.

## 22. Appointment and customer history

- invoice appointment and branch must match;
- appointment service must belong to the selected appointment;
- one appointment has at most one active non-voided invoice;
- service/employee data is copied from trusted appointment records;
- appointment completion and invoice posting commit together;
- cancelled/no-show appointments require an explicitly permitted correction path before billing.

No mutable `customer_history` table is created. History is queried from posted invoices/lines, payments, returns, appointments, loyalty, memberships and package usage.

`Customer.LastVisitAtUtc` remains a convenience value. It is updated for a completed saved-customer POS visit. If the latest sale is fully reversed, it is recalculated from the latest remaining non-fully-reversed posted customer invoice.

## 23. External provider boundary

No external card, UPI or WAMD network call runs inside a serializable database transaction.

Current Phase 5 may record approved manual successful references. A future gateway flow must:

1. create an idempotent pending attempt in a short transaction;
2. call the provider outside the database transaction;
3. finalize success/failure in a second short idempotent transaction;
4. complete/post the invoice only when required successful value is confirmed.

This prevents long locks, deadlocks and duplicate settlement during provider timeouts.

## 24. Atomic manual-sale completion

One serializable transaction:

1. loads and version-checks draft invoice;
2. resolves effective branch runtime;
3. validates salon/branch/customer/guest/appointment scope;
4. resolves trusted service/product/membership/package prices;
5. validates price override and discount permission;
6. calculates line adjustments;
7. allocates invoice adjustments per line;
8. resolves inclusive/exclusive tax and rounding;
9. validates product availability and cost snapshots;
10. validates country-specific payment methods;
11. validates split totals and cash tender/change;
12. allocates invoice/payment numbers;
13. freezes invoice, lines, adjustments, allocations, employees and tax snapshots;
14. appends successful payment rows when total is above zero;
15. posts `POS_SALE` stock transaction;
16. appends loyalty/package ledger rows;
17. creates/renews membership or purchased package;
18. completes appointment;
19. updates customer last visit;
20. appends status history, audit and outbox;
21. commits.

Any required failure rolls back every step.

## 25. Immutability, concurrency and idempotency

- drafts use `version_number` concurrency;
- posted invoice/return commercial fields are immutable;
- posted lines, adjustments, allocations, employee and tax snapshots are immutable;
- payment/refund rows cannot be deleted;
- terminal payment identity/amount/method cannot be edited;
- status history, stock, loyalty and package usage are append-only;
- DbContext guards reject prohibited changes even if service code is wrong;
- stale versions return `409 Conflict`;
- equivalent idempotent retry returns original result;
- reused key with different request hash returns `409 Conflict`;
- document sequences are reused for invoice, payment and return numbers.

## 26. Mandatory verification before API/UI work

1. Backend Release build passes.
2. EF model has no relationship ambiguity or cascade cycle.
3. Migration SQL is manually reviewed.
4. All columns, precision, indexes, filtered indexes, FKs and delete behaviors are reviewed.
5. Migration applies to a clean database.
6. Migration applies to the current Phase 4 database without data loss.
7. Pending-model-change check is clean.
8. India accepts Cash/Card/UPI and rejects WAMD for new payments.
9. Kuwait accepts Cash/Card/WAMD and rejects UPI for new payments.
10. Historical refunds still work after a method is disabled or branch country changes.
11. Cash tender/change constraints pass.
12. Split-payment exact-total and zero-total tests pass.
13. Inclusive/exclusive tax and INR/KWD rounding tests pass.
14. Adjustment allocations reconcile by adjustment, line and invoice.
15. Duplicate appointment invoice is blocked.
16. Cross-salon and cross-branch FK tests fail safely.
17. Insufficient/reserved-stock failure rolls back the sale.
18. Partial-return quantity/value limits pass under concurrent requests.
19. Posted return cannot be modified or voided.
20. Refund totals reconcile to returns/void and parent payments.
21. Package consume/reversal/expire/cancel balance invariants pass.
22. Used membership/package purchase return is blocked until dependent usage is reversed.
23. Loyalty earn/redemption/reversal reconciles.
24. Posted financial/history/ledger mutations are rejected.
25. Sales, payment, tax, cost, stock and return report queries reconcile.

## 27. Implementation order

1. Add domain entities and constants.
2. Add EF configurations, alternate keys and DbContext guards.
3. Build Release without migration.
4. Review EF model relationships and generated schema diff.
5. Generate one Phase 5 migration.
6. Review migration SQL and data seed changes.
7. Apply to clean and current Phase 4 databases.
8. Run the mandatory database test matrix.
9. Start application services and APIs only after database verification passes.
