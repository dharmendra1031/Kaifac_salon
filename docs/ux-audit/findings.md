# Deep audit findings — Keifac Salon enterprise UX

Source reviewed: **`development` on 2026-11-01**. Every source path below is clickable relative to the repository. This file records **what code currently does**, why it creates friction or risk, the proposed change and what remains unverified.

## P0 / P1 — Fix correctness and misleading branch context before cosmetic redesign

### UX-001 | P1 | C/V | Operating branch and viewing filter need clearer labels

- **Evidence:** [AdminShell](../../admin/src/app/AdminShell.tsx#L408-L415) already renders `<Outlet key={currentBranchId} />`, which **remounts the current page when the authenticated branch changes**. [Dashboard](../../admin/src/features/dashboard/DashboardPage.tsx#L38-L55), [Appointments](../../admin/src/features/appointments/AppointmentsPage.tsx#L89-L100), and [Inventory](../../admin/src/features/inventory/InventoryPurchasePage.tsx#L41-L48) initialize local viewing filters from the current branch. A page can also deliberately view a branch different from the operating branch.
- **Correction:** The earlier conclusion that old local filter state necessarily survives the global branch switch was **too strong**. The existing keyed Outlet is a meaningful safeguard; preserve it rather than add redundant reset logic. No wrong-branch mutation has been reproduced.
- **Remaining UX risk:** The sidebar's `Current branch` and an independent page `Branch` filter can show different locations without clearly distinguishing `Working in` from `Viewing`. The global branch-switch confirmation is generic, and dirty forms need a reliable guard before remount.
- **Fix:** Display both scopes explicitly when different. Keep the keyed remount, add a shared dirty-form guard, and only modify filter lifecycle if actual browser tests demonstrate inconsistent requests.
- **Tests:** Switch 105→109 within Dashboard, Appointments, Inventory, Services, Reports and open editors; verify mounted page state, API request branch, viewing label, unsaved draft handling and pending responses.

### UX-002 | P1 | C | Services list shows global price under a branch filter

- **Evidence:** [ServicesPage: branch filter + list](../../admin/src/features/services/ServicesPage.tsx#L337-L377) and [base price cell](../../admin/src/features/services/ServicesPage.tsx#L446-L479) use `service.price`. [POS workspace](../../backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs#L145-L155) chooses a time-valid branch override. [POS quote](../../backend/src/Salon.Infrastructure/Features/Pos/PosSalePricingService.Lines.cs#L72-L101) checks effective branch price/availability.
- **Observed mismatch:** Admin may legitimately show `1.500 KWD` while branch POS charges `2.000 KWD`. Labeling both simply `Price` is misleading.
- **Fix:** In a branch-scoped list show `Effective price`, `Base price`, and `Override/Inherited` badge; in All Branches scope show `From …` or `Varies by branch` rather than a single authoritative price. Use one read-only API for pricing preview that shares the effective-price rule, date and currency with POS.
- **Tests:** No override, active override, future override, expired override, inactive branch, permissions, today-local-date boundary, and quote match.

### UX-003 | P1 | C | Appointment service list ignores assignment to the selected branch

- **Evidence:** [AppointmentSchedulingService.GetServiceOptionsAsync](../../backend/src/Salon.Infrastructure/Features/Appointments/AppointmentSchedulingService.cs#L16-L57) checks salon/global activation but **no `BranchAvailability`**. [BuildPlanAsync services lookup](../../backend/src/Salon.Infrastructure/Features/Appointments/AppointmentSchedulingService.cs#L165-L185) also lacks branch assignment. [AppointmentAvailabilityService.LoadCandidateSetsAsync](../../backend/src/Salon.Infrastructure/Features/Appointments/AppointmentAvailabilityService.cs#L164-L186) lacks assignment check.
- **Risk:** A service that is active in Branch A, but unavailable in Branch B, can appear when booking B or proceed to later validation. Employee skill validation may reject some cases, but is not a replacement for service-branch validation.
- **Fix:** Apply the same `BranchAvailability.Any(active, not deleted, branchId)` predicate as POS at service options, booking plan and slot-candidate boundaries. Normalize error message to `This service is not available at this branch`.
- **Tests:** A-only service in B's options, slot availability, create/update/reschedule, no-employee service, removed branch assignment with future booking.
- **Important:** Draft [PR #33](https://github.com/dharmendra1031/Kaifac_salon/pull/33) partially adds appointment checks; it is **not yet `development`** and does not, by itself, establish a complete fix for options.

### UX-004 | P1 | C | Price override creation may target an unassigned service

- **Evidence:** [BranchServicePriceForm: service choices](../../admin/src/features/servicePackages/BranchServicePriceForm.tsx#L38-L64) filters active services, not selected branch's service availability. [ServicePackageManagementService.CreateBranchPriceOverrideAsync](../../backend/src/Salon.Infrastructure/Features/ServicePackages/ServicePackageManagementService.cs#L397-L430) verifies active branch, active service and overlapping periods; no explicit assignment check appears in this flow. [POS catalog](../../backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs#L111-L121) requires an active branch-service assignment.
- **Risk:** Staff can configure a price rule for a service that does not appear in that branch POS; wasted setup and support confusion.
- **Fix:** Validate assignment server-side on create/update/activation and filter UI options by branch. Prefer `Assign this service to Branch X first` shortcut with authorization.
- **Tests:** Unassigned service blocked, assigned service accepted, detached service's existing rule review/handling, overlap and date range validation unaffected.

### UX-005 | P1 | C | Multi-branch service capability not surfaced in development

- **Evidence:** [ServiceForm.toggleBranch](../../admin/src/features/services/ServiceForm.tsx#L164-L175) selects a single branch for new or single-branch services; [radio condition](../../admin/src/features/services/ServiceForm.tsx#L875-L929) hides `Select all` unless editing a multi-branch legacy record. Backend [ServiceManagementService](../../backend/src/Salon.Infrastructure/Features/Services/ServiceManagementService.cs) also validates one branch on create/update (source reviewed).
- **Risk:** Team creates duplicate Haircut masters per location, complicating employee skills, catalog reporting, historical IDs and price changes.
- **Fix:** One service master with many authorized active branch mappings; checkbox + `Select all shown`; separate effective branch price step. Never auto-merge already-invoiced duplicates.
- **Tests:** 1/2/10 branches, mixed permission, code/name collision within a selected branch, remove assignment with appointments/skills, activation toggles, no duplicate mapping.
- **Status:** Separate draft PR #33 contains an initial patch. It must go through the full workflow and review before merge.

### UX-006 | P1 | R | Branch switching can discard unsaved form state

- **Evidence:** [AdminShell](../../admin/src/app/AdminShell.tsx#L206-L236) offers a generic `window.confirm` that states unsaved changes will be discarded. Individual modules have their own dirty state; [EmployeesPage](../../admin/src/features/employees/EmployeesPage.tsx#L315-L350) has dedicated dirty-form guards, but the global shell does not delegate to them.
- **Risk:** User confirms a generic branch change while a lengthy form has unsaved edits.
- **Fix:** Shared `DirtyFormGuard` / router blocker: `Save & Switch`, `Discard & Switch`, `Stay`. Don't attempt to save incomplete/invalid forms automatically. Financial transactions should have stricter recovery behavior.
- **Tests:** Partially completed service, employee, product, appointment and inventory transfer forms, failed save, multiple open dialogs.

### UX-007 | P1 | R | Multi-branch historical edits need impact preview

- **Evidence:** Service has global base fields and [BranchServicePriceOverride](../../backend/src/Salon.Infrastructure/Features/ServicePackages/ServicePackageManagementService.cs#L397-L430); the service editor [ServiceForm](../../admin/src/features/services/ServiceForm.tsx) lacks a single summary screen showing effective price in every assigned branch.
- **Risk:** User thinks they are changing only one branch, but a global price/duration/name edit affects all branches inheriting the master.
- **Fix:** Before save show `Global change: affects N locations`, list which branches inherit and which override. Require explicit confirmation for consequential global changes. Preserve posted-invoice snapshots.

### UX-008 | P1 | C/D | No explicit Head Office vs Branch Workspace in Admin

- **Evidence:** [AdminShell navigation](../../admin/src/app/AdminShell.tsx#L23-L128) mixes business catalog, local operations, payroll, stock and finance under Workspace/Growth/Finance/Stock while branch selector sits globally. The [dashboard](../../admin/src/features/dashboard/DashboardPage.tsx#L38-L56) is branch-filtered rather than presenting an independent all-branch leadership home.
- **Impact:** Users must infer if their task belongs to organization or to the selected location.
- **Fix:** Distinct `Head Office` and `Branch: [Name]` contexts. Enforce explicit operation scope and role-aware menu, not just visual hiding.

## P2 — High-impact navigation and data-density usability issues

### UX-009 | C | Two sidebar entries share a route and default tab
- [AdminShell: Packages and Branch Service Prices](../../admin/src/app/AdminShell.tsx#L104-L125) both navigate to `/service-packages`; [ServicePackagesPage](../../admin/src/features/servicePackages/ServicePackagesPage.tsx#L41-L83) starts on `packages` when both permissions exist.
- Result: `Branch Service Prices` click can land in `Packages`. Use `/catalog/prices` or `?tab=prices`, with permission-aware deep links and active breadcrumb.

### UX-010 | C | Global search is navigation search, not record search
- [AdminShell.submitAdminSearch](../../admin/src/app/AdminShell.tsx#L238-L251) finds the first matching authorized menu title; unmatched search does not display feedback.
- Label it `Go to page…` and support a no-results state. Add unified global record search only as a separate deliberate project (scoped permissions, recent items, server search).

### UX-011 | C | Service categories and services both rendered as dense parallel lists
- [ServicesPage](../../admin/src/features/services/ServicesPage.tsx#L388-L479) renders category rows beside a 6-column service list, each with repeated actions; branch names are concatenated inside the service name cell.
- Replace landing page with compact service cards/list (name, category, effective price, status, count). Categories as secondary tab; one selected service opens details panel with Branches/Prices/Staff. Preserve detailed list as an opt-in view.

### UX-012 | C | Category code appears without a semantic label
- [ServicesPage category row](../../admin/src/features/services/ServicesPage.tsx#L395-L400) puts `category.code` below the name, which users may interpret as service count.
- Display `Code: 6` or hide code in compact view. Show actual count only when API has a verified count.

### UX-013 | C | POS opens an employee modal on every service add
- [CatalogPanel.requestAdd](../../pos/src/features/catalog/CatalogPanel.tsx#L105-L126) assigns `pendingService` and clears selected employee for each service; [employee modal](../../pos/src/features/catalog/CatalogPanel.tsx#L374-L426) then asks for selection.
- Improve with compact inline employee choice, last-used eligible suggestion, and fast path when **exactly one** eligible employee exists, with visible editable attribution. Do not silently assign an ineligible employee or skip mandatory staff accounting.

### UX-014 | C | Operational actions hidden under generic POS Tools
- [PosTools](../../pos/src/features/tools/PosTools.tsx#L180-L331) groups Held Bills, Barcode, Benefits, Cash Register, Employee Work into one multi-tab dialog.
- Put `Hold`, `Open/Close Register`, `Invoices` in obvious context-sensitive actions; keep rarely used tools in More. Don't show `Close Register` unless a register is open and permission allows it.

### UX-015 | C | Payment dialog is multi-step even for simple full payment
- [PaymentDialog](../../pos/src/features/payments/PaymentDialog.tsx#L205-L355) uses `Add payment` then `Payments Added` and `Confirm`, even when a single method pays full total.
- Present simple full-Cash/KNET/WAMD fast path; expose `Split payment` when selected. Under the hood preserve quote validation, change computation, cash tendered, idempotency, locked-financial-submit and missing-register handling.
- **Do not** remove backend payment reconciliation to save clicks.

### UX-016 | C | POS operational text is partially hard-coded English
- [RegisterPanel](../../pos/src/features/register/RegisterPanel.tsx#L51-L105) contains English phrases and `Expected cash` formula; [PaymentDialog](../../pos/src/features/payments/PaymentDialog.tsx#L219-L222) includes inline English explanatory text.
- Move strings into existing POS translation resources; verify Arabic RTL and numerical KWD formatting. This is a source-backed localization inconsistency, not a full translation completeness audit.

### UX-017 | C | Stock workspace exposes six horizontal task tabs
- [InventoryPurchasePage](../../admin/src/features/inventory/InventoryPurchasePage.tsx#L22-L29) uses Stock/Suppliers/Purchase orders/Goods receipts/Transfers/Barcode labels; permissions can add/remove tabs per location.
- Use Stock Overview first with four clear task actions: Receive goods, Transfer stock, Adjust stock, Find product. Keep Suppliers/Orders and audit history as second-level views. Show workflow state `Draft → Ordered → Received`.

### UX-018 | C | Reports require multiple category/report/filter decisions
- [ReportsPage](../../admin/src/features/reports/ReportsPage.tsx#L1144-L1258) has report category tabs, report selector, branch selector and additional report-specific filters.
- Start with `Frequently used` (Daily Sales, Day Closing, Collections, Staff/Branch Performance), date presets, current allowed scope and KPI-first preview. Use advanced controls only in detail mode. Do not delete report definitions.
- **Positive:** [clearVisibleReportData](../../admin/src/features/reports/ReportsPage.tsx#L461-L473) already clears prior results; [tabular scope comparison](../../admin/src/features/reports/ReportsPage.tsx#L820-L855) reduces stale-result risk. Regression tests should preserve these protections.

### UX-019 | C/D | Employee setup is technically guided but long
- [EmployeesPage](../../admin/src/features/employees/EmployeesPage.tsx#L468-L563) includes validation and progressive workspace tabs; branch-specific service skills and shift/availability features increase cognitive load.
- For initial create: Name/contact → Assign branches → Assign services → Save; advanced availability, shifts, custom service duration and commission settings live in details later. Keep current skill/branch conflict checks. Do not weaken scheduling validations.

### UX-020 | C/D | Products and stock concern boundaries are mixed
- [ProductsPage](../../admin/src/features/products/ProductsPage.tsx) manages product, barcodes, branch price, stock settings; [Inventory workspace](../../admin/src/features/inventory/InventoryPurchasePage.tsx) manages adjustments, receipts and transfers.
- Group product master details separately from movement transactions; one product details screen should link to stock by branch, but **never** treat product edit as a stock adjustment.

### UX-021 | C/D | Payroll/Commissions tables should be review-only by default
- [PayrollPage](../../admin/src/features/payroll/PayrollPage.tsx) displays periods, detailed entries, approvals and settlement; [CommissionsPage](../../admin/src/features/commissions/CommissionsPage.tsx) includes rules and results.
- Lead with period status, total payroll, approval count and exceptions. Open employee line-items on request. Keep full detail/export/audit trail for accountants.

### UX-022 | C/D | Customers and Loyalty require a cross-module jump
- [CustomersPage](../../admin/src/features/customers/CustomersPage.tsx) manages directory/profile; [LoyaltyPage](../../admin/src/features/loyalty/LoyaltyPage.tsx) performs separate customer search/account review.
- Add permitted customer-profile quick links to loyalty, memberships, invoices and appointments. Must reuse scoped record IDs and avoid exposing records without access.

### UX-023 | C | Administration combines unrelated setup domains
- [AdministrationPage](../../admin/src/features/administration/AdministrationPage.tsx#L15-L51) has Users, Roles, Branches, Modules and Salon Settings in one page.
- Use guided `Set up a branch` and separate central `People & Access` vs `Business Configuration`. Advanced module and tax/payment settings can remain under restricted settings.

### UX-024 | C | Shared IndexTable needs accessible parent semantics
- [AdminSystem.IndexTable](../../admin/src/shared/AdminSystem.tsx#L270-L309) uses div-based `role=row` and `role=columnheader` without `role=table/grid` on outer container; [IndexRow](../../admin/src/shared/AdminSystem.tsx#L311-L339) is clickable with keyboard support.
- Add proper table semantics/relationships or native table for data-heavy views. Test screen-reader reading order, tab navigation, focus, responsive stacking, RTL and action names.

### UX-025 | D | Role-aware, task-first home screens are absent
- Owner needs consolidated performance and approvals; branch manager needs Today's tasks; receptionist needs appointments/queue; cashier needs register + POS.
- This is a design recommendation, **not** a claim of a broken backend permission model. Keep API permission enforcement and current branch isolation.

## Positive safeguards to preserve

- **Backend POS validates service branch assignment twice:** [catalog](../../backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs#L111-L122), [quote/posting](../../backend/src/Salon.Infrastructure/Features/Pos/PosSalePricingService.Lines.cs#L72-L85).
- **Price override selection uses active and effective-date restrictions:** [POS workspace](../../backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs#L146-L155).
- **Financial branch switch has a completion lock:** [POS header](../../pos/src/features/shell/PosHeader.tsx#L81-L81), [checkout branch actions](../../pos/src/features/checkout/useCheckoutShellActions.ts#L30-L55). This should not be removed to streamline UX.
- **Employee module already detects cross-branch skill mismatch:** [EmployeesPage](../../admin/src/features/employees/EmployeesPage.tsx#L506-L511).
- **Report loader clears stale visible data when category/report changes:** [ReportsPage](../../admin/src/features/reports/ReportsPage.tsx#L461-L473).
- **Price override overlap is validated:** [ServicePackageManagementService](../../backend/src/Salon.Infrastructure/Features/ServicePackages/ServicePackageManagementService.cs#L408-L420).
- **Customer app has understandable four-tab primary navigation:** [CustomerShellPage](../../apps/salon_customer/lib/app/customer_shell_page.dart#L22-L38); validate it on devices before redesigning.

## Evidence still needed

1. Screenshots and real save/edit/cancel flows for **every** Admin route, all permission roles, every POS modal, Owner app and Customer app.
2. Screenshots at 1920×1280 touch, 1280×853 Windows scaling, 1440px desktop, 390px phone and Arabic RTL.
3. Test whether Admin route changes currently remount and reset local branch filters. The code risk alone does not prove live misrouting.
4. Actual API/DB comparisons for branch prices, appointment eligibility, refunds, register reconciliations and report outputs on isolated SQL.
5. Screen-reader / keyboard accessibility and touch target checks.
6. Usability session with at least one untrained cashier, receptionist and branch manager: record task completion, wrong-branch actions, errors and time.
7. Baseline and target task-step count, with staff permission and financial invariants unchanged.

## Decision

**Do not begin a broad visual rewrite.** Fix P1 scope/pricing/appointment issues in focused PRs; establish shared navigation/layout patterns; migrate modules incrementally with test gates. See [implementation plan](./implementation-plan.md).
