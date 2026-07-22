# Phase 6 — Employee Operations

**Branch:** `feature/phase6-employee-operations`
**Dependencies:** Phase 2 employees and schedules, Phase 5 immutable invoice and employee-contribution snapshots

## Scope

Phase 6 implements attendance, employee time off, commission rules and earnings, and payroll preparation/approval/payment. It extends the existing employee and POS aggregates; it does not create replacement employee, shift, invoice, audit, outbox, idempotency, permission, or document-number systems.

## Duplicate-prevention ownership map

| Concern | Existing owner reused by Phase 6 | Phase 6 addition |
|---|---|---|
| Employee identity and branch assignment | `employees`, `employee_branch_assignments` | References only |
| Planned work schedule | `employee_shifts`, `employee_availability_rules` | Attendance compares actual time with these records |
| Service/product employee contribution | `invoice_line_employees` | Commission references the immutable contribution snapshot |
| Invoice commercial values | `invoice_lines`, `salon_invoices` | Commission snapshots the approved basis and calculated amount |
| Permissions and module catalog | Existing `attendance.*`, `commission.*`, `payroll.*` seeds | No duplicate permission or module codes |
| Document numbering | `document_sequences` | Payroll period numbers use the shared allocator |
| Audit, outbox and idempotency | Existing shared tables/services | Phase 6 appends to the shared infrastructure |

## New tables

1. `employee_time_off` — effective-dated leave/time-off requests and approval state.
2. `attendance_records` — one actual attendance result per salon, employee, branch and local date.
3. `commission_rules` — effective-dated priority rules scoped by branch, employee, service or product.
4. `employee_commissions` — immutable earnings/reversals linked to invoice-line employee snapshots.
5. `payroll_periods` — salon payroll lifecycle and reconciled totals.
6. `payroll_entries` — one calculated employee snapshot per payroll period.

## Attendance rules

- Attendance is branch-local and stores UTC check-in/out plus the local business date.
- A record is unique per employee, branch and local date.
- Worked, break, late and overtime minutes are server-derived or manager-approved snapshots.
- Approved full-day time off participates in appointment availability and payroll absence calculations.
- Corrections require `attendance.manage` and remain audit-visible.

## Commission rules

- Rules may be salon-wide or narrowed by branch, employee, service or product.
- The most specific active rule wins; priority breaks ties deterministically.
- Supported methods are percentage and fixed amount.
- Supported bases are gross, net before tax and net after tax.
- Contribution comes from `invoice_line_employees`; Phase 6 never reassigns completed invoice work.
- Earnings are immutable. Refund/void correction appends a linked reversal earning.
- An invoice-line employee snapshot can earn at most one original commission.

## Payroll lifecycle

```text
DRAFT -> APPROVED -> PAID
   \-> CANCELLED
```

- Only draft periods and entries may be recalculated or edited.
- Approval locks employee, attendance, commission and money snapshots.
- Payment records a timestamp, actor and external/manual payment reference.
- Payroll commission totals reconcile to earned commission rows inside the period.
- Paid payroll is immutable; correction requires a separately approved compensating period.

## Implementation order

1. Domain entities, EF relationships, constraints and DbContext guards.
2. Attendance/time-off application contracts, services and endpoints.
3. Commission-rule management and deterministic earning generation/reversal.
4. Payroll calculation, approval and payment lifecycle.
5. Admin employee-operations workspace.
6. One reviewed Phase 6 migration.
7. Clean and populated Phase 5 upgrade tests plus authenticated runtime smoke tests.

## Explicitly deferred

- Biometric device/vendor integration.
- Bank salary-file generation and live bank transfer.
- Country-specific statutory deductions not yet approved in the project scope.
- Employee self-service mobile attendance.
