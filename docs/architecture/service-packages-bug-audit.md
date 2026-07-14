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
29. Branch-price audit records could lose the affected branch because the inner write service was always executed with a salon-wide context.
30. An existing branch-price rule could be moved to another branch or service, rewriting the identity of a historical pricing record.
31. Branch-price authorization and existing-record identity checks occurred before the serializable transaction and could become stale before the write.
32. Request cancellation during rollback could hide the original database or business failure.
33. Capability flags defaulted to `true`, so a future wrapper-registration mistake could expose package-management controls.
34. A missing or permission-revoked branch/service option could be treated as a valid price-editor selection.
35. An active package rule for a branch that later became inactive stayed checked in the edit draft and prevented cleanup.
36. A package dependency could be deactivated by another request between validation and package create/update/activation.
37. The first role-scope implementation depended on a complex navigation projection and did not explicitly verify the role belonged to the current salon.
38. The initial hardening wrapper and its replacement could coexist as duplicate service implementations and create ambiguous future registration.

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
- explicit role/permission joins with current-salon role verification
- `services.view` checked for each readable branch
- `services.manage` checked for each branch-price target
- salon-scoped view/manage grants plus all-branch access required for package-master writes
- readable and manageable branch capabilities returned separately to the Admin UI
- capability flags fail closed until the scoped service explicitly grants them
- accessible-branch filtering on package and branch-price reads
- branch-price authorization, identity validation, overlap detection and write inside one serializable SQL Server transaction
- package dependency validation and package writes inside one serializable SQL Server transaction
- immutable branch/service identity for existing branch-price rules
- branch-scoped audit context for branch-price writes
- rollback cleanup that preserves the original failure even after request cancellation
- one-branch default selection for new packages
- inactive package branches automatically become unchecked edit-draft rules so they can be cleaned up safely
- inactive, missing or read-only historical price references remain visible but cannot be silently overwritten
- fresh package detail loading before edit
- request sequence guards for stale responses
- synchronous submit locks and modal background-scroll locks
- migration baseline guard for Service and Customer Management
- one registered scoped implementation plus a dedicated transaction decorator, with the superseded implementation removed

## Required local gate

Before the draft PR is ready for review:

1. Pull `feature/service-packages` locally.
2. Confirm the committed `ServicePackages` migration is the only migration added for this module.
3. Confirm the migration creates only package/branch-price tables, keys and indexes plus required composite alternate keys.
4. Apply the migration to SQL Server from a clean pre-package database.
5. Run backend Release build.
6. Run frontend lint and production build.
7. Run browser tests for package CRUD, salon/branch role scopes and branch price overlap.
8. Run two concurrent overlapping branch-price requests and confirm only one succeeds.
9. Attempt to change branch/service on an existing price rule and confirm the UI disables it and the API returns HTTP 409 for a forged request.
10. Confirm branch-price audit rows contain the affected `BranchId`.
11. Deactivate a service/branch concurrently with package activation and confirm one operation waits or fails rather than creating an invalid active package.
12. Regression-test Services and Customers after the new transaction decorator is registered.
