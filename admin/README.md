# Kaifac Salon Admin

React 19, TypeScript and Vite administration portal for the Kaifac Salon deployment.

## Runtime Flow

```text
Application start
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

New screens must reuse the existing API client, authentication provider, permission guards, shared controls and design tokens.

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- Backend API running locally

## Environment

From `admin/`:

```powershell
Copy-Item .env.example .env
```

Default local API setting:

```env
VITE_API_BASE_URL=https://localhost:7001
```

The backend CORS configuration must include:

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

Run the complete static Admin gate:

```powershell
npm run check
```

This runs:

- TypeScript-aware source linting
- CSS audit rules
- Production build

Run Playwright tests:

```powershell
npx playwright install chromium
npm run test:e2e
```

Build output is generated in `admin/dist/` and must not be committed.

## Security Rules

- The one-time setup key is sent only with the setup request and is never stored in browser session storage.
- JWT access tokens are stored in `sessionStorage` and verified against live backend state.
- Permission checks in the UI improve usability but never replace backend authorization.
- Real credentials, environment files, test artifacts and screenshots must not be committed.
