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
13. Arabic-Indic and Persian decimal digits could be stored differently from ASCII digits, allowing the same phone number to bypass salon-level uniqueness.
14. Letters and unsupported characters in phone fields could be silently removed before length validation.
15. Customer write endpoints required only `customers.manage`, so a misconfigured role could write and receive profile data without `customers.view`.
16. SQL Server had no digits-only check constraint protecting normalized phone columns from future imports or background jobs.
17. Customer creation returned HTTP 201 without a `Location` header for the newly created resource.
18. Arabic bidirectional format marks copied with a phone number could cause avoidable validation failures.
19. The customer directory query returned summary DTOs but still loaded every customer column, including notes and address, from SQL Server.
20. Customer codes used only a 48-bit GUID prefix, creating avoidable collision risk at larger customer volumes.
21. Last-visit timestamps were formatted in the browser/device timezone instead of the configured salon timezone.
22. Customer detail requests could complete after page unmount and attempt a stale state update.
23. SQL phone check constraints enforced a hard-coded four-digit minimum that could conflict with dynamic country phone profiles.
24. Text-only customer searches unnecessarily depended on valid phone/timezone configuration.
25. Timezone resolution could fail when a Windows timezone ID was used on Linux or an IANA ID was used on Windows.
26. Retry actions could leave an old customer action error visible after a successful reload.
27. Customer form background scrolling remained enabled on mobile and rapid clicks could send duplicate create/update requests.
28. Converting the entire search text from Arabic/Persian digits to ASCII fixed phone search but could break customer names containing native digits.

## Protections now in place

- summary-only list contracts and on-demand full detail loading
- SQL projection reads only customer directory columns for list requests
- salon-scoped unique normalized mobile numbers
- 80-bit customer code suffixes with a unique database index
- country-aware local/international phone normalization
- Arabic-Indic, Persian and other Unicode decimal digits canonicalized to ASCII `0-9` only for phone comparison/storage
- native customer name/email search text remains unchanged
- unsupported phone letters rejected instead of silently discarded
- harmless bidirectional format marks ignored during phone canonicalization
- normalized mobile and WhatsApp columns protected by SQL digits-only check constraints
- SQL constraints allow the configured country profile to control the actual phone-length minimum
- salon-timezone DOB validation and server-provided local date boundary
- list and detail Last Visit values use the salon timezone rather than the device timezone
- cross-platform Windows/IANA timezone resolution
- bounded pagination and search inputs
- optimistic concurrency and SQL unique-race mapping to HTTP 409
- separate settings/list/action recovery paths
- request sequence guards for stale list/detail responses and unmounts
- privacy-conscious audit metadata
- read APIs require `customers.view`; write APIs require both `customers.view` and `customers.manage`
- customer creation returns a discoverable resource `Location`
- active/inactive lifecycle without hard delete
- migration snapshot guard requiring the Service Management baseline
- editor close, cancel, backdrop and Escape blocking during saves
- synchronous submit locking prevents duplicate customer writes
- customer dialogs lock background page scrolling

## Required local gate

Before merge:

1. Commit the Service Management migration to `development` if it is still missing.
2. Merge the updated `development` branch into `feature/customer-management`.
3. Generate and review the `CustomerManagement` migration, including phone check constraints and the longer customer code model.
4. Apply the migration to SQL Server.
5. Run backend Release build, frontend lint and frontend production build.
6. Complete browser smoke tests for create, rapid double-submit, detail, edit, native-digit search, Arabic phone normalization, salon-timezone display, birthday filtering, pagination and status changes.
