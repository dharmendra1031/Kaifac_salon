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
- A mobile number can identify only one non-deleted customer in a salon.
- Inactive customers retain their mobile identity and can be reactivated.
- WhatsApp is optional and follows the same country phone rules.
- Email is normalized to lowercase when provided.
- Date of birth cannot be in the future or more than 120 years ago.
- Preferred language must be enabled for the salon.
- List requests are paginated and search is limited to 100 characters.
- Updates and status changes require the latest version number.
- Every create, update and status change writes a privacy-conscious audit entry without copying customer notes or address values into audit metadata.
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

- `page` defaults to `1`
- `pageSize` defaults to `20`, maximum `100`
- `includeInactive` defaults to `false`
- `birthdayMonth` accepts `1` through `12`
- `search` matches code, name, phone or email

## Admin workflow

The Customers screen provides:

- permission-aware navigation
- paginated customer directory
- name, code, phone and email search
- birthday-month filter
- inactive-record filter
- country-aware phone entry
- enabled-language preference
- add and edit dialogs
- customer profile detail panel
- activate/deactivate actions
- stale-request and stale-row protections
- responsive mobile layout

Visit history intentionally shows an integration placeholder until Appointments and POS own real visit records. No fake visits or metrics are generated.

## Migration and validation

Generate and apply the SQL Server migration from the repository root:

```powershell
.\scripts\create-customer-management-migration.ps1 -ApplyDatabase
```

Then run:

```powershell
.\scripts\verify-development.ps1
```

Runtime smoke checks:

1. Create a Kuwait customer using an eight-digit local mobile number.
2. Confirm `+965` and `00965` input formats normalize to the same local number.
3. Confirm a duplicate mobile returns HTTP 409.
4. Confirm an invalid phone length returns field validation.
5. Edit the profile and verify version conflict handling.
6. Filter by name, mobile and birthday month.
7. Deactivate and reactivate the customer.
8. Confirm inactive customers are hidden unless requested.
9. Confirm a user without `customers.manage` receives a read-only interface.
