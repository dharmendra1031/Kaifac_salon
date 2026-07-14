# Project-wide Bug Audit — 2026-07-14

## Scope

This audit covers the implemented Kaifac Salon foundation and business modules on `feature/membership-subscriptions`:

- Initial setup and authentication
- Service categories and services
- Service packages and branch service pricing
- Customer management
- Membership plans
- Membership subscriptions, renewals and cancellations
- React Admin shared request and form behavior
- Security and tenant integrity configuration

The review focused on authorization semantics, salon/branch isolation, optimistic concurrency, transaction cleanup, monetary validation, international phone handling, stale UI data, duplicate submissions and pagination safety.

## Fixed findings

### Authentication and setup

- Normalized Arabic, Persian and ASCII phone digits consistently.
- Supported local, country-code and `00` international phone formats.
- Rejected malformed phone-like login text instead of silently extracting digits from arbitrary strings.
- Enforced same-salon branch, role and permission checks when building authenticated sessions.
- Added rollback and change-tracker cleanup to the one-time setup transaction.
- Prevented duplicate Login and Setup submissions with synchronous locks.
- Prevented rapid double-submit from skipping setup wizard steps.

### Security and tenant integrity

- Added composite `(Id, SalonId)` alternate keys for users and roles.
- Enforced same-salon composite foreign keys for user-role assignments.
- Enforced same-salon optional branch scope for role assignments.
- Added a scope check constraint so salon and branch role assignments cannot contain contradictory `ScopeType`, `ScopeId` and `BranchId` values.
- Added a filtered unique index so a user cannot have more than one active default branch.
- Required both `services.view` and `services.manage` for service/category mutations, matching the other implemented modules.

### Customer management

- Added an upper page bound to prevent pagination multiplication overflow.
- Reused canonical Unicode digit and country-prefix normalization for search.
- Rejected customer mobile/WhatsApp input containing letters or unsupported symbols instead of silently stripping them.
- Accepted gender codes case-insensitively while storing their canonical uppercase value.

### Services and packages

- Added synchronous submit locks to Service Category and Service forms.
- Preserved modal body-scroll locking and Escape behavior during active submissions.
- Added database-safe maximum monetary amounts and four-decimal validation for package price, package branch overrides and branch service prices.
- Kept overlapping branch-price writes inside serializable transactions.

### Membership plans and subscriptions

- Added database-safe monetary bounds for membership plan and branch override prices.
- Added safe subscription page bounds.
- Canonicalized Arabic/Persian/international phone searches.
- Made repeated cancellation requests idempotent after authorization.
- Kept create, renew and cancel operations inside serializable transactions.
- Added branch context to subscription audit records.
- Preserved immutable purchase-time plan snapshots and renewal chains.
- Cleared stale Admin data after failed plan/subscription reloads.
- Separated customer-search errors from subscription-save errors.
- Prevented stale customer-search results and duplicate form submissions.

### Admin shell and dashboard

- Updated dashboard module status so implemented modules are no longer shown as planned/in progress.
- Added consistent Membership Plans/Subscriptions tab navigation.
- Prevented stale failed-load data from retaining mutation actions.

### Verification automation

- Added `.github/workflows/verify.yml` to restore/build the .NET backend and install/lint/build the Admin frontend.

## Verification status

GitHub Actions currently creates the `verify` job but marks it failed before any step is recorded. The job payload contains no step data and the job-log download endpoint returns no usable log. This is a repository Actions/runner/account configuration blocker until a job step actually starts; it is not evidence that the backend or Admin code failed to compile.

The following commands still need to pass in a usable local or CI environment:

```powershell
.\scripts\verify-development.ps1
```

Equivalent manual commands:

```powershell
dotnet restore .\backend\src\KaifacSalon.Api\KaifacSalon.Api.csproj
dotnet build .\backend\src\KaifacSalon.Api\KaifacSalon.Api.csproj --configuration Release --no-restore

cd .\admin
npm ci
npm run lint
npm run build
```

## Migration blockers

The current model includes additional security constraints, Membership Plans and Membership Subscriptions, but the required migration sequence is not complete.

1. Generate and commit the Membership Plan baseline migration from the correct `development` model state.
2. Update `feature/membership-subscriptions` from that baseline.
3. Generate and inspect the Membership Subscription plus security-integrity migration.
4. Apply the migrations to a clean SQL Server database and an upgrade copy of the target database.
5. Run the foundation seed and owner permission synchronizer.

Do not merge the subscription PR until the migration diff is inspected and backend/Admin verification completes successfully.

## Required regression scenarios

- Setup with email-only, local phone, `+country-code`, `00country-code`, Arabic digits and Persian digits.
- Invalid phone strings containing letters or a misplaced `+`.
- Login after user, salon, branch or role deactivation.
- A role with manage permission but without view permission.
- Multiple attempted active default branches for one user.
- Cross-salon role, user and branch assignment attempts.
- Maximum and over-maximum monetary values, including more than four decimals.
- Concurrent branch-price creation, membership purchase and renewal.
- Duplicate form clicks and rapid Enter submission.
- Failed list reload followed by an attempted edit, status change, renewal or cancellation.
- Customer and subscription search using local and international phone formats.
- Stale optimistic-concurrency versions for every update/status/cancel operation.
