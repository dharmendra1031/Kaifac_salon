# Phase 7 — Reports and Analytics

## Reference pattern

The reporting UX follows the proven Quality Restaurant structure: a catalog of report categories, one centralized authorized filter context, dedicated handlers per report, shared metric/table result contracts, pagination, and CSV export using the same active filters. Restaurant-specific order, kitchen and menu semantics are not copied.

## Salon report catalog

| Category | Reports |
| --- | --- |
| Sales & Finance | Sales summary; branch performance; tax summary; discount performance; refund reconciliation; payment reconciliation; sales performance |
| Appointments | Appointment register; status performance; source performance; cancellation/no-show analysis; completion time |
| Services | Service performance; category performance; package performance |
| Customers | New customers; returning customers; customer spending; membership performance; loyalty activity |
| Employees | Employee service sales; commission performance; attendance; payroll summary |
| Inventory | Product performance; stock valuation; low-stock report; stock movement; purchase and supplier performance |

## Shared behavior

- Current branch is the default and mandatory security boundary.
- Salon-scoped report permission may expose an explicit all-authorized-branches comparison; branch-scoped permission never does.
- Dates use branch-local business dates, not browser or server UTC dates.
- Financial reports use posted immutable invoices and succeeded payment/refund activity.
- Every report returns metric cards, typed columns, typed rows, total row count and an empty-state message.
- UI pages are paginated; export is capped and protected against spreadsheet-formula injection.
- `reports.view` controls viewing and `reports.export` independently controls CSV export.
- Admin and Owner app consume the same reporting contracts.

## Implemented architecture

1. The backend catalog exposes 29 available reports across six categories.
2. Sales & Finance has dedicated summary handlers; every report also exposes a server-paged tabular query.
3. Appointment, service, customer, employee, payroll, inventory and purchase reports query their authoritative operational ledgers.
4. `/api/reports/detail/{reportKey}` applies validated database pagination with a maximum page size of 200.
5. `/api/reports/export/{reportKey}` generates report-specific CSV in bounded 200-row reads and neutralizes spreadsheet formulas.
6. The Admin workspace is catalog-driven, branch-aware, permission-protected and localized through the shared English/Arabic locale provider.

Authenticated runtime coverage is provided by `scripts/test-reports.ps1`; it validates all 29 catalog entries, every paged detail route and every report-specific CSV export without printing the access token.
