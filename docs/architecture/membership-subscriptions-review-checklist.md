# Membership Subscription Review Checklist

## Architecture

- [x] Existing Customer, Membership Plan, permissions and branch access reused
- [x] No duplicate membership permission namespace added
- [x] Subscription is transactional and auditable, not a soft-deletable master
- [x] Purchase snapshots are immutable
- [x] Status is derived from dates and cancellation state
- [x] Renewal creates a new linked record

## Database

- [x] Same-salon Customer foreign key
- [x] Same-salon Membership Plan foreign key
- [x] Same-salon purchase Branch foreign key
- [x] Same-salon renewal self-reference
- [x] One direct renewal per source subscription
- [x] Customer period indexes
- [x] Price and paid amount constraints
- [x] Purchase/start/expiry chronology constraints
- [x] Cancellation consistency constraint
- [x] Version-number concurrency token
- [ ] Restore and inspect the Membership Plan migration baseline
- [ ] Generate and inspect the Membership Subscription migration
- [ ] Apply migrations to SQL Server

## Business rules

- [x] Active customer required
- [x] Active plan and branch availability required
- [x] Server calculates effective purchase price
- [x] Server calculates expiry date
- [x] Paid amount must equal purchased price before POS integration
- [x] Overlapping non-cancelled subscriptions rejected
- [x] Create and renew run in serializable transactions
- [x] Renewal stays on the source Membership Plan
- [x] Renewal starts after source expiry
- [x] Cancelled and scheduled subscriptions cannot be renewed
- [x] Expired subscriptions cannot be cancelled
- [x] Cancellation reason required

## Security

- [x] `membership.view` required for reads
- [x] `membership.manage` required for writes
- [x] Read results restricted to readable purchase branches
- [x] Create and renew require selected-branch manage access
- [x] Cancel requires original purchase-branch manage access
- [x] Cross-salon ids rejected by service and database constraints
- [ ] Test salon-scoped owner
- [ ] Test branch-scoped manager
- [ ] Test read-only membership role

## Admin UI

- [x] Customer lookup
- [x] Branch-aware plan list
- [x] Fixed price and expiry preview
- [x] Create subscription
- [x] Renew subscription
- [x] Cancel with reason
- [x] Search, plan, branch and status filters
- [x] Pagination
- [x] Stale detail reload before actions
- [x] Renewal UI locked to original plan
- [x] Responsive styles
- [ ] Run ESLint
- [ ] Run production build
- [ ] Browser-test desktop and mobile widths

## Release gates

- [ ] Backend Release build
- [ ] Admin lint
- [ ] Admin production build
- [ ] Commit Membership Plan migration and model snapshot from a baseline-only branch
- [ ] Merge the baseline fix into `development` and update this feature branch
- [ ] Generate only the `MembershipSubscriptions` migration
- [ ] Foundation seed and owner permission sync
- [ ] Create scheduled and active subscription tests
- [ ] Incorrect price and precision tests
- [ ] Overlap and concurrent create tests
- [ ] Renewal and duplicate renewal tests
- [ ] Cancellation and stale-version tests
- [ ] Customers and Membership Plans regression
