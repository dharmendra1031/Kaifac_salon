# Admin + POS regression testing plan

> Source branch: `development`. This document describes actual coverage, not a certification that the application has passed every business workflow. Do not run destructive tests on the VPS production database (`saloonshams`).

## Phase 1 — Existing build checks and unit baseline

Run these commands in PowerShell **from the repository root**, with Node.js 22.12+ and the project's required .NET SDK installed:

```powershell
.\scripts\test-project.ps1 -Mode Quick
.\scripts\test-project.ps1 -Mode Full
```

- **Quick** runs the existing code-structure audit, Admin Node unit tests and POS Node unit tests. It does not build the backend or run browsers/database integration tests.
- **Full** calls the existing `verify-development.ps1`, preserving Backend Release build, Admin/POS lint, CSS audit and production builds, and adding the existing Admin/POS Node unit tests.
- Both commands write `.artifacts/test-results/latest.json` (ignored by Git). Use `-ReportPath` to choose a different path.
- A nonzero process exit code represents a failed implemented check. `PASS` means that exact check completed successfully. `NOT_TESTED` means the corresponding coverage has not been implemented or was outside the selected mode.
- Backend-connected browser/end-to-end, SQL integration, business workflow and changed-file impact checks are **not implemented by Phase 1**. Separate mocked cloud browser smoke tests are documented below. Never present a green Quick/Full result as proof of those workflows.

The Node unit test entrypoint is `npm run test:unit` in each frontend. Tests are discovered automatically from the existing `*.test.mjs` files. Node 22 is needed because these tests import TypeScript sources using the native strip-types support. The existing application build can still use its separately declared runtime requirements.

## Existing automated unit coverage

| Component | Test source | Scope |
| --- | --- | --- |
| Admin | `admin/scripts/appointment-pages.test.mjs` | Appointment pagination and malformed page handling |
| POS | `pos/scripts/checkout-rules.test.mjs` | Service eligibility, split payment methods, draft identity and discount reason |
| POS | `pos/scripts/payment-keypad.test.mjs` | Amount parsing, rounding input precision and keypad edits |
| POS | `pos/scripts/pending-sale-recovery.test.mjs` | Retry/idempotency payload persistence and unavailable storage |
| POS | `pos/scripts/pos-privacy.test.mjs` | Logout and session-expiry recovery-data handling |

These are *unit* tests, not complete bill posting or payment transaction tests.

## Cloud UI screen checks (GitHub Actions)

Workflow: `.github/workflows/cloud-ui.yml` — **Cloud UI Screen Tests**. GitHub cloud runner installs Chromium, starts Admin and POS Vite dev servers, and runs responsive Playwright checks with deterministic mocked API responses.

- Trigger: **every push to `development`**, every pull request, or manual **Actions → Cloud UI Screen Tests → Run workflow**. This keeps UI screenshots current even for backend-only changes; API contract testing is still separate.
- Initial screen suite plus 10 new interaction scenarios, primarily at 1440px desktop and 390px mobile: Admin login, setup, dashboard, users, services, roles editor, branch editor, module toggle/reset, salon settings, category modal, POS login/catalog, held bills, invoice history, permission navigation, Arabic RTL and mobile navigation (desktop-only mobile-menu test is skipped by design).
- Results: **Actions → Workflow run → Artifacts → cloud-ui-report-...**. Open `playwright-report/index.html` in the downloaded artifact for screenshots, assertion failures, browser traces and video on failure.
- Screenshots are captured even for passing tests and attached to the HTML report. Responsive overflow and JavaScript page errors are checked; screenshot pixel-to-pixel baselines are **not yet implemented**.
- **Important boundary:** API responses are intentionally mocked in browser. The cloud UI suite verifies components, navigation and fixture-based interactions, **not live backend authorization, SQL persistence, real sales or RDLC correctness**. Production `saloonshams` is never contacted.
- Expand screen coverage incrementally with real fixture shapes. New unrecognized fixture API requests return 501 so tests don't silently pass without data.
- Current fixtures and test selectors are maintained in `tests/cloud-ui/fixtures.mjs`, `screens.spec.mjs` and `interactions.spec.mjs`. Each newly added page must test meaningful controls rather than treating a rendered error banner as successful page coverage.
- **Remaining Admin pages not yet covered in depth:** Customers, Employees, Appointments, Attendance, Inventory, Products, Membership Plans, Subscriptions, Loyalty, Commissions, Payroll, Service Packages and Reports. POS payments, refund/void, barcode, register and narrow-tablet workflows also remain NOT TESTED.


## Planned phases (NOT TESTED until implemented)

1. **Isolated test database** — separate SQL Server database with deterministic salon/branch/users and repeatable cleanup. Never point tests at `saloonshams`.
2. **Backend integration** — ASP.NET Core requests, effective module permissions, role and branch isolation, transactions, invoice posting/discount/refund, migration correctness.
3. **Backend-connected browser smoke tests** — Extend the mocked UI checks to exercise real API/SQL flows: user creation, role assignments, module visibility, appointments, billing, payments, and reports. Screenshots and console/network failures should be captured.
4. **Change impact selection** — map changed source files to responsible feature suites, always test cross-feature dependencies.
5. **Full business regression** — run all implemented suites before production publish, including SQL persistence, report datasets, and RDLC PDF output.

Do not add production SQL credentials or production user passwords to test scripts or logs. Do not claim the full six-phase system has been implemented merely because a build passed.

## Required Codex / ChatGPT change report

Every changed feature should have:

- Changed file paths and rationale.
- Affected Admin, POS, API and database paths.
- Implemented automated checks actually executed (PASS/FAIL) and skipped checks (NOT_TESTED).
- Regression risks, particularly branch/salon scope, module gating, payments, and permissions.
- Deployment gate: do not publish when a relevant implemented check fails; high-risk money and authorization changes still need integration and browser verification before release.

When adding a regression test for a bug, first confirm the test fails against the buggy implementation and passes after the fix. Only mark it PASS after execution.
