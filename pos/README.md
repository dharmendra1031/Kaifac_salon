# KVL Salon POS

React 19, TypeScript and Vite point-of-sale application. `KVL Salon` is the neutral fallback; the active salon name/logo are loaded from `/api/public/branding`.

## Responsibilities

- Secure cashier session and branch context
- Database-driven salon branding
- Customer, appointment, service and product selection
- Barcode-assisted product entry
- Backend-trusted quotes, discounts, tax and totals
- Split payments, sale posting and receipt rendering
- Invoice history, reprints, returns and voids
- English and Arabic interface support

Trusted totals, stock changes, loyalty, packages, payments and commission are validated and committed by the Backend transaction. The browser UI is not the source of truth for financial calculations.

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- Backend API running locally

## Environment

From `pos/`:

```powershell
Copy-Item .env.example .env
```

```env
VITE_API_BASE_URL=https://localhost:7001
```

Backend CORS:

```env
Cors__AllowedOrigins__2=http://localhost:5174
```

## Install and Run

```powershell
cd pos
npm ci
npm run dev
```

Open `http://localhost:5174`.

## Verification

```powershell
npm run check
npx playwright install chromium
npm run test:e2e
```

The Playwright suite mocks `/api/public/branding` with a demo salon and verifies that the POS header and receipt use the database-provided name.

Build output is generated in `pos/dist/` and must not be committed.

## Receipt and Hardware Boundary

The web receipt supports an 80 mm print layout and includes the database-provided salon name plus branch, invoice, cashier, customer, item, discount, tax, payment, change and refund information.

Native printer drivers, cash-drawer commands and device-specific integrations remain deployment concerns outside the browser application.
