# Kaifac Salon Admin

Premium React + TypeScript administration portal for the single-client Kaifac Salon deployment.

## Current Flow

```text
Application start
→ Check GET /api/setup/status
→ First-time setup form when no salon exists
→ Owner login after setup
→ JWT session verification through GET /api/auth/me
→ Protected enterprise dashboard
```

The frontend now verifies the backend through the real UI. Postman or `.http` files remain useful for focused debugging, but they are no longer the primary day-to-day workflow.

## Frontend Architecture

```text
admin/src/
├── app/
│   ├── App.tsx                 # routing and route guards
│   └── AuthProvider.tsx        # verified browser session state
├── core/
│   ├── apiClient.ts            # centralized fetch/error handling
│   ├── session.ts              # sessionStorage token lifecycle
│   └── types.ts                # backend API contracts
├── features/
│   ├── setup/SetupPage.tsx
│   ├── auth/LoginPage.tsx
│   └── dashboard/DashboardPage.tsx
├── shared/ui.tsx               # reusable controls, icons and branded layouts
└── styles/
    ├── tokens.css              # design system tokens
    └── global.css              # responsive component styling
```

## Design Rules

- premium neutral-and-gold visual system
- clear spacing, typography and hierarchy
- responsive desktop, tablet and mobile layouts
- logical CSS properties for future RTL support
- no copied dashboard template
- no fake business metrics
- all API errors are presented through reusable UI states
- future modules must reuse the existing shell, API client and design tokens

## Requirements

- Node.js compatible with Vite 8
- npm
- Kaifac Salon API running at `https://localhost:7001`

## Environment

From `admin/`:

```powershell
Copy-Item .env.example .env
```

Default local setting:

```env
VITE_API_BASE_URL=https://localhost:7001
```

Change this only when the backend is running on another URL.

## Install and Run

```powershell
cd admin
npm install
npm run dev
```

Open:

```text
http://localhost:5173
```

The backend CORS configuration must include the same frontend origin:

```env
Cors__AllowedOrigins__0=http://localhost:5173
```

## Production Build

```powershell
cd admin
npm run lint
npm run build
```

Build output:

```text
admin/dist/
```

## Browser Test Flow

1. Start the backend.
2. Start the admin frontend.
3. The browser automatically checks setup status.
4. Complete the real one-time salon setup when required.
5. Sign in using the owner email or phone and password.
6. Confirm the protected dashboard loads.
7. Sign out and confirm the login route returns.

The setup key is submitted only with the one-time setup request and is never stored in browser session storage. The JWT access token is stored in `sessionStorage`, expires according to the backend setting, and is verified against `/api/auth/me` when the frontend starts.
