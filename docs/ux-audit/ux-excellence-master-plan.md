# Keifac Salon — 10/10 Enterprise Usability Master Plan

**Date:** 2026-11-01  
**Branch:** audit/enterprise-ux-deep-20261101  
**Source baseline:** development (code review + audit documents; not a verified end-user benchmark)  
**Goal:** Make the product immediately understandable for every authorized salon role while preserving enterprise-grade data correctness and financial safety.

**Status:** PLAN ONLY. The audit branch contains documentation. The 10/10 outcome is **not achieved**, and a perfect score cannot be guaranteed without implementing and measuring it.

## Executive decision

Keep the existing React Admin, React POS, ASP.NET Core, SQL Server, RDLC and Flutter foundations. Do not rewrite the app. Create a single, consistent task-first experience for Head Office, branch manager, receptionist, cashier, accountant, employee, and customer. Use progressive disclosure instead of mandatory wizards and endless tables.

**The first release is about correctness, not aesthetics:** remove ambiguity around operating vs viewing branch, effective service price, service eligibility and permission. An attractive dashboard that can silently show or act on the wrong branch is not enterprise-ready.

**Release order:** Verify baseline → repair cross-module P1 defects → install shared workspace/navigation + design system → simplify daily task flows → simplify secondary modules → full accessibility/performance/localization and real-user UAT → staged rollout and monitoring.

## 1. Define 10/10 unambiguously

A theoretical perfect interface for every person does not exist. For this project, **10/10 is a product-specific acceptance score** given only when all ten quality dimensions pass objective criteria, **and every hard safety gate passes**. No unverified or untested screen earns a pass.

The [10-point rubric](./ux-10-scorecard.md) has ten equally weighted dimensions (0–10 each), 100 points total. Report both the total and the hard-gate state. Example: 94/100 with a failed cash reconciliation test is **BLOCKED**, not 9.4/10. A claim of 10/10 is reserved for 100/100 with evidence; publish observed results, not an aspirational number.

Initial 5.5/10 and projected 8.5/10 values discussed previously were **opinions, not instrumented measurements**. First establish actual baseline.

## 2. User journeys: one job, one obvious starting point

| Persona | Opens at | Primary tasks on landing | Advanced actions, but not daily clutter |
|---|---|---|---|
| Owner / business leader | Head Office Overview | Compare branches, urgent alerts, sales, collections | Global config, analytics, approvals |
| Super Admin | Setup & Control | Create/activate branch, manage people/access, catalog | Module settings, audit/technical config |
| Branch Manager | Branch Today | Arrivals, staffing, register, low stock, pending approvals | Branch reports, corrections, schedule |
| Receptionist | Today's Appointments | Book, walk-in, check in, find customer | Week planning, advanced filters |
| Cashier | POS Sale | Add service/product, collect payment, print | Refund/void, split payment, history |
| Barber / employee | My Work | My appointments, services, shift | Advanced settings only when authorized |
| Accountant | Finance Work Queue | Reconcile cash/payment, review exceptions, approve settlements | Full ledgers, exports, payroll history |
| Customer | Customer Home | Book, reschedule/cancel, upcoming visit | Loyalty, offers, profile |

Users with overlapping roles may switch to additional authorized workspaces. Do **not** infer all permissions from a displayed role title.

**Default destination:** Determine from permissions + last authorized location, not a mandatory scope selection each login. Never land a cashier in Head Office controls.

## 3. Mandatory scope contract

There are three different concepts and the UI must not conflate them:

1. **Authenticated scope**: Salon and branches the user may access; server enforced.
2. **Operating scope**: Head Office or one specific branch where a transactional action can happen.
3. **Viewing filter**: Selected branch(es), period and status for read-only lists/reports.

**Rules:**
- Header clearly shows: “Working in: Main Branch / POS 01” or “Head Office — All Authorized Branches”.
- Lists/reports with different filtering explicitly show “Viewing: Branch 109” and current date range. If a dashboard intentionally views a branch other than operating branch, label both.
- New invoice, appointment, inventory adjustment, payroll mutation or cash register operation must use an explicit authorized branch; “All Branches” is never a write destination.
- On operating-branch switch, page filters must update or an explicit cross-branch viewing state must be retained with a visible explanation. No stale old-branch records.
- Switching with dirty form shows Save / Discard / Stay (or Stay when save unavailable). Pending financial completion blocks switching until transaction status is resolved.
- Use branch-local business date/timezone and correct currency decimals (e.g. 3 for KWD).
- No new UUID/GUIDs. Retain numeric auto-increment IDs, stable invoice numbers, branch FKs and historical immutable financial amounts.

## 4. The shared UX design system — before mass redesign

Build or extend existing components and tokens. Use current AdminSystem and POS component ownership; keep names simple and developer-readable.

### 4.1 Screen layout contract

- Persistent workspace/scope indicator and breadcrumb.
- One clear page title, optional short guidance and **one primary action**.
- One contextual search; one or two frequent filters; “More filters” for the rest.
- Compact records (3–4 salient fields) with status and one open action. Show details in an accessible drawer or full detail route.
- Action buttons consistently named: Create, Save, Cancel, View, Assign, Deactivate, Approve, Refund, Close Register.
- Dangerous action uses context-rich confirm: item + branch + impact + reason as appropriate.
- Form saves retain drafts on error, focus invalid fields, show specific correction, and show success with affected record and clear next step.
- Financial actions include explicit Review: amount, currency, branch, method, customer/employee and irreversible effects.
- Existing tables remain in detailed finance, exports, audit logs, stock movements and payroll—not on the default daily landing.
- Compact lists for large data sets require server search/pagination/virtualization; do not render hundreds of large cards. On mobile show vertically scannable rows.
- Dense technical fields (internal code, audit IDs, advanced options) stay discoverable in details, never masquerade as counts.

### 4.2 Core reusable components

| Component (proposed) | Responsibility | Never do |
|---|---|---|
| WorkspaceScopePicker | Authorized Head Office / Branch switching | Grant permissions |
| ScopeIndicator | Operating scope vs Viewing filter | Hide mismatches |
| TaskHome | 3–6 role-specific tasks + exceptions | Duplicate master backend |
| CompactList + RecordDrawer | Fast search, condensed row, detail | Silently modify record |
| AdvancedFilters | Optional filters, Reset, active chips | Alter operating scope |
| DirtyFormGuard | Save / Discard / Stay | Autosave invalid data |
| PriceBreakdown | Base/effective/source/effective dates | Recalculate posted invoice |
| WorkflowReview | Exact scope and downstream impact | Bypass backend checks |
| FinancialConfirm | Amount, method, register, warnings | Initiate duplicate payment |
| ActionFeedback | Specific error, retry, success link | Display false success |
| EmptyState | Next action + permission-aware explanation | Make inaccessible features seem missing |

Extend existing shared React components instead of importing a new library unless validated need; avoid large-scale CSS rewrites.

### 4.3 Accessibility and languages

- **Target WCAG 2.2 AA** as product quality goal; requires automated checks and real keyboard/screen-reader tests. W3C: https://www.w3.org/TR/WCAG22/
- Touch targets target ~44×44 CSS px for frequently used POS controls; WCAG 2.2 AA 2.5.8 minimum is 24×24 CSS px subject to exceptions.
- Keyboard focus visible and not obscured; Escape and focus return on dialog close; semantic tables/tablists, labeled inputs, informative error focus.
- Test English, Arabic with genuine RTL mirroring, and Hindi where supported. Avoid hard-coded English in critical POS cash flows.
- Date format and timezone clear; KWD precision 3 decimal digits; aligned numeric totals, appropriate RTL direction for numbers.
- Test 1920×1280 touch, 1280×853 Windows scaling, 1440px desktop, tablet, 390px phone, text zoom and print.
- Reference heuristics: Nielsen Norman Group visibility, consistency, recognition over recall, error prevention and recovery: https://www.nngroup.com/articles/ten-usability-heuristics/

## 5. Complete screen-by-screen redesign

### 5.1 Admin navigation & dashboard

**Current friction:** Dense feature-first sidebar; Head Office vs Branch context implicit; Dashboard/other pages can retain local branch filters across sidebar switch.

**New:** Header switcher → role-based Today or Business Overview. Owner sees branch ranking, sales/collections, anomaly cards, pending approvals and short actionable alerts; manager sees arrivals, staff, open register, stock alerts and closures. Quick drill-down navigates to *already filtered* source screen with truthful scope.

**Preserve:** Existing routes/deep links, authorized permission checks, branch time zones, reporting totals.

**Acceptance:** Browser change 105→109 cannot leave an unlabeled 105 dashboard; navigation search is named “Go to page”; menu “Branch Service Prices” opens pricing tab.

### 5.2 Service & Category Management

**New default:** Search services, category chip (optional), branch viewing label, compact list with name/category/effective price or “Varies”, assignment count and status. Category master in secondary view.

**One-record editor:** Name, category, duration, default price, branches (checkbox / Select all shown), Save. Optional branch overrides/advanced bilingual details/images. On edit show the affected branches and price inheritance; warn before a global master change. Under “Details”: Overview, Branches, Pricing, Staff, History.

**Guard:** Same-name conflicts per business policy; never auto-merge previously posted duplicate service IDs. Service removal with future appointments requires an impact decision. A local manager only edits assigned branch price unless explicitly granted shared-master authority.

**Acceptance:** One service ID may serve many permitted branches; price displayed equals effective current branch price; service assigned only to branch A cannot be quoted/booked in B; historical invoices unchanged.

### 5.3 Employee / Skills / Availability / Shifts

**New default:** Employee compact directory by branch with photo/name/status/primary job; add employee starts essentials (name/contact → branches → eligible services), advanced schedule/availability/shifts on employee details.

**Guard:** Branch skill mapping, booking eligibility, custom duration, compensation/commission and existing appointments remain intact. A service cannot be assigned as a bookable skill where no eligible branch mapping exists.

**Acceptance:** New employee added without reading a full multipanel page; incorrect branch/service eligibility blocked before save and explained in human terms.

### 5.4 Appointments & Reception

**New default:** Today timeline grouped by employees, Now/Next/Pending states and New Booking action; list/week calendar in secondary views.

**Booking flow:** Customer (existing/walk-in) → valid services for branch → qualified/available staff → actual slots → review duration/price/date → Confirm. Show business-local timezone/date, conflict explanation and next available alternatives.

**Guard:** API service options, slot candidate, create/update/reschedule all use same branch eligibility; server wins on time conflicts; don't create duplicate appointments on network retry.

**Acceptance:** No branch A-only service appears in B options; receptionist completes booking without discovering hidden advanced filters.

### 5.5 Customers / Membership / Loyalty

**New:** One customer search by name/mobile; customer detail has Visits, Bookings, Invoices, Benefits, Membership. Show active membership and loyalty balance with clear actions and permission-aware links. Avoid separate searches for the same customer ID when drilling into benefits.

**Guard:** Correct customer identity, data visibility, loyalty ledger and paid entitlements; no leaked customer data across salons/branches.

### 5.6 POS Catalog, Staff Selection & Cart

**New:** Full-screen daily task: current Branch / POS / Cashier / Register status; service search/categories → eligible staff inline (one eligible employee can be offered as a clear editable default) → cart. Keep Hold, Discount, Customer, History easy to reach.

**Guard:** Backend quote and posting validate service assignment and employee eligibility; neither employee attribution nor financial amounts may be silently guessed.

**Acceptance:** Routine service added with fewer interruptions, no unknown employee or unassigned service posted. Held bill restores staff/customer/discount state.

### 5.7 POS Payments / Refunds / Cash Register / Day Closing

**New:** Default full Cash/KNET/WAMD simple pay; “Split payment” opens the detailed multi-method form. Show final total, method, tender/change or reference and explicit Confirm. Completion displays invoice number, Print, New Sale.

**Register:** Direct Open Register / Close Register status in POS. Closing guided as expected cash components → declared cash → variance/explanation → approval → receipt/reprint. Register close and business Day Closing report are clearly distinguished.

**Guard:** Split math, tax/discount, KWD precision, payment sequence uniqueness, idempotent uncertain-submit handling, variance approval, cashier/POS/branch ownership, refundable amount and inventory return effects. Never hard-code assumed cash expense into closing.

**Acceptance:** Same payment/refund/posting result before/after UI. Exact match with invoice, printer PDF and report.

### 5.8 Products, Inventory, Purchasing

**New:** Product master short editor; Stock overview shows low stock, balance and 4 task actions: Receive, Transfer, Adjust, Find. Draft→Order→Receipt and Draft→Dispatch→Receive stages clear. Supplier list and barcode labels second-level.

**Guard:** Product price overrides and inventory movements remain separate; stock movement require authorized source/destination branch, quantities and reason; no silent data mutation in detail views.

**Acceptance:** Posted stock balances reconcile with goods receipts/transfers/POS sale/returns on isolated SQL.

### 5.9 Reports, Payroll, Commissions, Finance

**New Reports Home:** Quick Reports (Daily Sales, Day Closing, Collections, Branch, Staff). Simple Today/Yesterday/This Month + scope picker; summary/graph first, details and PDF/CSV on demand.

**Payroll:** Period → Generate → Review exceptions → Approve → Settle. **Commission:** earnings overview then rules. Finance: collections, payment reconciliation, refunds/voids and cash discrepancies.

**Guard:** Report filters invalidate prior data; exported/printed figures reconcile to same scoped API snapshot; RDLC dataset and Arabic/English print layout preserved; payroll and commissions need versioning/audit approval.

**Acceptance:** Select different branch/report → no stale rows; no mismatched totals or incorrect day boundary.

### 5.10 Administration, Setup and Role/Module Security

**New:** Separate “People & Access” (users, roles, permissions) from “Business Settings” (tax, payments, language, modules) and “Branches” (location creation/readiness). Guided checklist: Create Branch → POS/Payments → Catalog assignment → Staff → Open Register readiness.

**Guard:** Scoped backend rights on every endpoint, readonly context and direct URLs, unique numeric identity, module gating and review of consequences before deactivation.

**Acceptance:** New branch cannot appear “ready” if it lacks an approved payment method, service catalog or required staff/register setup (when modules enabled); no privilege bypass via hidden menus.

### 5.11 Owner and Customer Flutter Apps

**Owner:** Keep dashboard; add authorized all-branch comparison, exceptions and short drilldowns. Don't rebuild whole Admin UI into the mobile app.

**Customer:** Keep Home, Bookings, Offers, More; streamline Book/Book Again/Upcoming/Reschedule/Cancel. Appointment price, branch, chosen employee and time must match backend; handle unavailable slot clearly.

**Acceptance:** API contract changes made for Admin do not break Flutter booking or owner aggregation; device/i18n flows verified.

## 6. Ordered engineering phases (not a time promise)

| Phase | Goal | Deliverables | Release gate |
|---|---|---|---|
| 0 — Baseline | Measure current user experience | Real role fixtures; all screen captures; click/time/error baseline; automated browser test harness | Reproducible baseline, first risk ledger signed |
| 1 — Correctness P1 | Eliminate wrong context and misleading price | Scope sync, dirty guard, appointment branch eligibility, price override assignment validation, effective-price preview | Cross-branch, pricing, booking, SQL tests PASS |
| 2 — Shared UX shell | One consistent navigation & page pattern | Head Office/Branch workspace, role-aware task home, common indicators, standard search/filters/drawers | All legacy routes/permissions & navigation tests PASS |
| 3 — Catalog & People | Simplify masters without losing branch rules | Services/Category/Pricing, Employees/Skills, Products master | Full POS/appointment/staff/price regression PASS |
| 4 — Front Desk | Make reception/checkout effortless | Today appointments, customer lookup, POS catalog/cart, held bill | Booking and POS sale/refund/held E2E PASS |
| 5 — Closing & Finance | Make money workflows obvious | Payments, register, day closing, payroll/commissions, report home | Exact receipts/reconciliation/prints/audit parity PASS |
| 6 — Inventory/Setup | Simplify infrequent but critical tasks | Stock task home, purchase/transfer stages, branch readiness, role settings | SQL stock/accounting/permissions PASS |
| 7 — Localization/Polish | Production-quality accessibility & responsiveness | WCAG 2.2 AA remediation, Hindi/English/Arabic, touch/RTL, performance | Real-device/keyboard/screen-reader evidence |
| 8 — UAT & Rollout | Prove 10/10 rubric with real users | Role-based task observations, dashboard + feature flag, staging/pilot, support docs | All scorecard hard gates + production rollback ready |
| 9 — Continuous tuning | Retain quality as software grows | Monthly UX checks, regression suite, support feedback, performance budgets | No critical UX/security/finance regressions across releases |

**Phase 1 is a prerequisite for future cosmetic/navigation rollout.** Every PR touches only one coherent workflow and uses a documented impact matrix.

## 7. Engineering implementation map

| Change family | Likely source owners (verify on edit) | Consumers to re-test |
|---|---|---|
| Scope / navigation | admin/src/app/AdminShell.tsx, AuthProvider.tsx, App.tsx, DashboardPage, AppointmentsPage, InventoryPurchasePage | All Admin views, tokens/permissions, POS switch, drafts |
| Services / pricing | ServicesPage.tsx, ServiceForm.tsx, ServiceManagementService.cs, BranchServicePriceForm.tsx, ServicePackageManagementService.cs | POS catalog, price quote, appointments, employee skills, reports |
| Appointments | AppointmentSchedulingService.cs, AppointmentAvailabilityService.cs, AppointmentsPage.tsx | Employee availability, customer, POS attachment, price |
| POS | pos/src/features/catalog, cart, payments, register, tools, checkout | Finance, invoice/return, stock, cash close, print |
| Inventory / Products | admin/src/features/products, inventory; Inventory services | POS stock, returns, costing, purchase lifecycle |
| Reports / Finance | ReportsPage.tsx, report services, RDLC/PDF, PayrollPage, CommissionsPage | Money totals, permissions, date/branch scope |
| Shared UI | admin/src/shared/AdminSystem.tsx, shared style/layout and POS CSS | All routes, touch/RTL, a11y, print |
| Mobile | apps/salon_owner, apps/salon_customer | Backend contracts and booking/pricing |

**Draft PR #33:** Multi-branch service patch exists separately. Review, rebase/resolve and test it as part of Phase 1/3; do not blindly cherry-pick or assume merged.

## 8. Engineering rules to avoid regression

1. Before edit: read current file/flow, write expected behavior + all consumers. Never replace the whole module without necessity.
2. Update only the smallest relevant files; prefer existing services/components and developer-standard naming.
3. Never mutate numeric IDs or reindex live invoices. No unwanted SQL table deletion/reseed, new GUIDs, or historical invoice repricing.
4. Write a test that reproduces the bug **before** fixing whenever possible.
5. Keep UI and API validation consistent; never rely on client-side guard for security.
6. Introduce new fields/API only when needed; make old clients backwards compatible until verified.
7. Price calculations, branch-local dates, currency formatting and payment rounding need **a single authoritative backend rule**; UI only displays.
8. For each new screen/changed shared component, add role, branch, locale and responsive screenshot assertions.
9. Run Admin, POS, backend, SQL/API, Flutter and report tests for every affected change family. Red CI cannot be called PASS because an unrelated job failed; classify/resolve the cause.
10. Always attach rollback plan. Prefer feature flags for major navigation changes and staged roles/branches rather than one all-at-once deployment.

## 9. Existing tooling and test coverage gap

Verified from development:
- Admin npm scripts: **npm run check**, **npm run test:unit**, **npm run build**, format checks.
- POS npm scripts: **npm run check** (includes format:check), **npm run test:unit**, **npm run build**.
- Project PowerShell verification: scripts/verify-development.ps1 performs backend restore/build and Admin/POS checks/unit tests plus optional Flutter build, and **explicitly warns automated Playwright suites are not yet configured**.
- Backend solution documented as backend/Salon.sln.

**Gap to close for 10/10:** Add deterministic Admin/POS Playwright E2E, screenshots, accessibility automation + manual AT, seeded non-production SQL integration, representative role/branch fixtures, print/PDF golden comparisons, Flutter integration/device smoke. Existing builds and partial SQL smoke are not enough.

## 10. Test strategy and quality gates

The existing [42-scenario regression list](./implementation-plan.md#2-full-end-to-end-regression-cases) is the minimum dependency test baseline. Extend it with business-local cross-midnight, role switches, cross-tab drafts, failed network retry, 500+ services/search scaling, Arabic RTL, 1280x853 Windows touch and accessibility.

### PR-level required proof

- BEFORE/AFTER screenshot or exact interaction notes for affected screens.
- What changed, what did not change, and all affected modules.
- Matched change-impact matrix rows from implementation-plan.md.
- Backend + Admin + POS tests relevant to changed surface; SQL fixture tests for branch/pricing/financial changes.
- Critical tasks verified via automation + manual smoke, including empty/error/read-only states.
- Rollback instructions, link to source commit and named reviewer.
- Status: PASS, FAIL, BLOCKED, NOT TESTED, never presumed.

### Organization release gates

- **G1:** No unresolved P0/P1 data loss, wrong-branch write, bypassed authorization, double invoice, wrong financial amount or staff/appointment invalid assignment.
- **G2:** All required role-specific end-to-end critical journeys PASS on staging seeded DB.
- **G3:** Customer/Owner app shared API compatibility PASS where contracts change.
- **G4:** Report/print parity PASS for financial-impacting changes.
- **G5:** WCAG 2.2 AA target evaluated with evidence, keyboard and screen-reader blocker-free.
- **G6:** English/Arabic RTL and touch screen core flows PASS; Hindi where feature claims support.
- **G7:** Actual user task success, confusion and time targets measured against baseline.
- **G8:** Production backup, low-risk rollout and tested rollback path approved.

Block 10/10 rating if any critical gate fails, even if visual appearance is polished.

## 11. Usability pilot / production rollout

1. Take screenshots, screen recordings (with test data), role-specific baseline task metrics using staging, not personal data from live.
2. Resolve correctness P1 tickets in small PRs. Add E2E tests before/alongside changes, not afterward.
3. Run a controlled prototype/UAT on staging with staff who did not implement the UI.
4. Release new navigation as controlled feature flag/pilot for selected *test branches* and roles, preserving old route compatibility and rollback.
5. Observe failed tasks and support tickets, not just crashes.
6. Broaden after scorecard gates pass; keep the original POS financial path available for rollback during staged transition.
7. Ensure final production changes to app/API/database are separately reviewed; audit documentation is not a deployment instruction.

## 12. Definition of complete

A phase/feature is DONE only when:
- The right person sees the right workspace and branch and always knows the next action.
- All business rules, financial totals, permissions, historical records and linked workflows behave correctly.
- Screens are easy on desktop/touch/mobile, accessible and localized.
- Errors are intelligible and recoverable.
- Relevant automated + manual + cross-feature regression tests are PASS.
- Actual untrained users can perform the target job and scorecard thresholds are met.
- The change is documented, reviewed, deployed safely and reversible.

**Current state:** A documented roadmap and code audit, NOT the completed UX redesign. Next operational step is Phase 0 baseline/UAT setup followed by Phase 1 correctness, without touching live SQL until separate approval and backup.

## Supporting audit documents

- [Code-backed findings](./findings.md): 25 findings.
- [Existing implementation and 42 regression scenarios](./implementation-plan.md).
- [Target flows](./redesign-blueprint.md).
- [First/second pass usability assessment](./usability-reassessment.md).
- [Screen and role coverage](./screen-coverage.md).
- [Objective 10/10 scorecard](./ux-10-scorecard.md).
