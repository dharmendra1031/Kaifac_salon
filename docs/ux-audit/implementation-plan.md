# Keifac Salon — Implementation, cross-feature regression and release plan

**Audit branch:** `audit/enterprise-ux-deep-20261101` — documentation only.  
**Baseline:** `development` 2026-11-01.  
**Implementation:** separate focused PRs only, never on production directly.

## Non-negotiable release rule

> **A UI change is NOT complete when it looks better or the code builds.** It is complete only when its direct task, all downstream and upstream workflows, permissions, branch scope, historical data behavior, responsive/i18n behavior, and regression tests pass. A test failure or missing proof is recorded as OPEN, not PASS.

Each implementation PR must include **before/after UX evidence, change-impact matrix, targeted tests, and rollback notes**. Avoid speculative refactors, unnecessary renames, database migrations and feature rewrites. All new database IDs remain numeric identity/auto-increment (no UUID/GUID).

## 1. Priority and sequencing

| Ticket | Priority | Minimal code location | Scope and completion condition |
|---|---|---|---|
| UX-SCOPE-01 | P1 | `AdminShell.tsx`, `AuthProvider.tsx`, Dashboard, Appointments, Inventory | Distinguish `Operating Branch` from `Viewing Branch`; branch switch updates or explicitly retains contextual filters without silently showing wrong-branch data |
| UX-SCOPE-02 | P1 | Shared Admin shell + editor ownership | Global Save/Discard/Stay guard for dirty editors, no silent loss on branch or route change |
| UX-APPT-01 | P1 | `AppointmentSchedulingService.cs`, `AppointmentAvailabilityService.cs` | Assigned-branch service check in options, slot search, create/update; clear validation message |
| UX-PRICE-01 | P1 | Branch price form/API + `ServicePackageManagementService.cs` | Cannot create/activate an unusable price override for a service not assigned to its branch |
| UX-PRICE-02 | P1 | Services read/API + branch-price UI | Admin effective branch price and POS quote match for date, status and branch |
| UX-SERVICE-01 | P1 | `ServiceForm.tsx`, `ServiceManagementService.cs` | One service assigned to N authorized branches; duplicate/conflict check and impact preview; review draft PR #33 before integration |
| UX-NAV-01 | P2 | `AdminShell.tsx`, `App.tsx`, shared components | Head Office/Branch workspace and role-aware task navigation; URL permission checks preserved |
| UX-NAV-02 | P2 | `AdminShell.tsx`, `ServicePackagesPage.tsx` | Branch Prices menu deep-links to Price tab; clear menu search label and no-result feedback |
| UX-SERVICE-02 | P2 | `ServicesPage.tsx`, branch price view, service details | Compact searchable list + details, branch pricing and employee links; category page secondary |
| UX-EMP-01 | P2 | `EmployeesPage.tsx` | Guided employee create and progressive advanced details, existing skill/branch checks preserved |
| UX-APPT-02 | P2 | `AppointmentsPage.tsx` | Today-first timeline, quick booking, optional list/week view; prevent stale slot/customer fetch results |
| UX-POS-01 | P2 | `CatalogPanel.tsx` | Fewer staff-selection interruptions with no incorrect auto-assignment or missing employee attribution |
| UX-POS-02 | P2 | `CartPanel.tsx`, `PaymentDialog.tsx` | Direct full payment vs explicit split; keep financial quote, permissions, tender/change and idempotency checks |
| UX-POS-03 | P2 | `PosHeader.tsx`, `PosTools.tsx`, `RegisterPanel.tsx` | Register, held bills, invoices and closing discoverable; pending variance approvals preserved |
| UX-INV-01 | P2 | `InventoryPurchasePage.tsx` and six stock/purchase tabs | Stock overview with Receive, Transfer, Adjust, Search actions, all posting/audit states intact |
| UX-REPORT-01 | P2 | `ReportsPage.tsx` and report UI | Popular reports first, summary-first, details on demand, stale-data clearing/export/print scope intact |
| UX-FIN-01 | P2 | `PayrollPage.tsx`, `CommissionsPage.tsx` | Period summary and approval exceptions first, detailed audit drilldown retains completeness |
| UX-SETUP-01 | P2 | `AdministrationPage.tsx` plus panels | Branch setup checklist, users/roles separated from global settings, permission rules unchanged |
| UX-A11Y-01 | P2 | `AdminSystem.tsx`, dialogs, styles, translations | Proper tab/table semantics, focus management, 1280x853 and touch usability, Arabic RTL |
| UX-MOBILE-01 | P3 | Owner + Customer Flutter screens | Mobile scenario reviews and targeted improvements, no new navigation framework without need |

**Dependencies:** Fix scope and branch eligibility before combining service/pricing; test POS pricing invariant before UX-POS-02; preserve existing document/report schema before redesigning Reports.

## 2. Full end-to-end regression cases

### Branch ownership, access and dirty form

- **T01** Owner switches 105 → 109 with Dashboard open: header, API branch, displayed business date and KPI agree.
- **T02** Do the same on Appointments calendar/list, Inventory stock, Services and Reports; compare operating scope and viewing filter separately.
- **T03** Partially edit Employee/Product/Service; attempt branch switch or route navigation: Save/Discard/Stay flows do not silently lose data.
- **T04** Manager lacking Branch 109 rights cannot use form selector, direct URL or forged API request to mutate it.
- **T05** Slow response from Branch 105 arrives after switching to 109: stale response never overwrites 109 UI.
- **T06** Network 401/403, timeout and retries keep truthful UI status; 403 does not create phantom success.
- **T07** Cross-midnight business time in Kuwait: report/appointment/service price effective date is branch-local.
- **T08** Two tabs with independent branch context: no draft corruption or silent cross-branch transaction.

### Service, price, employee and appointment dependency chain

- **T09** Create one Haircut master, assign several branches: one numeric service ID with one mapping per branch, authorized only.
- **T10** Select All shown in filtered branch picker: search and permissions behave correctly, accidental other-branch assignment impossible.
- **T11** Duplicate English/Arabic name conflict within a branch; identical name in unrelated branch follows existing business policy. Do not auto-merge historical IDs.
- **T12** Base price 1.500 KWD in A, override 2.000 KWD in B: Admin list, service detail, POS catalog, quote and posted invoice show correct effective price.
- **T13** Override future/expired/inactive and branch-local midnight: effective price matches across Admin/POS/Appointment quote.
- **T14** Service assigned only to A: B must not offer it in appointments, available slots, booking create/edit or POS catalog/posting.
- **T15** Price override for unassigned service rejected by UI and API; duplicate overlapping date rule rejected.
- **T16** Remove service from branch with upcoming appointments and employee skills: impact preview + safe business decision; historical invoice lines untouched.
- **T17** Global service base/name/duration change: list affected branches; overrides remain effective; posted invoices not recalculated.
- **T18** Employee joins 2 branches with distinct service availability: skills/booking/shift and POS staff picker stay branch-correct.
- **T19** Manager permitted only in branch A cannot mutate global fields impacting B. Local price override privileges remain explicit.
- **T20** Existing duplicate Haircut master IDs from different branches remain linked to correct old skills, appointments, invoices and reports.

### POS, held bills, returns, closing

- **T21** One eligible barber: optional safe fast path selects correct employee and allows change; two eligible barbers require explicit choice.
- **T22** No eligible employee: service cannot silently post; visible action tells manager which assignment is missing.
- **T23** Simple Cash sale: tender, exact cash change, invoice print and current register state correct.
- **T24** KNET / WAMD sale: valid payment method, reference requirement, total and invoice posting correct.
- **T25** Split payment with discount: amounts sum exactly to rounded final total, only one posted invoice and payment sequence persisted.
- **T26** Double-tap Confirm, server timeout/HTTP 409, reload, late success: idempotent recovery; no duplicate bill. Branch switch during uncertain completion locked.
- **T27** Hold bill with customer, appointment, staff, discounts and override → restore on same branch → post; state preserved, no ghost cart.
- **T28** Refund / Void: permissions, reason and returnable quantities enforced; history and reports consistent.
- **T29** Register open, collections, cash change/refunds, declared close and variance approvals: expected cash and approvals unchanged.
- **T30** Day Closing print/reprint: exact selected branch + register session + cashier + date. Do not add cash expenses to formula until authoritative expense transactions exist.
- **T31** Product stock control: sale/return changes balance correctly, not just visually.

### Admin supporting modules, reports, accessibility

- **T32** Appointments calendar and list after search/date filter: no stale results, no invalid employee/branch.
- **T33** Customers profile → membership/loyalty/appointment/invoice links honor permissions and same customer ID.
- **T34** Purchase Order → Goods Receipt → stock movement → Transfer → stock balances; no editable master price mistaken for stock transaction.
- **T35** Payroll period calculate → review → approve → settlement; no action bypass, balances equal line items.
- **T36** Commissions per service and branch reflect current rules without changing posted historic earnings.
- **T37** Every Report filter switch clears stale data; export CSV/PDF/print uses same branch/date/filter dataset and correct local date.
- **T38** All UI actions usable by keyboard, screen reader, Arabic RTL and Hindi; error focus and dialog close return.
- **T39** Responsive: desktop 1920x1280, 1440px, Windows scaling 1280x853, tablet and 390px phone; no truncated primary action or horizontal-overflow surprise.
- **T40** Browser back/refresh and dirty form: selected context, draft recovery and errors are predictable.
- **T41** Smoke test Customer app booking/reschedule/cancel, Owner app branch comparison and secure account scopes after API changes.
- **T42** New user with no training can complete Cash Sale, Appointment, Employee assignment and Day Closing without unintended branch/price selections.

**Test environment:** Dedicated restored/seeded SQL test DB and test users (Owner, Manager, Receptionist, Cashier, Accountant); never run destructive tests on go-live VPS. Track exact SQL snapshot, branch and test date. Record expected/actual results and screenshots.

## 3. Post-change impact matrix: do NOT skip

| If changing… | Also verify… | Why |
|---|---|---|
| Admin branch selector / session scope | Dashboard, Services, Appointments, Employees, Stock, Reports, Payroll, open dialogs, POS branch and route back/forward | View and write branch can diverge |
| Service multi-branch assignment | Global catalog, POS visibility/quote, employee skills, appointments options/slots/create/edit, branch prices, package items, historical reports | Shared ID affects many consumers |
| Base/override pricing | POS quote/post, appointments pricing, package price logic, discounts/tax, invoice snapshots, refunds, print/report | Money must not drift |
| Employee skills/branch assignment | POS employee eligibility, appointments, shifts, attendance, commissions and historical staff reports | Staff assignment drives scheduling and earnings |
| POS payment UI | Cash, KNET, WAMD, split, discounts, change, refunds, register receipts, print, retry/idempotency, permission change | Simplifying clicks must not simplify financial safeguards |
| Register/closing UI | Opening float, expected/actual, cash change/refunds, pending approvals, day closing RDLC/PDF, session ownership | Cash discrepancies and audit trail |
| Customer/appointment editor | POS attached booking, staff availability, loyalty/membership, no-shows, reports | Cross-module customer context |
| Product/stock UI | POS product availability, price overrides, stock deductions/returns, purchase receipts/transfers, stock valuation | Inventory and accounting consistency |
| Reports UI / filters | API query parameters, cached state, RDLC datasets, CSV/PDF, Arabic print, multi-branch totals | Wrong report scope is financially misleading |
| Roles / navigation | URL routes, backend guards, token refresh, branch access, hidden vs read-only actions, 403 UX | Hidden button ≠ authorization |
| Shared UI components / responsive CSS | Every route, modal, focus, keyboard, RTL, touch 1280x853, printer CSS | Small shared change can break many screens |
| Owner/Customer mobile | Login, branch scope, booking/appointments, notifications, API compatibility | Shared backend contract |

**Template for every subsequent PR**

```md
### Change and reason
### Before -> After (with desktop, touch, mobile, RTL evidence)
### What was deliberately NOT changed
### Impacted UI screens, APIs, DB entities, reports, roles
### Change-impact matrix rows reviewed
### Tests: exact commands + PASS/FAIL + manual scenarios
### Migration/rollback plan (if applicable)
### Remaining risks and explicit approvals
```

## 4. UX acceptance targets (design hypotheses, not measured results)

| Task | Goal |
|---|---|
| Find a Service, Customer or Appointment | One obvious search in the correct scoped workspace |
| New Service | 2–4 progressive steps, visible branch assignment + pricing review |
| POS normal sale | No unnecessary intermediate modals; financial checks unchanged |
| Employee create | Name/contact + branch + eligible skill first; advanced forms optional |
| Quick report | Common report within one menu, preset date and visible branch |
| Day Close | One clear action from register state, review expected vs counted cash |
| Long lists | 8–12 initial scannable items as a *design target*; pagination or load more, detailed table optional |
| Wrong-branch operations | 0 during test users' structured tasks |
| Visual / a11y | No hidden primary actions, keyboard/RTL/touch validated |

Measure median task completion time, count of errors, training questions, taps/clicks and wrong-branch attempts **before and after**; do not assert a score without a real usability test.

## 5. Merge / deploy gates

- [ ] Requirements and affected modules reviewed by responsible developer.
- [ ] Small scoped PR; no unrelated cleanups or speculative code.
- [ ] Backend build, Admin build, POS build and relevant Flutter checks complete.
- [ ] Targeted unit, integration and SQL tests pass (not just existing smoke tests).
- [ ] Before/after screenshots and role/task click-through attached.
- [ ] All post-change impact matrix rows relevant to this PR checked.
- [ ] SQL schema/data unchanged unless separately approved and backed up.
- [ ] Staging deployed, tested on 3+ roles, multiple branches, Arabic RTL and Windows touch scaling.
- [ ] Finance reconciliation and report parity pass wherever affected.
- [ ] Rollback/feature-toggle plan ready; separate reviewed production deployment.
- [ ] Mark as **Blocked** if any P1 regression or financial uncertainty remains.

**Status:** These tests have not been executed merely by writing this audit. No code was changed in this audit branch.
