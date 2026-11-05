# Salon Owner App

Flutter application using GetX for owner-level monitoring.

Keifac is the app brand. Salon name and logo come from the API. Set `SALON_CODE` for a salon-specific build; the app requests `/api/public/branding?salonCode=...` so its login screen never picks an unrelated salon. Without a salon code, branding is loaded from the authenticated `/api/context/branding` endpoint after sign-in.

For the Saloon Burhan Android build, run:

```powershell
flutter run -d YOUR_DEVICE_ID --dart-define=API_BASE_URL=https://saloonburhan.com --dart-define=SALON_CODE=101
```

Use the same defines for release builds. The salon code is deployment configuration, not a value embedded in the app source.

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

The technical package/folder name `salon_owner` is retained for build compatibility and is not shown as customer branding.
