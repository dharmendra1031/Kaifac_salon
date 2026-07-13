# Service Management Module

## Scope

This module owns salon-level service categories and service master records. It is the first operational master-data module and is a required dependency for appointments, packages, commission rules and POS billing.

## Data model

### ServiceCategory

- salon-scoped unique code
- English and Arabic names
- display order
- active/inactive status
- audit ownership and optimistic concurrency version

### SalonService

- salon-scoped unique code
- category relationship
- English and Arabic names and descriptions
- duration in minutes
- currency-neutral decimal price
- display order
- active/inactive status
- audit ownership and optimistic concurrency version

Branch-specific service price overrides are intentionally deferred until multi-branch operations are activated. The current price is the salon-level base price and remains migration-safe for a future branch override table.

## Business rules

- Records are never hard-deleted from operational screens.
- Codes are normalized to uppercase and must be unique inside the salon.
- English and Arabic names are required.
- Duration must be between 5 and 720 minutes.
- Price cannot be negative and supports up to four decimal places.
- An active service can only belong to an active category.
- A category cannot be deactivated while it contains active services.
- A service cannot be reactivated while its category is inactive.
- Updates and status changes require the latest version number.
- Every create, update and status change writes an audit log.
- All queries are scoped to the authenticated salon claim.

## Permissions

- `services.view`: list and read categories and services
- `services.manage`: create, update and change status

These permissions already exist in the foundation permission catalog and are included in the owner role created during initial setup.

## API routes

### Categories

- `GET /api/service-categories`
- `POST /api/service-categories`
- `PUT /api/service-categories/{id}`
- `PATCH /api/service-categories/{id}/status`

### Services

- `GET /api/services`
- `GET /api/services/{id}`
- `POST /api/services`
- `PUT /api/services/{id}`
- `PATCH /api/services/{id}/status`

## Admin workflow

The admin Services screen uses the shared authenticated shell and live APIs. It provides:

- bilingual category management
- bilingual service management
- category filter
- English, Arabic and code search
- inactive-record filter
- duration and currency-aware price display
- create and edit dialogs
- activate/deactivate actions
- permission-aware read-only behavior

## Migration and validation

Generate and apply the SQL Server migration from the repository root:

```powershell
.\scripts\create-service-management-migration.ps1 -ApplyDatabase
```

Then run the full verification:

```powershell
.\scripts\verify-development.ps1
```

Runtime smoke checks:

1. Sign in with the owner account.
2. Open Services from the sidebar.
3. Create a category with English and Arabic names.
4. Create a service with duration and KWD price.
5. Edit both records.
6. Deactivate the service.
7. Deactivate the category.
8. Reactivate the category and then the service.
9. Confirm duplicate codes return HTTP 409.
10. Confirm a stale version returns HTTP 409.
