# Kaifac Salon Owner App

Flutter application using GetX for owner-level monitoring.

Implemented responsibilities:

- Application routes and bindings
- Secure owner session foundation
- Shared API service and error handling
- English and Arabic localization foundation
- Theme foundation
- Push notification integration boundary
- Owner-only login and secure session restoration
- Accessible-branch selector with server-issued token rotation
- Custom date-range filtering
- Live operational reporting from `/api/reports/operational`
- Sales, refund, invoice, appointment and low-stock KPI cards
- Appointment-status, payment-method, top-service and top-employee drill-downs
- Pull-to-refresh, loading, empty and error states

Dashboard data comes from the secured, branch-aware reporting API. The mobile
application displays server-calculated totals and does not calculate business
totals independently. Push-provider registration and notification delivery remain
part of the later notification-dispatch phase.
