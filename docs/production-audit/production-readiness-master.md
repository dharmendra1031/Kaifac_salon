# Keifac Salon Production Readiness Master

> Scope: Admin Panel + POS only. Work branch: `development` only. This is the live audit tracker. Detailed older evidence remains in `docs/production-audit/admin-pos-hourly-audit.md`.

## Done rule

A feature is `VERIFIED` only after these layers are checked together:

1. Screen/layout/responsive/RTL/empty/loading/error states
2. Buttons/forms/modals/keyboard/focus/destructive-action UX
3. Frontend state, validation, stale-response and async-race handling
4. Exact API request/response contract
5. Backend authorization, business rules, transactions and concurrency
6. Database model, constraints, persistence and branch/salon isolation
7. Refresh, logout, session expiry, branch switch, retry and duplicate-submit behavior
8. Cross-feature flow and regression impact

Static source proof is not runtime proof. Anything requiring a running browser/API/DB remains `RUNTIME VERIFY` until that evidence exists.

## Severity

- `P0`: security, money corruption, tenant leak, irreversible data loss
- `P1`: major business-flow failure or realistic duplicate/lost operation
- `P2`: functional/UX problem with workaround
- `P3`: polish, consistency, cleanup

## Batch 01 — Foundation and POS entry flow

| # | Feature | Source status |
|---|---|---|
| 1 | First-time setup gate | SOURCE VERIFIED · RUNTIME VERIFY |
| 2 | Setup wizard/initialize | SOURCE VERIFIED · RUNTIME VERIFY |
| 3 | Admin login | SOURCE VERIFIED · RUNTIME VERIFY |
| 4 | Admin session restore/expiry | SOURCE VERIFIED · RUNTIME VERIFY |
| 5 | Admin branch switch | SOURCE VERIFIED · RUNTIME VERIFY |
| 6 | Role/permission routing | SOURCE VERIFIED · RUNTIME VERIFY |
| 7 | Employee creation + branch assignment | SOURCE VERIFIED · RUNTIME VERIFY |
| 8 | Administration user + employee link | SOURCE VERIFIED · RUNTIME VERIFY |
| 9 | POS login + branch access | SOURCE VERIFIED · RUNTIME VERIFY |
| 10 | Customer/appointment/Hold entry chain | SOURCE VERIFIED · RUNTIME VERIFY |

**Batch 01 source audit: COMPLETE.** No known P0/P1 remains in this audited source path. Runtime scenarios remain queued.

## Batch 02 — Core salon operations

| # | Feature | UI/frontend | Backend/DB | Status |
|---|---|---|---|---|
| 11 | Services + categories | Checked + catalog UX fixed | Scope/concurrency checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 12 | Customers + profile lifecycle | Checked | Scope/concurrency/deactivation checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 13 | Employee availability + shifts | Future-shift visibility P2 open | Branch/overlap/concurrency checked | P2 OPEN · RUNTIME VERIFY |
| 14 | Attendance + time off | Checked | DB race + appointment conflict fixed | SOURCE VERIFIED · RUNTIME VERIFY |
| 15 | Appointment create/edit/status | Functional source edit fixed; modal UX follow-up open | Scheduling/lifecycle/time-off checked | SOURCE PASS WITH P2 UI FOLLOW-UP · RUNTIME VERIFY |
| 16 | Products | Main workspace checked; in-flight UI lock follow-up | Scope/concurrency/barcode/branch setting checked | SOURCE PASS WITH P2 UI FOLLOW-UP · RUNTIME VERIFY |
| 17 | Inventory + purchase flow | Admin API/workspaces in progress | Posting/void/transfer/adjustment core checked | IN PROGRESS · RUNTIME VERIFY |
| 18 | Membership plans/subscriptions | Pending | Pending | NOT CHECKED |
| 19 | Loyalty | Pending | Pending | NOT CHECKED |
| 20 | POS register open/close/variance | Pending | Pending | NOT CHECKED |

## Confirmed findings

### PR-001 — Admin branch switch could silently discard unsaved edits
- Severity: `P1 UX/data-entry`
- Fix: central warning before branch switch; cancelling preserves current branch and draft.
- Fixed in: `f07e8d081c8f41367d5af019a0dac3d50dc85190`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-002 — Admin claimed “All systems normal” without a health signal
- Severity: `P2 UX/trust`
- Fix: replaced fake health claim with actual signed branch context.
- Fixed in: `30c447a3fc1b76d33ef7c619369d7fae1f4e771f`
- Status: `FIXED · SOURCE VERIFIED`

### PR-003 — Admin login trusted malformed setup-status payloads
- Severity: `P2 robustness`
- Fix: setup-status payload is validated before routing/sign-in decisions.
- Fixed in: `38d0c7f5aa077c8b3f5abfb0fc125047e778087a`
- Status: `FIXED · SOURCE VERIFIED`

### PR-004 — POS login failed when POS permission existed only on a non-default assigned branch
- Severity: `P1 multi-branch flow`
- Fix: authenticate once, then use server-authoritative branch switching to resolve a legitimate `pos.view` branch.
- Fixed in: `835ed9c2562f46593ee0a4318d2a982e46feb71d`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-005 — POS reads depended on hidden Admin-URL rewrites
- Severity: `P2 architecture/runtime fragility`
- Fixes: direct feature-owned POS customer/employee/appointment contracts and explicit customer response adapter.
- Fixed in: `f5ec7c571a037612726d9b9c6b1cce3c055ce28a`, `d06cbe08c4310ccdffe86a55a6a6083f49f7d37e`, `9ae4a343bf970d5e3ac3d88d18a2f278c31c7fce`, `45937dffc0c3e9a22761c47dd33c5ad39d1aa81a`, `e339bb3ab0ad963dde857c83de236908f371f2c9`.
- Status: `FEATURE COUPLING REMOVED · DEAD-CODE CLEANUP PENDING`

### PR-006 — Inactive Admin user assignment cleanup was split outside the update transaction
- Severity: `P2 data consistency`
- Fix: inactive branch/role rows remain inactive inside the same serializable parent-user update transaction.
- Fixed in: `a6bb90d3418a6c861b34646163fbe97170ffb683`
- Status: `FIXED · SOURCE VERIFIED`

### PR-007 — Inactive-category service could not be moved directly to an active category
- Severity: `P2 catalog UX`
- Fix: service can open and migrate to a valid active category without reactivating the old category.
- Fixed in: `aae36ba004643e909a0f952a8c6bbf2c243406e6`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-008 — Valid future employee shift disappears from the visible list after save
- Severity: `P2 scheduling UX`
- Root cause: backend supports shifts up to three years ahead; EmployeesPage always reloads `today → +30 days`.
- Fix direction: focus-date-aware shift window or explicit schedule range controls.
- Status: `OPEN — UI REFACTOR REQUIRED`

### PR-009 — Attendance simultaneous edit/create DB races could return 500
- Severity: `P1/P2 concurrency`
- Fix: EF concurrency and same employee/branch/date duplicate-key races map to retryable 409; unrelated DB failures remain unmasked.
- Fixed in: `c17a5fc144a826c3d2e420e308b2a7b5fbad4ffb`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-010 — Approved employee time off was ignored by appointment scheduling
- Severity: `P1 scheduling/business integrity`
- Fixes:
  - shared branch/full-day/partial-day time-off policy: `152f1f1527a39c024ec0fb3555900fe75059223a`
  - appointment create/update enforcement: `0deee34a059b4342664ad2ed3a0f0045a969b96e`
  - available-slot filtering: `803c6d13c1c01cabe9a25b1d9c042055c7c6b78a`
  - serializable leave create/approval + booked-appointment conflict check: `f66287cc4cf247924973063f1e554067d8c225cd`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-011 — External appointment source was rewritten to ADMIN when editing
- Severity: `P1 appointment flow`
- Root cause: `CUSTOMER_APP` and `ONLINE_BOOKING` appointments were converted to `ADMIN` in the Admin editor, while backend correctly treats source as immutable.
- Fix: appointment draft supports the complete source union and edit preserves the original persisted source.
- Fixed in: `683e31e0006d956c941c067f77a4e1c1209efab6`, `60afdd3c7c3ff67f823e3f3f0a95069708908bf5`
- Follow-up: existing appointment source control should be rendered read-only and external sources displayed cleanly.
- Status: `FUNCTIONAL P1 FIXED · P2 UI FOLLOW-UP · RUNTIME VERIFY`

### PR-012 — New branch-product setting audit could persist EntityId = 0
- Severity: `P2 audit integrity`
- Root cause: audit JSON was created before SQL Server generated the new `BranchProductSetting.Id`.
- Fix: persist setting/zero stock balance first, then create audit using the real identity inside the same serializable transaction.
- Fixed in: `b1609f05379a808e9db347e100df1c8dca906d56`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-013 — Purchase/inventory create audits could persist EntityId = 0
- Severity: `P2 audit integrity`
- Affected creates: Purchase Order, Goods Receipt, Inventory Transfer.
- Root cause: audit rows serialized database-generated IDs before the first SaveChanges identity materialization.
- Fix: each aggregate graph is persisted first, audit is then written with the real identity, and the outer serializable transaction keeps both saves atomic.
- Fixed in:
  - Purchase Order: `fa2be5e1380538848efb3800e0d0f2692e03ed38`
  - Goods Receipt: `ecf4dcabd890916151381ebab6c52b80a65ef048`
  - Inventory Transfer: `004338c52386bdbb34389653539da9df27882a58`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

## Source checks passed so far

### Foundation / access
- Setup is server-authoritative, rate-limited, setup-key protected and serializable with rollback.
- Stored Admin session is schema/expiry validated; `/auth/me` refreshes authoritative permission/branch state.
- Branch switching returns a fresh server-signed session.
- Linked employee branch assignments intersect user branch access; selected-branch roles/modules build permission snapshots.
- Held Bill remains server-backed, branch-scoped, versioned, audited and consumed atomically with invoice posting.

### Core salon operations
- Services/categories: salon scope, duplicate codes, currency precision, active-category constraints and optimistic concurrency checked.
- Customers: salon scope, normalized unique mobile, language/DOB rules, version conflicts and active-appointment deactivation protection checked.
- Employees: branch assignment, service skills, availability/dated-shift overlap and concurrency checked.
- Attendance: unique employee/branch/business-date, payroll-safe minute combinations, time-off overlap/status/version rules checked.
- Appointments: serializable/idempotent create, immutable source, branch access, server pricing, active service/employee/skill checks, shift/availability/time-off/reservation checks, lifecycle transition matrix, audit/outbox checked.
- Products: master/branch access, product/barcode uniqueness, barcode invariant, currency precision, optimistic concurrency and branch zero-stock initialization checked.

### Inventory / purchase checked so far
- Purchase Order lifecycle is explicit: draft → submitted → approved → partial/received → closed, with separate manage/approve permissions and version checks.
- Goods Receipt posting is serializable, requires accepted quantity, prevents accepted quantity above PO remaining, posts stock through the ledger, updates PO received quantities/status and links the real stock transaction identity before commit.
- Goods Receipt void requires a posted receipt, blocks after PO close, creates an exactly-once stock reversal and refuses unsafe reversal when current on-hand/reserved/value constraints would be violated.
- Stock ledger validates active stock-tracked salon products, non-zero unique product lines, branch balance safety, reserved quantity safety and non-negative stock/value.
- Inventory adjustment validates request replay against idempotency key content and persists stock identity before audit/outbox.
- Transfer lifecycle does not allow `IN_TRANSIT → CANCELLED`; source stock is deducted only on ship and destination stock is added on receive with idempotent stock transactions.
- Purchase/receipt/transfer writes use serializable transaction wrappers and map concurrency/duplicate conflicts to domain conflicts.

## Runtime verification queue — Batch 01

- Brand-new DB setup and forced rollback.
- Login variants: email/phone, wrong password, inactive user/branch, no role, expired token.
- Branch switch clean/dirty screen cancel + confirm behavior.
- Concurrent role/branch revoke while session is active.
- Employee branch/service assignments, duplicates and stale versions.
- Administration user/employee link scope and deactivate/reactivate.
- POS login with POS permission on default, alternate, or no assigned branch.
- POS customer search, >100 billable appointments, Hold → restore → payment → consumed.

## Runtime verification queue — Batch 02

- Move inactive-category service directly to active category.
- Customer duplicate mobile/future DOB/deactivation/stale version.
- Employee overlap across branches and >30-day future shift once PR-008 closes.
- Concurrent attendance create/update: one success + retryable 409, never 500.
- Full-day/partial-day leave against slot search and direct appointment create/update.
- Pending leave → book appointment → approve leave must return 409 and preserve pending state.
- Race appointment create against leave approval; both overlapping states must never commit together.
- Edit CUSTOMER_APP/ONLINE_BOOKING appointment without changing source.
- Appointment lifecycle happy path + invalid transitions.
- Product create/barcode/branch setting + audit EntityId verification.
- PO create/submit/approve/partial receive/full receive/close.
- Concurrent receipts must never exceed ordered quantity.
- Post receipt twice with same/different retry request must not double stock.
- Void receipt after stock has been consumed/reserved must fail safely; safe void must reverse exactly once.
- Transfer approve/ship/receive retry and concurrent source-stock consumption.
- Verify Purchase Order/Goods Receipt/Inventory Transfer create audits contain real non-zero EntityId values.

## Execution rule

Work continues in batches of 10. Confirmed P0/P1 issues are fixed before a batch is called source-complete. P2/P3 fixes are grouped under the clean architecture owner. Every fix is followed by dependent UI → API → backend → DB regression tracing. Runtime-only checks stay explicitly marked until a running browser/API/DB is available.
