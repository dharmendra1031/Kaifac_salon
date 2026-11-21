# Keifac Salon — Enterprise UX and Multi-Branch Workflow Audit

**Date:** 2026-11-01  
**Source:** `development` (reviewed without changing application code)  
**Audit branch:** `audit/enterprise-ux-deep-20261101`  
**Status:** **Code-backed assessment; NOT a full browser / production UAT certification**

## Goal

Make every user-facing workflow understandable to a first-time cashier, receptionist, branch manager, owner, and accountant without compromising financial correctness, authorization, branch isolation, historical invoices, or auditability.

This is a **documentation-only branch**, not an implementation branch. Do not merge the findings as proof that proposed changes are already implemented.

## Read in order

1. [Detailed findings and evidence](./findings.md) — confirmed code behavior, inferred UX risks, open verification questions, and source references.
2. [Target enterprise information architecture and task flows](./redesign-blueprint.md) — Head Office vs Branch operations, screen layout contracts, service/pricing/appointments/POS/closing workflows.
3. [Prioritized engineering backlog and verification matrix](./implementation-plan.md) — change scope, sequencing, regression cases, rollout gates, acceptance criteria.
4. [Full software screen coverage register](./screen-coverage.md) — every Admin route, POS feature and mobile shell, with runtime verification status.
5. [Usability reassessment](./usability-reassessment.md) — projected usability gain, eight simplifications to prevent redesign-induced confusion, and measurable UAT goals.
6. [10/10 UX Master Plan](./ux-excellence-master-plan.md) — target architecture, all modules and delivery gates.
7. [10/10 Quality Scorecard](./ux-10-scorecard.md) — objective acceptance criteria and safety blockers.
8. [Active implementation work log](./implementation-progress.md) — committed Phase 1 source changes, impacts and precise tests still pending.

**Critical rule:** After *every* UX change, run the relevant cross-feature impact checks in the [post-change impact matrix](./implementation-plan.md#3-post-change-impact-matrix-do-not-skip). A visual improvement or green build alone is not completion; downstream billing, appointment, staff, reports, branch context and historical data must remain correct.

## Scope inspected

| Surface | Material reviewed | Evidence limitation |
|---|---|---|
| Admin Web | Navigation/routes, authentication, dashboard, services, prices/packages, employees, appointments, customers, attendance, products, inventory, commissions, payroll, reports, administration, membership, loyalty | Source review + **one** previously observed logged-in Services screen; not full interactive browser tour |
| POS Web | Shell, service catalog, cart, checkout coordination, payments, invoices, held bills, cash register, operational tools | Source review; no end-to-end touch-screen session in this audit |
| API/SQL-facing code | Service/branch availability, pricing overrides, appointment selection/validation, POS quote/catalog validation | Source review; no production SQL reads/writes |
| Owner App | Login/root and dashboard structure | Source review; no device rendering |
| Customer App | Home, bookings, offers and profile shell | Source review; no device rendering |
| CI | Existing PR/CI results and prior code audit context | Build/smoke success does not prove usability or all workflows |

## Critical conclusions

1. **Organization context and location context are not clearly separated in Admin.** Multiple pages independently track branch filters. Sidebar switch is an authorization/session change, while a page-level branch filter is a view preference. The current UI does not consistently communicate that distinction.
2. **Service catalog price is not the effective branch price.** Admin service list renders base `service.price`; POS resolves effective branch overrides. A branch-filtered list can therefore show a different price than the branch POS with no explanation.
3. **Appointment services do not consistently enforce branch availability.** The service-options query, BuildPlan query and slot candidate query need consistent branch checks. A separate draft PR #33 fixes some appointment validation paths, **not the entire service-options flow**.
4. **Service creation is restricted to one branch in the `development` source** while domain schema/branch mappings support multi-branch. Multi-branch change exists in separate **draft PR #33**; do not conflate draft and deployed behavior.
5. **Branch prices are managed through a separate packages workspace** and both sidebar labels link to the same URL with package-first default, creating additional navigation and context ambiguity.
6. POS is substantially more modular and transaction-aware than the Admin navigation suggests; simplify the interaction layer without bypassing stock, register, permissions, totals, refund or idempotency protections.

## Evidence grading

- **C (Confirmed code fact):** Directly visible in the `development` file/lines referenced. Does not imply a runtime failure has been reproduced.
- **R (Reasoned risk):** Plausible bad user experience from multiple code facts; reproduce with browser + API before calling it a production bug.
- **D (Design improvement):** Proposed UX direction, not a defect.
- **V (Verification pending):** Needs live interaction, accessibility/device testing, backend test fixtures or product-policy decision.

Severity represents potential user/business impact, not proof of exploit or production outage.

## Non-negotiable invariants

- SQL primary keys and new identifiers remain numeric auto-increment; **no UUID/GUID migration**.
- An authenticated user's permitted salon and branches remain enforced at the backend; never infer authorization from hidden controls.
- A transactional POS sale always has one explicit branch, POS, cashier, immutable posted invoice amounts, valid payments, and idempotent completion/retry.
- Branch-specific price overrides do not rewrite already posted invoices.
- Existing migrations and the recent go-live invoice cleanup must not be rerun as part of UX work.
- Future UX work starts in isolated PRs, never directly on production or by force-merging PR #33.

## Preferred design principle

**One workspace → one explicit operating scope → one primary task → essential fields only → review & save → details on demand.**

Use compact searchable lists/cards for day-to-day discovery; retain detailed, accessible tables for reports, reconciliation, exports, inventory movements and payroll audits.

## Review before implementation

This audit is a decision framework. Validate each P0/P1 hypothesis using the exact test matrix in `implementation-plan.md`, record screenshots for 1440px desktop, 1280×853 Windows scaling, 390px mobile, touch, and Arabic RTL, then scope small implementation PRs.

**Baseline PR reference:** [#33 — multi-branch service assignment (draft)](https://github.com/dharmendra1031/Kaifac_salon/pull/33). This audit is separate and deliberately makes no app code changes.
