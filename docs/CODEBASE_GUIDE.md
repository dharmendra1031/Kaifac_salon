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

Large infrastructure services may use responsibility-named partial files while they are incrementally decomposed. Keep the root service file limited to constructor/DI state when responsibilities have been extracted. Name partial files after the behavior they own, such as `.Profile.cs`, `.Availability.cs`, `.Queries.cs`, `.Commands.cs`, `.Lifecycle.cs`, `.Access.cs`, `.Persistence.cs`, and `.Mapping.cs`. Do not duplicate constructor state or hide unrelated business flows in generic helper files.

### Employee backend ownership

`EmployeeManagementService` keeps its public application contract and DI boundary, but its implementation is organized by responsibility:

- `EmployeeManagementService.Profile.cs` owns profile queries and profile lifecycle commands.
- `EmployeeManagementService.ProfileSupport.cs` owns profile loading, assignment synchronization, identity checks, and phone normalization.
- `EmployeeManagementService.Availability.cs` owns availability rules and overlap protection.
- `EmployeeManagementService.Shifts.cs` owns shift scheduling and overlap protection.
- `EmployeeManagementService.Access.cs` owns current scope and branch-scoped employee access rules.
- `EmployeeManagementService.Persistence.cs` owns transaction, concurrency, write-conflict, and audit helpers.
- `EmployeeManagementService.Mapping.cs` owns entity-to-contract mapping and text normalization.

The `IEmployeeManagementService` runtime registration resolves directly to `EmployeeManagementService`; do not reintroduce a pass-through employee wrapper.

### Administration backend ownership

`AdministrationManagementService` retains the existing application contract while its base implementation is split by business responsibility:

- `AdministrationManagementService.Overview.cs` owns the base administration overview query.
- `AdministrationManagementService.Branches.cs` owns base branch create/update/status behavior.
- `AdministrationManagementService.Roles.cs` owns base role create/update/status behavior.
- `AdministrationManagementService.Users.cs` owns base staff-user create/update/status behavior.
- `AdministrationManagementService.Settings.cs` owns salon settings, languages, and payment-method updates.
- `AdministrationManagementService.UserAssignments.cs` owns user branch/role synchronization, identity checks, and user loading.
- `AdministrationManagementService.Support.cs` owns shared permission, transaction, concurrency, lookup, audit, and timezone helpers.
- `AdministrationManagementService.Mapping.cs` owns normalization and entity-to-contract mapping.

Administration still has deliberate runtime policy decorators for branch lifecycle, integrity checks, settings permissions, and self-lockout prevention. When debugging runtime behavior, check `DependencyInjection.cs` to see the active decorator chain before changing those safeguards.

### Appointment backend ownership

`AppointmentManagementService` also retains its public application contract and DI boundary:

- `AppointmentManagementService.Queries.cs` owns options, list paging/filtering, and detail reads.
- `AppointmentManagementService.Commands.cs` owns create and reschedule/update orchestration.
- `AppointmentManagementService.Lifecycle.cs` owns confirm, check-in, start, complete, cancel, and no-show transitions.
- `AppointmentManagementService.Persistence.cs` owns idempotency, appointment numbers, aggregate loading, transaction/concurrency handling, audit, and outbox helpers.
- `AppointmentManagementService.Mapping.cs` owns entity-to-contract mapping.
- `AppointmentAccessService`, `AppointmentRuntimeResolver`, and `AppointmentSchedulingService` remain focused collaborators for access, branch runtime configuration, and scheduling-plan construction.

When fixing an employee, administration, or appointment issue, start with the responsibility-named file instead of reading the complete feature implementation.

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

The following areas still need incremental decomposition when they are next changed:

- `admin/src/features/employees/EmployeesPage.tsx`: split editable profile, branch/skill, availability, and shift panels into leaf components.
- Administration runtime decorator chain: make branch lifecycle, integrity, settings-permission, and self-lockout policies easier to trace without weakening the safeguards.
- Inventory purchase/management services: reduce large service and decorator chains while preserving stock-ledger and transaction guarantees.
- POS backend financial services: continue separating sale posting, pricing, returns, and invoice concerns where individual services remain large.
- `pos/src/features/checkout/useCheckout.ts`: continue moving independent workflows into focused hooks while retaining one checkout coordinator.
- Admin and POS style modules: consolidate overlapping selectors by feature only after visual regression checks.

Avoid a large rewrite of these areas. Small behavior-preserving extractions are easier to review and safer to deploy.
