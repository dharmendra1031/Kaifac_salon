# Customer Management Hardening Audit

## Fixed before review

1. Customer list responses originally over-fetched address, WhatsApp, gender and internal notes for every row.
2. View and Edit originally reused list objects instead of loading a fresh, complete profile.
3. Customer settings, list and action requests shared one error state and could erase each other's messages.
4. View could remain clickable after customer settings failed, producing a no-response interaction.
5. Older list/detail responses could replace newer filter or detail requests.
6. Full `+965` and `00965` phone searches were not normalized to stored local numbers.
7. Invalid salon phone configuration did not have a clear controlled failure.
8. Date-of-birth boundaries used browser/UTC dates instead of the configured salon timezone.
9. Unbounded page values could overflow the integer calculation used by EF pagination.
10. Customer migration generation could accidentally combine Service Management and Customer Management when the service model snapshot had not been committed.
11. Editing inactive customer profiles was unnecessarily blocked in the detail panel.
12. Save dialogs could be dismissed during an in-flight write without explicit protection.

## Protections now in place

- summary-only list contracts and on-demand full detail loading
- salon-scoped unique normalized mobile numbers
- country-aware local/international phone normalization
- salon-timezone DOB validation and server-provided local date boundary
- bounded pagination and search inputs
- optimistic concurrency and SQL unique-race mapping to HTTP 409
- separate settings/list/action recovery paths
- request sequence guards for stale responses
- privacy-conscious audit metadata
- permission-aware read-only UI and secured APIs
- active/inactive lifecycle without hard delete
- migration snapshot guard requiring the Service Management baseline
- editor close, cancel, backdrop and Escape blocking during saves

## Required local gate

Before merge:

1. Commit the Service Management migration to `development` if it is still missing.
2. Merge the updated `development` branch into `feature/customer-management`.
3. Generate and review the `CustomerManagement` migration.
4. Apply the migration to SQL Server.
5. Run backend Release build, frontend lint and frontend production build.
6. Complete browser smoke tests for create, detail, edit, search, birthday filtering, pagination and status changes.
