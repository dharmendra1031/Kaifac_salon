# Membership Subscription Architecture

## Scope

This milestone implements customer membership purchases, renewal history and cancellation. It builds on the existing Customer and Membership Plan foundations and does not create a second permission or branch-access model.

Implemented:

- customer membership purchase
- immutable purchase-time plan snapshot
- branch-specific effective purchase price
- scheduled, active, expired and cancelled lifecycle
- date-derived status
- non-overlapping customer membership periods
- renewal as a new linked subscription
- cancellation reason and audit history
- optimistic concurrency
- branch-aware permissions
- Admin search, filters, purchase, renewal and cancellation flows

Deferred:

- partial payments, outstanding balances and refunds
- invoice and payment records
- POS integration
- membership usage entitlements beyond the stored discount snapshot
- loyalty and customer package integration

## Aggregate and snapshot design

`MembershipSubscription` is a transactional auditable entity, not a soft-deletable master. Historical purchases must remain available for reconciliation.

Stored references:

- salon
- customer
- membership plan
- purchase branch
- optional renewed-from subscription

Purchase-time snapshots:

- plan code
- English plan name
- Arabic plan name
- default plan price
- purchased branch price
- paid amount
- validity days
- discount percentage

Editing or deactivating the Membership Plan after purchase does not change an existing subscription.

## Lifecycle

Status is not stored as a mutable string. It is derived from salon-local dates and cancellation state:

- `SCHEDULED`: start date is after today
- `ACTIVE`: today is between start and expiry, inclusive
- `EXPIRED`: expiry date is before today
- `CANCELLED`: cancellation timestamp and reason exist

The expiry date is calculated server-side as:

`start date + validity days - 1`

The database verifies that purchase date is not after the start date and that the stored expiry matches the validity snapshot.

## Purchase rules

A purchase requires:

- an active customer in the authenticated salon
- an active Membership Plan
- active plan availability in the selected active branch
- branch manage access
- a start date on or after the salon-local current date
- paid amount equal to the current effective branch plan price
- no overlapping non-cancelled subscription for the customer

Paid amount is deliberately required to equal purchased price until POS and payment allocation exist. The module must not create fake payment records or unsupported customer balances.

## Renewal rules

Renewal never overwrites the source subscription.

A renewal:

- is allowed only from an active or expired subscription
- uses the same Membership Plan identity as the source
- requires that plan to remain active and available in the selected manageable branch
- starts after the source expiry date
- creates a new purchase snapshot using current plan data and branch price
- links the new row through `RenewedFromSubscriptionId`
- permits only one direct renewal from each source record

Create and renew operations run in serializable transactions. This protects overlap checks and duplicate renewal checks from concurrent requests.

## Cancellation rules

Only scheduled or active subscriptions can be cancelled. Cancellation requires:

- manage permission for the purchase branch
- the current version number
- a reason from 3 to 500 characters

Cancellation sets the timestamp and reason. It does not delete or rewrite the purchase snapshot.

## Authorization

The module reuses:

- `membership.view`
- `membership.manage`
- `UserBranchAccess`
- salon and branch role assignments
- `MembershipPlanAccessService`

Read results are restricted to readable purchase branches. Purchases and renewals require manage access to the selected branch. Cancellation requires manage access to the original purchase branch.

## Database protections

- same-salon composite foreign keys for Customer, Membership Plan and Branch
- same-salon self-reference for renewal chains
- unique non-null renewed-from reference
- indexes for customer periods, branch purchase dates and plan purchase dates
- nonnegative price checks
- paid amount equals purchased price
- validity and discount range checks
- purchase/start/expiry chronology check
- cancellation timestamp/reason consistency
- version-number concurrency token

## Migration baseline

The committed EF model snapshot must contain both `MembershipPlan` and `BranchMembershipPlan` before the subscription migration is generated. The helper intentionally refuses to create a combined migration because the target database may already contain the Membership Plan tables even when their migration files were not committed.

Required order:

1. create `fix/membership-plan-migration-baseline` from `development`
2. run `scripts/create-customer-benefits-migration.ps1` on that branch before subscription code is present
3. inspect and commit the generated Membership Plan migration and model snapshot
4. merge the baseline fix into `development`
5. merge or rebase the updated `development` into `feature/membership-subscriptions`
6. run the subscription migration helper

```powershell
.\scripts\create-membership-subscriptions-migration.ps1
```

The helper must generate only `MembershipSubscriptions`. Never bypass its baseline check or hand-create a combined migration against an unknown database state.

## Verification requirements

1. backend Release build
2. Admin lint and production build
3. restore and commit the Membership Plan migration baseline
4. generate and inspect the Membership Subscription migration
5. apply migrations to SQL Server
6. create scheduled and active subscriptions
7. reject inactive customer, plan or branch
8. reject incorrect price and currency precision
9. reject overlapping customer dates
10. renew an active and an expired subscription
11. reject duplicate and overlapping renewal requests
12. cancel scheduled and active subscriptions
13. reject expired cancellation and stale versions
14. verify salon and branch permission scopes
15. regression-test Customers and Membership Plans
