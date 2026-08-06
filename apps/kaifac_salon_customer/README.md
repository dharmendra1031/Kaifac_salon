# KVL Salon Customer App

Flutter customer application using GetX for state management, routing, dependency injection and localization.

`KVL Salon` is the neutral launcher/title fallback. After startup, the app calls `/api/public/branding` and uses the active salon name, logo and contacts stored in the database.

The app uses the ASP.NET Core customer APIs for catalog, profile, bookings, benefits, loyalty, offers, notifications, account security, reviews and favourites.

## Requirements

- Flutter SDK available in `PATH`
- Android Studio/Android SDK for an emulator, or an Android phone with USB debugging enabled
- Backend running locally
- For a physical phone, the computer and phone must be on the same Wi-Fi/LAN

## Install Dependencies

From the repository root:

```powershell
cd apps/kaifac_salon_customer
flutter pub get
cd ../..
```

## Start the Backend

From the repository root:

```powershell
.\scripts\start-development.ps1
```

Local Backend endpoints:

```text
HTTP:  http://0.0.0.0:5001
HTTPS: https://localhost:7001
```

Use HTTP port `5001` for normal Android development. `localhost` on a phone points to the phone itself, not the development computer.

## Check Devices

```powershell
flutter devices
```

## Android Emulator

The Android Emulator maps `10.0.2.2` to the host computer:

```powershell
.\scripts\start-customer-mobile.ps1 -EnableNetworkLogs
```

Specific emulator/device:

```powershell
.\scripts\start-customer-mobile.ps1 -DeviceId <device-id> -EnableNetworkLogs
```

## Physical Android Phone

1. Enable Developer options and USB debugging.
2. Connect the phone and approve the prompt.
3. Keep the phone and computer on the same Wi-Fi/LAN.
4. Find the computer IPv4 address:

```powershell
ipconfig
```

5. Run using that address:

```powershell
.\scripts\start-customer-mobile.ps1 `
  -ApiBaseUrl http://192.168.1.25:5001 `
  -DeviceId <device-id> `
  -EnableNetworkLogs
```

Replace the sample IP with the current computer IPv4 address.

## Dart Defines

| Define | Required | Description |
|---|---|---|
| `API_BASE_URL` | Recommended | Backend origin without `/api`. |
| `ENABLE_NETWORK_LOGS` | Optional | Use `true` only during local debugging. |

Defaults when `API_BASE_URL` is omitted:

- Android emulator: `http://10.0.2.2:5001`
- Web: `http://localhost:5001`
- Other platforms: `http://localhost:5001`

Do not enable network logs in production.

## Branding Check

After the salon setup is complete:

```powershell
Invoke-RestMethod https://localhost:7001/api/public/branding -SkipCertificateCheck
```

The response should contain the real salon name/code. The customer app uses that response instead of a hardcoded customer brand.

## Verification

```powershell
flutter analyze
flutter test
```

From the repository root, all Flutter checks can also be included with:

```powershell
.\scripts\verify-development.ps1 -IncludeFlutter
```

## Common Connection Problems

- Confirm Backend port `5001` is running.
- Confirm phone and computer are on the same network.
- Use the computer IPv4 address on a physical phone.
- Allow the .NET process or port `5001` through the private-network firewall.
- Disable VPN/guest-network isolation when devices cannot communicate.
- Do not add trailing `/api` to `API_BASE_URL`.
- Restart the app after changing Dart defines.

## Production

Production builds must use a trusted HTTPS API URL and disable network logging.

The technical package/folder name `kaifac_salon_customer` is retained for build compatibility and is not displayed as the customer salon brand.
