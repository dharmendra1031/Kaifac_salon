# Administration Hardening Plan

Status: PLAN ONLY. No runtime behavior is changed by this document.

## Goal

Make Administration faster and safer for salon owners and branch managers without replacing the existing RBAC, branch-access, authentication, employee, POS, or settings concepts.

The main principle is: keep the strong backend model, simplify the common UI, and expose advanced controls only when they are actually needed.

## Current architecture that must be preserved

- Authorization remains Role -> Permission based. `UserType` is not a substitute for permissions.
- User branch access remains explicit through `UserBranchAccess`, with exactly one active default branch.
- Role assignments remain salon-scoped or branch-scoped through `UserRoleAssignment`.
- Branch switching continues to issue a branch-specific authenticated session.
- OWNER remains protected and synchronized with the full permission catalog.
- Existing self-lockout protections for administrators and role updates remain intact.
- Existing version/concurrency checks remain intact.
- `AppUser.EmployeeId` already exists as an optional, salon-scoped unique link to `EmployeeProfile`; do not add a duplicate employee-user relation.
- Existing POS/admin/mobile session contracts continue to carry `UserType` until all consumers are deliberately migrated.

## Confirmed workflow and permission gaps

### Users

- Common branch staff creation requires too many repeated decisions: user type, branch access, default branch, role, scope, and sometimes the same branch again.
- `Add role` currently starts with the first available role at SALON scope. This is too permissive as a default for normal branch staff.
- `users.view` can expose the Users UI while write operations require both `users.view` and `users.manage`; the panel needs a true read-only mode.
- `users.manage` alone is included in Administration Console access but does not currently make the Users data editable/viewable in a coherent way. View/manage semantics need alignment.
- `UserType` is shown like an access-control choice even though effective authorization comes from role permissions.
- Employee-linked login support exists in the data model (`AppUser.EmployeeId`) but the employee/admin workflows do not expose it cleanly.

### Roles and permissions

- Granular permissions are useful but permission dependencies are not enforced in the role editor.
- Examples: create/manage actions generally require the corresponding view permission in the actual feature flow.
- There are no owner-friendly role templates such as Receptionist, Branch Manager, Inventory Manager, or Accountant.
- There is no module-level select-all, dependency preview, or useful permission search.
- Role deactivation blockers are discovered after attempting the action instead of being previewed.

### Branches

- Branch master creation is sound, but the next operational setup steps are scattered across users, services, booking settings, payments, tax, and future terminals.
- Branch deactivation blockers are validated by the backend, but the UI does not preview the affected users/roles/settings before the attempt.

### Settings

- The salon-settings update endpoint requires currency, tax, languages, and branch-settings permissions together, even though those are separately modeled permissions.
- Foundation-settings overview requires branch-settings, tax, and notification permissions together, while the individual write endpoints are more granular.
- General settings expose technical free-text or numeric fields where controlled choices are safer (timezone, date/time format, week start, fiscal date).
- Payment method rows expose provider/secret-reference details in the normal owner workflow; these belong in an advanced provider section.
- Settings navigation is nested and long: Administration -> Salon settings -> multiple forms -> Foundation -> another tab set.

### Administration UI/CSS

- Some helper text is too small for daily operational use.
- The Admin app still has multiple late visual layers and `!important` usage. Do not add another override layer.
- Workflow cleanup and CSS cleanup should not be mixed into the same large change set.

## Safe implementation strategy

### Phase 0 - Baseline and regression contract

Before changing behavior:

- Capture the current development HEAD.
- Add/confirm automated coverage for administration validators, branch/user/role status protections, branch switching, and authentication permission resolution.
- Add API-level tests for read-only vs manage permissions.
- Record the current create/update payload shapes for users, roles, branches, salon settings, languages, and payment methods.
- Keep existing endpoints working during migration.

Exit condition: existing tests/build checks pass and the baseline workflows are documented.

### Phase 1 - Fix permission semantics before changing the UI

This phase should be small and backend-first.

1. Align Users read/manage behavior:
   - `users.view` = read-only directory/detail access.
   - `users.manage` = write capability, but managing users must also imply/read the data needed to manage them.
   - UI must hide/disable create, edit, password, activation, and assignment controls when the current session is view-only.

2. Keep branch read/manage semantics explicit:
   - `branches.view` remains read-only.
   - branch create/update/status requires manage (and any required view dependency is resolved consistently).

3. Define permission dependency metadata in one backend/shared source of truth. Examples:
   - `users.manage` -> `users.view`
   - `branches.manage` -> `branches.view`
   - `customers.manage` -> `customers.view`
   - `appointments.manage/assign_employee/complete/cancel` -> `appointments.view`
   - `pos.create_sale/apply_discount/refund/void` -> `pos.view`
   - `products.manage` -> `products.view`
   - `inventory.adjust/transfer` -> `inventory.view`
   - `purchase.manage/approve/receive` -> `purchase.view`
   - equivalent dependencies for payroll, loyalty, membership, packages, marketing, and reports where applicable.

4. Role create/update must normalize or reject invalid dependency combinations server-side. UI auto-selection is convenience only; backend remains authoritative.

Exit condition: it is no longer possible to save a practically unusable permission combination.

### Phase 2 - Simplify the common user creation flow without removing existing contracts

Do not remove `UserType` from the entity, JWT/session response, POS, Admin, or owner app in this phase.

Change only the Administration experience:

- Primary fields: Name, login identity, branch, access role, temporary password.
- For one selected branch, make it the default automatically.
- Normal staff roles default to BRANCH scope, never SALON scope.
- Hide multi-branch/salon-scope/additional-role controls under Advanced Access.
- Preserve the existing backend payload (`branches` + `roles`) initially; the frontend builds it from the simpler form.
- Keep OWNER protected exactly as today.

Recommended common flow:

`Name -> Phone/Email -> Branch -> Access role -> Temporary password -> Create`

Advanced Access is used only for multi-branch, salon-wide, or multiple-role users.

Exit condition: a normal receptionist/cashier can be created without manually repeating the same branch/scope decision.

### Phase 3 - Role templates and role editor usability

Templates must create/use normal Role + RolePermission records. They must not add authorization bypasses or hard-coded role-name checks.

Recommended templates:

- Branch Manager
- Receptionist / POS Cashier
- Senior Receptionist
- Employee Login
- Inventory Manager
- Accountant / Reports

OWNER remains the only protected system role.

Role editor improvements:

- permission search
- module grouping
- module select-all
- automatic dependency selection
- selected-permission count
- high-risk permission warning for refunds, voids, payroll approval, purchase approval/receive, settings, users, and roles
- assigned-user count/impact before deactivation

Templates should be seedable per salon and customizable after creation, except OWNER.

Exit condition: owners can create safe common roles without understanding every low-level permission code.

### Phase 4 - Employee login integration using the existing `AppUser.EmployeeId`

No new employee-user join table is needed.

Add a safe optional workflow from Employee management:

- `Enable system login`
- choose login phone/email
- choose branch access (default from active employee branch assignments)
- choose role (default branch-scoped)
- temporary password

On create/update:

- link `AppUser.EmployeeId` to the employee
- enforce the existing unique salon+employee constraint
- do not automatically make every employee a login user
- do not make employee branch assignments and security branch access silently overwrite each other; show differences and require an explicit sync choice

Administration Users should display the linked employee when present and offer navigation to the employee profile.

Exit condition: staff who need login are configured once without duplicating identity data, while employees who do not need login remain EmployeeProfile-only.

### Phase 5 - Split Settings permissions/contracts additively

Do not delete the current salon-settings endpoint first.

Introduce smaller update contracts/endpoints, migrate UI to them, then retire the old combined endpoint only after all clients are migrated.

Suggested boundaries:

- General business settings: currency display, timezone, date/time format, week start, fiscal calendar, invoice rounding
- Tax settings: tax enablement/inclusive pricing and tax structures
- Languages: existing dedicated endpoint remains
- Payments: existing dedicated endpoint remains, with provider configuration separated visually
- Branch overrides / booking / signup / notification sections: load independently according to granted permission

Foundation overview should not require unrelated permissions just to load one authorized section. Either return permission-aware partial data or expose independent read endpoints.

Use controlled inputs instead of raw technical fields where possible:

- timezone select
- date format examples
- time format examples
- weekday select
- month/day selects

Exit condition: granting one settings permission actually allows the corresponding settings task without requiring unrelated settings permissions.

### Phase 6 - Branch setup experience

Keep Branch as the existing master entity.

After branch creation, show a non-blocking setup checklist/summary:

- General details
- Staff/access
- Services/pricing
- Booking policy
- Payments
- Tax
- POS terminals (when terminal support is introduced)

Do not create a hard wizard that prevents experienced admins from navigating directly.

Before branch deactivation, query and display blockers/impact instead of relying only on the final conflict response.

Exit condition: creating a branch naturally leads the owner to the remaining setup work without changing branch lifecycle rules.

### Phase 7 - Multi-terminal support as a separate operational layer

Terminal identity should not be merged into UserType or Role.

For this project, terminal is a physical/workstation identity belonging to a branch. User authentication remains user + branch + role/permission based.

Introduce terminal support only after the Administration access cleanup is stable:

- Branch -> Terminals management
- workstation pairing/selection
- terminal-aware cash register sessions
- terminal snapshot on sale/payment where operationally required
- backend held bills shared across permitted terminals

Do not add TerminalId to the JWT user identity as the primary design. Terminal context should be validated operational context, separate from who the user is.

Exit condition: several terminals in one branch can reconcile independently without duplicating users or deployments.

### Phase 8 - Administration CSS cleanup

Only after workflows are stable:

- define shared Admin typography/control/spacing tokens
- move structural ownership to the correct shared/feature stylesheet
- remove redundant final-layer overrides gradually
- reduce/remove `!important` where ownership is corrected
- keep responsive behavior explicit
- do not perform a mass visual rewrite together with access/permission logic changes

Exit condition: Administration reaches the same maintainability standard targeted in POS: predictable ownership, minimal override chains, consistent controls and typography.

## Changes that must NOT be done

- Do not replace RBAC with `UserType` checks.
- Do not delete `UserType` in the first migration; multiple clients/session contracts carry it.
- Do not default normal staff to SALON scope.
- Do not auto-grant all branches because a role sounds managerial.
- Do not make UI-only permission dependency logic the source of truth; backend must enforce it.
- Do not create a second employee-user relation; use existing `AppUser.EmployeeId`.
- Do not silently synchronize employee branch assignments with security branch access in both directions.
- Do not replace the current settings API in one breaking deployment; add smaller contracts first and migrate consumers.
- Do not combine terminal identity with user identity.
- Do not mix major RBAC/settings behavior changes with broad CSS override cleanup in one commit.

## Regression matrix for every phase

Each phase must verify at minimum:

| Flow | Must remain valid |
|---|---|
| OWNER login | Full protected salon access remains intact |
| Branch switch | New branch token contains only effective branch-scoped + salon-scoped grants |
| Receptionist | Cannot gain salon-wide access from UI defaults |
| View-only user | Can view authorized records but cannot see/use write actions |
| Role update | Cannot remove current admin's required console access |
| User deactivate/reactivate | Branch/role activation rules remain enforced |
| Branch deactivate | Existing blockers remain enforced |
| Employee without login | Continues to work without an AppUser |
| Employee with login | Exactly one AppUser may link to the employee in the salon |
| POS | Permission checks continue to use RolePermissions, not UserType |
| Admin | Permission-gated routes/forms do not expose actions that will inevitably 403 |
| Settings | Each granted settings permission exposes only its authorized section |
| Mobile/owner clients | Existing session contract remains compatible until explicitly migrated |

## Recommended execution order

The safest order is:

1. Baseline tests and permission semantics.
2. User read/manage fixes.
3. Backend permission dependencies.
4. User form simplification using existing payloads.
5. Role presets/editor improvements.
6. Employee login workflow using existing `EmployeeId` link.
7. Settings endpoint/permission split, additively.
8. Branch setup checklist and blocker previews.
9. Multi-terminal layer.
10. Administration CSS ownership cleanup.

This order minimizes the chance that visual simplification hides a security regression or that a database/API migration breaks already-working POS/Admin/mobile clients.

## Final architecture target

The final mental model for the salon owner should be simple:

- Branch = where the business operates.
- Employee = staff operational profile.
- User/Login = who can sign in.
- Role = reusable access bundle.
- Permission = low-level capability, mostly managed through role templates/advanced editor.
- UserBranchAccess = where the login may operate.
- Role scope = whether that role applies to one branch or the salon.
- Terminal = physical POS workstation inside a branch, separate from user identity.

The backend can remain granular and secure while the common UI exposes only the decisions a salon owner actually needs to make.