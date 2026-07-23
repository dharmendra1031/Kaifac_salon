# Kaifac Salon Feature Completion Roadmap

## Delivery rule

A feature is complete only when its domain rules, persistence, secured API, user interface, authorization, localization, runtime smoke coverage, and production build are all verified. A schema or placeholder screen alone is not complete.

## Current baseline

| Capability | Current state | Remaining completion work |
| --- | --- | --- |
| Foundation, setup, authentication, administration | Implemented | Regression and end-to-end runtime verification |
| Services, packages, customers, memberships, loyalty | Implemented | Verify POS benefit consumption and customer history handoffs |
| Employees, schedules, attendance, commissions, payroll | Implemented | Runtime workflow regression against posted invoices |
| Appointments and walk-ins | Implemented | Customer self-booking and notification delivery |
| Products, inventory, purchasing and transfers | Implemented | Runtime workflow regression and reporting integration |
| POS, invoices, payments, returns and voids | Implemented | Full authenticated transaction regression and receipt/printing completion |
| Reports and analytics | Missing | Branch-safe reporting API, Admin reports workspace, exports and owner-dashboard feed |
| Marketing and notifications | Partial | Campaign aggregate, targeting, approval/send workflow, dispatcher and delivery tracking |
| Customer mobile app | Foundation only | Customer authentication/profile, catalog, availability, booking, appointments, benefits and notifications |
| Owner mobile app | Foundation only | Secured reporting dashboard, branch/date filters and operational drill-downs |

## Dependency-ordered delivery

1. Phase 8: complete multi-branch behavior and isolation across all operational modules.
2. Phase 7: reporting and analytics, including the secured owner-dashboard contract.
3. Phase 9: marketing campaigns, recipient targeting and notification delivery tracking.
4. Phase 10: customer self-service APIs and Flutter application workflows.
5. Owner Flutter dashboard on the Phase 7 reporting contract.
6. Full clean-database migration, authenticated smoke, browser/mobile regression and release verification.

## Immediate Phase 7 scope

- Permission-scoped branch and date filters.
- Sales totals, refunds, net sales, tax, discounts, payment-method split and invoice count.
- Appointment totals and status breakdown.
- Top services, products and employees using immutable invoice snapshots.
- Low-stock and outstanding purchase operational indicators.
- JSON API shared by Admin and Owner app.
- Admin reports route with loading, empty, error and localized currency states.
- CSV export derived from the authorized API result.
