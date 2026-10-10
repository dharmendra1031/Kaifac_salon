# Keifac Salon — Enterprise Hardening Tracker (44 Checkpoints)

**Scope:** Admin, POS, ASP.NET Core backend, SQL Server, 9-branch deployment. **Branch:** `development`. **Started:** 2026-10-10.

## Status rules

- **OPEN:** source gap seen; acceptance criteria not met.
- **IN_PROGRESS:** some work implemented, acceptance not yet fully demonstrated.
- **NOT_TESTED:** missing real executable regression.
- **NOT_VERIFIED:** operational/deployment state not verified from repository.
- **REQUIRES_SCOPE / CONDITIONAL:** business decision or old-client migration needed.
- **FIXED:** code implemented, but release not certified.
- **CLOUD_VERIFIED:** exact affected executable cloud checks pass (name test scope).
- **PROD_VERIFIED:** production UAT and operational proof captured.

**Critical:** 4/4 Project CI and 35 mocked-API browser tests passed for commit `148dd0af`, but **are NOT real SQL financial, tenant-isolation, or production tests**. Do not use the live `saloonshams` database for automated testing.

## Tracking table

| ID | Priority | Gap | Status | Acceptance criteria |
|---:|:---:|---|---|
| | | **A — Business, security and financial safety** | | |
| 1 | P1 | Backend API and SQL integration | NOT_TESTED | Isolated SQL environment and API CRUD/negative tests |
| 2 | P1 | POS financial discount refund void retry | NOT_TESTED | Real SQL posting, totals, rollback, replay, duplicate suppression |
| 3 | P1 | Nine-branch data isolation | NOT_TESTED | Adversarial other-branch ID tests return forbidden or not found |
| 4 | P1 | Direct report module enforcement | OPEN | Disabled module denies detail, CSV export and print even via direct URL |
| 5 | P1 | Private customer and employee image access | OPEN | Sensitive uploads never anonymously accessible through public static URLs |
| 6 | P1 | SQL and media backup recovery drill | NOT_VERIFIED | Automated backups and isolated restore proof |
| 7 | P1 | Staged release and rollback | NOT_VERIFIED | Repeatable release artifacts and practiced rollback |
| 8 | P1 | Branch protection and mandatory checks | OPEN | Protected release process enforces review and green checks |
| 9 | P1 | Nine-branch concurrent load testing | NOT_TESTED | Documented POS, appointment and stock contention tests |
| 10 | P1 | KNET/card/cash reconciliation | NOT_TESTED | Settlement, mismatch and cash-close verification |
| | | **B — Business feature completeness** | | |
| 11 | P1 | POS catalog complete paging | OPEN | Browse and search beyond 200 items with consistent totals |
| 12 | P1 | Attached appointment add-on service | OPEN | Atomic invoice, commission and appointment linkage |
| 13 | P1 | Reports catalog completeness | OPEN | 89 setup-required entries either finished or explicitly excluded by scope |
| 14 | P1* | Batch and expiry inventory | REQUIRES_SCOPE | Client-approved per-batch expiry rules and stock tests |
| 15 | P2 | Product Brand Master | OPEN | Salon-scoped brand CRUD and safe product relationship |
| 16 | P2 | Preferred or multiple product suppliers | REQUIRES_SCOPE | Approved mapping model and valid ownership |
| 17 | P2 | Inventory and purchase pagination | OPEN | PO/receipts/suppliers/transfers complete histories |
| 18 | P1* | Loyalty automatic earn/redeem | REQUIRES_SCOPE | Approved earn, reversal, redemption with immutable ledger |
| 19 | P2 | POS catalog search error UX | OPEN | Visible error, retry, never silent stale results |
| 20 | P2 | Legacy GUID to BIGINT migration | CONDITIONAL | Only if client migrates old DB; dry run and restore |
| | | **C — Screen UX and localization** | | |
| 21 | P1 | Every Admin and POS screen UI regression | IN_PROGRESS | Forms, CRUD, errors, responsive, branches and retries covered |
| 22 | P2 | Visual screenshot baselines | NOT_TESTED | Approved snapshots compared against changes |
| 23 | P2 | Tablet and cross-browser coverage | NOT_TESTED | Tablet, Chromium, WebKit and Firefox smoke matrix |
| 24 | P2 | Arabic/Hindi translation completeness | OPEN | No mixed-language POS labels; RTL layouts reviewed |
| 25 | P2 | Accessible UI and keyboard support | NOT_TESTED | Keyboard, focus, contrast and axe checks |
| 26 | P2 | Consistent modal and form patterns | OPEN | Native prompts removed; consistent validation UX |
| 27 | P2 | Branch timezone date handling | OPEN | Correct reports and attendance around timezone midnight |
| 28 | P2 | User management streamlined role UX | IN_PROGRESS | Role/branch clarity and edit type preservation |
| 29 | P2 | Sensitive module changes and preview | OPEN | Branch impact, reauth where needed, audit |
| | | **D — Code quality and test assurance** | | |
| 30 | P1 | Real cloud API and SQL E2E testing | NOT_TESTED | CI launches app and isolated SQL, no production dependency |
| 31 | P2 | Oversized report/admin services | OPEN | Maintainable smaller units without changing behavior |
| 32 | P2 | RDLC CI trigger and regression coverage | OPEN | Renderer executes on query and contract changes |
| 33 | P2 | Package media permission separation | OPEN | Packages image upload governed by packages.manage |
| 34 | P2 | SAST and dependency security scans | NOT_VERIFIED | Frontend and .NET dependency audits, code scanning |
| 35 | P2 | Central operational metrics and logs | NOT_VERIFIED | Correlated errors, tracing and alert dashboards |
| 36 | P2 | JWT browser storage and MFA hardening | NOT_VERIFIED | Reviewed token lifecycle, CSP and session strategy |
| 37 | P2 | Change impact test mapping | NOT_TESTED | Affected feature suites selected from changed paths |
| | | **E — Production operations and handover** | | |
| 38 | P1 | SQL backup policy and restore | NOT_VERIFIED | Documented scheduled backups and restore test |
| 39 | P1 | Coordinated media plus DB disaster recovery | NOT_VERIFIED | Consistent point-in-time file and SQL restore |
| 40 | P1 | Release tagging and rollout approval | NOT_VERIFIED | Reviewed staging release, tag, rollback evidence |
| 41 | P1 | Nine-branch operator UAT | NOT_TESTED | Cashier and manager journeys approved per branch |
| 42 | P2 | Central payment failure alerting | NOT_VERIFIED | Incidents surface and notify operators |
| 43 | P2 | IIS HTTPS SQL least privilege review | NOT_VERIFIED | Host config and adversarial security assessment |
| 44 | P2 | Runbooks manuals and support escalation | IN_PROGRESS | Operational drills, escalation contacts and handoff |

## Evidence baseline

- [Project CI: 4/4 successful](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/37883586532) — build/lint, no dedicated SQL integration.
- [Cloud UI: 35 PASS, 1 expected skip](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/37883586566) — isolated mocked API, not real billing.
- [Old source audit](../quality-tasks/salon-code-audit-2026-10-04.md) and [Readiness master](production-readiness-master.md) contain historical findings; recheck source rather than assuming stale defects persist.

## Change and verification log

| Date | IDs | Commit or files | Evidence | Remaining condition |
|---|---|---|---|
| 2026-10-10 | 1–44 | This tracker | Document commit only | No runtime status upgraded by writing the tracker |

## Batch order

1. #4: Guard reports detail/export/print by the requested report's effective module, include negative tests.
2. #5 and #33: review private file serving and segregate package image permissions.
3. #1, #2, #3, #30: cloud SQL Server plus real authenticated API/financial/branch integration.
4. #21 and #11: critical Admin/POS interactions and catalog completeness.
5. #6–#10 and #38–#44: recovery, performance, protected releases and 9-branch acceptance.

Never mark a gap fixed based on a passing unrelated test. Production DB and VPS stay untouched unless explicitly approved.
