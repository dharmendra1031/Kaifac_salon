# Enterprise UX Implementation — Work Log

**Branch:** audit/enterprise-ux-deep-20261101  
**Base:** development at branch creation; development has NOT been modified by this work.  
**Start date:** 2026-11-01.  
**Status:** Implementation started, **verification pending**. No live VPS or production SQL changes.

## Services UX and SQL pagination — 2026-11-02

**Audit branch implementation committed (not production):**
- The Services endpoint accepts `page` (1-based) and `pageSize` (10/20/50/100), validates inputs, applies **readable-branch security, active/category/search filters before** SQL `CountAsync`, and retrieves only the ordered page via stable `ThenBy(Id)`, `Skip` and `Take`. Response returns `items`, `page`, `pageSize`, `totalCount`, branches and the existing currency/permissions. No database schema change; service IDs are unchanged numeric values.
- Admin has a four-column Service/Price/Status/Actions list. Category, duration and code are shown beneath the service name; selecting a viewing branch shows its current effective override or inherited base price. With All Branches, the column explicitly says Base Price. Branch Manager's single-branch edit permission remains unchanged.
- Replaced client-side `Show more services` with SQL-backed **Previous / Next**, page number, record range and 10/20/50/100 page-size selection. Search/filters reset to page 1; after deleting or filtering past the end, the view returns to the last valid page. Debounced search no longer clears the list after every keystroke.
- Simplified master Service Form with three visible sections: Service Details, Base Service Settings, Branch Availability and Prices. Optional image/description fields are expandable. A new service's code is created authoritatively by the backend on save; no potentially misleading client-side preview is displayed during creation. The existing backend validations and confirmed unsaved-change guard remain.
- Removed the unbounded secondary `getServices(...includeInactive)` request from the Admin Services screen. **Limitation:** the existing form's duplicate-name advisory now only sees the loaded page. The server's global same-name/branch conflict validation remains authoritative and will reject duplicates even when they are not on the current page.
- Added isolated SQL integration assertions for page metadata, empty page 2 with stable total, filtered search and refusal to read unauthorized branch B. Hindi/Arabic strings and responsive styles added.
- **Deployment dependency:** Backend API introducing required pagination response fields **must be deployed before** this frontend. Do not deploy only the Admin build against an older API.
- **Not verified by these commits alone:** real browser keyboard/RTL/touch screenshots, full 42-scenario regression matrix, real user test, data-rich 200+ service catalog performance, POS/appointment price parity and full release signoff. Check the exact latest CI run, do not infer it from an earlier green run.

**Next release checks:**
- [ ] Latest Admin/Backend/POS/Customer CI job suite finishes PASS on the exact head SHA.
- [ ] SQL test with more than 20 services checks page 1/2 boundary, stable sort, category/search combinations and count; no cross-branch records.
- [ ] Owner All Branches vs specific branch price and Branch Manager only-own-branch price parity against POS, including business date and future overrides.
- [ ] Browser 1280×853 touch, 1440 desktop, Arabic RTL, 390px width; keyboard focus in collapsible form sections, dialog save/error/dirty close, and Next/Previous navigation.
- [ ] Backend old API compatibility assessed for staged release; never ship Admin first.

## Services UI clarity feedback — 2026-11-02

The Services UI is still **PARTIAL**, not user-tested or a 10/10 experience. The screen still exposes a six-column table (Service, Category, Duration, Base/Current Branch Price, Status, Actions). The full salon Service Form remains a long multi-field editor, and service assignment, global base price and branch overrides occupy one flow. Progressive display (20 rows) is not server-side pagination.

**Immediate targeted clarity fix committed:** the `Manage categories` button and master-management instructions now appear only to salon-level service managers. Branch-price managers see a clear scope-specific description; read-only users get a view-only description. Both strings have Hindi/Arabic translations. No role/price calculations or permissions changed with this UI-only update.

**Next UX task (NOT BUILT):**
1. A scan-friendly, condensed service list with a single explicit price scope and clear primary action; keep base price and branch override distinct for salon owners.
2. Split the salon editor into clearly labelled groups: Basic details, Branch availability, Branch prices; do not silently apply changes across branches.
3. Manager-specific single-branch price editing stays separate and never exposes a salon-wide master price action.
4. Test 1280×853 Windows touch, keyboard accessibility, Arabic RTL and representative catalogs using real screen captures before claiming success.

## Restricted Branch Manager pricing — 2026-11-02

**Requirement:** A Branch Manager must view only services assigned to the current authorized branch and edit only that branch's effective service price. The manager may not modify base price, service master, categories, global availability, or prices in other branches.

**Implemented on this audit branch:**

- Backend `GET /api/services` and `GET /api/services/{id}` honor current-branch visibility for branch-scoped managers, including mixed salon-read/branch-manage permission grants. Read-only salon-wide viewers and full salon managers retain their intended wider scope.
- `ServiceListResponse.canManageServiceMaster` is computed by the server based on salon-scoped service-manage permission. Service/category create/update/activation endpoints now enforce the master permission at the backend, not merely by hiding buttons.
- New `PATCH /api/services/{id}/branch-price` accepts only `price` (nullable to return to base) and `versionNumber`. **No branch ID comes from the caller.** Backend uses authenticated current branch, checks active branch-service assignment, service-view/manage branch access, price precision/range and optimistic version, and reuses existing scheduled-price-preserving `ApplyBranchPrices`. Audit trail is retained; no schema migration or new ID type.
- Admin Services shows `Your branch price` to branch-restricted viewers and only `Edit price` for an authorized Branch Manager. Salon managers retain the global master form; non-managers are read-only. Branch Price Editor contains only the current branch and supports Base/Custom pricing without exposing other branches.
- New branch-price editor and existing Service Form require confirmation before discarding unsaved changes. Hindi/Arabic strings were added for the new controls.
- Added regression unit cases confirming that changing Branch A's price or reverting it to base does not change Branch B's existing override and history.

**Pending release gates (NOT EXECUTED):**

- [ ] Backend Release build and Admin `npm run check`, unit tests and CI.
- [ ] SQL/API test with two actual branches: Manager A cannot list, fetch or update a service belonging only to B, cannot change B price through a forged path/body, and can update its current branch price on a shared service.
- [ ] API master write test: Manager A's full service/category POST/PUT/PATCH are denied, while salon-level owner flows continue to work.
- [ ] Numeric SQL ID, audit event and optimistic concurrency verification under simultaneous owner/manager writes.
- [ ] Branch A custom price -> POS/Appointment quote consistency; revert-to-base -> correct quote, and future-dated rules remain unchanged.
- [ ] Branch switch 105->109, readonly role, mixed salon-view/branch-manage role, Hindi/Arabic/RTL, Escape/outside-click/Cancel draft confirmation, mobile and touch testing.
- [ ] SQL LocalDB persistence test is still Windows-specific while CI uses Ubuntu; resolve before treating CI as reliable.
- [ ] Staged rollout needs updated backend deployed before new pricing editor; no live changes made here.

## Services simplified list — 2026-11-02

- **Default view:** Services list loads first. The Category management table is accessible through `Manage categories` and returns through `View services`; the two dense tables no longer compete side-by-side. All previous Category add/edit/status actions stay available in that workspace.
- **List length:** First 20 service records are shown, with `Show more services` revealing another 20 at a time. Search/branch/category/status filter changes reset to the first 20. This is **client-side progressive display**, not server-side pagination or proof that large-catalog performance improved.
- **Clean-up:** Removed unused Services split-grid styles; kept category table as an optional detailed view with its own minimum width. Added Hindi/Arabic translations for the new navigation and reveal actions.
- **Not touched:** Backend services, price calculation, POS, invoices, branch assignment rules, existing record IDs, API requests, SQL schema and production environment.
- **Required regression (NOT TESTED):** Permission-limited user category view/read-only state, Add/Edit/Activate/Deactivate category, Add/Edit/Activate/Deactivate service, filtered/large catalogs, keyboard focus on view switch, RTL, mobile/tablet/1280x853 layout, save refresh and no stale counts. Verify that returning from Categories does not lose an in-progress editor. Later add server-side paging/search if a realistic dataset warrants it.
- **Status:** Code committed to audit branch; compilation, test execution and browser/device verification still **PENDING**.

## Service base-price clarity — 2026-11-02

- **Service list:** Renamed the price column to `Base price (currency)`. It continues to display the actual shared master `service.price` returned by `GET /api/services`; it is **not** mislabelled as an effective branch price.
- **Navigation:** Added a direct `Branch Service Prices` action on the Services screen, using the existing permission-protected `/branch-service-prices` route. Existing Add Service / Add Category actions are retained.
- **i18n:** Added the base-price column label in Hindi and Arabic.
- **Safeguards:** No pricing formula, financial backend, invoice snapshot, service-master save or SQL schema was changed here.
- **Still open:** An actual `Effective branch price` preview must be sourced from authoritative backend pricing rules, including branch-local timezone, active/date-effective override, branch currency settings and permissions. Do not calculate it independently in React.
- **Required regression:** Owner/manager permissions, service-filtered vs all-branch base price, direct Branch Pricing navigation, 1280×853 scaling, Arabic RTL, and parity with POS quote; Admin/Backend build and browser tests remain **NOT VERIFIED**.

## Operating vs Viewing Branch — clarity update

- **AdminShell:** The persistent context bar now says `Working in: [branch name] · [branch code]` instead of an unexplained `Active branch`.
- **Dashboard and Reports:** Their branch selectors are labelled `Viewing branch`, distinguishing read-only filter context from the authenticated operating branch.
- **Services:** The branch filter has a visible `Viewing branch` label. For non-global readers, its default selection now reflects `session.user.currentBranchId` when `filters.branchId` is empty; this matches the backend's effective-current-branch fallback. Removed the dead commented-out `Current branch` option.
- **Translations:** Added `Working in` and `Viewing branch` entries in Hindi and Arabic alongside existing English source strings.
- **Do not infer:** These are committed minimal UI changes. Browser/RTL/layout checks, backend build and actual cross-branch interaction testing still need to run.
- **Regression to verify:** Single-branch and restricted multi-branch manager, global owner with All Branches, 105→109 switch, explicit viewing 109 while working in 105, old filter clearing, and Services search/category filters after scope change.

## Verification hardening — audit branch only

- **CI coverage:** `.github/workflows/project-ci.yml` now runs `npm run test:unit` for both Admin and POS after their normal `npm run check`. Previously, the Admin's new branch-price unit tests were not executed by Project CI.
- **Staggered deployment safety:** `isServiceAssignedToBranch` now **fails closed** when the API omits `branchIds`. The old fallback treated missing data as assigned, even though the older backend did not validate assignment. The price editor shows a clear warning in English, Hindi and Arabic. New frontend must follow updated backend in deployment order.
- **Unit regression:** `admin/tests/servicePackageTypes.test.mjs` explicitly tests that missing API assignments do not preselect a price-rule service or permit eligibility.
- **Checks required:** CI Admin+POS build and unit tests, backend build, restricted-manager API access, appointment cross-branch SQL scenario, browser route/pricing smoke and existing POS checkout/regression.
- **Status:** All changes committed to the audit branch. GitHub workflow results and actual local application tests are **NOT VERIFIED** in this session; do not mark Phase 1 complete.

## Continuation review — 2026-11-01

- **Security review:** Scoped service-package options now return `services[].branchIds` filtered to the caller's readable branch IDs using `access.ReadableBranchIds`. [ScopedServicePackageManagementService](../../backend/src/Salon.Infrastructure/Features/ServicePackages/ScopedServicePackageManagementService.cs). Code committed; endpoint-level permission tests **NOT RUN**.
- **Navigation UX:** Admin search is now labelled `Go to page` (rather than `Search admin`), gives a visible `No matching page found` status when nothing matches and clears the status on editing/success. The new strings are translated in Hindi/Arabic; supporting CSS is localized to the feedback. Code committed; responsive/translation browser checks **NOT RUN**.
- **Status:** The audit branch remains ahead of development without any commit/merge into `development`; independent compilation/SQL/E2E/UAT still pending. Build quality must not be inferred from GitHub file existence.

### Targeted follow-up verification

- [ ] Owner vs restricted branch manager options endpoint: branch IDs in `services[]` must exactly match readable locations, and no 403/permission bypass.
- [ ] Admin search: matching English/Hindi/Arabic page names navigate; unmatched query shows status; editing query clears it; Ctrl+K and 1280×853 layout still work.
- [ ] Translations compile and no other UI dictionary entries regress.
- [ ] Existing POS/Admin/Backend tests, isolated SQL tests, and price/appointment E2E pass; sign off before deploying.

## Phase 1 — Source changes on THIS audit branch

| Work item | Code affected | Change made | Status |
|---|---|---|---|
| UX-APPT-01 | backend/src/Salon.Infrastructure/Features/Appointments/AppointmentSchedulingService.cs | Branch availability check in service options, booking plan and staff skills list | CODE COMMITTED — BUILD/SQL/UAT PENDING |
| UX-APPT-01 | backend/src/Salon.Infrastructure/Features/Appointments/AppointmentAvailabilityService.cs | Branch availability check in available-slot service candidates | CODE COMMITTED — BUILD/SQL/UAT PENDING |
| UX-PRICE-01 | backend/src/Salon.Infrastructure/Features/ServicePackages/ServicePackageManagementService.cs | Validate assigned active branch service before creating, updating active, or activating a price rule | CODE COMMITTED — BUILD/SQL/UAT PENDING |
| UX-PRICE-01 | backend/src/Salon.Application/Features/ServicePackages/ServicePackageContracts.cs | Add active BranchIds to service options contract | CODE COMMITTED — API CONTRACT CHECK PENDING |
| UX-PRICE-01 | backend/src/Salon.Api/Endpoints/ServicePackages/ServicePackageApiModels.cs | Map the new BranchIds field into HTTP options response | CODE COMMITTED — API SERIALIZATION TEST PENDING |
| UX-PRICE-01 | backend/src/Salon.Infrastructure/Features/ServicePackages/ScopedServicePackageManagementService.cs | Filter new BranchIds output to the user's readable branches, matching the existing branch option permissions | CODE COMMITTED — ACCESS CONTROL TEST PENDING |
| UX-PRICE-01 | admin/src/features/servicePackages/servicePackageTypes.ts | Determine whether a service is eligible in a chosen branch; default to an eligible service, not any global service | CODE COMMITTED — TEST RUN PENDING |
| UX-PRICE-01 | admin/src/features/servicePackages/BranchServicePriceForm.tsx | Limit price service choices by assigned branch and reset the service selection when branch makes it invalid | CODE COMMITTED — BROWSER/UAT PENDING |
| UX-NAV-02 | admin/src/app/App.tsx, AdminShell.tsx, ServicePackagesPage.tsx | Dedicated /branch-service-prices route; tab selection follows URL, navigation goes directly to the intended tab | CODE COMMITTED — ROUTING TEST PENDING |
| UX-PRICE-01 | admin/tests/servicePackageTypes.test.mjs | Node-native unit regressions for correct eligible service and legacy payload | TEST ADDED — **NOT EXECUTED** |
| UX-SCOPE-01 | docs/ux-audit/findings.md | Corrected earlier branch-switch hypothesis after noticing existing keyed Outlet remount | AUDIT CORRECTED — BROWSER TEST PENDING |

**Important:** A committed fix is not production-ready until the linked checks pass.

## Latest independent verification

- GitHub comparison `development...audit/enterprise-ux-deep-20261101` returned `ahead` and `behind_by: 0` during this review. This confirms work has been committed to the audit branch; it is not a build/test result.
- The repo is not cloned into this runtime. `git ls-remote` failed because the container cannot resolve `github.com`, and the .NET SDK is unavailable here. Therefore compilation and full application/SQL/browser E2E are not runnable from this session.
- Direct GitHub combined commit statuses and PR-triggered workflow query returned **no checks/runs** for the branch's latest documentation commit. No CI PASS is claimed.
- Static code review identified a new permission leak in the recently added `BranchIds` response. The scoped backend option reader now filters that field using `access.ReadableBranchIds`, consistent with its already-filtered branch list. Real authorization tests remain pending.

## Audit correction: branch switching

[AdminShell.tsx](../../admin/src/app/AdminShell.tsx) already uses an Outlet keyed by currentBranchId. This remounts the page on authenticated branch change and normally resets page-local view filters. **Do not introduce a duplicate global reset or declare this a confirmed wrong-branch bug.** The remaining work is to clarify Operating vs Viewing scope, protect dirty forms, and run actual browser tests to catch any stale async or route edge cases.

## Pending verification checklist — exact dependency chain

### Appointments (high risk)

- [ ] Backend compiles with new EF Core \`BranchAvailability.Any\` predicates.
- [ ] Branch A-only Haircut is absent from Branch B's appointment service dropdown.
- [ ] Branch B rejects Haircut A in slot query, booking create, update and reschedule; clear API error.
- [ ] Employee skill options only include services valid in chosen branch.
- [ ] A continues to book and quote the correct current price.
- [ ] Existing bookings and other branch appointments remain readable; historical invoice data unchanged.

### Price overrides (high risk)

- [ ] New Branch Service Prices endpoint returns \`branchIds\` in \`services[]\`.
- [ ] Price form shows only assigned active branch services; changing branch clears an invalid selected service.
- [ ] Create/Update Active/Reactivate reject an unassigned service with readable 409; inactive historical price can still be viewed or deactivated.
- [ ] Existing valid override effective dates and overlap checks work.
- [ ] POS catalog and quote/posting resolve same effective branch price as before.
- [ ] Multiple branches and a restricted branch manager do not expose or edit unrelated branch mappings; verify the HTTP `services[].branchIds` contains **only** the readable branch IDs after scoped-service filtering.
- [ ] Old deployed frontend (without \`branchIds\`) can still read extra JSON fields; code remains backward-compatible.
- [ ] Staggered deployment is **backend first**: if new frontend sees an old API with missing `branchIds`, editing branch prices remains disabled with an explanatory warning. Confirm existing rule/history remains viewable and no unsafe save is possible.

### Admin navigation

- [ ] \`/branch-service-prices\` opens Prices tab, including direct URL and reload.
- [ ] \`/service-packages\` continues opening Packages tab; no existing deep link broken.
- [ ] Changing tabs updates URL and sidebar active item.
- [ ] User with only services.view can access Prices; user with only packages.view cannot open Prices.
- [ ] Browser back/forward, route changes and existing editors behave correctly.

### Baseline regression

- [ ] Run \`cd admin && npm ci && npm run check && npm run test:unit\`.
- [ ] Run \`cd pos && npm ci && npm run check && npm run test:unit\`.
- [ ] Run \`dotnet restore backend/Salon.sln && dotnet build backend/Salon.sln --configuration Release\`.
- [ ] Run existing backend tests and isolated SQL/API smoke suites with an authorized test DB.
- [ ] Run relevant cases T01–T20, T23–T30, T37–T40 from [42-scenario matrix](./implementation-plan.md).
- [ ] Run desktop, 1280×853 touch, 390 mobile, English and Arabic RTL browser flows.
- [ ] Have a non-builder receptionist and manager complete the changed tasks unassisted.
- [ ] Inspect CI logs and any lint, format or TypeScript/EF translation failure before a release decision.

### Constraints

- **No .NET SDK available in current isolated execution environment; outbound GitHub clone is unavailable.** Therefore full builds, tests, SQL tests and browser UAT are **NOT VERIFIED** by this authoring session; do not report PASS.
- No GitHub PR has been merged into development and no code deployed.
- Existing [draft PR #33](https://github.com/dharmendra1031/Kaifac_salon/pull/33) for multi-branch service creation is **separate**, not silently copied here. Resolve it explicitly with regression verification when UX-SERVICE-01 is addressed.
- Numeric SQL ID/identity conventions remain unchanged. No schema migration or data reset.

## Next implementation actions (on this branch, subject to test evidence)

1. Establish runnable CI / isolated SQL testing for this branch and fix any compiler/regression issues **before continuing to broad UX work**.
2. Add effective branch price preview to Admin Services by sharing backend price resolution rather than duplicating the calculation.
3. Implement shared dirty-form guard before touching global branch navigation.
4. Revisit UX-SERVICE-01 with PR #33 and ensure branch master permission, skills, appointments, packages and historical IDs are safe.
5. Start reusable simplified Services and Employee screens only after P1 functional correctness is verified.
6. Continue phase-by-phase per [10/10 master plan](./ux-excellence-master-plan.md) and [scorecard](./ux-10-scorecard.md).

**No feature is marked done by this log.** Each completion must include a commit, the exact tests executed and real pass/fail evidence.
