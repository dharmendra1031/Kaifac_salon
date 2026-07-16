# Phase 3 Appointment Browser Regression

## Purpose

Use this checklist after the backend Release build, Admin production build and appointment API smoke runner pass.

The browser check covers the operational Admin experience only. Customer self-booking, POS billing, stock movements, package or membership consumption and live notifications remain outside Phase 3.

## Prerequisites

- `Phase3AppointmentScheduling` migration is applied.
- Foundation seed and OWNER permission synchronization have completed.
- At least one active branch exists.
- At least one active service has an active, bookable employee skill.
- The employee has either an effective recurring availability rule or an active dated shift.
- Backend API and Admin Vite application are running.
- Test user has:
  - `appointments.view`
  - `appointments.manage`
  - `appointments.assign_employee`
  - `appointments.complete`
  - `appointments.cancel`
- Browser console and Network tab are open.

## Automated gate

Run from the repository root after setting a valid bearer token in the current terminal:

```powershell
$env:KAIFAC_SMOKE_ACCESS_TOKEN = "<temporary-access-token>"
.\scripts\verify-phase3.ps1 -AllowUntrustedCertificate
```

The runner must pass:

- backend Release build
- Admin production build
- authenticated session lookup
- appointment options lookup
- available-slot search
- appointment creation
- idempotency replay
- double-booking conflict
- detail and list queries
- lifecycle transitions
- immutable status history

The runner leaves one clearly labelled cancelled smoke appointment for audit visibility.

## English desktop workflow

1. Sign in and open **Appointments** from the sidebar.
2. Confirm the page opens without a route redirect, blank screen or console error.
3. Confirm the current week, branch and timezone are visible.
4. Switch between **Calendar** and **List**.
5. Change branch when multiple readable branches exist.
6. Move to the previous and next week.
7. Filter by status, employee, source and free-text search.
8. Clear all filters and confirm the list reloads.
9. Open an appointment card and confirm:
   - appointment number
   - customer or guest
   - local date and time
   - branch
   - services
   - assigned employees
   - status history
10. Close the details panel with the close button and Escape.

## Scheduled appointment editor

1. Select **New appointment**.
2. Select a saved customer.
3. Select one service.
4. Select a primary employee skilled for that service.
5. Search available slots.
6. Select one suggested slot and employee combination.
7. Save the appointment.
8. Confirm the new appointment appears in the calendar and list.
9. Open it and verify the service, employee, duration and price snapshots.
10. Edit or reschedule the appointment using its latest version.
11. Confirm stale-version submissions return a conflict message instead of overwriting newer data.

## Quick walk-in

1. Select **Quick walk-in**.
2. Enter a guest name.
3. Add a service and primary employee.
4. Select a current or future available slot.
5. Save.
6. Confirm the initial status is `CHECKED_IN`.
7. Confirm the walk-in appears in both calendar and list views.

## Lifecycle actions

Test only actions shown for the current status.

| Current status | Action | Expected status |
|---|---|---|
| `BOOKED` | Confirm | `CONFIRMED` |
| `BOOKED` or `CONFIRMED` | Check in | `CHECKED_IN` |
| `CHECKED_IN` | Start | `IN_SERVICE` |
| `IN_SERVICE` | Complete | `COMPLETED` |
| Allowed non-terminal status | Cancel with reason | `CANCELLED` |
| Booked/confirmed appointment | No-show with reason | `NO_SHOW` |

Verify after every action:

- status badge updates
- version number advances
- status-history entry appears
- refresh retains the final state
- terminal appointments do not expose invalid scheduling edits

## Conflict and failure states

1. Attempt to book the same employee at the same overlapping time.
   - Expected: HTTP 409 and a clear conflict message.
2. Disable or remove employee availability, then search slots.
   - Expected: no invalid slot is shown.
3. Submit without a service.
   - Expected: inline validation.
4. Submit a service without exactly one primary employee.
   - Expected: inline validation.
5. Use a past date or non-slot-aligned start time.
   - Expected: validation response.
6. Stop the API and refresh the page.
   - Expected: connection error with retry path; no infinite spinner.
7. Expire or remove the access token.
   - Expected: session is cleared and user returns to login.
8. Use a read-only appointment role.
   - Expected: calendar/detail remain visible; create and lifecycle controls are hidden or blocked.

## Arabic RTL regression

1. Switch language to Arabic.
2. Confirm `dir="rtl"` is applied to the document.
3. Confirm sidebar, filters, calendar columns, cards, panels and forms align correctly.
4. Confirm Arabic service and employee names are preferred where available.
5. Confirm date/time values remain readable and are not reversed incorrectly.
6. Confirm close buttons and lifecycle actions remain visible on narrow panels.
7. Confirm English API fallback messages do not break layout.

## Responsive checks

Test at approximately:

- 1440 × 900 desktop
- 1024 × 768 tablet landscape
- 768 × 1024 tablet portrait
- 390 × 844 mobile

Verify:

- no horizontal page overflow
- sidebar opens and closes correctly
- calendar remains usable or falls back to a readable stacked layout
- editor and details panels scroll independently
- primary actions remain reachable
- focus is not trapped behind a closed panel

## Accessibility and browser quality

- Tab through filters, calendar cards, panels and form controls.
- Confirm visible focus states.
- Confirm buttons have understandable labels.
- Confirm Escape closes active overlays.
- Confirm loading states prevent duplicate submissions.
- Confirm no uncaught errors appear in the console.
- Confirm appointment requests are not duplicated unexpectedly in the Network tab.

## Sign-off record

Record the following in PR #14:

- backend build result
- Admin build result
- API smoke result
- browser and OS
- English desktop result
- Arabic RTL result
- mobile responsive result
- any remaining defects with screenshots and reproduction steps
