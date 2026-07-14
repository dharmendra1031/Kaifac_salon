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

The merged Membership Plan feature currently has application and persistence configuration code, but its migration may not be present in the committed model snapshot. The helper detects this automatically:

- snapshot contains Membership Plan: create `MembershipSubscriptions`
- snapshot does not contain Membership Plan: create `MembershipPlansAndSubscriptions`

Run:

```powershell
.\scripts\create-membership-subscriptions-migration.ps1
```

Inspect the generated migration and model snapshot before applying it.

## Verification requirements

1. backend Release build
2. Admin lint and production build
3. migration generation and inspection
4. SQL Server migration apply
5. create scheduled and active subscriptions
6. reject inactive customer, plan or branch
7. reject incorrect price and currency precision
8. reject overlapping customer dates
9. renew an active and an expired subscription
10. reject duplicate and overlapping renewal requests
11. cancel scheduled and active subscriptions
12. reject expired cancellation and stale versions
13. verify salon and branch permission scopes
14. regression-test Customers and Membership Plans
