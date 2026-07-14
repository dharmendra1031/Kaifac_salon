# Loyalty Account and Immutable Points Ledger

## Scope

This module introduces one salon-scoped loyalty account per customer and an immutable transaction ledger for every points movement.

The first milestone supports:

- account summary and current points balance
- customer search with current balance
- paginated branch-authorized ledger views
- manual earn, redeem, expire and signed adjustment entries
- reversal by creating an opposite transaction
- request idempotency
- optimistic concurrency and serializable write transactions
- same-salon customer, branch, account and reversal relationships
- privacy-conscious audit records

Automatic POS earning, invoice redemption allocation, scheduled expiry jobs and loyalty-rule configuration are intentionally deferred until the POS and background-processing boundaries exist.

## Aggregate model

### `LoyaltyAccount`

`LoyaltyAccount` is the mutable balance projection. It contains the customer identity, current points, last transaction time and concurrency version. There is exactly one account per `(salon_id, customer_id)`.

The account balance is never edited through a generic update endpoint. It can change only while an immutable ledger transaction is inserted in the same serializable database transaction.

### `LoyaltyTransaction`

Every points movement creates a new row. Existing rows are never edited or deleted through the application.

Supported transaction types:

- `EARN`: positive points
- `REDEEM`: negative points
- `EXPIRE`: negative points
- `ADJUSTMENT`: approved positive or negative manual correction
- `REVERSAL`: exact opposite of one eligible original transaction

Each row stores:

- points delta
- balance before and after
- branch and customer snapshots through relationships
- source and optional external reference
- business reason
- idempotency key and request hash
- optional original transaction being reversed
- occurrence time and audit user

## Integrity rules

SQL constraints enforce:

- account balance cannot be negative
- transaction delta cannot be zero or exceed the supported per-entry range
- balance after must equal balance before plus delta
- earn must be positive
- redeem and expire must be negative
- only reversal rows may reference an original transaction
- one idempotency key per salon
- one reversal per original transaction
- all customer, account, branch and reversal relationships remain inside the same salon

Application rules additionally enforce:

- active customer and active branch for new writes
- readable and adjustable branch scopes
- `loyalty.view` for reads
- both `loyalty.view` and `loyalty.adjust` for manual writes
- negative balance prevention
- stale account concurrency rejection
- exact idempotent retries return the recorded result
- reused idempotency keys with a different payload are rejected
- reversal of a reversal is rejected

## Visibility model

The loyalty balance is salon-wide for the customer. A branch-scoped user with loyalty view access can see the current salon balance, while ledger rows are limited to branches that user can read. Manual writes must target a branch in the user’s adjustable branch set.

## Deferred POS boundary

The current endpoints create `MANUAL` source transactions only. POS integration will later create `POS` source rows using invoice/payment identifiers as idempotent references. The loyalty module does not create fake invoices, payments, redemption allocations or automatic expiry records.

## Migration rule

Generate the EF migration only after the backend compiles and the model snapshot includes the merged Membership Subscription and Security Integrity migrations. The loyalty migration must create only loyalty account and transaction schema changes; it must not recreate existing customer, membership, branch or security tables.
