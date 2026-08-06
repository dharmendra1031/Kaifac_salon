# Kaifac Salon POS

React 19, TypeScript and Vite point-of-sale application.

## Responsibilities

- Secure cashier session and branch context
- Customer, appointment, service and product selection
- Barcode-assisted product entry
- Backend-trusted quotes, discounts, tax and totals
- Split payments, sale posting and receipt rendering
- Invoice history, reprints, returns and voids
- English and Arabic interface support

Trusted totals, stock changes, loyalty, packages, payments and commission are validated and committed by the backend transaction. The browser UI is not the source of truth for financial calculations.

## Requirements

- Node.js 20.19+ or 22.12+
- npm
- Backend API running locally

## Environment

From `pos/`:

```powershell
Copy-Item .env.example .env
```

Default local API setting:

```env
VITE_API_BASE_URL=https://localhost:7001
```

The backend CORS configuration must include the POS development origin:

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
```

This runs source linting and the production build.

Run Playwright tests:

```powershell
npx playwright install chromium
npm run test:e2e
```

Build output is generated in `pos/dist/` and must not be committed.

## Receipt and Hardware Boundary

The web receipt supports an 80 mm print layout and includes salon, branch, invoice, cashier, customer, item, discount, tax, payment, change and refund information.

Native printer drivers, cash-drawer commands and device-specific integrations remain deployment concerns outside the browser application.
