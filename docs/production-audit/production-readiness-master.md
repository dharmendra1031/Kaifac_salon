# Keifac Salon Production Readiness Master

> Scope: Admin Panel + POS only. Work branch: `development` only. This file is the live master tracker; detailed older evidence remains in `docs/production-audit/admin-pos-hourly-audit.md`.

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

Static source proof is not called runtime proof. Anything requiring a running browser/API/DB remains `RUNTIME VERIFY` until that evidence exists.

## Severity

- `P0`: security, money corruption, tenant leak, irreversible data loss
- `P1`: major business-flow failure or realistic duplicate/lost operation
- `P2`: functional/UX problem with workaround
- `P3`: polish, consistency, cleanup

## Batch 01 — Foundation and POS entry flow

| # | Feature | UI/UX | Frontend | API/backend | DB/scope | Status |
|---|---|---|---|---|---|---|
| 1 | First-time setup gate | Source checked | Source checked | Checked | Transaction checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 2 | Setup wizard/initialize | Source checked | Source checked | Checked | Serializable/rollback checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 3 | Admin login | Source checked | Checked + fixed | Checked | Auth scope checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 4 | Admin session restore/expiry | Source checked | Checked | Checked | N/A | SOURCE VERIFIED · RUNTIME VERIFY |
| 5 | Admin branch switch | UX guard fixed | Checked | Checked | Scope checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 6 | Role/permission routing | Source checked | Checked | Checked | Branch/salon scope checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 7 | Employee creation + branch assignment | Source checked | Checked | Checked | Assignment sync checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 8 | Administration user + employee link | Source checked | Checked | Checked + fixed | Employee/branch/role scope checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 9 | POS login + branch access | Source checked | P1 fixed | Checked | Employee/user branch intersection checked | SOURCE VERIFIED · RUNTIME VERIFY |
| 10 | Customer/appointment/Hold entry chain | Source checked | Direct POS contracts + Hold hardened | Checked | Branch/salon scope checked | SOURCE VERIFIED · RUNTIME VERIFY |

**Batch 01 source audit: COMPLETE.** No known P0/P1 remains in the audited source path. Browser/API/DB scenarios below still require runtime evidence before the batch can be called fully `VERIFIED`.

## Batch 02 — Core salon operations

| # | Feature | UI/UX | Frontend | API/backend | DB/scope | Status |
|---|---|---|---|---|---|---|
| 11 | Services + categories | Pending | Pending | Pending | Pending | NOT CHECKED |
| 12 | Customers + profile lifecycle | Pending | Pending | Pending | Pending | NOT CHECKED |
| 13 | Employee availability + shifts | Pending | Pending | Pending | Pending | NOT CHECKED |
| 14 | Attendance | Pending | Pending | Pending | Pending | NOT CHECKED |
| 15 | Appointment create/edit/status | Pending | Pending | Pending | Pending | NOT CHECKED |
| 16 | Products | Pending | Pending | Pending | Pending | NOT CHECKED |
| 17 | Inventory + purchase flow | Pending | Pending | Pending | Pending | NOT CHECKED |
| 18 | Membership plans/subscriptions | Pending | Pending | Pending | Pending | NOT CHECKED |
| 19 | Loyalty | Pending | Pending | Pending | Pending | NOT CHECKED |
| 20 | POS register open/close/variance | Pending | Pending | Pending | Pending | NOT CHECKED |

## Current confirmed findings

### PR-001 — Admin branch switch could discard unsaved screen edits without warning

- Severity: `P1 UX/data-entry`
- Area: Admin shell / branch-scoped editors
- Root cause: branch switch replaces the signed session and `<Outlet key={currentBranchId}>` remounts the current feature tree.
- Fix: branch switching is now an explicit high-impact action. Before switching, Admin shows a central warning that branch-scoped data will reload and unsaved screen edits will be discarded; cancelling keeps the current signed branch session and draft screen intact.
- Fixed in: `f07e8d081c8f41367d5af019a0dac3d50dc85190`
- Follow-up UX improvement: a future shared dirty-form registry can suppress the confirmation on provably clean screens, but data loss is no longer silent.
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-002 — Admin context bar claimed “All systems normal” without a health signal

- Severity: `P2 UX/trust`
- Area: Admin shell
- Fix: removed the unconditional health claim. Context bar now shows the actual signed active branch context / branch-switch state instead of pretending API/DB health is known.
- Fixed in: `30c447a3fc1b76d33ef7c619369d7fae1f4e771f`
- Status: `FIXED · SOURCE VERIFIED`

### PR-003 — Admin login trusted malformed setup-status payloads

- Severity: `P2 robustness`
- Area: Admin login routing
- Fix: LoginPage now validates the setup-status response before deciding whether to route to setup or allow sign-in; malformed responses surface as an invalid server response instead of changing flow silently.
- Fixed in: `38d0c7f5aa077c8b3f5abfb0fc125047e778087a`
- Follow-up cleanup: consolidate equivalent setup-status guards into one shared parser during setup UI refactor.
- Status: `FIXED · SOURCE VERIFIED`

### PR-004 — POS login rejected users whose POS permission exists on a non-default assigned branch

- Severity: `P1 multi-branch flow`
- Area: POS login / branch access
- Root cause: `/api/auth/login` returns a permission snapshot for the current/default branch. POS rejected immediately when that branch lacked `pos.view`, even if another server-assigned branch legitimately granted `pos.view`.
- Fix: authenticate once, then resolve a POS-capable branch only through `/api/auth/switch-branch`; the first server-signed branch session containing `pos.view` is used. No client-side permission is fabricated or bypassed.
- Fixed in: `835ed9c2562f46593ee0a4318d2a982e46feb71d`
- Status: `FIXED · SOURCE VERIFIED · RUNTIME VERIFY`

### PR-005 — POS feature APIs depended on hidden Admin-URL rewrites in the generic HTTP client

- Severity: `P2 architecture/runtime fragility`
- Area: POS customer, employee and appointment reads
- Root cause: checkout features called Admin-shaped URLs while `apiClient` silently rerouted exact string patterns to POS-safe endpoints.
- Fixes:
  - Checkout customer/employee reads now call direct POS endpoints: `f5ec7c571a037612726d9b9c6b1cce3c055ce28a`.
  - Separate customer search now calls POS endpoint: `d06cbe08c4310ccdffe86a55a6a6083f49f7d37e`.
  - Customer array responses are explicitly adapted to the paged frontend contract: `9ae4a343bf970d5e3ac3d88d18a2f278c31c7fce`, `45937dffc0c3e9a22761c47dd33c5ad39d1aa81a`.
  - Appointment feature owns direct POS paging/detail reads: `e339bb3ab0ad963dde857c83de236908f371f2c9`.
- Remaining cleanup: old compatibility helpers stay until the repo-wide dead-code pass proves no unaudited caller depends on them.
- Status: `AUDITED FEATURE COUPLING REMOVED · CLEANUP PENDING`

### PR-006 — Updating an inactive Admin user persisted assignment cleanup in a second non-transactional phase

- Severity: `P2 data consistency`
- Area: Administration users
- Root cause: the serializable user update could reactivate synchronized branch/role rows, then a second SaveChanges outside that transaction disabled them again.
- Fix: inactive branch/role rows are now kept inactive inside the same serializable update transaction as the parent user and assignment synchronization.
- Fixed in: `a6bb90d3418a6c861b34646163fbe97170ffb683`
- Status: `FIXED · SOURCE VERIFIED`

## Foundation checks that passed

- One-time setup is server-authoritative; `/initialize` rechecks setup status and returns conflict after initialization.
- Setup deployment key must be configured and is compared using a fixed-time hash comparison.
- Setup status and initialize endpoints have rate limiting appropriate to public/authentication flows.
- Initial setup uses a SQL execution strategy plus `IsolationLevel.Serializable` transaction; salon, owner, first branch, settings, languages, modules, payment methods, owner permissions, branch access, sequences and audit are committed together and failures roll back.
- Admin stored session is schema-validated and expiry-validated before reuse.
- `/auth/me` refreshes stored user/permission/branch state at provider startup.
- Admin/POS branch switching is server-authoritative and returns a fresh signed session rather than only changing a client-side branch ID.
- Authentication intersects linked employee active branch assignments with user branch access.
- Selected-branch role grants and enabled modules determine the permission snapshot.
- Employee save validates active branches and active services from the same salon before synchronizing branch/skill assignments.
- Linked employee users can access only branches assigned to that employee; one employee cannot be linked to two active/non-deleted user accounts.
- Staff administration cannot assign/edit/deactivate the OWNER through normal staff flows.
- POS customer/employee/appointment endpoints enforce authenticated salon/branch readability and require `pos.view`.
- POS appointment billing reads expose only checked-in/in-service appointments, and detail reads recheck branch access and billable status.
- POS appointment paging is mapped and returns authoritative `totalCount/totalPages`, avoiding 100-row truncation.
- Held Bill remains server-backed, branch-scoped, versioned, audited and consumed atomically with final invoice posting.

## Runtime verification queue — Batch 01

- Setup from a brand-new DB, then verify exactly one salon/main branch/owner and rollback on forced failure.
- Login with email and phone, wrong password, inactive user, inactive/default branch, no role, expired token.
- Branch switch on clean and dirty screens; cancel must preserve current branch/draft, confirm must load the new signed branch context.
- Revoke role/branch from another admin while the session is active.
- Employee create/edit with one and multiple branches, invalid branch, duplicate code/mobile/email, inactive service and concurrency conflict.
- Administration user link to employee with subset/superset branch assignments, duplicate employee link, role scope mismatch, deactivate/reactivate.
- POS login where default branch has POS access, default branch lacks POS access but another branch has it, and no branch has `pos.view`.
- POS customer search, >100 eligible checked-in appointments, appointment detail restore into cart, Hold → restore → payment → consumed state.

## Execution rule

Work continues in batches of 10. Confirmed P0/P1 issues are fixed before a batch is marked source-complete. P2/P3 fixes are grouped when they share a clean architecture owner. Every fix is followed by a regression trace through dependent UI → API → backend → DB flows.