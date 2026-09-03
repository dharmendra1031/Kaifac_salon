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

Public screen names are now semantic. Old `PosCheckout` and `InvoiceManagement` files are compatibility bridges only.

## Target feature ownership

```text
features/
  checkout/       CheckoutPage + checkout draft orchestration
  catalog/        catalog load/search/filter/cards
  cart/           bill lines, quantity, employee and line adjustments
  customers/      customer search/create/select
  appointments/   appointment selection and bill hydration
  payments/       quote, split payment and sale completion
  invoices/       invoice history, refund and void
  register/       cash register lifecycle
  held-bills/     hold/restore/delete bills
  shell/          POS header/sidebar/application shell
```

## Shared code

```text
shared/
  api/            HTTP client and transport concerns
  components/     reusable presentation only
  hooks/          cross-feature UI/browser hooks
  utils/          pure helpers
```

`core/apiClient.ts` is now a compatibility bridge. New code imports `shared/api/apiClient`.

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
2. Components render UI; API and reusable state should be extracted into hooks/services.
3. A feature must not reach into another feature's internal implementation file.
4. Compatibility bridge files contain no business logic.
5. Delete a legacy selector/module after its final consumer is migrated.
