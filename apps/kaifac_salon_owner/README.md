# KVL Salon Owner App

Flutter application using GetX for owner-level monitoring.

`KVL Salon Owner` is the launcher/title fallback. After startup, the app calls `/api/public/branding` and uses the active salon name from the database.

Implemented responsibilities:

- Application routes and bindings
- Database-driven salon branding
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

Dashboard data comes from the secured, branch-aware reporting API. The mobile application displays server-calculated totals and does not calculate business totals independently.

The technical package/folder name `kaifac_salon_owner` is retained for build compatibility and is not shown as customer branding.
