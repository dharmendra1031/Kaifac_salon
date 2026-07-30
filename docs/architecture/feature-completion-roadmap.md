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
| POS, invoices, payments, returns and voids | Implemented | Full authenticated transaction regression and deployment-specific printer/cash-drawer integration |
| Reports and analytics | Implemented for Backend and Admin | Authenticated regression and Owner mobile dashboard consumption |
| Marketing and notifications | Partial | Campaign aggregate, targeting, approval/send workflow, dispatcher and delivery tracking |
| Customer mobile app | Foundation only | Customer authentication/profile, catalog, availability, booking, appointments, benefits and notifications |
| Owner mobile app | Foundation only | Secured reporting dashboard, branch/date filters and operational drill-downs |

## Dependency-ordered delivery

1. Stabilize the current Backend, Admin, POS and generated Postman workspace; complete clean-database and authenticated regression gates.
2. Finish POS receipt/printing and production transaction verification.
3. Complete multi-branch behavior and isolation regression across all operational modules.
4. Build the Owner Flutter dashboard on the implemented Phase 7 reporting contract.
5. Implement marketing campaigns, recipient targeting, notification dispatch and delivery tracking.
6. Implement customer self-service APIs and Flutter application workflows.
7. Run full browser/mobile regression and release verification.

## Implemented Phase 7 scope

- Permission-scoped branch and date filters.
- Sales totals, refunds, net sales, tax, discounts, payment-method split and invoice count.
- Appointment totals and status breakdown.
- Top services, products and employees using immutable invoice snapshots.
- Low-stock and outstanding purchase operational indicators.
- JSON API shared by Admin and Owner app.
- Admin reports route with loading, empty, error and localized currency states.
- CSV export derived from the authorized API result.

The backend exposes 29 report definitions and the Admin report workspace consumes the shared paged and CSV-export contracts. Remaining Phase 7 work is runtime regression and Owner mobile dashboard integration, not report API construction.
