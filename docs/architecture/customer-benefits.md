# Customer Benefits Architecture

## Scope of this milestone

This milestone implements the Membership Plan Master only. It deliberately does not create placeholder runtime entities for subscriptions, loyalty, customer package purchases or usage. Those aggregates depend on the stable plan master and will be implemented in later milestones with their own migrations, APIs and verification.

Implemented now:

- bilingual membership plan master
- price, validity and service discount percentage
- branch availability with optional branch price override
- active/inactive lifecycle
- salon and branch authorization
- optimistic concurrency
- audit events
- Admin UI and API smoke requests

Deferred:

- customer membership subscriptions and renewals
- loyalty account and immutable transaction ledger
- customer package purchase snapshots
- package balance and usage ledger
- POS and appointment integration

## Existing database and permission audit

The repository already contains the required foundations:

- `Customer` is a salon-scoped master and is the future subscription/account owner.
- `ServicePackage`, `ServicePackageItem` and `BranchServicePackage` provide the package catalog required by future customer package purchases.
- `Branch`, `UserBranchAccess`, role assignments and scoped permissions provide branch authorization.
- `AuditLog` provides append-only operational audit events.
- every `Entity` has a `VersionNumber` concurrency token.
- `MEMBERSHIP`, `LOYALTY` and `PACKAGES` module catalog entries already exist.
- `membership.view` and `membership.manage` permissions already exist and are synchronized to owner roles by the existing foundation seed workflow.

No existing Membership Plan entity, API or Admin screen was found, so this implementation does not duplicate an existing module.

## Membership Plan database design

### `membership_plans`

Salon-level master record.

Key fields:

- `id`
- `salon_id`
- `code`
- `name_english`
- `name_arabic`
- `description_english`
- `description_arabic`
- `price`
- `validity_days`
- `discount_percentage`
- `display_order`
- standard active, soft-delete, audit and version fields

Rules:

- code is unique per salon while the record is not deleted
- price cannot be negative
- validity is 1 to 3650 days
- discount is 0 to 100 percent with at most four decimal places
- display order is 0 to 9999
- currency precision follows salon settings

### `branch_membership_plans`

Branch availability and optional price override.

Key fields:

- `id`
- `salon_id`
- `branch_id`
- `membership_plan_id`
- `override_price`
- standard active, soft-delete, audit and version fields

Rules:

- one non-deleted row per salon, branch and plan
- composite foreign keys prevent cross-salon relationships
- an inactive branch cannot receive active membership availability
- override price cannot be negative and follows salon currency precision

## Authorization model

Read access requires `membership.view`, active user branch access and a compatible salon/branch role scope.

Membership Plan Master writes require:

- `membership.view`
- `membership.manage`
- salon-scoped view and manage assignments
- readable access to every non-deleted salon branch

The JWT default branch identifies the current login context but does not reduce a valid salon-scoped membership role to one branch. This prevents a branch-scoped role from changing a salon-wide plan while allowing an authorized salon owner to manage the master and branch-scoped users to review plans visible to their branches.

## API surface

- `GET /api/membership-plans/options`
- `GET /api/membership-plans`
- `GET /api/membership-plans/{id}`
- `POST /api/membership-plans`
- `PUT /api/membership-plans/{id}`
- `PATCH /api/membership-plans/{id}/status`

## Future Customer Benefits design

### Customer membership subscriptions

Planned aggregate:

- customer and membership plan references using same-salon composite foreign keys
- purchase branch
- plan name, price, validity and discount snapshots
- purchased, start and expiry dates
- paid amount
- active, expired, cancelled and renewed lifecycle
- original subscription reference for renewal chains
- optimistic concurrency and audit events

Snapshots are required so editing a plan does not change historical customer purchases.

### Loyalty account and ledger

Planned aggregate:

- one loyalty account per salon/customer
- immutable loyalty transaction ledger
- earn, redeem, expire, reverse and manual adjustment transaction types
- source type and source id for idempotent POS integration
- balance updated only within the same transaction as ledger insertion
- no direct balance overwrite API

### Customer packages and usage

Planned aggregate:

- customer package purchase with package header snapshot
- customer package item balances with service and quantity snapshots
- immutable usage and reversal ledger
- branch, employee, appointment and invoice references when those modules exist
- expiry and consumed states
- duplicate consumption protection through source identifiers and transactions

## Migration and verification

Generate the migration only after pulling the latest `development` baseline:

```powershell
.\scripts\create-customer-benefits-migration.ps1
```

Generate and apply locally:

```powershell
.\scripts\create-customer-benefits-migration.ps1 -ApplyDatabase
```

Required verification:

1. inspect the generated migration and model snapshot
2. apply it to SQL Server
3. run backend Release build
4. run Admin lint and production build
5. seed foundation data so owner permission assignments are synchronized
6. test create, edit, status, duplicate code, currency precision and stale version conflicts
7. test salon-scoped versus branch-scoped role access
8. regression-test Customers, Services and Service Packages
