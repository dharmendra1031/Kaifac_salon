# Keifac Salon Agent Instructions

## Working branch

- Work only on the existing `development` branch unless the user explicitly asks otherwise.
- Do not create a new branch for routine audit, cleanup, bug fixes, or UI polish.
- Before changing code, inspect the current implementation and preserve existing working behavior.

## Current scope

The current production-readiness work covers:

- `backend/` — ASP.NET Core 8 API, Entity Framework Core, domain/business logic, migrations and tests.
- `admin/` — React administration portal.
- `pos/` — React point-of-sale application.

Do not spend time on the Flutter mobile applications unless the user explicitly asks for mobile work.

## Primary goal

Make Admin + POS + Backend production-ready for a multi-branch salon deployment. Prioritize correctness, understandable human-written code, clean architecture, maintainability, and polished UI/UX.

## Feature audit workflow

For each feature, trace it end-to-end before declaring it correct:

1. Inspect the visible Admin/POS screen and its user flow.
2. Check UI state, validation, loading, empty, success and error states.
3. Trace the frontend component/service/API client used by the screen.
4. Identify the exact backend endpoint being called.
5. Inspect controller/endpoint, application/service logic and authorization/permission checks.
6. Inspect request/response contracts and frontend/backend type compatibility.
7. Inspect entities, relationships, branch scoping and relevant EF Core queries.
8. Verify that persisted database values match the intended request and business rules.
9. Check runtime edge cases: nulls, duplicates, invalid IDs, wrong branch, stale data, retries and partial failures.
10. Fix confirmed defects with the smallest clean change, then run the relevant verification.

## Coding rules

- Write simple, readable code that another developer can understand quickly.
- Prefer existing project patterns over introducing a new abstraction.
- Keep trusted totals, tax, stock, loyalty, package, payment and commission calculations on the backend.
- Reuse existing API clients, auth providers, route guards, components and design-system patterns.
- Do not duplicate business logic across frontend and backend.
- Avoid dead code, unnecessary wrappers, speculative abstractions and broad refactors unrelated to the bug being fixed.
- Keep comments short and useful. Comments may use simple Hinglish when they explain non-obvious business logic for the team.
- Never hardcode customer salon name/code; branding must remain data-driven.
- Never commit passwords, JWT keys, setup keys, connection strings, real customer data or local `.env` files.
- Never edit/delete an already-shared EF Core migration merely to make a local database work. Add a new migration when a schema change is genuinely required.

## Multi-branch correctness

Treat branch isolation as a first-class requirement.

For branch-aware features, verify:

- The selected/current branch is explicit and valid.
- Users/employees are authorized for that branch.
- Queries cannot leak another branch's appointments, sales, inventory, cash, employees or configuration.
- POS login/session behavior respects branch assignment.
- IDs supplied by the frontend are revalidated on the backend rather than trusted blindly.

## UI/UX rules

When touching Admin or POS UI:

- Preserve the current design system and layout conventions.
- Fix alignment, spacing, hierarchy, overflow, responsiveness and inconsistent component states when they are part of the affected screen.
- Avoid redesigning unrelated screens in the same change.
- Make error messages actionable and human-readable.
- Do not hide backend failures behind fake success states.

## Verification

Use the narrowest relevant checks during iteration, then the repository verification gate before completing a substantial change.

Repository-level verification:

```powershell
.\scripts\verify-development.ps1
```

When browser coverage is relevant and Playwright Chromium is installed:

```powershell
.\scripts\verify-development.ps1 -IncludeBrowserTests
```

Fresh/local setup uses:

```powershell
.\scripts\setup-project.ps1
.\scripts\start-development.ps1
```

Do not claim a bug is fixed if the relevant build/test/lint check was not run or could not be run; report the exact blocker instead.

## Change reporting

For each completed batch, report briefly:

- feature/screen audited;
- bugs found;
- files changed;
- verification run and result;
- remaining known risk or next feature to audit.

Prefer small coherent batches (roughly 5–10 related checks/fixes) instead of mixing unrelated areas.
