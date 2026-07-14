# Service Packages and Branch Pricing

## Scope

This module extends the existing salon service catalog with reusable bilingual package masters, branch availability, optional branch package prices and date-effective branch service prices.

It does **not** create customer-owned packages or usage transactions. Customer purchase snapshots, balances and usage belong to the future Customer Benefits and POS modules.

## Data model

### ServicePackage

- salon-scoped package code
- English and Arabic name/description
- salon default package price
- validity in days
- display order
- active/inactive lifecycle
- optimistic concurrency and audit ownership

### ServicePackageItem

- package/service relation
- allowed quantity
- optional item validity override, never longer than package validity
- display order
- same-salon composite foreign keys
- duplicate service prevention inside a package

### BranchServicePackage

- package availability for a branch
- optional package price override
- optional availability start/end dates
- active/inactive lifecycle
- same-salon branch/package integrity

### BranchServicePriceOverride

- branch/service relation
- price
- effective start/end dates
- active/inactive lifecycle
- same-salon branch/service integrity
- overlapping active periods rejected

## Permissions and branch access

The module reuses:

- `services.view`
- `services.manage`

Every JWT contains a default branch, but that default is not treated as the user's complete access boundary. The branch-aware service resolves all active `UserBranchAccess` rows for the authenticated user.

- Package and branch-price reads return only accessible branch data.
- Branch price changes are allowed only for accessible branches.
- Salon-wide package master changes require access to every non-deleted salon branch. This prevents a branch-scoped user from overwriting unseen branch availability records.
- The Admin UI exposes package-master controls only when the API confirms full salon branch access.

## Business rules

- A package requires English and Arabic names.
- A package must contain at least one distinct active service from an active category.
- Allowed quantity is between 1 and 999.
- Package validity is between 1 and 3650 days.
- Item validity cannot exceed package validity.
- A package must contain at least one active branch rule.
- An inactive branch cannot receive active package availability.
- Package and branch prices follow the salon currency decimal precision.
- Package/service/branch records are never hard-deleted from operational screens.
- Package activation is blocked when services, categories or branches are inactive.
- Package operational status also considers current branch availability dates.
- Branch service price periods cannot overlap for the same branch and service.
- Branch-price overlap checks and writes execute inside a serializable SQL Server transaction.
- All write APIs require both `services.view` and `services.manage`.
- Stale updates return HTTP 409.

## APIs

### Service packages

- `GET /api/service-packages/options`
- `GET /api/service-packages`
- `GET /api/service-packages/{id}`
- `POST /api/service-packages`
- `PUT /api/service-packages/{id}`
- `PATCH /api/service-packages/{id}/status`

Package-list filters:

- `branchId`
- `includeInactive`
- `search`

### Branch service prices

- `GET /api/branch-service-prices`
- `POST /api/branch-service-prices`
- `PUT /api/branch-service-prices/{id}`
- `PATCH /api/branch-service-prices/{id}/status`

Price-list filters:

- `branchId`
- `serviceId`
- `includeInactive`

## Admin workflow

The Packages navigation screen contains two tabs:

1. **Service Packages**
   - bilingual package editor
   - package price and validity
   - dynamic service items and quantities
   - optional item validity
   - branch availability, dates and package-price overrides
   - operational warnings
   - search, branch filter and inactive filter

2. **Branch Service Prices**
   - default/override price comparison
   - branch and service selection
   - effective date range
   - overlap protection
   - active/inactive lifecycle

Forms lock background scrolling and synchronously block repeated submit requests.

## Migration

From the repository root:

```powershell
.\scripts\create-service-packages-migration.ps1 -ApplyDatabase
```

The helper confirms the Service and Customer Management model snapshot exists before generating `ServicePackages`.

Then run:

```powershell
.\scripts\verify-development.ps1
```

## Required smoke tests

1. Create a package with one active service and one active branch.
2. Confirm duplicate package code returns 409.
3. Confirm the same service cannot be added twice.
4. Confirm item validity cannot exceed package validity.
5. Confirm inactive services/categories/branches block activation.
6. Confirm a branch package price uses configured KWD precision.
7. Confirm a branch-scoped user sees only accessible branch data.
8. Confirm a branch-scoped user cannot edit the salon package master.
9. Create an open-ended branch service price.
10. Confirm an overlapping price period returns 409.
11. Confirm two simultaneous overlapping writes cannot both succeed.
12. Confirm stale package and price updates return 409.
13. Confirm package and price deactivate/reactivate flows.
14. Confirm mobile editor and table layouts.
