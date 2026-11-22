# Salon — role-by-role enterprise UI/UX review (2026-11-22)

**Source of truth:** `development` source of `dharmendra1031/Kaifac_salon`. Scope: Admin web, POS web, Owner Flutter app and Customer Flutter app. This document is **audit and prioritized acceptance plan**, not an implementation or production-test certificate. No application source, permissions or production data modified.

**Evidence boundary:** Public Burhan/Shams Admin/POS deployments passed basic asset/API/SQL smoke checks in user-provided PowerShell logs; SQL service-master integrity verified separately. The *authenticated* screens below were inspected **in source code**, not visually in authenticated production sessions. Before visual sign-off test actual roles, data and permissions at 1366x768, 1920x1080, 375x812 and Arabic RTL. Real role assignments can differ from starter templates.

## 1. Actual role model / login surfaces

Roles from `backend/src/Salon.Infrastructure/Features/InitialSetup/SetupRoleTemplates.cs`, `backend/src/Salon.Infrastructure/Persistence/Seeding/StarterRoleSynchronizer.cs`, `OwnerPermissionSynchronizer.cs`:

| User / default role | Authenticated surface | Default scope and screen expectations | Source fact / audit gap |
|---|---|---|---|
| Salon Owner (`OWNER`) | Admin web, POS if branch access, separate Owner Flutter app | All active permission codes seeded to owner; global and branch management | Admin web full modules, but mobile Owner app only has dashboard-led tab sections, not parity with Admin console |
| Branch manager (`BRANCH_MANAGER`) | Admin web + POS | Branch reporting, customers, services view, staff, limited inventory, POS sale/discount/refund/void | Needs branch-focused cockpit and differentiated elevated POS actions |
| Receptionist (`RECEPTIONIST`) | Admin web | Customer create/manage, services view, employees view; appointment permissions | Appointments currently disabled in rollout; receptionist lacks `pos.view` in default template. Their daily work surface may be disconnected from counter billing |
| Cashier (`CASHIER`) | POS web | `pos.view`, `pos.create_sale`, `pos.day_closing_report` | POS-first login; refunds, voids, manual discounts NOT granted by default. Admin dashboard is reachable by auth even if empty |
| Service staff (`SERVICE_STAFF`) | No finished staff-specific workspace demonstrated | Starter permissions are empty | **Functional/UX gap:** cannot claim staff dashboard, own-bookings or employee self-service is complete |
| Inventory manager (`INVENTORY_MANAGER`) | Admin web | Products, inventory, purchasing/receiving/transfers, branch viewing | Need stock/receiving landing rather than unhelpful sales dashboard |
| Accountant (`ACCOUNTANT`) | Admin web | Reporting/export, payroll view, commission view, purchase view | Need finance/reconciliation landing; no POS permissions by default |
| HR/Payroll manager (`HR_PAYROLL_MANAGER`) | Admin web | Employees, attendance, commission, payroll read/manage | Need people operations landing; do not show irrelevant sales placeholder tiles |
| Customer (mobile app user) | Customer Flutter app | Signup/signin, catalog, booking, bookings, offers, benefits and profile | Appointment rollout disabled: validate navigation/hero/book flow and explicit disabled state before release |
| Platform/Super Admin | Not found as a distinct current Admin route or starter role in inspected source | **Not implemented/verified as separate portal by this audit** | Do not confuse salon `OWNER` with SaaS platform super-admin |

Role-based visibility **must be determined from effective branch-scoped permissions AND enabled module entitlements**, not the role name alone. Admin route permissions: `admin/src/app/App.tsx`; sidebar: `admin/src/app/AdminShell.tsx`. POS gate: `pos/src/app/App.tsx`.

## 2. Sequential screen path per user

Legend: **P0** critical for role flow/security/data accuracy, **P1** enterprise usability, **P2** disabled/deferred. A listed source file means a screen exists in code, NOT screenshot acceptance.

### 2.1 Salon OWNER — Admin web (primary)

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| O01 | Entry/status/login | P0 | Salon identity + secure session; SSO not assumed; errors, language, mobile keyboard |
| O02 | Default Dashboard | P0 | KPI permission/data-source awareness, correct salon currency and business date, hide disabled appointment modules |
| O03 | Shell, search, branch selector | P0 | One current branch context, unsaved editor protection, no generic browser confirm/alert |
| O04 | Services and categories | P0 | Shared service master, branch eligibility, price override shown separately; safe edit |
| O05 | Employee list/profile/skills/branches | P0 | Effective per-branch skills and employee access obvious; bulk edits safely previewed |
| O06 | Customers and visits | P1 | Fast search, stable pagination, history and safe edit |
| O07 | Products and inventory | P0 | Stock by branch, receiving, purchases, transfers, audit trail |
| O08 | Attendance/commission/payroll | P0 | State, deductions/reversals, confirm payment/approval |
| O09 | Membership/loyalty/packages | P1 | Eligibility, liabilities, expiry, validation |
| O10 | Reports and 80mm day-closing | P0 | Summary vs Details, discounts, employee aggregation, printed PDF parity |
| O11 | Admin users/roles/branches/modules/settings | P0 | Save scope, inheritance, module entitlement, protected Owner, no confusing cross-branch effects |
| O12 | Switch branch, return, logout | P0 | Dirty-state protection, authenticated branch scope, predictable return destination |

Sources: `admin/src/app/App.tsx`, `AdminShell.tsx`, `features/dashboard/`, `services/`, `employees/`, `customers/`, `inventory/`, `reports/`, `administration/`.

### 2.2 Branch Manager — Admin + POS

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| BM01 | Login & assigned branch | P0 | Default branch is explicit, unauthorized branch invisible |
| BM02 | Branch Dashboard | P0 | Branch-only KPIs and actionable exception list |
| BM03 | Customers / services / employees | P0 | Respect template's view/manage split; employee modifications scoped |
| BM04 | Attendance / inventory | P1 | Read-only vs manage actions accurately reflected |
| BM05 | Reports | P0 | Selected branch and export permission; avoid report data leakage |
| BM06 | POS sale / discount / refund / void | P0 | Elevated actions clearly separated with confirmation/audit; no silent irreversible actions |
| BM07 | Day close | P0 | Reconciliation, invoice count and staff totals accurately grouped |
| BM08 | Branch switch/logout | P0 | Preserve unsaved sale; prevent cross-branch state leakage |

### 2.3 Receptionist — Admin (appointments currently disabled)

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| RE01 | Login and assigned branch | P0 | Clear daily action landing |
| RE02 | Customer lookup and add | P0 | Phone search, optional guest vs customer, no duplicate creation |
| RE03 | Services catalogue read-only | P0 | Display effective prices; no edit controls |
| RE04 | Employee listing read-only | P1 | Correct branch availability |
| RE05 | Appointment flow | P2 | **Hide if branch feature disabled**; do not expose dead calendar actions |
| RE06 | Counter POS | P0 | **Not accessible with default role**; decide business intent before granting POS or designing receptionist billing UI |

### 2.4 CASHIER — POS (primary)

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| CA01 | POS login / session / branch | P0 | Branch selected with `pos.view`; errors, password visibility, keyboard |
| CA02 | Checkout shell / catalog / service search | P0 | Approved compact reference layout; responsive, category filters, no duplicated services |
| CA03 | Service selection and eligible employee | P0 | Accurate source-branch skills following service migration |
| CA04 | Customer / guest lookup | P0 | Fast and non-blocking, no overbroad create permissions |
| CA05 | Cart item / quantity / line options / discount | P0 | Permission gate and clear explicit discount reason |
| CA06 | Hold/resume bill | P0 | No data loss or duplicate line keys |
| CA07 | Payment popup/split/tender/change | P0 | Multiple methods and amounts, recoverable network errors, double-submit lock |
| CA08 | Receipt/invoice history/reprint | P0 | History and current invoice align; 80mm proof |
| CA09 | Cash register / Day Closing / Employee Work | P0 | Cashier day-close access based on permission; avoid exposing unauthorized financial controls |
| CA10 | Barcode/benefits | P1 | Hide unless enabled module and branch permissions |
| CA11 | Logout / switch branch | P0 | Held draft persisted or guarded before exit |

Sources: `pos/src/features/checkout/CheckoutPage.tsx`, `catalog/`, `cart/`, `customers/`, `payments/`, `invoices/`, `held-bills/`, `reports/`, `tools/PosTools.tsx`.

### 2.5 INVENTORY_MANAGER — Admin

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| IM01 | Login to stock dashboard/branch | P0 | Stock-focused landing, not Sales KPI placeholder |
| IM02 | Product directory, barcode, price | P1 | Branch/catalog identity separated |
| IM03 | Stock balances | P0 | Available vs physical stock, low-stock, branch scope |
| IM04 | Suppliers | P1 | Identity, search, safe deactivate |
| IM05 | Purchase orders | P0 | Draft → approval/receiving; status and totals |
| IM06 | Goods receipt | P0 | Partial receipt/variance, confirmation before posting |
| IM07 | Stock transfers | P0 | Source/destination and in-transit lifecycle clear |
| IM08 | Branch view and audit | P1 | No unauthorized branch edit or financial data |

### 2.6 ACCOUNTANT — Admin

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| AC01 | Login / finance landing | P0 | Show only available finance data, not empty generic cards |
| AC02 | Reports branch/date/summary/details | P0 | Correct currency, filter, grand totals, historical aliases |
| AC03 | Export/print | P0 | Export permission explicit; PDF/CSV data parity |
| AC04 | Payroll view | P0 | Read-only without manage permission |
| AC05 | Commissions view | P1 | No unauthorized reversals |
| AC06 | Purchase view | P1 | Read-only receipt and PO summary |
| AC07 | Logout | P1 | Normal |

### 2.7 HR_PAYROLL_MANAGER — Admin

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| HR01 | Login / employee operations landing | P0 | Team/attendance-first cockpit |
| HR02 | Employee directory/profile | P0 | Forms grouped; unsaved guard; PII visibility scoped |
| HR03 | Attendance/time off | P0 | Editable vs non-editable states; audit trail |
| HR04 | Commission rules and earnings | P0 | Guarded changes/reversals |
| HR05 | Payroll period/draft/approve/pay | P0 | Lifecycle/permissions, irreversible action confirmation |
| HR06 | Logout | P1 | Normal |

### 2.8 SERVICE_STAFF — gap

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| ST01 | Staff login | P0 | Starter role presently has **zero** permissions |
| ST02 | Own work / attendance / earnings | P0 | Not a completed dedicated frontend from reviewed code; needs product decision and scoped own-only API grants |
| ST03 | No-access feedback | P1 | Avoid empty dashboard / accidental feature exposure |

### 2.9 OWNER mobile Flutter app — distinct from Admin web

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| OM01 | Owner login | P0 | Clear brand/session/errors |
| OM02 | Dashboard / branch context | P0 | Correct branch totals, quick range picker |
| OM03 | Appointments tab | P2 | **Bottom navigation declares tab unconditionally**; hide/disable if appointments feature off |
| OM04 | Reports tab | P1 | Financial details and drilldown match backend entitlements |
| OM05 | Inventory tab | P1 | Actual status/metrics vs expectation |
| OM06 | More / employee performance | P1 | Relevant actionable menu and readability |
| OM07 | Locale change/logout | P1 | RTL, session and safe actions |

Sources: `apps/salon_owner/lib/app/owner_root_page.dart`, `features/dashboard/presentation/owner_dashboard_page.dart`.

### 2.10 CUSTOMER mobile Flutter app — distinct user identity

| Order | Screen / intent | P | Review / acceptance |
|---|---|---|---|
| CU01 | Splash / startup / authentication and recovery | P0 | Safe progress/error, no forced signup for browsing if allowed |
| CU02 | Home / branch selection / services | P0 | Catalog master, availability, price accurate per branch |
| CU03 | Service details | P1 | Duration/price as displayed; timing not authoritative if salon does not schedule by duration |
| CU04 | Booking wizard / slot / payment | P2 | Appointment rollout disabled: hide/disable CTA with understandable state; don't let broken flow start |
| CU05 | My Bookings / modify/cancel | P2 | Disabled features must not expose broken controls |
| CU06 | Offers, membership, loyalty/benefits | P1 | Only entitled live modules |
| CU07 | Profile/account/preferences | P1 | Data editing, validation, notification preferences |
| CU08 | Alerts/reviews/notifications | P1 | Empty state and accessibility |

Sources: `apps/salon_customer/lib/app/customer_shell_page.dart`, `customer_home_page.dart`, `features/booking/`, `features/session/`, `features/benefits/`.

## 3. Code-evidenced enterprise UX findings

| ID | Priority | What source proves | Impacted user(s) | Expected correction |
|---|---|---|---|---|
| ROLE-01 | **P0** | `admin/src/app/App.tsx` has unguarded authenticated `/dashboard`; its APIs use permission checks and can render placeholder data | Cashier, staff, inventory, HR, accountant | Role/permission-aware landing: POS cashiers to POS link, other specialists to relevant first authorized screen; useful no-access page |
| ROLE-02 | **P0** | Admin `AdminShell.tsx` nav filters permission but not explicit effective module availability, while Appointment module disabled in current rollout | Owner, Manager, Receptionist | Nav/route/dashboard effective module guards; do not grant hidden access based on permission only |
| ROLE-03 | **P0** | `SERVICE_STAFF` role template permissions array is empty | Staff | Own-only app/API product design before claiming staff screen coverage |
| ROLE-04 | **P0** | Receptionist default lacks `pos.view` but has appointments permissions, and appointments currently disabled | Receptionist | Decide whether counter billing is part of reception role; do not silently grant wider access |
| ROLE-05 | **P0** | Owner Flutter bottom nav declares appointments tab directly; Customer Flutter shell always declares Bookings, Home booking CTA exists | Owner mobile, Customer mobile | Effective appointment module gating; disabled state without dead actions |
| ROLE-06 | **P1** | Admin `AdminShell.tsx` branch switch uses native `window.confirm` and `window.alert` | Owner, all branch-switching Admin roles | Accessible design-system confirmation, dirty-form guard, success/failure |
| ROLE-07 | **P1** | Admin `AdminShell.tsx` sidebar organizes `Packages` under Stock and Employee Performance under Workspace | Owner/Manager | Role-specific information architecture: Overview, Customers/Services, Team, Inventory, Finance, Settings |
| ROLE-08 | **P1** | POS `PosTools.tsx` uses literal `Cash register`, `Reports`, `Employee work`, `Day Closing Report`; PaymentDialog literal `Quick amounts` and `Payments Added` | Cashier, Manager | All translatable copy and Arabic RTL/shortcuts |
| ROLE-09 | **P0** | POS tools day-closing UI checks report permission; employee report is rendered as fallback even when not day-closing user; actual API permissions must be tested | Cashier, Manager | Match tool visibility to server-authorized report scope; test endpoint 403 and empty state |
| ROLE-10 | **P0** | Service consolidation completed separately in Burhan and Shams; report aliases and prices verified in DB | Owner, Cashier, Manager, Accountant, Customer | UI regression for effective price, employee eligibility, invoice history, day-closing printed and summary |
| ROLE-11 | **P1** | Admin/POS web share UI code across Burhan/Shams but roles/branch context and brand are dynamic | All | Role/salon/branch switch, locale and mobile visual QA with both sites |
| ROLE-12 | **P1** | Authenticated mobile app appearance not inspected; owner/customer Flutter sources have separate widget trees | Owner/Customer | Actual device screenshots required for pixel-level sign-off; web design cannot substitute |

## 4. Audit sequence and sign-off process

Do **one actual screen at a time**, using test users with exact permissions. For each screen record: role, entry route, permission/module preconditions, current screenshot desktop/mobile/RTL, business flow, alignment, typography, density, empty/loading/error/success/confirmation states, keyboard, visual defect P0/P1/P2, accepted mockup, implemented diff, local build result, then read-only staging test. Keep production untouched until release approval.

**Phase A — shared entry and role landing:** owner login → cashier POS login → branch manager login → receptionist → inventory/accountant/HR specialist landing → staff no-access state → navigation/branch switch.

**Phase B — operational by role:** Owner services/pricing/employees → Cashier catalog/employee/cart/payment/invoice/day-close → Reception customers → Inventory stock/purchasing → Accountant reports → HR attendance/payroll.

**Phase C — mobile and optional:** Owner mobile dashboard/menu and Customer splash/home; Appointment-related pages deferred until module enabled. Super Admin is a separate platform requirement, not automatically an Admin page in current code.

### Immediate first-screen audit — Admin Login (all Admin roles)

Source: `admin/src/features/auth/LoginPage.tsx` and `admin/src/app/App.tsx`.
- **Present in code:** credential login, show/hide password, language, setup check, session/error feedback, successful redirect to `/dashboard`.
- **Role-specific UX gap:** success destination is the same dashboard for OWNER/manager/reception/HR/inventory/accountant, even where their daily first action should differ. Session must preserve branch scoping and show role-based relevance.
- **Enterprise design target:** visible salon identity, correctly grouped credential fields, primary Sign In, password toggle, explicit API/session errors, language switch, keyboard focus, 375px and Arabic RTL, role-aware next destination.
- **Status:** source reviewed; exact authenticated screenshot and physical UI spacing not yet verified. No frontend code change made.

## 5. Implementation boundaries

- Branch: `development` only; no editing production directly.
- No speculative or fake cards/KPIs/actions.
- No permission changes for visual convenience; backend authorization remains authoritative.
- No rewrites of posted invoices, branch prices or historical aliases.
- Reuse existing components and CSS semantics. Do not over-engineer or duplicate dead code.
- Confirm functional change and browser appearance before marking a screen accepted.


## 6. Implementation log — Screen 01 / Admin Login

**Branch:** `development`. **Scope:** Admin Login only (all Admin web users). This is a code review and implementation checkpoint, not authenticated screenshot sign-off.

| Improvement | Source | State |
|---|---|---|
| Native keyboard Enter submits through the browser form path; no blanket key interception | `admin/src/features/auth/LoginPage.tsx` | Implemented |
| Server-side Login field errors focus Login; other sign-in errors focus Password instead of overriding every case | same | Implemented |
| Initial setup-status connection errors show Retry and prevent unavailable sign-in form submissions | same | Implemented |
| Invalid fields expose `aria-invalid`; form exposes `aria-busy` | same | Implemented |
| Clean role/branch access note and support guidance replace technical/owner-only copy | same, `translations/arabic.ts`, `translations/hindi.ts` | Implemented |
| Tighter laptop-height layout and form spacing, clear mobile-first entry, RTL panel ordering | `admin/src/styles/auth-login-polish.css` | Implemented |
| Component/source and translation presence assertions | GitHub source read-back | Passed |
| Local lint, TypeScript build, rendered signed-in and mobile pixel QA | Developer machine / CI | **Not verified** |
| User-specific first destination rather than generic `/dashboard` | `admin/src/app/App.tsx`, role routes | **Pending — Screen 02/03** |

**Release gate:** Do not deploy from this checkpoint until `npm --prefix admin run check` passes locally and physical/mobile browser checks are accepted. No change to existing production Burhan or Shams.
