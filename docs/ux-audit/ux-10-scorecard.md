# Keifac Salon — Evidence-based 10/10 UX Scorecard

**Purpose:** Objective, repeatable evaluation of the 10/10 target after implementation. This file **does not** score the current product, certify WCAG, or claim that any future design is already good.

**Rating:** 10 dimensions × up to 10 points each = 100 points (divide by 10 for a score out of 10). Each dimension has exactly five binary evidence criteria worth 2 points each. A criterion is worth 2 ONLY when evidence covers the specified scopes and no blocking exception is found. Otherwise 0. Record evidence URL. **No estimated/partial credit**.

**Important:** A perfect 100/100 is **necessary but not sufficient** for a release claim: all hard gates below must pass. A failure blocks release regardless of points. This is a project-defined quality rubric, not a scientifically universal UX rating.

## 1. Score categories and pass evidence (2 points per check)

### D1 — Branch context and correctness (10)
- [ ] D1.1 Scope always shows “Working in” location vs “Viewing” filter clearly for Admin/POS/report.
- [ ] D1.2 105→109 branch switching updates or intentionally labels local views correctly (Dashboard, Appointments, Services, Inventory, Reports).
- [ ] D1.3 Every branch-scoped write is forced to explicit authorized branch at API and UI.
- [ ] D1.4 Dirty edit/switch handling offers stay/discard/save appropriately; financial lock preserved.
- [ ] D1.5 Multi-tab, slow API response, local timezone and permission changes cannot show misleading context.

### D2 — Navigation and findability (10)
- [ ] D2.1 Role-appropriate landing and task-first actions tested for all required personas.
- [ ] D2.2 One clear route to every routine task; deep links and browser back/forward work.
- [ ] D2.3 Search labels match actual behavior: navigation search vs record search; useful no-results feedback.
- [ ] D2.4 No duplicate menu routes landing in wrong tab; readable breadcrumbs and current location.
- [ ] D2.5 Untrained users reach the right task without relying on a guide in UAT.

### D3 — Service/catalog/pricing clarity (10)
- [ ] D3.1 One service may map to multiple permitted branches without duplicate master ID generation.
- [ ] D3.2 Default price, branch effective price and override source are explicit and agree with POS/appointment.
- [ ] D3.3 Name collisions, unassigned pricing, inactive service, and time-valid rules are correctly handled.
- [ ] D3.4 Change impact across inherited branches, future bookings and staff is displayed; past invoices unchanged.
- [ ] D3.5 Compact service discovery is fast with 500+ records; details/advanced configuration available.

### D4 — Employee, appointment and customer tasks (10)
- [ ] D4.1 Employee create is understandable with short essential flow and correct branch/skill mapping.
- [ ] D4.2 Booking lists only assigned branch services and eligible/available staff.
- [ ] D4.3 Appointment create/edit/reschedule/cancel conflict checks pass with actual DB data.
- [ ] D4.4 Receptionist can find customer and complete check-in, appointment and POS handoff without duplicate entry.
- [ ] D4.5 Search, history, membership, loyalty and customer permissions remain correct after navigation changes.

### D5 — POS speed and integrity (10)
- [ ] D5.1 Service/product find and employee assignment are quick and attribution is unambiguous.
- [ ] D5.2 Whole Cash/KNET/WAMD and Split paths show understandable totals and use correct precision.
- [ ] D5.3 Hold/restore, discounts, invoice history, return/void and print survive redesigned UI.
- [ ] D5.4 Double-submit, timeout, retry, late 409 and branch switching cannot create double invoices.
- [ ] D5.5 Cashier UAT median normal transaction time/clicks improve from measured baseline without error-rate increase.

### D6 — Finance, register, inventory and reports (10)
- [ ] D6.1 Register open/close and variance approval are obvious and reconcile to posted cash movements.
- [ ] D6.2 Day Closing branch, POS, cashier, business date and selected session are truthful in preview/print.
- [ ] D6.3 PO→receipt→transfer→adjustment→POS/return stock flows reconcile; no master-edit-as-transaction.
- [ ] D6.4 Report/CSV/RDLC/PDF data use same exact scope/date/amounts; stale content not shown.
- [ ] D6.5 Payroll/commissions have exception-first summaries; approval and audit history remain intact.

### D7 — Simplicity and visual hierarchy (10)
- [ ] D7.1 Each daily screen has one obvious primary action, short explanation and visible status.
- [ ] D7.2 Routine screen displays only essential columns and filters; advanced details available on demand.
- [ ] D7.3 No mandatory long wizard for basic record creation; advanced setup remains accessible.
- [ ] D7.4 Error, empty, success, loading, read-only and conflict states show actionable next step.
- [ ] D7.5 Untrained users describe what screen does and what next action to take without coaching.

### D8 — Accessibility, localization and responsive UI (10)
- [ ] D8.1 WCAG 2.2 AA target assessed with automated and manual screen-reader/keyboard evidence.
- [ ] D8.2 1280×853 Windows touch and 1920×1280, 1440 desktop, tablet and 390px phone pass flows.
- [ ] D8.3 Arabic RTL layout, numerals and KWD decimals; English and supported Hindi text pass localization UAT.
- [ ] D8.4 All modals, tables, tablists, forms and status messages have correct accessible semantics and focus.
- [ ] D8.5 Critical touch controls, hover/focus, zoom, scroll and print are discoverable and usable.

### D9 — Reliability, errors and performance (10)
- [ ] D9.1 No wrong-branch/salon data leakage via UI/API, forged URL or role change.
- [ ] D9.2 Successful save gives truthful confirmation; failed save retains draft, focused errors and retry.
- [ ] D9.3 No unresolved stale-request, duplicate action, concurrent-write or idempotency incident in tested journeys.
- [ ] D9.4 Performance measured on realistic seeded data; no loading/performance usability blockers in common tasks.
- [ ] D9.5 Diagnostics and support recovery identify failing workflow without exposing secrets/customer data.

### D10 — Learnability, evidence and sustainable release (10)
- [ ] D10.1 Baseline time/click/error measurements collected per persona; post-change improvements demonstrated.
- [ ] D10.2 At least five independent, non-builder participants per frontline role test multiple scenarios; no verbal prompting in first-attempt tasks.
- [ ] D10.3 ≥95% untrained first-attempt success across sampled noncritical tasks; 100% correct completion for critical finance/branch tasks tested.
- [ ] D10.4 All changed modules have reproducible browser E2E + targeted integration and cross-feature regression checks.
- [ ] D10.5 Staging signoff, role/branch pilot, rollback proof and structured feedback support continuous releases.

## 2. Hard blockers (any one means score cannot be reported as release-ready 10/10)

- Open **P0 or P1** involving wrong-branch writes, lost unsaved data, denied permissions bypassed, service offered in wrong branch, wrong pricing, incorrect tax/discount, duplicate invoice or cash discrepancy.
- Core Admin/POS/Backend/SQL E2E critical path fails or is untested.
- Financial report/print totals do not reconcile; historical invoices silently repriced.
- Payment completion uncertain but UI permits unsafe session switch/new duplicate request.
- Customer/employee data exposed outside granted salon/branch scope.
- Unresolved accessibility blocker on a core task or real role unable to finish task without a workaround.
- Significant failing CI/test suite with untriaged root cause. Do not mark unrelated failures PASS.
- Feature requires uncontrolled production database mutation, destructive reset, or no rollback plan.
- Pending core UI browser/device coverage; screenshots only or unit tests only cannot pass the relevant criteria.

## 3. Baseline measurement protocol

**Test system:** isolated test SQL Server database, deterministic business data, known branches A(105)/B(109) as illustrative IDs where valid, one admin owner, branch manager, cashier, receptionist, accountant and optional employee/customer app role. No live VPS destructive operations. Measure normal network and an intentionally slow/unstable network.

**Core scenarios (minimum):**
1. New cashier: login, verify branch/POS/register, sell one Haircut for exact Cash, print.
2. Split Payment with discount and retry after transient network error.
3. Receptionist: customer search, new appointment and reschedule with eligible barber.
4. Manager: add service once to 3 branches with distinct effective prices and check POS.
5. Manager: create employee with branch/skills and verify booking/POS assignment.
6. Manager: receive stock, transfer, verify balances after POS product sale.
7. Accountant: Day Closing, count cash, approve variance and print.
8. Owner: compare branches, find Daily Sales, inspect actual branch price vs POS, export.
9. Permission edge: limited manager tries another branch or global service edit.
10. Multiple locales/screens: Arabic RTL, 1280×853 touch and narrow phone.

**Collect:** success on first attempt, wrong-branch/price mistakes, median/p95 clicks and completion time, help questions, backtracks, misclicks, abandonment, error recovery, perceived confidence (1–5), accessibility issues and performance times.

**Participants:** Prefer 5–8 independent people per relevant frontline role, at least two proficiency levels; include practical Kuwait/POS users when possible. The thresholds are internal goals, not statistically universal guarantees.

**Evidence record:**
| Test ID | Role / branch | Before | After | First-try success | Errors / help | Screenshots + build/commit | Status |
|---|---|---|---|---|---|---|---|
| Example T01 | Manager / 105→109 | NOT MEASURED | NOT MEASURED | NOT TESTED | NOT TESTED | link pending | OPEN |

Do not enter imaginary results.

## 4. Current status

| Category | Score | Evidence |
|---|---|---|
| D1–D10 | **NOT SCORED** | Audit and proposed design exist; no before/after end-user measurement |
| Hard gates | **OPEN** | Regression tests are written but not executed by the documentation work |
| Overall 10/10 | **NOT ACHIEVED / NOT VERIFIED** | Must implement + validate |

The earlier rough 5.5/10 and potential 8.5/10 were illustrative subjective assessments; neither was a measured product result. **No false 10/10 promises.**

## 5. Reviewer signoff and regression impact

Every implementation PR links:
- [Master plan](./ux-excellence-master-plan.md).
- [Code findings](./findings.md).
- [42 scenario baseline](./implementation-plan.md).
- [Affected app screen register](./screen-coverage.md).
- Before/after evidence of relevant D1–D10 criteria.
- Status of all cross-feature impact matrix dependencies.

Signoff needs development reviewer + role owner/UAT reviewer for relevant task + financial reviewer for affected money workflows. Approval means evidence was reviewed, not simply a green build.

## References

- W3C WCAG 2.2 Recommendation — https://www.w3.org/TR/WCAG22/
- Nielsen Norman Group, ten usability heuristics — https://www.nngroup.com/articles/ten-usability-heuristics/
