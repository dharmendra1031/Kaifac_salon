# Codebase Guide

This guide is the starting point for developers changing the Backend, Admin, or POS applications. Read the feature folder you are changing before editing a shared module.

## System boundaries

| Application | Responsibility | Entry point |
| --- | --- | --- |
| Backend | Authorization, business rules, persistence, trusted totals, and API contracts | `backend/src/Salon.Api/Program.cs` |
| Admin | Salon configuration and operational management | `admin/src/main.tsx` |
| POS | Fast branch-scoped checkout and invoice operations | `pos/src/main.tsx` |

The frontends display and coordinate state. They must not become the source of truth for prices, tax, stock, loyalty, permissions, or commission calculations.

## Backend feature flow

For a normal request, read files in this order:

1. `Salon.Api/Endpoints/<Feature>` maps HTTP input and output.
2. `Salon.Application/Features/<Feature>` defines contracts, interfaces, permissions, and input validation.
3. `Salon.Infrastructure/Features/<Feature>` implements authorization-aware business operations and persistence.
4. `Salon.Domain/Entities` contains persisted domain state.
5. `Salon.Infrastructure/Persistence/Configurations` contains EF Core mappings and database invariants.

Endpoint files should only translate HTTP concerns. Business decisions belong in application validation or infrastructure services. Never edit an applied migration to change current behavior; add a new migration.

Large infrastructure services may use responsibility-named partial files while they are incrementally decomposed. Keep the root service file limited to constructor/DI state when responsibilities have been extracted. Name partial files after the behavior they own, such as `.Profile.cs`, `.Availability.cs`, `.Shifts.cs`, `.Access.cs`, `.Persistence.cs`, and `.Mapping.cs`. Do not duplicate constructor state or hide unrelated business flows in generic helper files.

### Employee backend ownership

`EmployeeManagementService` keeps its public application contract and DI boundary, but its implementation is now organized by responsibility:

- `EmployeeManagementService.Profile.cs` owns profile queries and profile lifecycle commands.
- `EmployeeManagementService.ProfileSupport.cs` owns profile loading, assignment synchronization, identity checks, and phone normalization.
- `EmployeeManagementService.Availability.cs` owns availability rules and overlap protection.
- `EmployeeManagementService.Shifts.cs` owns shift scheduling and overlap protection.
- `EmployeeManagementService.Access.cs` owns current scope and branch-scoped employee access rules.
- `EmployeeManagementService.Persistence.cs` owns transaction, concurrency, write-conflict, and audit helpers.
- `EmployeeManagementService.Mapping.cs` owns entity-to-contract mapping and text normalization.

When fixing an employee issue, start with the responsibility-named file instead of reading the entire employee implementation.

## Frontend feature flow

Admin and POS organize code by business feature:

- `*Page.tsx` or a top-level component composes the screen.
- `*Api.ts` owns HTTP paths and transport calls.
- `*Types.ts` owns API and UI types.
- `use*.ts` owns reusable stateful behavior.
- `*Model.ts`, `*Utils.ts`, or `*Sale.ts` owns pure mapping and validation logic.
- Feature-local CSS stays beside the feature; shared primitives stay under `shared`.

When a page or hook becomes difficult to scan, extract pure rules first, then leaf UI components, then independent state hooks. Keep orchestration in the page/hook so the feature flow remains visible.

## Naming and error conventions

- Use business names (`paymentDifference`, `defaultBranchId`), not abbreviations or implementation names.
- Boolean names start with `is`, `has`, `can`, or `should`.
- Async methods end in `Async` in C#.
- API validation keys must match public command property names (`Roles`, not a local parameter name such as `roles`).
- Convert unknown frontend errors at the API/UI boundary and show a safe localized fallback.
- Comments explain constraints or reasons. Do not narrate obvious syntax.

## Definition of done

Before opening a pull request:

1. Run `./scripts/verify-development.ps1` from the repository root.
2. Add or update focused tests for changed business rules.
3. Confirm no `.env`, credentials, build output, screenshots, or local logs are staged.
4. Update this guide or the feature README when ownership or flow changes.
5. In the PR description, state the user-visible behavior, affected permissions, database impact, and verification performed.

The verification command starts with `scripts/audit-code-structure.mjs`. It prevents new explicit `any` usage, growth beyond the current oversized-file budget, and files larger than the current application ceiling. These are ratcheting limits: lower them whenever a large module is decomposed; never raise them to make a change pass.

## Current maintainability hotspots

The following files still need incremental decomposition when they are next changed:

- `admin/src/features/employees/EmployeesPage.tsx`: split editable profile, branch/skill, availability, and shift panels into leaf components.
- `backend/src/Salon.Infrastructure/Features/Appointments/AppointmentManagementService.cs`: continue separating booking/status orchestration from scheduling and availability rules.
- `backend/src/Salon.Infrastructure/Features/Administration/AdministrationManagementService.cs`: separate branch, user, role, and settings-oriented administration responsibilities.
- `pos/src/features/checkout/useCheckout.ts`: continue moving independent workflows into focused hooks while retaining one checkout coordinator.
- Admin and POS style modules: consolidate overlapping selectors by feature only after visual regression checks.

Avoid a large rewrite of these areas. Small behavior-preserving extractions are easier to review and safer to deploy.
