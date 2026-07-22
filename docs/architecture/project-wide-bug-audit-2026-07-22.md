# Project-wide bug audit — 2026-07-22

## Scope

Reviewed the current `feature/phase6-employee-operations` branch across:

- ASP.NET Core API, EF Core model, authorization and payroll lifecycle
- React Admin application, including all Phase 6 employee-operation screens
- React POS application
- Customer and owner Flutter applications
- Development configuration, migrations and repository hygiene

The audit distinguishes confirmed defects from missing product scope. Placeholder mobile
features and the planned Reports module are not recorded as bugs.

## Confirmed defects fixed

| Severity | Area               | Defect                                                                                                                                                                                                                             | Resolution                                                                                                                                                                                                       |
| -------- | ------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| High     | Payroll API        | Period and document sequence were saved before entry calculation. A calculation failure could leave a partial draft and consume a sequence number. A direct transaction also conflicts with SQL Server's retry execution strategy. | Payroll creation now runs overlap detection, sequence allocation, period creation and calculation in a serializable transaction wrapped by EF's execution strategy. Failure rolls back and clears tracked state. |
| High     | Attendance UI      | A user with the global manage claim saw Edit controls for records belonging to readable but non-manageable branches.                                                                                                               | Row actions now also require the row branch's `canManage` capability returned by the API.                                                                                                                        |
| Medium   | Time-off UI        | Changing the optional branch could retain an employee who is not assigned to that branch, producing a preventable rejected request.                                                                                                | Employee options are filtered by the selected branch and branch changes clear the previous employee selection.                                                                                                   |
| Medium   | Payroll UI         | Salary editing used three browser `prompt()` calls. Empty/invalid input could become `NaN`; the flow had no field constraints and was inaccessible on mobile.                                                                      | Added a keyboard-accessible salary dialog with numeric constraints, finite-number validation, notes and submission locking.                                                                                      |
| Medium   | Payroll UI         | Payment capture used a browser `prompt()` with weak feedback and no visible lifecycle warning.                                                                                                                                     | Added a validated payment-reference dialog with length enforcement and a paid-state lock warning.                                                                                                                |
| Medium   | Commission UI      | Reversal used a browser `prompt()` and allowed whitespace-only/weak reasons to reach the API.                                                                                                                                      | Added an accessible reversal dialog with minimum/maximum reason validation and immutable-ledger warning.                                                                                                         |
| Medium   | Payroll UI         | Default dates used UTC, which can select the wrong local business date near midnight.                                                                                                                                              | Defaults now use the browser's local calendar date.                                                                                                                                                              |
| Low      | Phase 6 UI         | Narrow screens could overflow tables, tabs and dialogs; several action buttons lacked explicit button types/focus treatment.                                                                                                       | Added bounded scroll containers, mobile dialog layouts, wrapping, focus-visible states and explicit non-submit button behavior.                                                                                  |
| Low      | Phase 6 UI         | Failed payroll reloads could leave stale actionable data visible.                                                                                                                                                                  | Failed list reload now clears periods and selection; operations consistently clear stale notices/errors.                                                                                                         |
| High     | Appointment API    | Appointment options sorted a projected record containing a correlated branch-price subquery. EF Core could not translate it and the UI received HTTP 500.                                                                          | Sorting now occurs on the service entity before projection; authenticated appointment options return HTTP 200.                                                                                                   |
| Medium   | API error handling | Missing or unparsable minimal-API query parameters reached the generic exception handler and returned HTTP 500.                                                                                                                    | Added a dedicated handler returning HTTP 400 Problem Details without leaking framework exception text.                                                                                                           |
| Medium   | Shared Admin UI    | The shared `Button` inherited HTML's default `submit` behavior, so secondary actions inside forms could submit unexpectedly.                                                                                                       | Shared buttons now default to `type="button"`; intentional submissions explicitly use `type="submit"`.                                                                                                           |
| Medium   | Admin UI           | Form-control borders depended on individual modules and had insufficient contrast, making dropdown boundaries disappear on several screens.                                                                                        | Added a consistent workspace baseline with stronger borders, hover/focus/disabled states, RTL-safe arrows and visible textarea boundaries.                                                                       |
| Medium   | POS UI             | Desktop POS used document-height layout, a tall header and expanding content, causing browser scrolling and checkout overflow.                                                                                                     | Desktop POS is now viewport-locked with a 58px header, compact controls and contained panel scrolling; mobile keeps document flow.                                                                               |

## Verification results

- Backend Infrastructure Release build: passed, 0 warnings and 0 errors.
- Admin lint: passed without findings.
- Admin production build: passed.
- POS lint and production build: passed.
- Customer Flutter analyze: passed with no issues.
- Owner Flutter analyze: passed with no issues.
- EF pending-model check had already passed for the Phase 6 migration; this audit makes no model change.
- `git diff --check`: passed.
- Authenticated API response matrix: tested Admin/POS read endpoints returned HTTP 200; malformed required parameters returned HTTP 400.
- Authenticated Chromium POS layout at 1366x768: body/root/app stayed exactly within the viewport with no page-level scroll; header measured 58px.
- Payroll create/calculation runtime: HTTP 201 with four employee entries; the exact audit period, entries and previously absent sequence were removed and verified back at zero rows.

## Non-blocking observations

- The Admin production bundle reports a performance warning because its main JavaScript
  chunk is above 500 kB. Route-level lazy loading is a performance enhancement, not a
  functional release blocker.
- There is no automated .NET test project. Existing PowerShell phase verification and
  runtime API scenarios provide coverage, but service-level unit/integration tests should
  be added as a separate engineering task.
- Flutter reports eight newer transitive packages outside current compatible constraints;
  `flutter analyze` is clean. Dependency upgrades should be handled separately with device
  regression testing.

## Files changed by this audit

- `PayrollManagementService.cs`
- Attendance, commission and payroll Admin pages
- Attendance, commission and payroll responsive styles
- Shared Admin control styling and safe button defaults
- Appointment query and API bad-request handling
- POS single-screen desktop layout
- This audit report
