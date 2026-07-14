# Customer Benefits Review Checklist

## Scope

- [x] Existing Customer, Service Package, branch access, audit and permission foundations audited
- [x] No duplicate Membership Plan implementation found
- [x] Membership Plan Master implemented
- [ ] Membership Subscriptions intentionally deferred
- [ ] Loyalty ledger intentionally deferred
- [ ] Customer Package purchase and usage intentionally deferred

## Database

- [x] Salon-scoped Membership Plan master
- [x] Same-salon branch relationship enforced with composite foreign keys
- [x] Filtered unique plan code index
- [x] Filtered unique plan/branch index
- [x] Price, validity, discount and display-order constraints
- [x] Active/inactive and soft-delete lifecycle
- [x] Optimistic concurrency tokens
- [ ] Generate and inspect `MembershipPlans` migration
- [ ] Apply migration to SQL Server

## Security

- [x] `membership.view` required for reads
- [x] `membership.manage` required for writes
- [x] Active UserBranchAccess required
- [x] Salon and branch role scopes resolved server-side
- [x] Salon-level plan writes require access to every salon branch
- [x] Default JWT branch does not incorrectly reduce salon-level role scope
- [x] Cross-salon branch ids rejected
- [ ] Test owner salon scope
- [ ] Test branch-only view scope
- [ ] Test branch-only manage scope cannot change plan master
- [ ] Test user without membership permission

## Validation and consistency

- [x] Bilingual names required
- [x] Plan code normalized and validated
- [x] Salon currency precision enforced
- [x] Discount precision limited to four decimal places
- [x] At least one active branch required
- [x] Inactive branch cannot have active availability
- [x] Duplicate branches rejected
- [x] Client sends only selected or persisted branch rules
- [x] Stale version returns conflict
- [x] Audit events exclude sensitive customer data

## Admin UI

- [x] Permission-aware navigation
- [x] Search, branch and inactive filters
- [x] Create and edit form
- [x] English and Arabic fields
- [x] Branch availability and override price
- [x] Status actions
- [x] Stale request protection
- [x] Responsive layout
- [ ] Run ESLint
- [ ] Run production build
- [ ] Browser test desktop and mobile widths

## Regression and release gates

- [ ] Backend Release build
- [ ] Admin lint
- [ ] Admin production build
- [ ] Foundation seed and owner permission synchronization
- [ ] Create, read, update and status smoke tests
- [ ] Duplicate code test
- [ ] Currency precision test for INR and KWD
- [ ] Stale concurrency test
- [ ] Customers regression
- [ ] Services regression
- [ ] Service Packages regression
