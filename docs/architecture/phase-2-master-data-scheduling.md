# Phase 2 Master Data and Scheduling Foundation

## Scope alignment

This milestone completes the pending Phase 2 items from the approved project scope:

- employee profiles and branch assignments
- employee service skills
- recurring employee availability rules
- date-specific employee shifts
- product master records
- product barcodes
- branch product sale availability, price overrides and reorder levels
- branch stock balance foundation

The milestone does not implement Phase 3 appointments, Phase 4 purchases or stock movements, or Phase 5 POS billing.

## Employee foundation

### Employee profiles

Each employee belongs to one salon and contains:

- salon-unique employee code
- English and Arabic names
- optional normalized mobile and email
- bilingual job title
- hire date
- bookable status
- internal notes
- active/inactive lifecycle
- optimistic concurrency version
- audit history for management actions

An employee must have at least one active branch assignment and exactly one primary branch in every create or update request.

### Branch access and authorization

Employee reads and writes are filtered through:

- the authenticated salon claim
- active `UserBranchAccess`
- salon- or branch-scoped `employees.view`
- salon- or branch-scoped `employees.manage`

A user can manage an employee only when every active branch assigned to that employee is manageable by the user. Salon-wide availability requires salon-level employee management access across all salon branches.

### Service skills

Employee skills reference active services from the same salon and include:

- proficiency level from 1 to 5
- optional custom service duration from 5 to 720 minutes
- bookable flag
- active/inactive lifecycle

The appointment engine will consume these records in Phase 3. No appointment slots are generated in this milestone.

### Availability rules

Availability rules support:

- salon-wide or branch-specific scope
- day of week
- start and end time
- effective start and optional end date
- available/unavailable meaning
- active/inactive lifecycle

Serializable writes reject overlapping active rules for the same employee, scope, day, time and effective-date range.

### Employee shifts

Shifts support:

- employee and branch
- shift date
- start and end time
- break minutes
- active/inactive lifecycle

The employee must be active and assigned to the selected branch. Serializable writes reject overlapping active shifts for the same employee and date, even if the overlapping request targets another branch.

## Product and branch stock foundation

### Product master

Each product belongs to one salon and contains:

- salon-unique code
- English and Arabic names and descriptions
- optional brand
- unit of measure
- cost price
- retail price
- display order
- stock tracking flag
- active/inactive lifecycle
- optimistic concurrency and audit history

Prices follow the salon currency decimal precision.

Product master writes require salon-level `products.view` and `products.manage` access across every salon branch. This prevents a branch-scoped user from changing data shared by other branches.

### Barcodes

A product may have multiple barcode identities. Each barcode contains:

- globally salon-unique barcode value
- barcode type such as EAN13, UPC, CODE128 or SKU
- primary/alternate designation
- active/inactive lifecycle

Primary barcode switching is protected by a serializable transaction so only one active primary barcode remains after the write.

### Branch product settings

Each branch can configure:

- optional price override
- effective sale price
- reorder level
- sale availability
- active/inactive lifecycle

Branch setting writes require manageable branch access. The first branch setting initializes a zero stock balance for that branch and product.

### Stock balance boundary

`BranchStockBalance` stores:

- quantity on hand
- quantity reserved
- computed available quantity
- optimistic concurrency version

This milestone exposes balances as read-only information. It intentionally provides no public quantity adjustment endpoint.

Real quantities will be changed only through approved transaction sources in later phases:

- purchase receiving
- stock adjustments
- branch transfers
- POS product sales and returns

That prevents fabricated opening inventory and keeps future stock movement history reconcilable.

## API surface

### Employees

- `GET /api/employees/options`
- `GET /api/employees`
- `GET /api/employees/{id}`
- `POST /api/employees`
- `PUT /api/employees/{id}`
- `PATCH /api/employees/{id}/status`
- `GET /api/employees/{employeeId}/availability`
- `POST /api/employee-availability`
- `PUT /api/employee-availability/{id}`
- `PATCH /api/employee-availability/{id}/status`
- `GET /api/employee-shifts`
- `POST /api/employee-shifts`
- `PUT /api/employee-shifts/{id}`
- `PATCH /api/employee-shifts/{id}/status`

### Products

- `GET /api/products/options`
- `GET /api/products`
- `GET /api/products/{id}`
- `POST /api/products`
- `PUT /api/products/{id}`
- `PATCH /api/products/{id}/status`
- `POST /api/products/{productId}/barcodes`
- `PUT /api/products/{productId}/barcodes/{id}`
- `PATCH /api/products/{productId}/barcodes/{id}/status`
- `PUT /api/products/{productId}/branches/{branchId}`

## Admin interface

The React administration application includes:

- employee directory, branch filter and inactive filter
- bilingual employee editor
- exactly-one-primary-branch selection
- service skill configuration
- recurring availability management
- date-specific shift management
- product directory and barcode search
- bilingual product editor
- barcode lifecycle management
- branch price and reorder configuration
- read-only branch stock balances
- English and Arabic RTL labels

## Integrity rules

- every record is scoped to the authenticated salon
- cross-salon branch, service, employee and product references are rejected
- duplicate employee code, mobile or email is rejected
- duplicate product code or barcode is rejected
- every employee has exactly one primary branch in a saved profile request
- availability effective dates and times must be valid
- active recurring availability cannot overlap in the same scope
- active employee shifts cannot overlap
- product prices and branch overrides must follow salon currency precision
- reserved stock cannot exceed quantity on hand
- stale writes return concurrency conflicts
- writes create privacy-conscious audit records
- no hard-delete endpoint is exposed

## Database migration

New domain entities require one reviewed EF migration. Generate it locally only after pulling the latest `development` migration baseline:

```powershell
.\scripts\create-phase2-master-data-migration.ps1
```

After inspection, apply it through the same helper:

```powershell
.\scripts\create-phase2-master-data-migration.ps1 -ApplyDatabase
```

The generated migration must contain only Phase 2 employee/product foundation changes. Do not combine appointments, suppliers, purchases, stock movement, invoices, payments, payroll or reporting entities.

## Verification gates

1. generate and inspect `Phase2EmployeeProductFoundation`
2. apply the migration to the configured SQL Server database
3. run backend Release build
4. run `dotnet ef migrations has-pending-model-changes`
5. run foundation seed and OWNER permission synchronization
6. run Admin lint and production build
7. test employee profile create/update/status
8. test exactly-one-primary-branch validation
9. test cross-branch authorization
10. test service skill assignment
11. test recurring availability overlap rejection
12. test shift overlap rejection, including different-branch overlaps
13. test product create/update/status
14. test duplicate code and duplicate barcode rejection
15. test primary barcode switching
16. test salon currency precision
17. test branch price/reorder settings
18. confirm branch stock balances initialize at zero and cannot be edited through the Phase 2 UI/API
19. test English and Arabic RTL layouts on desktop and mobile
20. regression-test Services, Packages, Customers, Membership and Loyalty

## Deferred approved phases

- online and walk-in appointments
- appointment slot calculation and double-booking protection
- WhatsApp appointment reminders
- suppliers and purchase orders
- purchase receiving
- stock adjustments, transfers and immutable stock movement ledger
- product and service POS billing
- discounts, payment allocation and refunds
- loyalty/package/membership consumption from POS
- employee attendance, commission and payroll
- operational reports and reconciliation
