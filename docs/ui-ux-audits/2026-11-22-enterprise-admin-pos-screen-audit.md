# Salon Enterprise UI/UX screen-by-screen audit (2026-11-22)

**Repository:** `dharmendra1031/Kaifac_salon` — **branch:** `development`. **Scope:** Salon Admin and POS only; both Burhan and Shams run the same published UI build, with different databases/site branding. No application code or production data changed by this audit.

## What was actually inspected

- **Live public page observation:** `https://saloonburhan.com/` Admin sign-in and `https://saloonburhan.com/pos/` POS sign-in were rendered read-only in a browser (no login and no form submissions).
- **Source inspection:** `admin/src/app/App.tsx`, `AdminShell.tsx`, all declared 17 Admin routes and key subcomponents; `pos/src/features/shell/PosApplicationShell.tsx`, `CheckoutPage.tsx`, POS tools/panel files, localization and CSS; publishing and deployment instructions.
- **Production evidence already supplied:** both public websites pass HTML/static asset/API/SQL connectivity smoke checks; both service consolidation databases passed SQL integrity checks. These checks **do not prove** visual quality, checkout behavior, multilingual correctness, 80mm printing, historical reports, or authenticated role UX.
- **Not yet visually inspected:** authenticated dashboards and data screens, 1366x768 actual signed-in viewport, mobile viewport 375px and Arabic RTL in a live authenticated session. Entries below are real-code inventory + design targets; never present them as screenshot-verified bugs.

## Prioritized evidence-backed findings

| ID | Severity | Verified fact / risk | Source | Enterprise action |
|---|---|---|---|---|
| F01 | P0 | Appointments page is permission-routed, and sidebar shows its navigation from permission only. Current site has Appointment module disabled; dashboard still defines appointment KPIs. | `admin/src/app/App.tsx`, `AdminShell.tsx`, `features/dashboard/DashboardPage.tsx` | Filter route/nav/widgets by BOTH granted permission and enabled module/branch entitlement; show empty module state only when appropriate. |
| F02 | P0 | POS features contain literal untranslated English such as `Please select an employee for this service`, `Quick amounts`, `Payments Added`, `Cash register`, `Employee work`, `Day Closing Report`, `Preparing PDF...`, and uncertain-sale text. | `pos/src/features/catalog/CatalogPanel.tsx`, `payments/PaymentDialog.tsx`, `tools/PosTools.tsx`, `checkout/CheckoutPage.tsx` | Move user-facing labels/errors into the existing locale dictionaries, verify Arabic RTL and Hindi. |
| F03 | P1 | Live Admin login: two-panel brand + form, show-password control. Live POS login: single card, no show-password control observed, `login`/`password` placeholders. | Public browser observation 2026-11-22; `admin/src/features/auth/LoginPage.tsx`; `pos/src/features/auth/LoginPage.tsx` | One brand language but tailored workflows; consistent labels, password control, errors, focus and responsive layout. |
| F04 | P1 | Admin uses foundation grayscale/green tokens and a later navy/blue premium layer. POS uses teal/gold. The Admin premium stylesheet contains **495** `!important` declarations and responsive stylesheet another **70**, making cascade changes risky. | `admin/src/styles/tokens.css`, `admin-premium-system.css`, `responsive-content.css`, `pos/src/styles/tokens.css` | Rationalize semantic tokens and component styles incrementally; remove superseded CSS only after pixel regression testing. Do not replace working layouts wholesale. |
| F05 | P1 | EmployeesPage uses browser `window.confirm` for unsaved form changes; unlike the app's styled dialogs. | `admin/src/features/employees/EmployeesPage.tsx` | Reusable accessible confirm dialog and dirty-state guard for tab/branch navigation. |
| F06 | P1 | ReportsPage is **2,016 lines**, EmployeesPage **1,753**, UserAdministrationPanel **1,882**, ProductsPage **1,078**: multiple forms/tables/modes in one file; visual layout and regressions hard to reason about. | exact files in repo | Refactor per-screen/panel boundaries when editing; keep request/permission/business logic centralized, avoid duplicate UI code. |
| F07 | P1 | Admin sidebar places `Packages` under `Stock`, `Employee Performance` under `Workspace`, alongside 17 routes; information architecture is functionally populated but can be harder to scan. | `admin/src/app/AdminShell.tsx` | Reorganize navigation to Overview, Clients & Services, Team, Sales & Finance, Inventory, Administration. Only show authorized items. |
| F08 | P0 | Day Closing has web report and multiple embedded RDLC layouts, including 80mm; there was prior 3-meter receipt/employee repeated-row feedback. Current latest publish has not been independently paper-tested. | `pos/src/features/reports/DayClosingReport.tsx`, `backend/src/Salon.Api/Salon.Api.csproj` | Test 80mm at real printer, aggregate employee-level summary, and compare web totals to physical print & history. |
| F09 | P1 | The current POS desktop CSS already uses a two-column `minmax(0,1fr) minmax(370px,38%)` and hides the left rail outside small screens. Responsive CSS sets header height to 110px for 901–1699px widths. | `pos/src/styles/layout.css`, `pos/src/styles/responsive.css` | Keep close-to-approved 61/39 compact split. Test usable catalog/cart height at 1366×768; avoid extra unnecessary fixed-height rows. |
| F10 | P0 | Both salons share UI build but have distinct service-master IDs/branch price mappings after consolidation. UI and reporting must use live catalog/availability/effective-price APIs rather than assumptions. | service migration results and `admin/src/features/services/ServicesPage.tsx` | Regression against both DBs for services, branch price overrides, employee skills, invoices and PDF. |

## Full screen inventory and work backlog

**Legend:** P0 = release-critical workflow, P1 = first enterprise polish wave, P2 = disabled/deferred module. All rows are **code-located**; “Target / audit” is a specification or test condition, not an allegation that the live screen failed.

### 01. Entry, authentication and application shell

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| E01 | Startup/loading/error gate | **P1** | Explicit retry, authenticated redirect, no blank or indefinite state | `admin/src/app/App.tsx` |
| E02 | Setup: Business identity | **P1** | Three-step wizard; country, salon identity and validations readable | `admin/src/features/setup/SetupPage.tsx` |
| E03 | Setup: Main branch | **P1** | Branch and locale fields logically grouped and saved once | `admin/src/features/setup/SetupStepContent.tsx` |
| E04 | Setup: Owner access | **P1** | Clear strength, password visibility, sensitive field assistance | `admin/src/features/setup/OwnerStep.tsx` |
| E05 | Setup: Confirmation | **P1** | Next sign-in action, completed summary, no secrets | `admin/src/features/setup/SetupSuccess.tsx` |
| E06 | Admin login (live public page observed) | **P0** | Consistent focused login, keyboard/RTL, mobile layout, clear field/help copy | `admin/src/features/auth/LoginPage.tsx` |
| E07 | Admin permission denied | **P1** | Explain unavailable module without dead-end; suitable escape | `admin/src/app/App.tsx` |
| E08 | Admin shell/sidebar/global search/branch switch | **P0** | Role AND module entitlement in navigation; active route, accessible Ctrl+K, consistent branch context | `admin/src/app/AdminShell.tsx` |
| E09 | POS login (live public page observed) | **P0** | Add show/hide password and helpful label/placeholder; match Admin quality | `pos/src/features/auth/LoginPage.tsx` |
| E10 | POS session / branch switch / profile | **P1** | Predictable profile actions and branch switching; preserve unsaved draft | `pos/src/features/shell/PosHeader.tsx` |
| E11 | POS mobile navigation | **P1** | Keyboard, 375px reachability, cart vs catalog counts and no overlays blocking actions | `pos/src/features/shell/PosSidebar.tsx` |

### 02. Core Admin workspace and service/customer masters

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| A01 | Dashboard KPI/date/branch selection | **P0** | Only enabled modules shown, accurate date/branch metrics, chart/table hierarchy | `admin/src/features/dashboard/DashboardPage.tsx` |
| A02 | Dashboard sales trend + appointments/attention | **P1** | Visible data states; appointment widget hidden/replaced when disabled | `admin/src/features/dashboard/DashboardPage.tsx` |
| A03 | Employee performance | **P1** | Ranked metrics, drill-through, branch/date filters, export parity | `admin/src/features/dashboard/EmployeePerformanceDashboard.tsx` |
| A04 | Services directory (Active/All) | **P0** | One catalog row per shared service with explicit branches & effective prices | `admin/src/features/services/ServicesPage.tsx` |
| A05 | Service category master | **P1** | Category hierarchy, guarded deactivate, bilingual list/search | `admin/src/features/services/ServiceCategoryForm.tsx` |
| A06 | Service add/edit/details | **P0** | Service-wide identity vs branch-specific attributes clearly separated | `admin/src/features/services/ServiceForm.tsx` |
| A07 | Branch-specific service prices | **P0** | Base vs override and effective price unmistakable; no accidental cross-branch edits | `admin/src/features/services/BranchServicePriceEditor.tsx` |
| A08 | Customers directory and bulk actions | **P1** | Fast search, status filters, pagination, destructive action confirmations | `admin/src/features/customers/CustomersPage.tsx` |
| A09 | Customer create/edit | **P1** | Phone rules, fields grouped, validation at source, clean save | `admin/src/features/customers/CustomerForm.tsx` |
| A10 | Customer detail/visits | **P1** | Overview, invoices, contact, history organized with clear tabs | `admin/src/features/customers/CustomerDetailsPanel.tsx` |
| A11 | Employees directory | **P1** | Dense directory, active/branch filters, predictable selection | `admin/src/features/employees/EmployeesPage.tsx` |
| A12 | Employee profile add/edit | **P1** | Sectioned form with one Save/Cancel standard; no native confirm | `admin/src/features/employees/EmployeeProfileForm.tsx` |
| A13 | Employee branches & service skills | **P0** | Effective skill access across branches crystal-clear; no hidden changes | `admin/src/features/employees/EmployeesPage.tsx` |
| A14 | Employee recurring availability | **P2** | Hidden/disabled if appointment availability module off | `admin/src/features/employees/EmployeesPage.tsx` |
| A15 | Employee date-specific shifts | **P2** | Hidden/disabled if shifts module off | `admin/src/features/employees/EmployeesPage.tsx` |
| A16 | Employee read-only profile | **P1** | Same visual data layout as editor without pretending fields are editable | `admin/src/features/employees/ReadOnlyEmployeeProfile.tsx` |

### 03. Products, inventory, attendance, payroll

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| I01 | Products directory | **P1** | Searchable product table with price, active, barcode, stock indicators | `admin/src/features/products/ProductsPage.tsx` |
| I02 | Product create/edit | **P1** | Separate product master vs branch operations; unsaved change guard | `admin/src/features/products/ProductsPage.tsx` |
| I03 | Product barcode management | **P1** | No barcode conflicts, scanner-friendly flow | `admin/src/features/products/ProductsPage.tsx` |
| I04 | Product branch pricing/reorder | **P0** | Branch stock, reorder, effective price distinctly labeled | `admin/src/features/products/ProductsPage.tsx` |
| I05 | Stock balance | **P0** | At-a-glance quantity by branch, reserved/available, low stock | `admin/src/features/inventory/StockTab.tsx` |
| I06 | Suppliers | **P1** | Create/edit/list and safe deactivation | `admin/src/features/inventory/SuppliersTab.tsx` |
| I07 | Purchase orders | **P1** | Draft -> submitted -> received status, clear totals, confirmations | `admin/src/features/inventory/PurchaseOrdersTab.tsx` |
| I08 | Goods receiving | **P0** | Partial receiving/variance errors visible before posting | `admin/src/features/inventory/GoodsReceiptsTab.tsx` |
| I09 | Stock transfers | **P0** | Source, destination, quantity and status prominent, prevent same-branch mistakes | `admin/src/features/inventory/TransfersTab.tsx` |
| I10 | Barcode labels | **P1** | Print size, preview, quantity and output labels tested | `admin/src/features/inventory/BarcodeLabelsTab.tsx` |
| I11 | Attendance | **P1** | Branch/date views, manual correction audit, mobile table | `admin/src/features/attendance/AttendancePage.tsx` |
| I12 | Time-off requests | **P1** | Pending/approved/rejected states and permission-scoped actions | `admin/src/features/attendance/AttendancePage.tsx` |
| I13 | Commission rules | **P1** | Rules list, eligibility clarity and validation | `admin/src/features/commissions/CommissionsPage.tsx` |
| I14 | Commission earnings/reversals | **P0** | Earnings vs reversals and permission to reverse unambiguous | `admin/src/features/commissions/CommissionsPage.tsx` |
| I15 | Payroll periods & entries | **P0** | Draft/approved/paid visually distinct with immutable posted periods | `admin/src/features/payroll/PayrollPage.tsx` |
| I16 | Payroll edit/approval/pay dialogs | **P0** | Second confirmation for irreversible actions, clear amounts and roles | `admin/src/features/payroll/PayrollPage.tsx` |

### 04. Growth, membership, loyalty, appointments

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| G01 | Membership plans directory | **P1** | Readable plan comparison and status | `admin/src/features/membershipPlans/MembershipPlansPage.tsx` |
| G02 | Membership plan editor | **P1** | Validity, discounts and branch pricing explained | `admin/src/features/membershipPlans/MembershipPlanForm.tsx` |
| G03 | Subscription directory | **P1** | Customer, active/expired, branch visibility | `admin/src/features/membershipSubscriptions/MembershipSubscriptionsPage.tsx` |
| G04 | Subscription detail/cancel | **P0** | Show financial/usage impact, reason, confirm, no silent deletion | `admin/src/features/membershipSubscriptions/MembershipSubscriptionCancelDialog.tsx` |
| G05 | Loyalty customer search | **P1** | Fast find; balance and branch context visible | `admin/src/features/loyalty/LoyaltyPage.tsx` |
| G06 | Loyalty ledger & adjustment | **P0** | Earn/redeem vs manual adjustments, reason, no ambiguity | `admin/src/features/loyalty/LoyaltyMovementDialog.tsx` |
| G07 | Loyalty reversal | **P0** | Reference transaction and required reversal reason | `admin/src/features/loyalty/LoyaltyReversalDialog.tsx` |
| G08 | Service packages directory | **P1** | Package identity, availability, included services | `admin/src/features/servicePackages/ServicePackagesPage.tsx` |
| G09 | Service package editor | **P1** | Included quantities and branch rules clearly visible | `admin/src/features/servicePackages/ServicePackageForm.tsx` |
| G10 | Appointments calendar | **P2** | Module disabled: hide entry point; when enabled, scheduler conflict handling | `admin/src/features/appointments/AppointmentViews.tsx` |
| G11 | Appointments list/detail | **P2** | Module disabled: hide; when enabled, status and customer/staff cues | `admin/src/features/appointments/AppointmentDetailsPanel.tsx` |
| G12 | Appointment editor | **P2** | Module disabled: hide; when enabled, collision validation and slot feedback | `admin/src/features/appointments/AppointmentEditor.tsx` |

### 05. Reports, documents and printed output

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| R01 | Reports category navigation | **P0** | Group by business task; avoid excessive horizontal tabs and category hopping | `admin/src/features/reports/ReportsPage.tsx` |
| R02 | Report selection, branch/date/filters | **P0** | Date and summary/details controls clear, Apply state predictable | `admin/src/features/reports/ReportsPage.tsx` |
| R03 | Sales summary/dashboard/totals | **P0** | Correct KPIs, totals, provenance and consistent currency formatting | `admin/src/features/reports/ReportsPage.tsx` |
| R04 | Report Details table | **P0** | Sticky headers, column alignment, one business row per entity where intended | `admin/src/features/reports/ReportsPage.tsx` |
| R05 | CSV export / PDF print | **P0** | What you see vs printed/exported values must match; role guarded | `admin/src/features/reports/ReportsPage.tsx` |
| R06 | Admin Day Closing detail view | **P0** | Employee/service group totals compact, readable, no repeat spam | `admin/src/features/reports/DayClosingReportView.tsx` |
| R07 | 80mm/receipt RDLC reports | **P0** | Validate 80mm page, employee summary, physical receipt length, totals and bilingual | `backend/src/Salon.Api/Salon.Api.csproj` |
| R08 | POS Employee Work report | **P0** | Summary/detail grouping by employee, not repeated service rows by default | `pos/src/features/reports/EmployeeWorkReport.tsx` |
| R09 | POS Day Closing report | **P0** | 80mm and full formats with deliberate aggregation and print preview | `pos/src/features/reports/DayClosingReport.tsx` |

### 06. Administration settings, roles and compliance

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| M01 | Users and branch assignment | **P0** | Master list, role grants, branch scopes, save/undo obvious | `admin/src/features/administration/UserAdministrationPanel.tsx` |
| M02 | Roles & permission matrix | **P0** | Nested permissions, clear defaults and protected roles | `admin/src/features/administration/RoleAdministrationPanel.tsx` |
| M03 | Salon branches | **P0** | Identifiers, status, branch scope; warn on deactivation | `admin/src/features/administration/BranchAdministrationPanel.tsx` |
| M04 | Module entitlements | **P0** | Enabled/disabled state reflected immediately in whole UI; dependencies | `admin/src/features/administration/ModuleAdministrationPanel.tsx` |
| M05 | Currency/timezone/tax/languages/payment methods | **P1** | Separate blocks and save scopes; effective setting/inheritance visible | `admin/src/features/administration/SettingsAdministrationPanel.tsx` |
| M06 | Branch override settings | **P1** | Inheritance vs override chips, explicit Reset-to-inherit | `admin/src/features/administration/BranchOverrideSettingsPanel.tsx` |
| M07 | Branch feature switches | **P0** | Appointments etc disappear from UI when disabled | `admin/src/features/administration/BranchFeatureSettingsPanel.tsx` |
| M08 | Booking policy | **P2** | Disabled in current rollout; hide irrelevant controls until enabled | `admin/src/features/administration/BookingPolicySettingsPanel.tsx` |
| M09 | Customer signup policy | **P1** | OTP/activation choices with validation and clear customer impact | `admin/src/features/administration/CustomerSignupSettingsPanel.tsx` |
| M10 | Tax rule settings | **P1** | Tax model preview and saved status | `admin/src/features/administration/TaxSettingsPanel.tsx` |
| M11 | Notification templates | **P1** | Language, channel, scope and preview grouped before save | `admin/src/features/administration/NotificationTemplateSettingsPanel.tsx` |
| M12 | Global foundation tab group | **P1** | Six advanced tabs need progressive disclosure, not forms stacked everywhere | `admin/src/features/administration/FoundationSettingsPanel.tsx` |

### 07. POS terminal — whole shift workflow

| ID | Screen or dialog | Priority | Enterprise acceptance / current audit task | Code anchor |
|---|---|---|---|---|
| P01 | POS session / shared one-screen layout | **P0** | Reference 61/39 catalog/cart, no desktop permanent rail, 1366×768 viewport-safe | `pos/src/features/checkout/CheckoutPage.tsx` |
| P02 | Catalog tabs and category rail | **P0** | Immediate search, category and service/product switching, no clipped labels | `pos/src/features/catalog/CatalogPanel.tsx` |
| P03 | Service employee picker dialog | **P0** | Localized, valid employees for branch only; keyboard and touch safe | `pos/src/features/catalog/CatalogPanel.tsx` |
| P04 | Customer search and walk-in drawer | **P0** | Search -> select -> edit guest, avoid duplicate identity confusion | `pos/src/features/customers/CustomerPanel.tsx` |
| P05 | POS new customer | **P1** | Fast minimal capture, validates phone, returns to active sale | `pos/src/features/checkout/NewCustomerModal.tsx` |
| P06 | Cart panel + summary | **P0** | Always visible on desktop, sticky total and pay; line discounts/qty/staff clear | `pos/src/features/cart/CartPanel.tsx` |
| P07 | Cart line actions | **P0** | Clear selected row, quantity, employee, price and item-type feedback | `pos/src/features/cart/CartLine.tsx` |
| P08 | Bill options/discount drawer | **P0** | Reason, tax, discount and net total preview before Apply | `pos/src/features/cart/BillOptionsDialog.tsx` |
| P09 | Line override/employee drawer | **P0** | Edit without losing cart; branch eligibility, reason & validation | `pos/src/features/cart/LineOptionsDrawer.tsx` |
| P10 | Payment popup / quick amounts | **P0** | Single consistent total, keypad, tendered/change, split and balance | `pos/src/features/payments/PaymentDialog.tsx` |
| P11 | Payment method and collected payment list | **P0** | Method allocation, remaining and invalid entry visible, prevent double submit | `pos/src/features/payments/AddedPayments.tsx` |
| P12 | Payment completion / unknown outcome | **P0** | Clear success/retry semantics, no duplicate invoices, print reachable | `pos/src/features/checkout/CheckoutPage.tsx` |
| P13 | Held bills / resume | **P0** | Hold/resume/delete with customer, total, creator and last-updated cues | `pos/src/features/held-bills/HeldBillsPanel.tsx` |
| P14 | Held customer quick strip | **P1** | Does not steal catalog viewport, easy discoverability | `pos/src/features/held-bills/HeldCustomersBar.tsx` |
| P15 | Barcode scanning | **P1** | Scanner focus, exact match, stock feedback, non-product modules hidden | `pos/src/features/barcode/BarcodePanel.tsx` |
| P16 | Customer benefits | **P1** | Loyalty/membership/benefits in a single explainable flow | `pos/src/features/customer-benefits/CustomerBenefitsPanel.tsx` |
| P17 | Cash register | **P0** | Open/close, variance approvals, cash reconciliation warnings | `pos/src/features/register/RegisterPanel.tsx` |
| P18 | POS invoice history | **P0** | Filters, table readability, quick invoice detail and print | `pos/src/features/invoices/InvoiceHistory.tsx` |
| P19 | Invoice detail/refund/void | **P0** | Refund quantity/reason and void warnings; irreversible actions confirm | `pos/src/features/invoices/InvoiceDetail.tsx` |
| P20 | POS tools modal + 5 inner tabs | **P1** | Held/Barcode/Benefits/Register/Reports consistently keyboard accessible | `pos/src/features/tools/PosTools.tsx` |
| P21 | POS report picker | **P1** | Employee work vs Day Closing obvious, localized and permission filtered | `pos/src/features/tools/PosTools.tsx` |

## Approved enterprise UI implementation standard

1. **Frontend-first, safe:** ship screen by screen on `development`; design and layout fixes before new business logic; no duplicate state, dead CSS, fake KPI data or overengineering. Preserve all currently working backend contracts and permission checks.
2. **One design system:** brand-aware, consistent typography, control sizes, spacing, light surfaces, legible tables, restrained color; POS purposefully more compact than Admin. One hierarchy for primary/secondary/destructive actions and feedback.
3. **Desktop / terminal:** fixed-width sidebar only in Admin; POS catalog/cart ~61/39 and no permanent desktop navigation rail. Target 1366x768 plus 1920x1080; all primary controls visible with minimal nested scroll.
4. **Mobile / zoom:** test 320px, 375px and 768px as well as 200% zoom; avoid clipped labels and dialogs; 44px touch targets where applicable.
5. **Locales:** English, Arabic RTL and Hindi on ALL user-facing text, forms, error messages, buttons, print previews and useful empty states. Currency and branch business date from server.
6. **Role/module security UX:** server is the authority; client hides unauthorized or disabled navigation, never invents access; changing branch cannot silently discard unsaved changes or cross salon boundaries.
7. **Financial safety:** posting, refund, void, payroll approval and closing need visible consequences, reliable status feedback and protection from double-click/unknown responses. No live payment tests without controlled safe test workflow.
8. **States:** loading skeleton/progress, empty, filter-empty, offline, validation, forbidden, and retry are designed as first-class UI states.
9. **Print/reports:** tabular sums, CSV, web summary/details, A4 PDF and 80mm RDLC checked against same known transactions; maintain historical invoice alias interpretation.
10. **Visual signoff:** before marking any screen complete, screenshot at 1366x768 and 375px, RTL screenshot, keyboard tab order, role/branch matrix and current production smoke tests. No claim of “pixel perfect” without a visual baseline.

## Execution order (one screen at a time)

- **Wave 1:** Admin login -> POS login -> Admin shell/sidebar -> Dashboard. Lock design tokens/components and remove obvious active-module navigation confusion.
- **Wave 2:** Services list/categories/editor/branch prices -> Customers -> Employee directory/profile/skills; protect real migrated branch pricing and eligibility.
- **Wave 3:** POS catalog/customer/cart -> employee picker -> bill options -> Payment popup -> held bills -> invoice history/refund -> register -> 80mm day-closing/employee work reports.
- **Wave 4:** Inventory/products/purchase/transfer -> Finance/payroll/commissions -> Membership/loyalty/packages -> Reports category, summary/detail/export -> Users/roles/branches/settings.
- **Wave 5:** Full EN/AR/HI, 320/375/mobile, 200% zoom, keyboard and screenshot regression; signed-in smoke tests on Burhan and Shams separately.

**Change control:** audit-only commit. This audit does not authorize production changes, SQL reruns, or in-scope feature activation (Appointments remains disabled). Next engineering task is E06 Admin login comparative baseline, followed by E09 POS login. The existing checkout/payment behavior must continue to work through changes.
