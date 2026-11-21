# Full software UX audit coverage register

**Baseline:** `development`, 2026-11-01. **This file is an inspection ledger, not a completed test report.**

## Status definitions

- **CODE REVIEWED:** inspected component or related logic; observations exist in `findings.md`. Not equivalent to rendered UI or real data testing.
- **LIVE REFERENCE SEEN:** previously inspected an authenticated Services page (one branch context); no comprehensive click-through.
- **RUNTIME PENDING:** real browser/API interactions and screenshots not validated.
- **REGRESSION PENDING:** tests in `implementation-plan.md` require execution after each actual change.

## Admin routes (route list from `admin/src/app/App.tsx`)

| Route | Functional area | Source owner | Main UX issue/check | Evidence level |
|---|---|---|---|---|
| `/dashboard` | Dashboard | `features/dashboard/DashboardPage.tsx` | Branch context, date/timezone, KPI clarity, stale responses | Code reviewed; runtime pending |
| `/employee-performance` | Performance | Employee performance feature + reports | Employee/branch scope, ranking and totals | Route inspected; full component/runtime pending |
| `/services` | Service master/categories | `features/services/ServicesPage.tsx`, `ServiceForm.tsx` | Dense category + services layout, duplicate price meaning, branch selection | Code reviewed + prior live reference |
| `/service-packages` | Packages & branch prices | `features/servicePackages/ServicePackagesPage.tsx` | Same route reached from two menu labels; wrong default tab | Code reviewed; runtime pending |
| `/customers` | Customer directory | `features/customers/CustomersPage.tsx` | Discoverability, customer activity drilldown and quick search | Code reviewed; runtime pending |
| `/membership-plans` | Membership catalog | `features/membershipPlans/MembershipPlansPage.tsx` | Pricing/branch scoping, progress, setup | Code reviewed; runtime pending |
| `/membership-subscriptions` | Membership lifecycle | `features/membershipSubscriptions/MembershipSubscriptionsPage.tsx` | Status clarity, POS-origin purchase vs Admin view | Code reviewed; runtime pending |
| `/loyalty` | Loyalty ledger | `features/loyalty/LoyaltyPage.tsx` | Separate customer search, permissions, point audit | Code reviewed; runtime pending |
| `/employees` | Employee profiles | `features/employees/EmployeesPage.tsx` | Progressive create, branch skill mismatch, dirty form | Code reviewed; runtime pending |
| `/attendance` | Attendance/time off | `features/attendance/AttendancePage.tsx` | Daily vs history view, forms/tables, timezone | Code reviewed; runtime pending |
| `/commissions` | Commission rules | `features/commissions/CommissionsPage.tsx` | Rules vs earned totals, advanced detail default | Code reviewed; runtime pending |
| `/payroll` | Payroll lifecycle | `features/payroll/PayrollPage.tsx` | Period-first approval vs employee table | Code reviewed; runtime pending |
| `/products` | Product master | `features/products/ProductsPage.tsx` | Master/barcode/branch stock clutter, price semantics | Code reviewed; runtime pending |
| `/inventory` | Stock & purchases | `features/inventory/InventoryPurchasePage.tsx` + six tabs | Six-tab task finding, operating/viewing branch | Code reviewed; runtime pending |
| `/appointments` | Booking | `features/appointments/AppointmentsPage.tsx` | Branch-local dates, options and eligible service lists | Code reviewed; runtime pending |
| `/reports` | Financial/management reports | `features/reports/ReportsPage.tsx` | Report discovery, filter/scope, stale rows, print parity | Code reviewed; runtime pending |
| `/administration` | Users/roles/branches/settings | `features/administration/AdministrationPage.tsx` | Configuration grouping and guided setup | Code reviewed; runtime pending |
| `/login`, `/setup` | Sign-in and setup | `features/auth/LoginPage.tsx`, setup feature | New-user path, role errors, setup resume | Route + login code reviewed; runtime pending |

### Admin supporting tabs needing explicit testing

| Workspace | Subfeatures | Why this matters |
|---|---|---|
| Inventory | Stock, Suppliers, Purchase Orders, Goods Receipts, Transfers, Barcode Labels | Stock movement and purchase state transitions are financial/inventory critical |
| Administration | Users, Roles, Branches, Modules, Salon settings | Role and cross-branch permission leakage prevention |
| Services | Categories, Service master, Price overrides, Packages | Shared master/branch price/collision correctness |
| Employees | Profile, branches, service skills, availability, shifts | Appointment conflict and POS staff billing |
| Reports | Sales, finance, staff, branch, taxes, returns, day closing | Filter parity and financial reconciliation |
| Membership | Plans, subscriptions, POS assignment | Branch-specific entitlements and sale consistency |

## POS Web feature inventory

| Feature | Source owner | Risk to check after redesign | Evidence |
|---|---|---|---|
| POS shell/header | `pos/src/features/shell/` | Branch/POS/cashier, pending financial completion lock | Code reviewed |
| Catalog | `pos/src/features/catalog/CatalogPanel.tsx` | Employee eligibility, search, service/product price | Code reviewed |
| Cart | `pos/src/features/cart/CartPanel.tsx` | Totals, discounts, quantity, shortcuts, hold | Code reviewed |
| Checkout coordination | `pos/src/features/checkout/` | Quote refresh, dirty draft, branch switching, idempotent recovery | Code reviewed |
| Payment | `pos/src/features/payments/PaymentDialog.tsx` | Cash tender/change, KNET/WAMD, split, lock/retry | Code reviewed |
| Invoice history/returns | `pos/src/features/invoices/` | Refund/void authorizations, printed amounts, history | Code reviewed |
| Held bills | `pos/src/features/held-bills/` | Restore full customer/staff/discount context, branch isolation | Code reviewed |
| Cash register | `pos/src/features/register/` | Opening/closing, counted cash, variance approval | Code reviewed |
| POS tools | `pos/src/features/tools/PosTools.tsx` | Action discoverability; no hidden critical closing | Code reviewed |
| Barcode/Benefits | `pos/src/features/barcode/`, `customer-benefits/` | Eligibility, scanner focus, discounts/entitlements | Code structure reviewed; runtime pending |

## Mobile apps

| App | Main navigation | Audit position |
|---|---|---|
| Customer Flutter | `CustomerShellPage`: Home / Bookings / Offers / More(Profile) | Four destinations are structurally compact. Booking/reschedule/cancel and RTL need device UAT |
| Owner Flutter | `OwnerRootPage` → `OwnerDashboardPage` | Dashboard-centric. Branch comparison/alerts and navigation need device UAT |

## Technical and accessibility checks

- Locales: English, Arabic RTL, Hindi, translated labels and API errors.
- Layout targets: 1920×1280 touch; 1280×853 scaled Windows; 1440 desktop; 390 phone; tablet.
- Accessibility: correct table semantics, live errors, interactive label, tablist keyboard support, focus restoration, modals.
- Operations: slow network, offline status, 401/403 role changes, zero results, large datasets, concurrent updates.
- Financial: branch-local date, decimal precision KWD (3 digits), actual invoice vs report/printing, refunds, register reconciliation.
- DB: no data migration just for UX and no nonnumeric new IDs.

## Next human/browser test evidence ledger

For each module record:
```
Module / route:
Role, operating branch and viewing filter:
Device / size / locale:
Action sequence:
Expected:
Actual:
Screenshot references:
API request branch and status:
Related DB record ID (numeric):
Regression IDs (T01–T42):
PASS / FAIL / BLOCKED:
Developer reviewer:
```

Every module in this register starts as **RUNTIME PENDING** until such a record exists. No production or test DB was modified in preparing these documents.
