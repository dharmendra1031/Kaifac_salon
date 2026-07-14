# Service Packages PR Notes

## Included

- bilingual salon-level package master
- package services, allowed quantities and item validity
- branch availability and optional package price overrides
- date-effective branch service price overrides
- same-salon composite foreign keys and filtered unique indexes
- active/inactive lifecycle, audit and optimistic concurrency
- salon currency precision and salon timezone handling
- branch access plus salon/branch role-scope enforcement
- serializable overlap protection for branch service prices
- responsive Admin packages and branch pricing screens
- migration helper, API smoke requests and review checklist

## Excluded intentionally

- customer-owned package purchases
- customer package balances
- package usage transactions
- POS invoice integration
- loyalty or membership integration

Those belong to future Customer Benefits and POS modules.

## Required before merge

1. Generate and inspect the ServicePackages migration.
2. Apply the migration to SQL Server.
3. Run backend Release build.
4. Run frontend lint and production build.
5. Test package CRUD and package activation rules.
6. Test salon/branch-scoped permissions.
7. Test overlapping branch prices, including concurrent writes.
8. Test responsive Admin UI and regression-check Services and Customers.
