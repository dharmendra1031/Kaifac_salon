# Customer Management Module

## Scope

Customer Management owns salon-level customer profiles used by future Appointments, POS, Loyalty, Membership and Package modules. It stores only master profile data; appointment and billing history remain owned by their respective modules.

## Data model

### Customer

- salon-scoped, server-generated customer code
- salon-scoped unique normalized mobile number
- optional WhatsApp and email
- optional gender and date of birth
- optional preferred enabled salon language
- optional address and internal notes
- read-only last visit timestamp for future operational modules
- active/inactive status
- audit ownership and optimistic concurrency version

## Business rules

- Customers are never hard-deleted from operational screens.
- Customer codes are generated on the server and cannot be edited.
- Mobile numbers are normalized using the salon country profile.
- Kuwait customers use the configured `+965` prefix and eight local digits.
- Full `+965` and `00965` input/search forms normalize to the same local number.
- A mobile number can identify only one non-deleted customer in a salon.
- Inactive customers retain their mobile identity and can be reactivated.
- WhatsApp is optional and follows the same country phone rules.
- Email is normalized to lowercase when provided.
- Date of birth is validated against the salon's configured local timezone, cannot be in the future and cannot be more than 120 years ago.
- Preferred language must be enabled for the salon.
- List requests are paginated, page/page-size are bounded and search is limited to 100 characters.
- Updates and status changes require the latest version number.
- Every create, update and status change writes a privacy-conscious audit entry without copying customer notes or address values into audit metadata.
- Customer list responses contain only directory summary fields. WhatsApp, gender, address and internal notes are returned only by the customer-detail endpoint.
- All reads and writes are scoped to the authenticated salon claim.

## Permissions

- `customers.view`: options, list and customer profile details
- `customers.manage`: create, update and activate/deactivate customers

These permissions already exist in the foundation catalog and are included in the owner role. Existing owner roles remain synchronized when foundation seeding runs.

## API routes

- `GET /api/customers/options`
- `GET /api/customers`
- `GET /api/customers/{id}`
- `POST /api/customers`
- `PUT /api/customers/{id}`
- `PATCH /api/customers/{id}/status`

List query parameters:

- `page` defaults to `1` and is capped to prevent integer-overflow pagination requests
- `pageSize` defaults to `20`, maximum `100`
- `includeInactive` defaults to `false`
- `birthdayMonth` accepts `1` through `12`
- `search` matches code, name, phone or email

## Admin workflow

The Customers screen provides:

- permission-aware navigation
- paginated customer directory
- summary-only list payloads for privacy and performance
- fresh full-profile loading for View and Edit
- name, code, phone and email search
- birthday-month filter
- inactive-record filter
- country-aware phone entry
- salon-local date-of-birth boundary
- enabled-language preference
- add and edit dialogs
- customer profile detail panel
- activate/deactivate actions
- isolated settings/list/action error recovery
- stale-request and stale-row protections
- responsive mobile layout

Visit history intentionally shows an integration placeholder until Appointments and POS own real visit records. No fake visits or metrics are generated.

## Migration and validation

Customer Management depends on a committed EF model snapshot that already contains Service Management. This prevents EF Core from accidentally combining service and customer tables into one migration.

If the Service Management migration is not yet committed to `development`, complete it first:

```powershell
.\scripts\create-service-management-migration.ps1 -ApplyDatabase
```

Commit and push those migration files to `development`, then update this feature branch. After the snapshot contains `ServiceCategory` and `SalonService`, generate and apply the customer migration:

```powershell
.\scripts\create-customer-management-migration.ps1 -ApplyDatabase
```

The customer migration helper validates the model snapshot and stops with a clear error when the service baseline is missing.

Then run:

```powershell
.\scripts\verify-development.ps1
```

Runtime smoke checks:

1. Create a Kuwait customer using an eight-digit local mobile number.
2. Confirm `+965` and `00965` input formats normalize to the same local number.
3. Confirm a duplicate mobile returns HTTP 409.
4. Confirm an invalid phone length returns field validation.
5. Confirm today's DOB boundary follows the configured salon timezone.
6. Edit the profile and verify version conflict handling.
7. Filter by name, full international mobile and birthday month.
8. Confirm list responses do not contain notes or address fields.
9. Deactivate and reactivate the customer.
10. Confirm inactive customers are hidden unless requested.
11. Confirm a user without `customers.manage` receives a read-only interface.
