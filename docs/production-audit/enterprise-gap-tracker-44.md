# Keifac Salon — Enterprise Gap Tracker (44 checkpoints)

**Branch:** `development` · **Created:** 2026-10-10 · **Scope:** Admin + POS + ASP.NET Core + SQL Server · **Client:** nine-branch Kuwait salon

**Important:** These are **44 checkpoints, not 44 proven bugs**. Status terms distinguish confirmed source gaps, partial implementations, unverified hosting controls, and missing tests. Older notes can become stale: re-check the latest source before changing a row. Do not assume screenshots from mocked Playwright prove the database, transactions or access control.

## Status policy

- `CONFIRMED GAP` / `SOURCE GAP` — directly observed source behavior contrary to defined requirements.
- `SOURCE RISK` — potential security/quality weakness to reproduce or policy-review.
- `PARTIAL` — useful implementation already exists but acceptance is incomplete.
- `REQUIREMENTS` / `CONDITIONAL` — customer/product decision required; not automatically a bug.
- `NOT TESTED` / `NOT VERIFIED` / `NOT IMPLEMENTED` — insufficient evidence, not proof of failure.
- `IN PROGRESS` — actively being worked, without completion claims.
- `FIXED — VERIFICATION PENDING` — source change committed, acceptance still needs CI/API tests.
- `CLOUD VERIFIED` — specific test and run URL identified, including test boundaries.
- `PRODUCTION VERIFIED` — deployment and representative DB/runtime acceptance signed off.

**Release rule:** Build green is necessary but not sufficient. P1 financial/security gates need isolated SQL + API negative tests and nine-branch sign-off; deployment requires backup and rollback rehearsal.

## Checkpoints

### Financial & Security

| ID | Priority | Gap | Status | Completion evidence / next action | Area |
|---|---|---|---|---|---|
| 01 | P1 | Backend Integration Testing | IN PROGRESS | ASP.NET+SQL isolated real API tests; financial, permissions and branch scopes | Testing |
| 02 | P1 | POS Billing Regression | PARTIAL — CLOUD VERIFIED | Real SQL owner discounted split sale, refund, void and retry PASS. Cashier basic sale, denied discount/refund/void, permission grant and quote PASS; tracked-product sale/partial restock/void balance and replay PASS. Cashier permission-granted refund/void, idempotency retries and revocation denial PASS on disposable SQL. Cashier with discount permission also POSTED a discounted invoice, reloaded persisted totals/payment and replayed without duplicates in Cloud SQL run 38049318258. External payment-gateway settlement remains untested. | Financial |
| 03 | P1 | 9-Branch Data Isolation | PARTIAL — CLOUD VERIFIED | Disposable SQL: 9 branches, 9 scoped cashiers, 9 posted invoices and 720 cross-branch POS denials PASS. Inventory, bookings, admin/report matrix, concurrency and live nine-branch UAT still pending. | Security |
| 04 | P1 | Reports Direct API Permissions | CLOUD VERIFIED (targeted) | Real ASP.NET + disposable SQL confirmed PRODUCTS OFF → catalog hidden and direct detail/export/PDF HTTP 404; unit tests also PASS. Extend module/branch matrix later. | Security |
| 05 | P1 | Customer/Employee Image Privacy | SOURCE RISK | Image GET privacy/access policy reviewed; protected media not anonymous | Security |
| 06 | P1 | Backup and Disaster Recovery | NOT VERIFIED | Automatic SQL backups, uploads backups and restore-test evidence | Operations |
| 07 | P1 | Deployment Rollback | NOT VERIFIED | Repeatable signed release bundle, rollback and smoke evidence | Operations |
| 08 | P1 | Branch Protection | CONFIRMED GAP | Required CI and reviews enforced on development; currently unprotected | Governance |
| 09 | P1 | Multi-Branch Performance | NOT TESTED | 9-branch concurrent booking/payments/stock load results and thresholds | Performance |
| 10 | P1 | Payment Reconciliation | NOT TESTED | Cash/KNET/card settlement, mismatch and failed provider cases | Financial |

### Business Completeness

| ID | Priority | Gap | Status | Completion evidence / next action | Area |
|---|---|---|---|---|---|
| 11 | P1 | POS Catalog Pagination | CONFIRMED GAP | Browse >200 items, total counts, reliable search with paging | POS |
| 12 | P1 | Appointment Add-on Service | CONFIRMED GAP | Add-on linked atomically to appointment/invoice/commission | Appointments |
| 13 | P1 | Report Catalogue Completeness | PARTIAL | 239 catalog definitions; 150 Ready tagged, 89 setup placeholders. Admin Day Closing now has the requested sales, payment, cash, employee-by-service, category, invoice and final-closing sections, with branch/day and register-session scope. RDLC rendering and targeted desktop/mobile UI checks pass; live SQL reconciliation against a representative multi-cashier day and the remaining catalogue placeholders still need acceptance. POS captures register closing. | Reports |
| 14 | P1* | Product Expiry/Batch Tracking | REQUIREMENTS | Batch expiry and stock FIFO/FEFO policy if client requires it | Inventory |
| 15 | P2 | Brand Master | CONFIRMED GAP | Salon-scoped brand CRUD, product FK and non-destructive migration | Products |
| 16 | P2 | Product Supplier Linking | REQUIREMENTS | Preferred/multiple supplier design, branch-scoped selection | Products |
| 17 | P2 | Inventory/Purchase Pagination | PARTIAL | Complete paging and server aggregates for 200+ rows | Inventory |
| 18 | P1* | Loyalty Auto Earn/Redeem | REQUIREMENTS | Approved earn/redeem formulas, ledger + refund reversal tests | POS |
| 19 | P2 | POS Search Failure UX | SOURCE GAP | Visible retry/failed-search state not a silent fallback | POS |
| 20 | P2 | Legacy GUID Migration | CONDITIONAL | Rehearsed GUID→BIGINT migration only if legacy DB needs conversion | Database |

### Admin/POS UI and UX

| ID | Priority | Gap | Status | Completion evidence / next action | Area |
|---|---|---|---|---|---|
| 21 | P1 | Complete UI Screen Coverage | PARTIAL | Mocked Cloud UI 39 PASS / 1 expected skip, including POS product quote/payment dialog and denied sale action on desktop/mobile. Full Admin/POS forms, CRUD, errors, loading and branch switching still pending | UI |
| 22 | P2 | Visual Regression | NOT TESTED | Approved screenshot baselines and drift review | UI |
| 23 | P2 | Tablet/Cross-Browser | NOT TESTED | Tablet, Edge, Firefox, Safari support matrix and tests | UI |
| 24 | P2 | Arabic/Hindi Localization | PARTIAL | All labels, currencies, dates and RTL including register | UI |
| 25 | P2 | Accessibility | NOT TESTED | Keyboard, contrast, focus, semantics, axe audits | UI |
| 26 | P2 | Forms/Dialogs Consistency | PARTIAL | Standardized prompts, errors, loading/empty/success and confirmations | UI |
| 27 | P2 | Branch Timezone | SOURCE GAP | Business dates and attendance UTC conversions use branch zone | UI |
| 28 | P2 | User Administration UX | PARTIAL | Role/branch scope defaults and linked employee workflow tested | Admin |
| 29 | P2 | Module Management UX | PARTIAL | Scoped permissions, reauthentication and sensitive confirmations | Admin |

### Architecture & Test Automation

| ID | Priority | Gap | Status | Completion evidence / next action | Area |
|---|---|---|---|---|---|
| 30 | P1 | Real Cloud End-to-End | IN PROGRESS | Cloud browser + live isolated API + SQL, no production data | Testing |
| 31 | P2 | Code Maintainability | SOURCE RISK | Incrementally split huge services without changing behavior | Code |
| 32 | P2 | RDLC Regression Triggers | FIXED — VERIFICATION PENDING | RDLC workflow path filters now include report templates, API report endpoints and infrastructure report service changes; confirm the workflow fires on a service-only push. | CI |
| 33 | P2 | Package Media Permission | FIXED — CLOUD VERIFIED (unit) | `package` upload now requires `packages.manage`, not `services.manage`; tested in .NET security suite. Authenticated multipart HTTP scenario still NOT TESTED. | Security |
| 34 | P2 | Security Checks | PARTIAL | NuGet advisory, SAST, secret scan, security regression suite | Security |
| 35 | P2 | Observability | NOT VERIFIED | Metrics, traces, actionable errors, alerts and alert tests | Operations |
| 36 | P2 | Session Hardening | SOURCE RISK | Token storage/XSS/CSP, expiry/revocation, MFA decision | Security |
| 37 | P2 | Change Impact Testing | NOT IMPLEMENTED | Related regression suites selected from changed source files | Testing |

### Production Operations

| ID | Priority | Gap | Status | Completion evidence / next action | Area |
|---|---|---|---|---|---|
| 38 | P1 | SQL Backups/Restore Drills | NOT VERIFIED | Full/diff/log backup schedule and time-measured restoration | Operations |
| 39 | P1 | SQL + Uploads Recovery | NOT VERIFIED | Coordinated restore and recovery time point objectives | Operations |
| 40 | P1 | Release Control | PARTIAL | Tagged/staged release approval and rollback packages | Operations |
| 41 | P1 | Nine-Branch UAT | NOT VERIFIED | Role matrix, cashier concurrency, payment, reporting UAT sign-off | Operations |
| 42 | P2 | Centralized Alerts | NOT VERIFIED | Service, error and settlement alerts tested | Operations |
| 43 | P2 | Host/SQL Security Review | NOT VERIFIED | IIS TLS headers SQL privileges secrets rotation review | Security |
| 44 | P2 | Support Runbook | PARTIAL | Operator training, incident escalation and support SLAs | Operations |

## Execution batches (no new branch)

1. **Security API gate:** enforce category-aware module access on direct report detail/export/print. Add tests and keep pre-existing sales reports compatible.
2. **SQL-backed cloud verification:** isolated ephemeral database, real backend, API/branch/payment smoke; separate from mocked UI suite. Do not use VPS or `saloonshams`.
3. **High-risk financial scenarios:** cashier discount, payment split, repeated submission/idempotency, cancel/refund/void and branch scopes.
4. **Every-screen browser coverage:** login, setup, core Admin/POS CRUD, keyboard/mobile/RTL, view states; then visual baselines and accessibility.
5. **Business gaps:** POS >200 pagination, appointment add-on, report placeholders, optional product/loyalty requirements.
6. **Operations:** backup/restore, controlled release/rollback, load testing and UAT.

## Cloud baseline and limitations

- [Project CI including .NET report policy tests (4/4 jobs passed)](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991398).
- [Cloud UI Screens 35 passed, 1 expected skip](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991426). These are mocked browser fixtures, not real SQL invoicing.
- [Expanded Cloud UI 39 PASS, 1 expected skip](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38039936023): desktop/mobile POS product quote → payment modal, sale-permission-disabled payment, previous Admin/POS screens; isolated mock APIs, not live backend invoicing.
- [Cloud API + isolated SQL real HTTP smoke PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991401): Setup 201/409, SQL persistence, JWT login 200/401, unauthorized branch 403/404 and real POS reads. **Financial invoice posting and refunds remain NOT TESTED.**
- [Windows isolated LocalDB multi-branch/150 report SQL smoke PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991562): migrations, synthetic operations, authorized and denied branch switching, 150 Ready reports. **Not** full 9-branch UAT or POS financial reversal certification.
- [Previous production-readiness audit](../production-audit/production-readiness-master.md) and [testing-regression-plan](../testing-regression-plan.md).
- The RDLC workflow now watches report service and endpoint paths as well as templates. Verify a service-only push triggers it.
- Production SQL/hosting status requires independently collected evidence. Avoid destructive testing or prod credentials in GitHub logs.

## Financial regression evidence

- [Financial Cloud SQL regression PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38036939069): real SQL service invoice, 10% discount, KWD split tender, persisted totals, key replay, full service return/refund, void. Fix: `PosDocumentNumberService` now reuses EF-tracked unsaved branch payment sequence. This baseline run uses a synthetic OWNER.
- [Cashier financial permission SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38038834534): real branch CASHIER role, normal sale, HTTP 403 discount/return/void denial, permission-granted discount quote.
- [Cashier permission-granted refund/void SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38040466084): explicitly granted refund and void operations, idempotent retries, permission revocation and unchanged invoice after denied operation all verified on disposable SQL.
- [Cashier discounted invoice POST/SQL reload/idempotency PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38049318258): real branch CASHIER was granted pos.apply_discount, saved a discounted cash invoice in SQL, reloaded its discount and payment totals and replayed the same key without a duplicate. Cloud SQL cashier step completed successfully; all-run nine-branch test outcome tracked separately.
- [Tracked-product stock SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38039561167): 10 initial units → 8 sale → 9 partial restock → 8 second sale → 9 void. Idempotent return/void replays leave stock unchanged. Uses disposable cloud SQL only; not nine-branch load or hardware/settlement acceptance.
- [Nine-branch POS isolation SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38041883578): nine created branches, nine scoped cashiers, nine persisted invoices, 720 negative cross-branch Workspace/Catalog/Invoice/Report/Quote/Sale/Refund/Void/Switch-Branch attempts, and unchanged financial records. Other business modules, concurrent load, production UAT not certified.

## Change log

| Date | Change | Verification |
|---|---|---|
| 2026-10-10 | 44-point tracker created, priority and scope documented | Tracker committed; functional tests not implied |
| 2026-10-10 | #04 report endpoint module gate and .NET authorization regression | [Project CI PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991398); direct real-API negative case still pending |
| 2026-10-10 | #01/#30 real API on disposable Linux SQL Server + branch denials | [Cloud SQL API Smoke PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991401); full nine-branch/financial E2E still pending |
| 2026-10-10 | #04 direct report Detail, CSV, PDF negative security regression with PRODUCTS disabled | [Real SQL API run PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38029300974): each route HTTP 404, report catalog hidden |
| 2026-10-10 | #01 isolated LocalDB business seeding and 150 Ready report SQL smoke | [Windows SQL run PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991562); financial/refund/9-branch load untested |
| 2026-10-10 | #03 partial branch and ready-report SQL smoke | [Windows LocalDB Business Smoke PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38028991562): two branches, 150 ready report queries; not complete 9-branch/financial UAT |
| 2026-10-10 | #02 scoped real SQL financial regression; fixed duplicate PAYMENT sequence on split tender | [Cloud Financial SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38036939069) and [Project CI 4/4 PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38036939097); cashier roles, stock, external KNET settlement still pending |
| 2026-10-10 | #02 cashier authorized Refund/Void, replay, permission revocation and invoice consistency | [Disposable Cloud SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38040466084); external payment settlement and full nine-branch E2E still pending |
| 2026-10-10 | #03 targeted 9-branch POS branch-scope regression | [Real disposable SQL PASS](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38041883578): 720 forbidden cross-branch requests and 9 unaffected invoices; larger endpoint matrix and production UAT pending |
| 2026-10-10 | #33 package image upload permission isolated from services.manage | [Project CI 4/4 PASS including xUnit policy tests](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/38049318211); multipart HTTP and #05 protected media access still pending |
