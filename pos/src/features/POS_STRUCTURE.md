# POS developer map

## Start here

Authenticated POS composition:

```text
App
└── PosApplicationShell
    ├── PosTools
    │   └── InvoiceHistory
    │       └── CheckoutPage
    └── PosFullStateBridge
```

`CheckoutPage.tsx` is the active checkout composition root.
Old `PosCheckout.tsx` and `InvoiceManagement.tsx` are compatibility bridges only.
`checkout/CheckoutWorkspace.tsx` is a legacy reference snapshot from before the modular split; do not add new logic there.

## Current checkout ownership

```text
features/
  checkout/
    CheckoutPage.tsx       screen composition only
    useCheckout.ts         cross-feature rules + API orchestration
    checkoutTypes.ts       checkout-specific contracts
    checkoutUtils.ts       pure checkout helpers

  catalog/
    CatalogPanel.tsx       catalog rendering
    useCatalog.ts          catalog search/filter state

  cart/
    CartPanel.tsx          current bill composition
    CartLine.tsx           one bill line
    LineOptionsDrawer.tsx  employee/discount/price override UI
    BillOptionsDialog.tsx  invoice discount + notes
    useCart.ts             line adjustment state

  customers/
    CustomerPanel.tsx      customer section composition
    CustomerSearch.tsx     customer lookup UI
    NewCustomerModal.tsx   customer creation UI

  appointments/
    AppointmentSelector.tsx
    useAppointments.ts

  payments/
    PaymentDialog.tsx
    SplitPaymentList.tsx
    usePayments.ts

  shell/
    PosHeader.tsx
    PosSidebar.tsx

  invoices/                invoice history, refund and void
  register/                cash register lifecycle
  held-bills/              hold/restore/delete bills
```

## Reading a checkout change

Use this order instead of opening the legacy workspace file:

1. Start at `checkout/CheckoutPage.tsx` to see which feature owns the UI.
2. Open that feature's component (`CatalogPanel`, `CartPanel`, `CustomerPanel`, `PaymentDialog`, etc.).
3. Open the feature hook (`useCatalog`, `useCart`, `useAppointments`, `usePayments`) for local state.
4. Open `checkout/useCheckout.ts` only for rules that coordinate multiple features or call checkout APIs.
5. Open `shared/api/apiClient.ts` only for HTTP transport behavior.

## Shared code

```text
shared/
  api/            HTTP client and transport concerns
  components/     reusable presentation only (including POS icons)
  hooks/          cross-feature UI/browser hooks
  utils/          pure shared helpers
```

`core/apiClient.ts` is a compatibility bridge. New code imports `shared/api/apiClient`.

## CSS rule

`styles/pos.css` is the only stylesheet entry point:

```text
tokens.css
base.css
components.css
legacy.css
```

`legacy.css` contains the old phase/premium/modern import chain. Migrate selectors out of it instead of adding another override layer.

## Non-negotiable rules

1. No new `phase-*`, `premium-*`, `v2/v3` feature names.
2. Do not add business logic to `CheckoutWorkspace.tsx` or compatibility bridge files.
3. Components render UI; feature hooks own local state; `useCheckout` coordinates cross-feature rules.
4. A feature must not reach into another feature's internal implementation file.
5. Compatibility bridge files contain no business logic.
6. Delete a legacy selector/module after its final consumer is migrated.
7. Before changing checkout behavior, trace UI → feature hook → controller/API → backend instead of patching CSS or DOM globally.
