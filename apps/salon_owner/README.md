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

## Login and API configuration

The owner app uses the same `/api/auth/login` endpoint as Admin and POS.
A valid owner account needs an active salon, accessible active branch, and
an active `OWNER` role (or owner user type). Login, salon and branch IDs are
numeric; a phone app built before the numeric-ID fix must be rebuilt.

The backend URL is supplied **at build time**. For a release APK, point to
the actual HTTPS API host (not the Admin/POS frontend):

```sh
cd apps/salon_owner
flutter pub get
flutter run --dart-define=API_BASE_URL=https://YOUR_API_HOST
flutter build apk --release --dart-define=API_BASE_URL=https://YOUR_API_HOST
```

A local Android emulator may use `http://10.0.2.2:5001` in debug builds.
For a physical Android device, `10.0.2.2` and `localhost` will not reach
the development computer; use a reachable server URL. Never use an HTTP
URL or an untrusted TLS certificate for a release build.

If login fails, check the error on screen:
- "Invalid login details": verify the account email/phone and password.
- "Account access unavailable": verify an active branch and role assignment.
- "Owner access required": sign in using a salon owner account.
- "Unable to connect": check the API address shown on screen and connectivity.
- "Secure login storage is unavailable": check device secure-storage support.

Do not share passwords or authentication tokens when reporting an issue.
