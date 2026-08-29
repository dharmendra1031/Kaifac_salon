# Kaifac Salon — Product Completion Roadmap

Updated: 09 August 2026

## 1. Objective

Kaifac Salon ko ek installable codebase se production-ready salon operating system banana, jisme Admin, POS, Customer App, Owner App aur Backend ek hi reliable workflow ke roop mein kaam karein.

Target release: **Pilot-ready v1 in 8 weeks**, followed by a 2-week controlled pilot.

> Timeline assumption: 2 full-time developers + part-time QA/product owner. Ek developer ho to 8-week plan ko approximately 12–14 weeks maan kar chalna chahiye.

## 2. Current Baseline

### Already implemented

- ASP.NET Core backend with authentication, permissions, multi-branch context and database migrations
- Admin: setup, dashboard, services, packages, appointments, customers, employees, attendance, commissions, payroll, inventory, memberships, loyalty, reports and administration
- POS: catalog, barcode-assisted cart, appointment/customer selection, backend quotes, discounts, split payments, receipt, returns, voids and invoice history
- Customer app: account, profile, catalog, booking, benefits, loyalty, offers, notifications, reviews and favourites
- Owner app: secure session, branch switching, operational KPIs and drill-downs
- English/Arabic and database-driven branding foundations
- Installation, seed, validation and Postman scripts
- CI for backend, Admin and POS

### Verified on 09 August 2026

- Backend Release build: pass, 0 warnings/errors
- Backend tests: **35/35 pass**
- Admin lint, CSS audit and production build: pass
- POS lint and production build: pass
- Known gaps: browser and Flutter suites were not part of this verification run
- Dependency audit reported 2 moderate and 2 high findings in each npm install; impact and remediation must be reviewed
- CSS audit passes but reports substantial duplicate-selector cleanup warnings

## 3. Release Scope

### v1 must-have journeys

1. New salon installation → initial setup → owner login
2. Branch, staff, services, pricing, tax and payment configuration
3. Customer creation → appointment → check-in → service → checkout → receipt
4. Walk-in → service/product sale → split payment → receipt
5. Cancellation, no-show, refund, return and void with permission/audit enforcement
6. Stock purchase → receipt → sale consumption → transfer/adjustment → low-stock report
7. Attendance → commission/payroll calculation → approval/payment
8. Customer registration/login → booking/reschedule/cancel → notifications → history/loyalty
9. Owner branch switching → live KPI and report validation
10. Backup → restore → application recovery

Anything that does not directly protect or complete these journeys is post-v1 unless required by the pilot salon.

## 4. Eight-Week Execution Plan

| Phase | Timeline | Priority | Deliverables | Exit criteria |
|---|---:|---|---|---|
| 0. Scope freeze and release inventory | Days 1–2 | P0 | One v1 backlog, endpoint-to-screen matrix, named owner for every journey, accepted deferred list | No ambiguous v1 feature; every must-have journey has UI, API and test ownership |
| 1. Quality and security gate | Week 1 | P0 | Review/fix npm audit findings, remove secrets from deployment path, auth/RBAC/branch-isolation tests, rate limits, upload validation, audit-log checks | CI green; no unresolved critical/high exploitable issue; permission-negative tests pass |
| 2. End-to-end workflow closure | Weeks 2–3 | P0 | Real database E2E for setup, appointment-to-payment, walk-in, refund/void, inventory and payroll; concurrency/idempotency checks | All ten v1 journeys pass on a fresh database without manual data repair |
| 3. Client completion and UX hardening | Weeks 3–4 | P0 | Admin/POS responsive and Arabic/RTL QA; Customer/Owner Android device tests; loading, empty, error and retry states; accessibility pass | Supported desktop/mobile sizes pass; no blocking overflow, untranslated action or dead end |
| 4. Real-world integrations | Weeks 4–5 | P0/P1 | Production notification provider, printer/barcode/cash-drawer validation, image storage policy, payment method reconciliation/export | Pilot hardware works; notification delivery is observable; failed integrations degrade safely |
| 5. Production operations | Week 6 | P0 | HTTPS hosting, environment/secrets management, DB backup/restore, structured logs, monitoring/alerts, retention policy and runbook | Staging deploy is repeatable; restore drill succeeds; alerts reach responsible person |
| 6. UAT and data rehearsal | Week 7 | P0 | Real salon master-data import, role-based UAT, opening stock rehearsal, tax/rounding/report reconciliation, training material | Owner/cashier/manager sign-off; financial totals match agreed test ledger |
| 7. Pilot launch | Week 8 | P0 | One branch, limited users, daily reconciliation, incident log, rollback plan, hypercare | Five consecutive operating days without Sev-1; sales/payment/stock reconciliation accepted |
| 8. Stabilize and v1 release | Weeks 9–10 | P0 | Pilot fixes, performance regression, final backup/restore, production release and handover | Two-week pilot complete; zero open Sev-1/Sev-2; signed release checklist |

## 5. Workstreams and Definition of Done

### Backend and database

- Transactions protect sale, payment, stock, loyalty, commission and refund consistency.
- Repeated payment/sale requests are idempotent or safely rejected.
- Branch/role authorization has positive and negative integration coverage.
- Migration works on both a blank database and a copy of the pilot database.
- API errors use consistent, user-safe messages and correlation IDs.
- Reports reconcile with underlying invoices, payments, refunds and taxes.

### Admin

- Every enabled navigation item completes a real workflow; no demo-only action remains.
- Forms prevent duplicate submission and preserve actionable validation errors.
- Destructive/financial operations show consequences and require correct permission.
- English/Arabic, keyboard navigation and target responsive widths are verified.
- Duplicate CSS warnings are reduced after functional P0 work; visual regression screenshots protect critical routes.

### POS

- Cashier can finish the full shift without entering Admin.
- Barcode scanner, 80 mm receipt and chosen printer are tested on pilot hardware.
- Double-click/network retry cannot create duplicate invoices or payments.
- Offline behavior is explicit: block unsafe posting, preserve recoverable cart state, and show reconnection status.
- Refund, return, void, reprint and cash reconciliation are permission-controlled and audited.

### Customer and Owner apps

- `flutter analyze`, unit/widget tests and Android release builds run in CI.
- Authentication expiry, poor network, empty state and retry paths are tested on a physical Android device.
- Deep links/push notifications open the correct screen after authentication.
- Production API uses trusted HTTPS; network logging is disabled.
- Store signing, privacy policy, support contact, screenshots and release notes are ready.

### DevOps and support

- Staging mirrors production configuration without sharing production secrets/data.
- Automated daily backups have retention, encryption and a tested restore procedure.
- Health, error rate, latency, disk/database capacity and failed notification jobs are monitored.
- A named on-call owner, severity model and rollback/runbook exist.
- Audit logs and business records follow an agreed retention policy.

## 6. Prioritized Backlog

### P0 — before pilot

- Run Playwright suites against real integration APIs, not only mocked branding responses.
- Add Flutter analysis/tests/builds to CI.
- Triage and resolve/explain npm high vulnerabilities.
- Add financial, authorization, branch-isolation, concurrency and idempotency integration tests.
- Validate fresh install and upgrade migration on staging SQL Server.
- Complete production notifications and delivery observability.
- Test receipt printer, barcode scanner and cash workflow on selected hardware.
- Complete HTTPS, secrets, monitoring, backup and restore drill.
- Perform tax, rounding, discount, refund, stock, loyalty, commission and payroll reconciliation.
- Finish role-based UAT and operational training.

### P1 — pilot or immediately after

- Consolidate duplicate CSS rules and add route-level visual regression coverage.
- Improve performance for large customer, invoice, appointment and stock datasets.
- Add controlled import/export tools and validation reports.
- Add notification retry/dead-letter administration.
- Harden device/session management and user activity reporting.
- Add customer app release automation and crash reporting.

### P2 — post-v1 growth

- Online payment gateway and automated reconciliation
- WhatsApp/SMS marketing journeys and consent management
- Gift cards, referrals, campaigns and advanced CRM segmentation
- Offline-first/native POS if unreliable connectivity proves to be a real pilot problem
- Multi-tenant SaaS conversion; current architecture is documented as single-salon deployment
- Advanced forecasting, demand planning and business intelligence

## 7. Weekly Governance

- Monday: select only work tied to a v1 journey and assign an owner.
- Daily: 15-minute blocker review; financial/security defects outrank visual polish.
- Wednesday: staging demo using realistic data, not mocks.
- Friday: full CI, exploratory QA, defect triage and roadmap update.
- Product decisions and deferred requests are recorded; scope does not silently expand.

Recommended status board columns: `Backlog → Ready → In Progress → Review → Staging QA → UAT → Done`.

## 8. Release Metrics

- 100% of v1 journeys automated or covered by signed UAT evidence
- 0 open Sev-1 or Sev-2 defects
- 0 known exploitable critical/high dependency vulnerabilities
- 100% payment total reconciliation and explainable refund/void variance
- 100% tested backup restore within the agreed recovery time
- ≥99.5% API availability during pilot operating hours
- p95 normal API response below 750 ms on pilot-sized data, excluding exports/uploads
- Crash-free mobile sessions ≥99.5% during pilot

## 9. Immediate Next 10 Tasks

1. Freeze the ten v1 journeys with the salon owner.
2. Create the endpoint/screen/test coverage matrix.
3. Run `npm audit` in Admin and POS and document remediation decisions.
4. Run both Playwright suites and fix blockers.
5. Run Flutter analysis/tests/builds for both apps and add them to CI.
6. Build real-database E2E for appointment → checkout → refund.
7. Add branch-isolation and duplicate-payment tests.
8. Select and test pilot printer/scanner hardware.
9. Deploy staging with HTTPS, monitoring and automated backups.
10. Conduct restore drill, then schedule role-based UAT.

## 10. Product Completion Rule

A feature is complete only when its API, UI, permission behavior, validation, auditability, English/Arabic states, automated tests, operational monitoring and user documentation are complete. “Screen exists” or “build passes” alone does not qualify as production-ready.
