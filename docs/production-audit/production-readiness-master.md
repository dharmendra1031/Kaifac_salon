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
| 1 | First-time setup gate | Source checked | Source checked | Checked | In progress | CHECKING |
| 2 | Setup wizard/initialize | Source checked | Source checked | Checked | In progress | CHECKING |
| 3 | Admin login | Source checked | Source checked | Checked | In progress | CHECKING |
| 4 | Admin session restore/expiry | Source checked | Checked | Checked | N/A | CHECKING |
| 5 | Admin branch switch | Gap found | Checked | Checked | In progress | BUG FOUND |
| 6 | Role/permission routing | In progress | Checked | Checked | In progress | CHECKING |
| 7 | Employee creation + branch assignment | Pending | Pending | Pending | Pending | NOT CHECKED |
| 8 | Administration user + employee link | Source started | Source started | Pending | Pending | CHECKING |
| 9 | POS login + branch access | Pending | Pending | Pending | Pending | NOT CHECKED |
| 10 | Customer/appointment/Hold entry chain | Hold hardened earlier | Hold hardened earlier | Hold hardened earlier | Hold hardened earlier | REGRESSION CHECK |

## Current confirmed findings

### PR-001 — Admin branch switch can discard unsaved screen edits

- Severity: `P1 UX/data-entry`
- Area: Admin shell / all branch-scoped forms
- Evidence: branch switch replaces the authenticated session and `<Outlet key={currentBranchId}>` remounts the current feature tree. There is no shared dirty-form contract in the shell before switching.
- User impact: while editing a customer, employee, appointment, settings or another branch-scoped form, changing branch can silently throw away local edits.
- Fix direction: introduce one shared unsaved-changes registry/guard at the Admin composition layer, then make editable feature forms register dirty state. Avoid per-screen `window.confirm` duplication.
- Status: `OPEN — architecture fix required`

### PR-002 — Admin context bar claims “All systems normal” without a health signal

- Severity: `P2 UX/trust`
- Area: Admin shell
- Evidence: the status text is unconditional and not backed by `/health`, API reachability, DB health or sync state.
- User impact: backend/database degradation can coexist with a green “All systems normal” message.
- Fix direction: replace the claim with a truthful branch/session context indicator, or bind it to a real health signal with degraded/error states.
- Status: `OPEN`

### PR-003 — Login setup-status response validation is weaker than StartupGate/SetupPage

- Severity: `P2 robustness`
- Area: Admin login routing
- Evidence: StartupGate and SetupPage validate the `InitialSetupStatus` response shape before routing; LoginPage directly reads `status.isSetupCompleted`.
- User impact: malformed/partial gateway response may incorrectly route to setup instead of reporting an invalid server response.
- Fix direction: reuse one shared setup-status parser/guard across StartupGate, SetupPage and LoginPage.
- Status: `OPEN`

## Foundation checks that passed so far

- One-time setup is server-authoritative; `/initialize` rechecks setup status and returns conflict after initialization.
- Setup deployment key must be configured and is compared using a fixed-time hash comparison.
- Setup status and initialize endpoints have rate limiting appropriate to public/authentication flows.
- Admin stored session is schema-validated and expiry-validated before reuse.
- `/auth/me` is used to refresh stored user/permission/branch data at provider startup.
- Branch switching is server-authoritative and returns a fresh signed session rather than only changing a client-side branch ID.
- Route permission checks are duplicated by backend authorization; frontend route visibility is not treated as the security boundary.

## Runtime verification queue

- Setup from a brand-new DB, then verify exactly one salon/main branch/owner and rollback on forced failure.
- Login with email and phone, wrong password, inactive user, inactive/default branch, no role, expired token.
- Branch switch while a clean screen is open and while a dirty form is open.
- Revoke role/branch from another admin while the session is active.
- POS login for cashier with one branch, multiple branches, missing `pos.view`, and missing `pos.create_sale`.

## Execution rule

Work continues in batches of 10. Confirmed P0/P1 issues are fixed before the batch is marked verified. P2/P3 fixes are grouped when they share a clean architecture owner. Every fix is followed by a regression trace through dependent UI → API → backend → DB flows.