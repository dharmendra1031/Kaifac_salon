# Salon Admin

React 19, TypeScript and Vite administration portal. `Salon` is the neutral fallback; after one-time setup, the visible salon name and logo are loaded from the active salon record through `/api/public/branding`.

## Runtime Flow

```text
Application start
-> Apply neutral SALON fallback branding
-> Load public branding when a salon exists
-> Check setup status
-> Run one-time salon setup when required
-> Owner or staff login
-> Verify JWT session through /api/auth/me
-> Load permission-aware Admin routes
```

## Structure

```text
admin/src/
├── app/          application shell, providers and route composition
├── core/         API client, branding, session and shared contracts
├── features/     business modules and feature-owned styles
├── shared/       reusable UI and cross-feature helpers
└── styles/       global tokens, layouts and final visual system
```

New screens must reuse the existing API client, authentication provider, permission guards, shared controls, branding runtime and design tokens. Do not hardcode a customer salon name.

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- Backend API running locally

## Environment

Set the shared repository-root `.env` (or process environment) for both frontends:

```env
VITE_API_BASE_URL=https://localhost:7001
```

Backend CORS:

```env
Cors__AllowedOrigins__0=http://localhost:5173
```

## Install and Run

```powershell
cd admin
npm ci
npm run dev
```

Open `http://localhost:5173`.

## Verification

```powershell
npm run check
```

This runs the source linter, CSS structure audit, TypeScript compiler, and production bundle build.

Build output is generated in `admin/dist/` and must not be committed.

If the VPS serves Admin and proxies `/api/` and `/uploads/` on the same HTTPS
host, build with the same-origin API setting:

```powershell
$env:VITE_API_BASE_URL = '/'
npm run build
Remove-Item Env:VITE_API_BASE_URL
```

Deploy the rebuilt `dist/` contents. Vite embeds the API URL at build time;
changing `.env` after building cannot update the existing JavaScript bundle.

## Security Rules

- The one-time setup key is sent only with the setup request and is never stored in browser session storage.
- JWT access tokens are stored in `sessionStorage` and verified against live Backend state.
- UI permission checks never replace Backend authorization.
- Real credentials, environment files, test artifacts and screenshots must not be committed.
