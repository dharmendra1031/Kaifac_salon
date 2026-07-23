# Phase 7 — Reports and Analytics

## Reference pattern

The reporting UX follows the proven Quality Restaurant structure: a catalog of report categories, one centralized authorized filter context, dedicated handlers per report, shared metric/table result contracts, pagination, and CSV export using the same active filters. Restaurant-specific order, kitchen and menu semantics are not copied.

## Salon report catalog

| Category | Reports |
| --- | --- |
| Sales & Finance | Sales summary; branch performance; tax summary; discount performance; refund reconciliation; payment reconciliation |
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

## Implementation sequence

1. Replace the initial operational dashboard response with catalog/filter/result contracts.
2. Implement Sales & Finance handlers and CSV export.
3. Add Appointments and Services handlers.
4. Add Customers, Employees and Inventory handlers.
5. Build the catalog-driven Admin workspace.
6. Connect the Owner app to authorized summary and drill-down contracts.
