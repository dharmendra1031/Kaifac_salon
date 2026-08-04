# Kaifac Salon Customer App

Flutter customer application using GetX for state management, routing,
dependency injection and localization. The app uses the ASP.NET Core customer
APIs for catalog, profile, bookings, benefits, loyalty, offers, notifications,
account security, reviews and favourites.

## Requirements

- Flutter SDK available in `PATH`
- Android Studio/Android SDK for an emulator, or an Android phone with USB
  debugging enabled
- Kaifac Salon backend running locally
- For a physical phone, the computer and phone must be on the same Wi-Fi/LAN

## Install dependencies

From PowerShell:

```powershell
cd D:\dharmendra\projects\my\Kaifac_salon\apps\kaifac_salon_customer
flutter pub get
```

## Start the backend

The existing development script starts the backend, Admin and POS in separate
terminals. From the repository root:

```powershell
cd D:\dharmendra\projects\my\Kaifac_salon
.\scripts\start-development.ps1
```

The development backend listens on:

```text
HTTP:  http://0.0.0.0:5001
HTTPS: https://localhost:7001
```

Use the HTTP port `5001` for Android development. `localhost` on a phone points
to the phone itself, not the development computer.

## Check connected devices

```powershell
flutter devices
```

## Run on an Android emulator

Android Emulator maps `10.0.2.2` to the host computer:

```powershell
.\scripts\start-customer-mobile.ps1 -EnableNetworkLogs
```

To select a specific emulator/device:

```powershell
.\scripts\start-customer-mobile.ps1 -DeviceId <device-id> -EnableNetworkLogs
```

## Run on a physical Android phone

1. Enable Developer options and USB debugging on the phone.
2. Connect the phone through USB and approve the debugging prompt.
3. Keep the phone and computer on the same Wi-Fi/LAN.
4. Find the computer's IPv4 address:

```powershell
ipconfig
```

5. Run the app using that IPv4 address. Example for this development machine:

```powershell
.\scripts\start-customer-mobile.ps1 -ApiBaseUrl http://192.168.1.13:5001 -EnableNetworkLogs
```

For a specific connected phone:

```powershell
.\scripts\start-customer-mobile.ps1 -ApiBaseUrl http://192.168.1.13:5001 -DeviceId <device-id> -EnableNetworkLogs
```

Replace `192.168.1.13` whenever the computer receives a different IPv4
address.

The run script installs Flutter dependencies, validates the API URL, passes the
required Dart defines and then starts `flutter run`. Without `-ApiBaseUrl`, it
uses the Android Emulator default `http://10.0.2.2:5001`.

## Dart defines

| Define | Required | Description |
| --- | --- | --- |
| `API_BASE_URL` | Recommended | Backend origin without `/api`, for example `http://192.168.1.13:5001`. |
| `ENABLE_NETWORK_LOGS` | Optional | Set to `true` during local debugging to log network requests. Defaults to `false`. |

When `API_BASE_URL` is omitted, the app defaults to:

- Android: `http://10.0.2.2:5001`
- Web: `http://localhost:5001`
- Other platforms: `http://localhost:5001`

Do not enable network logs in a production build.

## Useful verification commands

```powershell
flutter analyze
flutter test
```

## Common connection problems

- Confirm the backend is running on port `5001`.
- Confirm the phone and computer are on the same network.
- Use the computer's IPv4 address, not `localhost`, on a physical phone.
- Allow the backend/.NET process or TCP port `5001` through Windows Firewall for
  the private network when prompted.
- Disable a VPN or guest Wi-Fi isolation if devices cannot reach each other.
- If the computer's DHCP address changes, update `API_BASE_URL` and rerun the app.
- Keep the trailing `/api` out of `API_BASE_URL`; repositories add API paths.

## Production note

The HTTP commands above are for local development. Production builds must use a
trusted HTTPS API URL and keep `ENABLE_NETWORK_LOGS` disabled.
