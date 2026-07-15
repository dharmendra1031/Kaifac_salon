# Phase 1 Completion

## Scope alignment

This milestone completes the approved Phase 1 application and administration foundations without implementing later operational transactions early.

## Completed foundations

### Platform and backend

- ASP.NET Core API and SQL Server persistence
- signed JWT authentication and session validation
- salon and branch-aware roles, permissions and user access
- audit logs, idempotency records, outbox boundary and optimistic concurrency
- country, currency, timezone, language, tax, payment and notification configuration records
- migration-based database lifecycle

### Web Admin

- protected administration console
- user creation, update, password reset, activation and deactivation
- branch access and one active default branch per user
- salon and branch-scoped role assignments
- role and permission management
- protected OWNER role and owner/current-user lockout prevention
- branch creation, update and lifecycle control
- salon currency, timezone, fiscal, invoice rounding and tax flags
- enabled/default language management
- payment-method display, order, provider code and secret-reference management
- branch setting overrides with explicit inheritance
- effective-dated salon/branch tax schemes, components and rates
- multilingual salon/branch WhatsApp, SMS and push template management

### POS application foundation

- React, TypeScript and Vite application shell
- secure owner/staff login and session persistence
- protected branch-aware workspace
- shared API client and error handling
- customer, service, product, cart and payment state boundaries
- barcode-scanner and receipt-printer integration interfaces

The POS foundation does not create invoices or calculate trusted totals. Real billing is implemented in the approved POS phase after product stock and required dependencies exist.

### Customer Flutter application foundation

- GetX dependency injection, state management, routing foundation and localization
- Clean Architecture feature/core separation
- Dio API client
- secure session storage contract
- English and Arabic localization
- application theme
- push-notification gateway boundary
- guest/session-ready application shell

Customer authentication and booking are not fabricated. They are connected after their approved backend APIs exist.

### Owner Flutter application foundation

- GetX and Clean Architecture foundation
- existing owner login API integration
- secure access-token storage
- authenticated-session restoration through `/api/auth/me`
- permission-aware owner shell
- English and Arabic localization
- push-notification gateway boundary
- dashboard placeholders that do not invent sales or appointment totals

## Security and integrity rules

- all administration records are scoped to the authenticated salon
- administration writes require explicit salon-level permissions
- OWNER role permission synchronization remains seed-driven and protected
- owner/current-user accounts cannot be deactivated from staff administration
- branch deactivation is rejected while non-owner active user access remains
- branch-specific roles require active branch access
- one active default branch is required per managed user
- stale writes return concurrency conflicts
- no administration hard-delete endpoint exists
- tax rates cannot overlap for the same component, scope and effective-date range
- notification templates require enabled salon languages and valid salon/branch scope
- provider secrets are stored only as external secret references, not plaintext credentials

## Database boundary

This milestone reuses the already committed Phase 1 entities and relationships. It does not require a new EF migration unless `dotnet ef migrations has-pending-model-changes` reports an unexpected model difference. Do not create an empty migration.

## Local verification gates

1. backend Release build
2. no pending EF model changes
3. foundation seed and owner permission synchronization
4. Admin lint and production build
5. POS lint and production build
6. customer Flutter `pub get`, `analyze` and web debug build
7. owner Flutter `pub get`, `analyze` and web debug build
8. browser/API tests for users, roles, branches, settings, tax and notification templates
9. owner/current-user protection and branch-scope regression tests

## Deferred approved phases

- employee profiles, skills, shifts and availability
- online booking, walk-ins and appointment lifecycle
- products, suppliers, purchases and branch stock
- atomic POS invoices, payments, discounts and stock updates
- attendance, commission and payroll
- operational reports and reconciliation
- live KNET/card/Apple Pay, WhatsApp, SMS and push provider delivery
- customer booking and owner reporting features backed by stable operational APIs
