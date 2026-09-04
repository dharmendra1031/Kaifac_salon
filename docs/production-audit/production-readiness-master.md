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
| 13 | Employee availability + shifts | Future-shift post-save visibility fixed | Branch/overlap/concurrency checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 14 | Attendance + time off | Checked | DB race + appointment conflict fixed | SOURCE VERIFIED · RUNTIME VERIFY |
| 15 | Appointment create/edit/status | Immutable source display + editor contract fixed | Scheduling/lifecycle/time-off checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 16 | Products | Dirty-draft/sibling-refresh/hard mutation guards fixed | Scope/concurrency/barcode/branch setting checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 17 | Inventory + purchase flow | Goods-receipt stale-draft posting fixed | Posting/void/transfer/adjustment core checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 18 | Membership plans/subscriptions | Admin history/cancellation; paid sale kept in POS | POS purchase invoice linkage + subscription rules checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 19 | Loyalty | Admin immutable manual ledger checked; POS benefit view is read-only | Serial/idempotent/non-negative/reversal rules checked | SOURCE PASS · AUTO POS EARN/REDEEM BUSINESS RULE NOT IMPLEMENTED |
| 20 | POS register open/close/variance | Open/close + manager pending-approval workflow wired | Cash ownership/rounding/serial approval hardened | SOURCE VERIFIED · RUNTIME VERIFY |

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

### PR-008 — Valid future employee shift disappeared from the visible list after save
- Severity: `P2 scheduling UX`
- Root cause: backend supports multi-year future shifts while EmployeesPage always reloaded `today → +30 days` after create/update/toggle.
- Fix: successful create/update reloads a bounded 30-day window anchored at the saved shift date; enable/disable does the same, and the new draft keeps that focus date.
- Fixed in: `5e377cef5086421beb23683a586b73087814365a`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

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
- Functional fix: appointment draft supports the complete source union and edit preserves the original persisted source.
- UI completion: existing appointments now render booking source read-only, external sources display correctly, and the misleading “Any available employee” placeholder was replaced because explicit staff selection is required by validation.
- Fixed in: `683e31e0006d956c941c067f77a4e1c1209efab6`, `60afdd3c7c3ff67f823e3f3f0a95069708908bf5`, `f692fe3600047b6583186ea4ab38f678de547844`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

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

### PR-014 — Unsaved Goods Receipt edits could post old persisted stock quantities
- Severity: `P1 stock integrity`
- Root cause: edit form could show changed accepted/rejected quantity, unit cost or tax while the separate Post action still sent the previously persisted `selected` receipt.
- Fix: posting is blocked while the draft differs from persisted receipt data; save/post mutation periods lock receipt editing/navigation so the visible values and posted server state cannot diverge silently.
- Fixed in: `884ff97c05fdbf7aefee65687705f36f899ed551`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-015 — Admin could activate a paid membership without an invoice/payment
- Severity: `P1 financial/benefit integrity`
- Root cause: Admin create/renew wrote `PaidAmount` and activated the same benefit entity consumed by POS while `PurchaseInvoiceId/PurchaseInvoiceLineId` remained null.
- Fix: paid membership purchase and renewal are POS-checkout-only, where invoice/payment and membership linkage are committed together. Admin remains the history/cancellation workspace; stale direct create/renew API callers are rejected.
- Fixed in: `1497dc6df7606fa135eae4cd49dbb79d6003e469`, `1e88a94e3182971c890f231a10e8cff55560262c`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-016 — Loyalty free-text reference ID could be silently lost
- Severity: `P2 audit traceability`
- Root cause: UI accepted references such as `case-001`, backend contract stores a string, but frontend API coerced the value through `Number(...)`; non-numeric text serialized as null.
- Fix: preserve the reference ID as trimmed string end-to-end.
- Fixed in: `721c59a392a3780eab80641559a9603bb272f9e9`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-017 — CASH refund could be recorded without an open cashier register
- Severity: `P1 cash reconciliation`
- Root cause: CASH sale required an open drawer, but CASH return/void refund did not. Register close reconstructs cash flow by cashier + time window, so cash could leave without an owning open session.
- Fix: any refund whose historical parent payment is CASH now requires the current operator to have an OPEN register in the same salon/branch before the refund row is recorded.
- Fixed in: `632db3961c06de5a07bce152c5445659f131fc89`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-018 — Register variance had no usable manager approval workflow
- Severity: `P1/P2 operational reconciliation`
- Root cause: backend could mark close variance `PENDING` and had an approval command, but no manager-facing pending list/workflow existed.
- Fixes:
  - manager-only pending variance query with cashier identity and expected/declared/variance values;
  - branch-scoped `pos.view + pos.void` endpoint;
  - POS Register tool lists another cashier's pending sessions and requires an approval reason;
  - self-approval remains blocked;
  - approval is serializable, reason is bounded to DB contract, and UI uses a hard mutation lock/stale-context guard.
- Fixed in: `8d4dd92529afeb360f1e667eee0dc03f9c4f4223`, `c16c9063472ea24d9cfe16aa21afdf09a7687dcd`, `d2372f2537a4b9585b2dd38b00634d0cc64fdaed`, `0eaa1b68505b062d42ad47613466c5c4e99ba0cb`, `643250a2bc6aca79182b42d607b083c0262d3e9f`, `4173977b419c732df9665249a4473c80019e7bc6`, `7639339a44bfc1be38df5a6afa5f1a1e3b6765ad`, `7003a92d3b825c192536676650f84b8f11137868`
- Additional hardening: register open/declared values now validate branch currency precision and expected/variance amounts use authoritative currency rounding.
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-019 — Automatic POS loyalty earn/redeem is not implemented
- Severity: `FEATURE GAP — business rule required`
- Evidence: POS sale contract contains no earn/redeem instruction or configured points conversion; customer-benefits tool exposes balance/history as read-only. Admin manual loyalty ledger is immutable, serializable, idempotent and non-negative, and POS returns can reverse invoice-linked loyalty rows if such rows exist.
- Decision: do not invent points-per-currency or redemption value rules in code. Production auto earn/redeem requires an explicit salon-configurable business rule before implementation.
- Status: `OPEN BUSINESS REQUIREMENT · NOT A SAFE GUESS`

### PR-020 — Product workspace could discard unsaved sub-form changes during internal navigation
- Severity: `P2 data-entry UX`
- Area: product master/barcode/branch setting editors.
- Root cause: product selection/New Product and subresource refreshes could replace another unsaved draft; React `isSaving` alone also left rapid same-frame duplicate mutation exposure.
- Fix: one workspace dirty guard covers product/barcode/branch-setting drafts, sibling subresource actions refuse to refresh over another dirty editor, product-context switching requires explicit discard confirmation, and a ref-based mutation lock gates every product/barcode/branch write. Mutation-time controls are disabled and the current mutation owns its authoritative detail refresh.
- Fixed in: `5e42a22bd961ac19b8c227c52c2ea26b25cefc13`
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
- Employees: branch assignment, service skills, availability/dated-shift overlap and concurrency checked; post-save future shift visibility now follows saved date.
- Attendance: unique employee/branch/business-date, payroll-safe minute combinations, time-off overlap/status/version rules checked.
- Appointments: serializable/idempotent create, immutable source, branch access, server pricing, active service/employee/skill checks, shift/availability/time-off/reservation checks, lifecycle transition matrix, audit/outbox checked.
- Products: master/branch access, product/barcode uniqueness, barcode invariant, currency precision, optimistic concurrency and branch zero-stock initialization checked; frontend context switching and sibling editor refreshes preserve dirty drafts until explicit discard/save.
- Memberships: server validates active customer/plan/branch, effective price, overlap, renewal chain and version; paid purchase/renew is POS-invoice linked only.
- Loyalty Admin ledger: append-only transaction rows, serializable writes, request-hash idempotency, non-negative balance and exactly-once linked reversal checked.

### Inventory / purchase
- Purchase Order lifecycle is explicit: draft → submitted → approved → partial/received → closed, with separate manage/approve permissions and version checks.
- Goods Receipt posting is serializable, requires accepted quantity, prevents accepted quantity above PO remaining, posts stock through the ledger, updates PO received quantities/status and links the real stock transaction identity before commit.
- Goods Receipt UI cannot post a stale persisted draft while showing unsaved quantity/cost/tax changes.
- Goods Receipt void requires a posted receipt, blocks after PO close, creates an exactly-once stock reversal and refuses unsafe reversal when current on-hand/reserved/value constraints would be violated.
- Stock ledger validates active stock-tracked salon products, non-zero unique product lines, branch balance safety, reserved quantity safety and non-negative stock/value.
- Inventory adjustment validates request replay against idempotency key content and persists stock identity before audit/outbox.
- Transfer lifecycle does not allow `IN_TRANSIT → CANCELLED`; source stock is deducted only on ship and destination stock is added on receive with idempotent stock transactions.
- Purchase/receipt/transfer writes use serializable transaction wrappers and map concurrency/duplicate conflicts to domain conflicts.

### POS register / cash
- CASH sales and CASH refunds require an open register owned by the current operator in the sale/refund branch.
- Register close reconstructs current cashier cash received/change/refunds within the open→close window and applies branch currency rounding.
- Non-zero variance becomes pending; another manager with `pos.void` branch access can review expected/declared values and approve with reason. Cashier cannot self-approve.
- Register open/close/approval writes are serializable; UI mutation ref prevents rapid duplicate open/close/approve and branch/token context version prevents stale response overwrite.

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
- Employee overlap across branches and save/edit/toggle a shift >30 days ahead; the saved future window must remain visible.
- Concurrent attendance create/update: one success + retryable 409, never 500.
- Full-day/partial-day leave against slot search and direct appointment create/update.
- Pending leave → book appointment → approve leave must return 409 and preserve pending state.
- Race appointment create against leave approval; both overlapping states must never commit together.
- Edit CUSTOMER_APP/ONLINE_BOOKING appointment; source must display read-only and save unchanged.
- Appointment lifecycle happy path + invalid transitions.
- Product master/barcode/branch-setting dirty draft switching; cancelled context switch must preserve drafts, sibling mutation must be blocked until other draft is saved/discarded, rapid double-submit must create one write.
- Product create/barcode/branch setting + audit EntityId verification.
- PO create/submit/approve/partial receive/full receive/close.
- Concurrent receipts must never exceed ordered quantity.
- Edit a saved receipt without saving again: Post must remain blocked until the draft is persisted.
- Post receipt twice with same/different retry request must not double stock.
- Void receipt after stock has been consumed/reserved must fail safely; safe void must reverse exactly once.
- Transfer approve/ship/receive retry and concurrent source-stock consumption.
- Verify Purchase Order/Goods Receipt/Inventory Transfer create audits contain real non-zero EntityId values.
- Membership purchase + renewal in POS must create invoice/payment-linked subscriptions; direct Admin/stale API create/renew must fail.
- Loyalty manual earn/redeem/adjust/expire/reverse idempotency and negative-balance tests.
- Register open → CASH sale → CASH refund → close; expected drawer must equal opening + tendered − change − refunds.
- Attempt CASH refund without current operator register: must fail with conflict.
- Close register with variance, verify another manager sees pending row, self-approval is blocked, approval reason persists, concurrent second approval cannot succeed.

## Execution rule

Work continues in batches of 10. Confirmed P0/P1 issues are fixed before a batch is called source-complete. P2/P3 fixes are grouped under the clean architecture owner. Every fix is followed by dependent UI → API → backend → DB regression tracing. Runtime-only checks stay explicitly marked until a running browser/API/DB is available.
