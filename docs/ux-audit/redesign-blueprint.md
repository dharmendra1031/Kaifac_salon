# Keifac Salon — Enterprise multi-branch UX blueprint

**Proposal**, not implemented. Designed to keep the existing React Admin, React POS, ASP.NET Core backend and SQL Server data model.

## 1. Architecture: separate scope from filters

```text
Salon login (current authenticated user)
  |
  +-- Head Office (business scope; only where allowed)
  |     +-- Organization overview (all authorized branches)
  |     +-- Branches and business hours
  |     +-- Catalog: Services, Products, Categories, Packages
  |     +-- Branch assignment and effective pricing
  |     +-- People, roles and permissions
  |     +-- Finance, reconciliation, approvals, payroll
  |     +-- Analytics and full report library
  |     +-- Business settings
  |
  +-- Branch workspace (one explicit authorized branch)
        +-- Today (schedule, sales, attention items)
        +-- Appointments and walk-ins
        +-- Customers / quick search
        +-- POS / billing / invoices / held bills
        +-- Employees and attendance
        +-- Stock (receive, adjust, transfer)
        +-- Cash register and day closing
        +-- Branch reports
```

### Important distinctions

- **Operating scope:** `Head Office` or `Branch: [name/code]`, visible in a persistent header. A transactional action must always have an explicit branch context. Do not silently turn `All Branches` into a transaction scope.
- **Viewing filter:** Report/search/list scope may be different from active branch, but must be labelled `Viewing: Branch X`; default to active branch for branch workflows. A `Viewing All Branches` report is a read-only aggregate.
- **Permission boundary:** The backend remains authoritative. Frontend screens adapt to granted permissions; hiding links is never used as authorization.
- **Branch time zone:** Business date, appointment dates, price effective dates, POS closing date and report boundaries come from branch-local business time, not browser-local `new Date()` when business logic depends on it.
- **Dirty form:** When changing operating scope, offer explicit Save/Discard/Stay. Pending financial completion requires lock/recovery rather than a generic discard dialog.
- **Use numeric IDs:** All new entities continue using existing auto-increment integer/bigint patterns.

## 2. Role-based landing pages

| Role | Landing page | Primary action | Key secondary tasks | Restricted areas |
|---|---|---|---|---|
| Owner | Company health, top/low branches, unresolved alerts, business cash position | Inspect branch exception | Finance, catalog, reports, approvals | According to policy, not blanket permission |
| Super Admin | Configuration checklist, data readiness, branch access | Set up branch | Users, permissions, catalog, modules | Financial approvals only when authorized |
| Branch Manager | Today: arrivals, open register, sales, shortages | Resolve next task | Appointments, staff, local stock, closing | Other-branch writes, global role changes |
| Receptionist | Today's appointment board | New booking / walk-in | Customer search, check-in/out, POS link | Payroll, backend settings |
| Cashier | POS with current branch/register clearly visible | Add service/product and collect payment | Held bills, invoice history, open/close register | Organization management |
| Barber | My schedule and attendance (or self-service app) | Mark service work | Assigned skills, shift | Reports/finance outside permissions |
| Accountant | Day closing exceptions and reconciliation | Review unsettled period | Cash, payouts, refunds, payroll, exports | Service/catalog changes |

A user can have multiple roles; build capabilities from effective permissions and the selected operating scope, not from a single hardcoded role name.

## 3. Common screen anatomy (applies across all modules)

```text
[Workspace: Branch 105 v]  [Today / breadcrumbs]         [User]
[Page title]   [Scope badge: BRANCH 105]      [ONE primary action]
[Status/alerts: only when actionable]
[Search] [one frequent filter]       [More filters v]
[Summary cards / compact rows: 8–12 initial items as a design target]
[Open detail drawer or drill-down; no full form in list row]
[Pagination / load more]                  [Export in advanced mode]
```

Rules:
1. One primary button at a time: `Add service`, `New appointment`, `Receive stock`, etc.
2. Search is explicit: `Search services` vs `Go to page`; never silently return no result.
3. Use categories as chips or tabs only when users actually navigate by them. Long categories belong in search/filter.
4. Default compact list/card displays only 3–4 scannable fields; show full table in `Detailed view`.
5. Single record opens a side drawer or dedicated detail route. Danger actions are behind a clearly named menu, not repeated alongside each row.
6. Empty states tell users *what they can do next*; missing permissions tell users *why* actions are absent; read-only data is labelled.
7. Every asynchronous request has loading, timeout/retry and stale-request ownership guard.
8. Save errors appear next to the relevant field and summary. Preserve entered values.
9. Support English, Arabic RTL and Hindi across shell/dialogs/errors; test keyboard, focus return, touch target size, currency formatting and screen readers.
10. Do not remove audit logs, record version/concurrency checks, ID invariants, approval gates or backend validation.

## 4. Target task flows

### 4.1 Service catalog / multi-branch pricing

```text
Head Office → Catalog → Services → Add Service
  1. Basics (English/Arabic names, category, duration, base price)
  2. Locations (authorized branch checkboxes; select all shown)
  3. Prices (Inherited / Override + effective period per branch)
  4. Review (affected branches, duplicates, existing staff/appointments)
  5. Save (one service ID; mapping rows per branch; separately versioned overrides)
```

On existing service details:
- **Overview:** canonical master name, category, base price, status.
- **Branches:** assigned branches; deactivation must show impact on POS and scheduled appointments.
- **Pricing:** effective branch price, inherited flag, time-valid rules; separate price history.
- **Staff:** qualified employees by branch; shortcut to resolve missing eligible staff.
- **History:** who changed what; historical invoices never re-priced.

Duplicate names in different branches can continue to exist as separate legacy services; creating an overlapping duplicate within one branch should show a targeted conflict and `Open existing` action. Never auto-merge IDs.

**Data contract:** A branch effective-price response needs `serviceId`, `branchId`, `basePrice`, `effectivePrice`, `source` (`INHERITED`/`OVERRIDE`), `effectiveFrom`, `effectiveTo`, `businessDate` and `currency`. All IDs are numeric.

### 4.2 Employees and skills

```text
People → Employees → Add
  Basics → Branch assignments → Service skills → Review & Save
  after create: Availability | Shifts | Advanced setup
```

- The services picker contains only services available in *at least one selected branch* and shows where they are available.
- In multi-branch assignment, avoid an ambiguous `Select All` without indicating branch skill eligibility and level.
- On removing a branch/service, show future appointments, active shifts and pending earnings affected; never delete transactions.
- Offer `Mark all eligible skills` only when permissions and employee capability are explicitly confirmed.

### 4.3 Appointments / receptionist

```text
Branch Today → Schedule
  Search existing customer / Walk-in
  Select service(s) [only assigned to this branch]
  Select employee(s) [only skilled/available]
  Select open time slot [branch-local date]
  Review duration and price → Confirm
```

Default view: today's timeline grouped by employee; alternate compact list and week calendar optional. Provide `Check in`, `Start`, `Complete`, `Cancel` actions contextually. Keep conflict validation server-side on every create/update.

### 4.4 POS / cashier

```text
Branch + POS + Cashier + Register status
  Search/service category → select service → eligible employee (inline)
  Cart total → Cash / KNET / WAMD → Review payment → Confirm
  Invoice success → Print / New Sale
```

- **Simple payment:** collect whole amount in one method without requiring an extra Add Payment click when safe.
- **Split payment:** explicit toggle, method/amount rows, amount remaining, validation before final commit.
- **Current sale context:** customer, appointment, assigned employees, taxes/discount reason and total remain visible near the cart.
- **Held bills:** direct Hold action and `Held N` indicator, not buried in Tools.
- **Uncertain submit:** never show a second `New Sale` for an unknown committed payment; preserve idempotent reconciliation and lock branch/session switch as today.
- **Refund / Void:** owner permission, invoice context, reason, irreversible-action review; avoid overly friendly one-tap destructive shortcuts.

### 4.5 Cash Register / Day Closing

```text
Start Shift → Open Register (opening float)
  Sell / Refund / Void / Cash Movement according to policy
  Close Day → Review counted cash and reconciliation
  Explain difference if any → Submit/approval
  Print or Reprint closed-session receipt
```

- Prominent `Register Open` / `Register Closed` state in POS header and branch operations.
- A closing preview should show expected cash breakdown, actual counted, variance and who closes. Cash expenses are **not** silently assumed; if the business requires expenses in cash reconciliation, they need an authoritative transaction entry and dedicated accounting rules before this UI displays them.
- Do not mix gross sales, net sales, actual payment receipts, returns and cash drawer movements into a false single number.

### 4.6 Stock / purchasing

```text
Stock Overview → choose task:
  A. Receive goods → link PO / vendor → verify quantities → Post receipt
  B. Transfer → origin / destination → draft → dispatch → receive
  C. Adjust → product / branch / reason / quantity → review → post
  D. Search stock → by branch/product → movement history on demand
```

Keep product master creation distinct from inventory transaction posting. Make source and destination branch obvious on transfers; never preselect the same branch without checking.

### 4.7 Reports / finance

```text
Reports Home → Favorites / Frequently used
  Pick report → Today/Yesterday/This Month
  Pick scope (Branch / All authorized branches)
  View KPI / chart summary → Details → Print/Export
```

- Quick reports: Daily Sales, Day Closing, Collections, Branch Performance, Staff Performance, Expense Summary when implemented.
- Day Closing shows register/session-based data for a branch; all-branch summary is a different read-only aggregation.
- Report switching clears previous report data and invalidates stale requests. Preserve this existing behavior.
- Keep RDLC datasets and print templates stable unless explicitly changing report layout with golden PDF tests.
- Payroll: periods → calculation → review exceptions → approve → record settlement, with finance-only access.

### 4.8 Customer + Owner apps

- **Customer app:** Keep four primary destinations Home, Bookings, Offers, Profile. Prioritize `Book again`, `Upcoming appointment`, `Reschedule`, `Cancel`; move rare profile settings into More. Avoid nested booking screens with no progress indicator.
- **Owner app:** Existing dashboard-centric design is a good start. Add visible branch vs all-branch scope, key alert drill-down, and branch comparison; do not recreate all Admin management forms on mobile.
- Distinguish mobile UX proposals from untested implementation behavior until screenshots/device tests exist.

## 5. UI patterns / reusable components

Prefer minimal extensions to existing React component boundaries:

| New/extended component | Responsibility | Keep out of it |
|---|---|---|
| `WorkspaceScopePicker` | Head Office/Branch mode + authorized locations + current scope label | Permission logic / API mutation |
| `PageScopeBadge` | Labels `Operating at` and `Viewing` | Fetching data |
| `TaskHome` | 3–6 frequent role-aware actions and exception list | Entire dashboard data model |
| `CompactRecordList` | Short cards/rows with search and empty state | Full business forms |
| `DetailDrawer` | Focus-managed details and contextual actions | Silent stateful backend side effects |
| `AdvancedFilters` | Hidden-by-default optional filters + reset state | Permanent route context |
| `DirtyFormGuard` | Cancel/Save/Discard scope/route switching | Automatic save of invalid forms |
| `BranchPricePreview` | Read-only effective price by location/date | Separate price algorithm |
| `WorkflowProgress` | 2–4 step guided creates with persistent draft | Data schema changes |
| `ActionFeedback` | Success/error with retry and record link | Ambiguous generic toast |

Reuse the existing Admin components `AdminPage`, `PageTabs`, `IndexTable`, `FormCard`, `SaveBar` and POS component ownership. Do not introduce a new UI framework without evidence of a real need.

## 6. Acceptance principles

- Each screen has a visible scope, clear task title and one primary next action.
- No long table is required to complete a routine daily task. Detailed and exportable tables remain for advanced users.
- Branch scope, effective price, employee eligibility and payment totals are consistent across Admin, POS, appointments and reports.
- A user can recover from errors without losing entries or creating duplicate invoices.
- A supervisor can trace decisions and historical amounts with unchanged audit data.
- UI complexity is measured with timed UAT, not assumed from component count.
