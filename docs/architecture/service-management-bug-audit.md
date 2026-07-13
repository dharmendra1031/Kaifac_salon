# Service Management Bug Audit

## Fixed before merge

1. Inactive categories could leak active services into the normal active-only list.
2. Prices could be saved with more decimal places than the salon currency supports.
3. Concurrent duplicate-code writes could bypass the pre-check and return HTTP 500.
4. Soft-deleted records could permanently block code reuse through unfiltered unique indexes.
5. A service could theoretically reference a category from another salon at database level.
6. Concurrent service creation/activation and category deactivation could create an invalid active-service/inactive-category state.
7. Missing `includeInactive` query parameters could produce avoidable request-binding failures.
8. Service search input had no server-side length limit.
9. A failed refresh could leave stale catalog data interactive in the admin screen.
10. Editing or activating a service under an inactive category could appear to do nothing or fail only after the request.
11. Authenticated HTTP 401 responses did not centrally clear the rejected browser session.
12. Category/service dialogs could close while a save request was running, allowing a successful background write without refreshing the visible list.

## Protections now in place

- active-only queries require both service and category to be active
- currency-specific price precision validation
- SQL Server unique-constraint race mapping to HTTP 409
- filtered unique indexes for soft-delete compatibility
- composite same-salon service/category foreign key
- category concurrency version advances when services change
- optional query flags default safely
- 100-character search limit in UI and backend
- failed loads clear stale service state
- inactive-category actions show an immediate controlled error
- rejected authenticated sessions sign out automatically
- save dialogs disable close, cancel, backdrop dismissal and Escape until the request completes

## Required local gate

The branch still requires a locally generated and reviewed EF Core migration, backend Release build, frontend lint/build, and browser smoke test before the draft PR can be merged.
