# Phase 3 Appointments, Walk-ins and Slot Scheduling Architecture

## 1. Document status

- **Status:** Design proposal for approval
- **Implementation status:** Not started
- **Target branch:** `feature/phase3-appointments-walkins`
- **Base branch:** `development`
- **Required approval before coding:** Yes

This document defines the Phase 3 architecture and appointment data model only. It does not add domain entities, EF configurations, migrations, APIs, Admin pages, customer-app booking, POS billing, stock movements, commissions, payroll, or live notification-provider delivery.

## 2. Existing foundation

Phase 3 builds on the already implemented salon-scoped foundations:

- customers and customer lookup
- service categories and services
- branch-effective service pricing
- employee profiles and branch assignments
- employee service skills and optional custom durations
- recurring employee availability
- date-specific employee shifts
- branch access and appointment permissions
- salon/branch settings including slot interval, reminder timing, and walk-in enablement
- audit logs, outbox messages, idempotency records, and optimistic concurrency
- English and Arabic Admin shell

Phase 3 must reuse these records and must not create duplicate customer, service, employee, branch, permission, or setting models.

## 3. Phase 3 objective

Deliver a trusted operational appointment engine for Admin users that supports:

- scheduled appointments
- same-day and future appointments
- walk-in visits
- multiple services in one visit
- one or multiple employees assigned to each service
- server-calculated available slots
- employee schedule and skill validation
- transactional double-booking protection
- appointment lifecycle management
- branch-local calendar views
- future handoff to POS, customer booking, reminders, packages, memberships, loyalty, and commission modules

## 4. Scope

### 4.1 Included

1. Appointment and walk-in domain model
2. Appointment number generation
3. Multiple service lines per appointment
4. Multiple employee assignments per service line
5. Price and duration snapshots
6. Available-slot calculation
7. Branch, employee, service, and customer validation
8. Double-booking prevention
9. Appointment create, update, reschedule, cancel, check-in, start, complete, and no-show lifecycle
10. Appointment status history
11. Admin day, week, and list views
12. English and Arabic RTL Admin support
13. Audit events and notification outbox boundaries
14. Runtime smoke tests and browser validation

### 4.2 Explicitly excluded

- invoice generation
- payment collection or allocation
- discounts, tips, refunds, and voids
- product stock deduction
- purchase orders and inventory receiving
- package balance consumption
- membership benefit consumption
- loyalty earning or redemption
- employee commission calculation
- attendance and payroll
- live WhatsApp, SMS, push, or email provider delivery
- customer self-service authentication and booking UI
- recurring customer appointment series
- room, chair, equipment, or physical-resource scheduling

These remain later phases or separate approved extensions.

## 5. Architectural approach

Phase 3 follows the existing modular Clean Architecture boundaries.

### 5.1 Domain

Contains appointment entities, lifecycle rules, status values, and invariants that do not depend on HTTP or EF Core.

### 5.2 Application

Contains commands, queries, result contracts, validators, slot-search contracts, and authorization-independent use-case definitions.

### 5.3 Infrastructure

Contains EF Core persistence, serializable transactions, branch authorization, slot calculation queries, overlap protection, document sequence allocation, audit writing, and outbox writing.

### 5.4 API

Contains request/response models, permission policies, route mapping, Problem Details responses, idempotency support, and cancellation-token propagation.

### 5.5 Admin

Contains calendar/list views, appointment creation and editing, customer lookup, service selection, slot suggestions, employee assignment, walk-in creation, lifecycle actions, and responsive English/Arabic presentation.

## 6. Aggregate boundaries

`SalonAppointment` is the aggregate root.

The aggregate owns:

- appointment header
- appointment service lines
- service employee assignments
- appointment status history

All aggregate writes occur through appointment commands. Child records do not expose independent public mutation endpoints.

This prevents partial appointments such as a saved header without service lines or an employee assignment that is not connected to a valid appointment service.

## 7. Proposed data model

### 7.1 `SalonAppointment`

Purpose: root record for scheduled appointments and walk-ins.

| Field | Type | Required | Notes |
|---|---|---:|---|
| `Id` | `Guid` | Yes | Entity identifier |
| `SalonId` | `Guid` | Yes | Tenant boundary |
| `BranchId` | `Guid` | Yes | Appointment branch |
| `AppointmentNumber` | `string` | Yes | Salon-unique human-readable number from `DocumentSequence` |
| `CustomerId` | `Guid?` | No | Optional only for permitted walk-in guest flow |
| `GuestName` | `string?` | No | Required when customer is absent |
| `GuestMobileNormalized` | `string?` | No | Optional normalized guest contact |
| `Source` | `string` | Yes | `ADMIN`, `WALK_IN`, `CUSTOMER_APP`, future `ONLINE_BOOKING` |
| `Status` | `string` | Yes | Lifecycle status |
| `LocalAppointmentDate` | `DateOnly` | Yes | Branch-local operational date |
| `StartAtUtc` | `DateTime` | Yes | Inclusive UTC start |
| `EndAtUtc` | `DateTime` | Yes | Exclusive UTC end |
| `TimeZoneIdSnapshot` | `string` | Yes | Branch/salon timezone used when saved |
| `LocalStartTimeSnapshot` | `TimeOnly` | Yes | Human and audit snapshot |
| `LocalEndTimeSnapshot` | `TimeOnly` | Yes | Human and audit snapshot |
| `Notes` | `string?` | No | Internal appointment notes |
| `CustomerNotesSnapshot` | `string?` | No | Optional booking-time note, not a copy of all customer notes |
| `CancellationReason` | `string?` | No | Required for cancellation |
| `NoShowReason` | `string?` | No | Optional operational note |
| `CheckedInAtUtc` | `DateTime?` | No | Set on check-in |
| `StartedAtUtc` | `DateTime?` | No | Set when service begins |
| `CompletedAtUtc` | `DateTime?` | No | Set on completion |
| `CancelledAtUtc` | `DateTime?` | No | Set on cancellation |
| `CreatedByUserId` | `Guid?` | No | Existing audit convention |
| `UpdatedByUserId` | `Guid?` | No | Existing audit convention |
| `CreatedAtUtc` | `DateTime` | Yes | Base entity field |
| `UpdatedAtUtc` | `DateTime?` | No | Base entity field |
| `VersionNumber` | `long` | Yes | Optimistic concurrency |
| `DeletedAtUtc` | `DateTime?` | No | No public hard delete |

#### Header rules

- `EndAtUtc` must be greater than `StartAtUtc`.
- Local snapshot values must correspond to the selected timezone and UTC range.
- Scheduled appointments require a customer.
- Walk-ins may use either an existing customer or a guest snapshot.
- A walk-in without `CustomerId` requires `GuestName`.
- Completed, cancelled, and no-show appointments cannot be rescheduled.
- Appointment number is immutable after creation.
- Branch is immutable after check-in.

### 7.2 `AppointmentService`

Purpose: one booked service within the appointment.

| Field | Type | Required | Notes |
|---|---|---:|---|
| `Id` | `Guid` | Yes | Entity identifier |
| `SalonId` | `Guid` | Yes | Tenant boundary |
| `AppointmentId` | `Guid` | Yes | Aggregate owner |
| `ServiceId` | `Guid` | Yes | Existing salon service |
| `ServiceCodeSnapshot` | `string` | Yes | Immutable booking-time code |
| `ServiceNameEnglishSnapshot` | `string` | Yes | Immutable booking-time name |
| `ServiceNameArabicSnapshot` | `string` | Yes | Immutable booking-time name |
| `DurationMinutesSnapshot` | `int` | Yes | Effective duration used for scheduling |
| `UnitPriceSnapshot` | `decimal` | Yes | Effective branch price at booking time |
| `Quantity` | `int` | Yes | Phase 3 default `1`; retained for future POS handoff |
| `LineStartAtUtc` | `DateTime` | Yes | Service line start |
| `LineEndAtUtc` | `DateTime` | Yes | Service line end |
| `Status` | `string` | Yes | Line lifecycle |
| `DisplayOrder` | `int` | Yes | Stable sequence |
| `Notes` | `string?` | No | Service-specific notes |
| `VersionNumber` | `long` | Yes | Optimistic concurrency |
| `DeletedAtUtc` | `DateTime?` | No | No public hard delete |

#### Service-line rules

- At least one active service line is required.
- Service must be active, salon-scoped, and available at the selected branch.
- Snapshot price follows salon currency precision.
- Duration is selected from employee custom duration only when one employee assignment provides a valid bookable custom duration; otherwise the service duration is used.
- `LineEndAtUtc` must equal `LineStartAtUtc + DurationMinutesSnapshot` unless the approved design later introduces parallel service timing.
- The appointment header start is the minimum service-line start.
- The appointment header end is the maximum service-line end.

### 7.3 `AppointmentServiceEmployee`

Purpose: assign one or more employees to a service line.

| Field | Type | Required | Notes |
|---|---|---:|---|
| `Id` | `Guid` | Yes | Entity identifier |
| `SalonId` | `Guid` | Yes | Tenant boundary |
| `AppointmentServiceId` | `Guid` | Yes | Parent service line |
| `EmployeeId` | `Guid` | Yes | Existing employee profile |
| `IsPrimary` | `bool` | Yes | Exactly one primary assignment per service line |
| `RoleCode` | `string?` | No | Future-friendly assignment role |
| `ContributionMethod` | `string` | Yes | `PERCENTAGE`, `ROLE_BASED`, or `INDIVIDUAL` snapshot |
| `ContributionValue` | `decimal?` | No | Percentage when applicable |
| `AssignedStartAtUtc` | `DateTime` | Yes | Employee reservation start |
| `AssignedEndAtUtc` | `DateTime` | Yes | Employee reservation end |
| `VersionNumber` | `long` | Yes | Optimistic concurrency |
| `DeletedAtUtc` | `DateTime?` | No | No public hard delete |

#### Assignment rules

- At least one employee is required for every booked service line in Phase 3 Admin booking.
- Exactly one active assignment is primary per service line.
- Employee must be active, bookable, assigned to the branch, and skilled for the service.
- Employee skill must be active and bookable.
- Employee count cannot exceed `services.max_employees_per_service`.
- Assigned employee times must fall within the service line times.
- The same employee cannot appear twice on the same service line.
- Percentage contributions, when used, must total 100 within the service line.
- Contribution data is a future commission handoff only; Phase 3 does not calculate earnings.

### 7.4 `AppointmentStatusHistory`

Purpose: immutable lifecycle history.

| Field | Type | Required | Notes |
|---|---|---:|---|
| `Id` | `Guid` | Yes | Entity identifier |
| `SalonId` | `Guid` | Yes | Tenant boundary |
| `AppointmentId` | `Guid` | Yes | Appointment reference |
| `FromStatus` | `string?` | No | Null for initial creation |
| `ToStatus` | `string` | Yes | New status |
| `Reason` | `string?` | No | Required where applicable |
| `ChangedAtUtc` | `DateTime` | Yes | Immutable event time |
| `ChangedByUserId` | `Guid?` | No | Actor |
| `BranchIdSnapshot` | `Guid` | Yes | Authorization/audit context |
| `MetadataJson` | `string?` | No | Small privacy-conscious metadata only |

#### History rules

- Records are append-only.
- No update or delete API is exposed.
- A history row is created in the same transaction as every status change.

## 8. Relationship diagram

```mermaid
erDiagram
    SALON ||--o{ SALON_APPOINTMENT : owns
    BRANCH ||--o{ SALON_APPOINTMENT : hosts
    CUSTOMER o|--o{ SALON_APPOINTMENT : books
    SALON_APPOINTMENT ||--|{ APPOINTMENT_SERVICE : contains
    SALON_SERVICE ||--o{ APPOINTMENT_SERVICE : snapshots
    APPOINTMENT_SERVICE ||--|{ APPOINTMENT_SERVICE_EMPLOYEE : assigns
    EMPLOYEE_PROFILE ||--o{ APPOINTMENT_SERVICE_EMPLOYEE : works
    SALON_APPOINTMENT ||--|{ APPOINTMENT_STATUS_HISTORY : records
```

## 9. Recommended database constraints and indexes

### 9.1 Alternate/composite keys

- alternate key on `(Id, SalonId)` for appointment aggregate entities where same-salon composite foreign keys are required
- unique filtered index on `(SalonId, AppointmentNumber)` where `DeletedAtUtc IS NULL`
- unique filtered index on `(AppointmentServiceId, EmployeeId)` where `DeletedAtUtc IS NULL`
- filtered unique index enforcing one active primary employee assignment per service line

### 9.2 Query indexes

- `(SalonId, BranchId, LocalAppointmentDate, Status)`
- `(SalonId, CustomerId, StartAtUtc)`
- `(SalonId, StartAtUtc, EndAtUtc)`
- employee-reservation index on `(SalonId, EmployeeId, AssignedStartAtUtc, AssignedEndAtUtc)`
- `(AppointmentId, DisplayOrder)` for service lines
- `(AppointmentId, ChangedAtUtc)` for history

### 9.3 Check constraints

- appointment end greater than start
- service-line end greater than start
- employee-assignment end greater than start
- quantity greater than zero
- duration within approved limits
- contribution percentage between 0 and 100
- guest identity rules based on source/customer presence
- terminal timestamps compatible with status

SQL indexes improve lookup speed but do not independently prevent arbitrary time-range overlap. Transactional overlap checks remain mandatory.

## 10. Appointment lifecycle

### 10.1 Header statuses

- `BOOKED`
- `CONFIRMED`
- `CHECKED_IN`
- `IN_SERVICE`
- `COMPLETED`
- `CANCELLED`
- `NO_SHOW`

### 10.2 Allowed transitions

| From | Allowed transitions |
|---|---|
| New | `BOOKED`, `CHECKED_IN` for immediate walk-in |
| `BOOKED` | `CONFIRMED`, `CHECKED_IN`, `CANCELLED`, `NO_SHOW` |
| `CONFIRMED` | `CHECKED_IN`, `CANCELLED`, `NO_SHOW` |
| `CHECKED_IN` | `IN_SERVICE`, `CANCELLED` with restricted authorization |
| `IN_SERVICE` | `COMPLETED`, `CANCELLED` with restricted authorization |
| `COMPLETED` | None |
| `CANCELLED` | None |
| `NO_SHOW` | None |

A later approved design may add reopening through a compensating workflow. Phase 3 does not mutate terminal history.

### 10.3 Service-line statuses

- `PENDING`
- `IN_SERVICE`
- `COMPLETED`
- `CANCELLED`

Header completion requires every active service line to be completed or cancelled according to approved business rules.

## 11. Time and timezone model

- API input uses branch-local date and time plus branch identifier.
- Infrastructure resolves the effective branch/salon timezone.
- UTC timestamps are calculated server-side.
- UTC timestamps are authoritative for conflicts.
- Local date/time and timezone are saved as booking-time snapshots.
- Appointment calendar grouping uses `LocalAppointmentDate`.
- Daylight-saving gaps and ambiguous local times must be rejected or deterministically resolved by the server.
- Client-supplied UTC timestamps are not trusted for create/reschedule operations.

## 12. Slot calculation engine

Slots are calculated on demand and are not pre-generated as rows.

### 12.1 Inputs

- branch
- local date
- ordered services
- optional preferred employee IDs per service
- optional current appointment ID for rescheduling exclusion
- branch setting `appointments.slot_interval_minutes`
- branch/salon timezone

### 12.2 Data consumed

- active branch services and effective prices
- active employees assigned to the branch
- active employee skills
- employee custom service durations
- recurring availability rules effective on the date
- dated employee shifts
- existing non-terminal appointment assignments
- service employee-count limit

### 12.3 Availability precedence

Recommended precedence:

1. employee and branch must be active
2. employee must have active branch assignment
3. employee must have active, bookable service skill
4. active dated shift defines the working window when a shift exists for the date
5. otherwise recurring availability defines candidate windows
6. unavailable recurring rules subtract time from available rules
7. break duration is excluded from candidate capacity using a deterministic approved policy
8. existing appointment employee assignments subtract occupied intervals
9. candidates align to the configured slot interval

### 12.4 Break policy requiring approval

Current shift data stores total `BreakMinutes` but not exact break start/end. Exact slot subtraction is therefore impossible without a policy.

Recommended Phase 3 decision:

- do **not** automatically subtract an unknown break interval from slots
- treat `BreakMinutes` as operational information only in Phase 3
- add exact employee break intervals in a later scheduling enhancement, or add a Phase 3 `EmployeeShiftBreak` child model only if the owner approves expanding the data model

This prevents inventing a break time that staff did not configure.

### 12.5 Multi-service sequencing

Recommended initial behavior:

- services execute sequentially in `DisplayOrder`
- each service has its own employee assignment set
- the slot is valid only when every service line can be placed consecutively
- parallel service execution is deferred

This is easier to reason about, audit, display, and protect from double booking.

### 12.6 Slot output

Each slot result should contain:

- local start and end
- UTC start and end
- candidate employee combinations per service
- duration breakdown
- effective quoted prices
- reason codes when no slot is available

Slot output is advisory. Create/reschedule performs all validations again inside a transaction.

## 13. Double-booking protection

An employee assignment conflicts when:

```text
requestedStart < existingEnd
AND requestedEnd > existingStart
```

Conflict checks include all non-deleted assignments whose appointment status is not `CANCELLED` or `NO_SHOW`.

Recommended write strategy:

1. validate request shape
2. open serializable transaction
3. reload all referenced salon/branch/customer/service/employee records
4. resolve effective prices, durations, and timezone
5. validate skills, availability, shifts, and permissions
6. query overlapping employee assignments
7. reject conflicts with HTTP 409
8. allocate appointment number for create
9. save aggregate, audit events, status history, and outbox messages
10. commit

The update/reschedule path excludes the current appointment aggregate from its own conflict check.

## 14. Authorization model

Existing permissions are reused:

- `appointments.view`
- `appointments.manage`
- `appointments.assign_employee`
- `appointments.complete`
- `appointments.cancel`

### 14.1 Read authorization

A user can read an appointment only when:

- the appointment belongs to the authenticated salon
- the user has active readable access to the appointment branch
- the user has effective `appointments.view` permission for that scope

### 14.2 Create/update authorization

- create and general update require `appointments.manage`
- employee assignment changes additionally require `appointments.assign_employee`
- completion requires `appointments.complete`
- cancellation and no-show require `appointments.cancel`
- all branch-scoped writes require manageable branch access

Unauthorized records should not leak existence through different 403/404 behavior. Existing project security conventions should be followed.

## 15. Proposed API surface

### 15.1 Options and slot search

```http
GET  /api/appointments/options?branchId={branchId}
POST /api/appointments/available-slots
```

### 15.2 Appointment query and detail

```http
GET /api/appointments
GET /api/appointments/{id}
```

Supported list filters:

- `branchId`
- `from`
- `to`
- `status`
- `employeeId`
- `customerId`
- `source`
- `search`
- pagination for list view

Calendar endpoints should use bounded date ranges. A range greater than the approved maximum, recommended 366 days, is rejected.

### 15.3 Aggregate writes

```http
POST /api/appointments
PUT  /api/appointments/{id}
```

Create/update requests contain the complete service-line and employee-assignment structure. The server calculates trusted snapshots and times.

### 15.4 Explicit lifecycle actions

```http
POST /api/appointments/{id}/confirm
POST /api/appointments/{id}/check-in
POST /api/appointments/{id}/start
POST /api/appointments/{id}/complete
POST /api/appointments/{id}/cancel
POST /api/appointments/{id}/no-show
```

Explicit routes are preferred over a generic status patch because they support separate permissions, validation, timestamps, reasons, and future integrations.

## 16. Request-design principles

- Commands include `VersionNumber` for mutable existing appointments.
- Client sends local date/time, service IDs, and employee IDs.
- Client does not send trusted price snapshots, service names, customer names, or durations.
- Server reloads and snapshots trusted values.
- Create supports an idempotency key to protect against duplicate clicks and network retries.
- Update and lifecycle commands reject stale versions with HTTP 409.
- Validation failures use field-keyed Problem Details.

## 17. Audit and outbox events

Recommended audit codes:

- `APPOINTMENT_CREATED`
- `APPOINTMENT_UPDATED`
- `APPOINTMENT_RESCHEDULED`
- `APPOINTMENT_CONFIRMED`
- `APPOINTMENT_CHECKED_IN`
- `APPOINTMENT_STARTED`
- `APPOINTMENT_COMPLETED`
- `APPOINTMENT_CANCELLED`
- `APPOINTMENT_NO_SHOW`
- `APPOINTMENT_EMPLOYEES_CHANGED`

Recommended outbox event types:

- `AppointmentCreated`
- `AppointmentRescheduled`
- `AppointmentConfirmed`
- `AppointmentCancelled`
- `AppointmentReminderDue`
- `AppointmentCompleted`

Phase 3 only writes provider-neutral outbox messages. It does not call WhatsApp, SMS, push, or email providers directly.

## 18. Admin UX proposal

### 18.1 Route

```text
/appointments
```

### 18.2 Views

- day calendar
- week calendar
- employee column view
- paginated/searchable list view

### 18.3 Primary actions

- New appointment
- Quick walk-in
- Previous/next date
- Today
- Branch filter
- Employee filter
- Status filter

### 18.4 Appointment editor flow

1. select branch
2. search/select or create customer
3. choose services
4. request available slots
5. select slot and employee assignment
6. add notes
7. review trusted price/duration summary
8. save

### 18.5 Appointment detail drawer

- appointment number and status
- customer or guest details
- source
- branch-local date/time
- services and employees
- price and duration snapshots
- notes
- status history
- lifecycle actions based on permission and status
- future POS handoff placeholder only

### 18.6 Walk-in flow

- only available when effective `appointments.allow_walk_in` is true
- customer selection is optional
- guest name is required when no customer is selected
- default status may be `CHECKED_IN`
- currently available employees are suggested
- all conflict and skill validations still apply

### 18.7 Read-only behavior

Users with `appointments.view` but without mutation permissions can open details and calendar views but cannot see enabled mutation forms or action buttons.

## 19. Customer app and POS handoff

### 19.1 Customer app

Customer self-booking is not part of the first Phase 3 implementation. Stable slot and appointment APIs are designed so a later customer-authenticated booking surface can reuse them with stricter public-booking policies.

### 19.2 POS

Phase 3 completion exposes a future handoff contract:

- appointment ID
- customer ID
- branch ID
- completed service lines
- service and employee snapshots

POS remains responsible for invoices, payments, discounts, taxes, stock, benefits, loyalty, and refunds. Phase 3 does not mark an appointment paid.

## 20. Migration plan

Recommended reviewed migration name:

```text
Phase3AppointmentScheduling
```

The migration must contain only:

- appointment header table
- appointment service table
- appointment service employee table
- appointment status history table
- related keys, constraints, and indexes
- model snapshot updates

Do not include purchase, supplier, stock movement, invoice, payment, commission, attendance, payroll, report, or customer-authentication tables.

## 21. Verification gates

### 21.1 Static and build gates

1. backend Release build
2. no pending EF model changes after the reviewed migration
3. migration applies to clean database
4. migration applies to upgrade copy of current database
5. foundation seed and OWNER permission synchronization
6. Admin lint
7. Admin production build
8. English and Arabic RTL desktop/mobile checks

### 21.2 API scenarios

- create scheduled appointment
- create immediate walk-in
- customer-required scheduled booking
- guest-required customerless walk-in
- multiple services
- multiple employees on one service
- exactly one primary assignment
- employee-count setting enforcement
- inactive/unassigned/unskilled employee rejection
- service branch availability rejection
- currency precision and trusted price snapshot
- recurring availability enforcement
- dated shift enforcement
- same-branch employee conflict
- cross-branch employee conflict
- boundary-touching appointments do not conflict
- reschedule conflict
- stale update and lifecycle conflicts
- duplicate idempotency-key behavior
- invalid status transitions
- cancellation reason validation
- terminal record immutability
- branch and salon authorization
- timezone conversion for India and Kuwait
- status history persistence
- audit and outbox persistence

### 21.3 Admin scenarios

- day/week/list loading
- rapid filter changes do not show stale results
- duplicate submit is prevented
- appointment create/edit/reschedule
- quick walk-in
- lifecycle buttons follow permissions/status
- server validation detail is visible
- refresh preserves saved records
- read-only user cannot mutate
- Arabic RTL layout

## 22. Delivery milestones after approval

### 22.1 Phase 3.1 — Domain and CRUD

- entities and configurations
- migration
- options/query/detail/create/update
- lifecycle and status history
- audit/outbox boundaries

### 22.2 Phase 3.2 — Slot and conflict engine

- slot search
- availability and shift evaluation
- employee combination selection
- serializable double-booking protection
- reschedule validation

### 22.3 Phase 3.3 — Admin workspace and verification

- calendar/list UI
- appointment editor
- quick walk-in
- lifecycle actions
- English/Arabic RTL
- smoke tests and regression verification

## 23. Decisions requiring owner approval

Coding must not start until these decisions are approved:

1. **Customerless walk-in:** Allow guest walk-ins without creating a Customer record? Recommended: yes, with required guest name.
2. **Service timing:** Sequential services only in Phase 3? Recommended: yes.
3. **Employee assignment:** Require at least one employee per service at booking time? Recommended: yes for Admin bookings.
4. **Shift breaks:** Keep total break minutes informational until exact break intervals exist? Recommended: yes.
5. **Walk-in initial status:** Create immediate walk-ins as `CHECKED_IN`? Recommended: yes.
6. **Cancellation after service start:** Allow only users with `appointments.cancel`, require reason, and retain history? Recommended: yes.
7. **Completed appointment edits:** Prevent all scheduling edits? Recommended: yes.
8. **Slot range:** Limit public slot searches to 31 days and Admin calendar queries to 366 days? Recommended: yes.
9. **Contribution:** Store contribution snapshot now without calculating commission? Recommended: yes.
10. **Customer app:** Defer customer self-booking UI until Admin workflow and APIs are stable? Recommended: yes.

## 24. Approval checklist

Approve only when the following are accepted:

- aggregate boundaries
- entity fields and relationships
- appointment and service statuses
- transition matrix
- sequential service scheduling
- skill, availability, shift, and double-booking rules
- timezone model
- API surface
- authorization matrix
- customerless walk-in policy
- break-minute policy
- Admin workflow
- explicit exclusions
- migration boundary
- verification gates

After approval, implementation starts on this branch through small reviewable commits. No later-phase functionality should be introduced without updating and re-approving this architecture document.
