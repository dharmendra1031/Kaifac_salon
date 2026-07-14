# Service Packages Hardening Audit

## Fixed before review

1. Package, item, branch and service relations could have been linked across salons without composite same-salon foreign keys.
2. Duplicate services could be inserted into one package.
3. Package item validity could outlive the parent package.
4. An active package could be saved without any active branch availability.
5. Inactive services, categories or branches could be assigned as new active package dependencies.
6. Package and branch prices could accept more decimal places than the configured salon currency.
7. Package code duplicate races could surface as HTTP 500.
8. Child package item/branch changes could bypass the package concurrency token unless the parent was explicitly touched.
9. Removing package items or branch rules could require hard deletion instead of preserving historical records.
10. Package activation could ignore inactive services, categories or branches.
11. Package status could appear operational even when its branch date window was not currently available.
12. Branch service price periods could overlap.
13. Concurrent overlapping price writes with different start dates could both pass a normal application-level overlap check.
14. Every JWT contains a default branch, which could incorrectly restrict an owner with access to multiple branches to only one branch.
15. Salon-wide package reads could expose branch availability outside the user's actual `UserBranchAccess` rows.
16. A branch-scoped package edit could overwrite or soft-delete branch rules the user could not see.
17. Branch-scoped users could attempt package-master actions from the Admin UI even though those writes require salon-wide context.
18. A new package form selected every active branch by default, risking unintended rollout.
19. Editing a historical branch price with an inactive branch/service could show an empty select and silently lose context.
20. Rapid repeated form submissions could create duplicate write requests.
21. Package and branch-price editors could leave the background page scrollable on mobile.
22. Older list/detail responses could replace newer tab/filter requests.
23. Package edits could reuse stale list data instead of loading a fresh concurrency version.
24. Service package migrations could be generated from an outdated model snapshot and combine unrelated module changes.
25. `UserBranchAccess` alone could allow a user with a role on one branch to modify prices for another readable branch.
26. A salon-wide package master could be changed using a branch-scoped `services.manage` grant when the user happened to have access to all branches.
27. Readable branches and price-manageable branches were not represented separately in the Admin options contract.
28. Price action buttons could appear for read-only branches and fail only after the API request.

## Protections now in place

- same-salon composite foreign keys for package/service/branch relations
- filtered unique indexes for package codes and relations
- soft-delete lifecycle for package children
- application validation plus SQL check constraints
- salon currency precision enforcement
- optimistic concurrency and SQL unique-conflict mapping to HTTP 409
- active dependency checks before package activation
- operational warnings for inactive or unavailable package dependencies
- branch access resolved from active `UserBranchAccess` rows plus current salon/branch role scopes
- `services.view` checked for each readable branch
- `services.manage` checked for each branch-price target
- salon-scoped view/manage grants plus all-branch access required for package-master writes
- readable and manageable branch capabilities returned separately to the Admin UI
- accessible-branch filtering on package and branch-price reads
- serializable SQL Server transactions for overlap check plus branch-price write
- one-branch default selection for new packages
- inactive or read-only historical price references remain visible but cannot be silently overwritten
- fresh package detail loading before edit
- request sequence guards for stale responses
- synchronous submit locks and modal background-scroll locks
- migration baseline guard for Service and Customer Management

## Required local gate

Before the draft PR is ready for review:

1. Pull `feature/service-packages` locally.
2. Generate and inspect the `ServicePackages` migration.
3. Confirm the migration creates only package/branch-price tables, keys and indexes.
4. Apply the migration to SQL Server.
5. Run backend Release build.
6. Run frontend lint and production build.
7. Run browser tests for package CRUD, salon/branch role scopes and branch price overlap.
8. Run two concurrent overlapping branch-price requests and confirm only one succeeds.
