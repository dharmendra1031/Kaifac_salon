# POS developer map

## Start here

Authenticated POS composition is intentionally flat:

```text
App
└── PosApplicationShell
    ├── CheckoutPage
    ├── InvoiceHistory
    ├── PosTools
```

Top-level features are siblings. Checkout does not live inside invoices, and invoices do not live inside tools.

The obsolete `PosCheckout.tsx`, `InvoiceManagement.tsx`, `CheckoutWorkspace.tsx`, and `InvoiceWorkspace.tsx` compatibility entries have been removed. Import the owning feature component directly.

## Feature ownership

```text
features/
  checkout/
    CheckoutPage.tsx       checkout composition
    useCheckout.ts         cross-feature screen coordination
    checkoutApi.ts         checkout HTTP/API boundary
    checkoutSale.ts        pure sale request + adjustment rules
    checkoutDerivedState.ts pure checkout selectors/totals
    checkoutTypes.ts       sale request and checkout-only view contracts
    useCheckoutUiState.ts  transient dialogs, mobile view, focus, connectivity
    useCheckoutWorkspace.ts workspace, catalog, employee, and appointment-list loading

  catalog/
    CatalogPanel.tsx       catalog rendering
    useCatalog.ts          catalog search/filter state
    catalogApi.ts          catalog HTTP boundary

  cart/
    CartPanel.tsx          bill composition
    CartLine.tsx           one bill line
    LineOptionsDrawer.tsx  employee/discount/price override UI
    BillOptionsDialog.tsx  bill discount + notes
    useCart.ts             line adjustment state
    cartTypes.ts           cart-owned line and bill option contracts

  customers/
    CustomerPanel.tsx
    CustomerSearch.tsx
    NewCustomerModal.tsx
    customerTypes.ts       customer selection contracts

  appointments/
    AppointmentSelector.tsx
    useAppointments.ts
    useAppointmentCheckoutFlow.ts appointment/customer/cart coordination
    appointmentApi.ts      appointment HTTP boundary

  payments/
    PaymentDialog.tsx
    SplitPaymentList.tsx
    usePayments.ts
    paymentTypes.ts         payment-owned editable contracts

  invoices/
    InvoiceHistory.tsx     invoice dialog/list composition
    InvoiceDetail.tsx      invoice detail + refund/void forms
    useInvoiceHistory.ts   list/detail/refund/void state and API coordination
    invoiceTypes.ts        invoice contracts
    invoiceUtils.ts        pure invoice helpers
    PrintableReceipt.tsx   print-only invoice view

  held-bills/
    HeldBillsPanel.tsx
    useHeldBills.ts

  barcode/
    BarcodePanel.tsx
    useBarcode.ts

  customer-benefits/
    CustomerBenefitsPanel.tsx
    useCustomerBenefits.ts

  register/
    RegisterPanel.tsx
    useRegister.ts

  tools/
    PosTools.tsx           tools dialog/tab orchestration only

  shell/
    PosApplicationShell.tsx
    PosHeader.tsx
    PosSidebar.tsx
```

## How to trace a change

1. Start at `shell/PosApplicationShell.tsx` to identify the top-level feature.
2. Open that feature's composition component.
3. Open the feature hook/controller for behavior.
4. For checkout HTTP calls, follow `checkoutApi.ts`; for sale mapping/validation, follow `checkoutSale.ts`.
5. Follow the API path to the backend endpoint and persistence model before changing a runtime rule.

For checkout: `CheckoutPage → feature component/hook → useCheckout (coordination) → checkoutApi/checkoutSale`.
For invoices: `InvoiceHistory → InvoiceDetail/useInvoiceHistory → invoiceUtils → API`.
For register/barcode/held bills/customer benefits, go directly to their named feature folders; they are no longer hidden inside a large tools component.

## Checkout state ownership

| State                                                | Owner                                                            |
| ---------------------------------------------------- | ---------------------------------------------------------------- |
| Sale draft and cart lines                            | Shell-level `sale/PosSaleProvider`, shared by checkout and tools |
| Line employee, discount, and override edits          | `cart/useCart`                                                   |
| Payment rows and split-payment state                 | `payments/usePayments`                                           |
| Customer search and selected customer                | `customers/useCustomerSelection`                                 |
| Appointment list and selection                       | `appointments/useAppointments`                                   |
| Dialogs, mobile view, connectivity, and UI refs      | `checkout/useCheckoutUiState`                                    |
| Workspace, quote, and completed invoice coordination | `checkout/useCheckout`                                           |

## Shared code

```text
shared/
  api/            HTTP transport
  components/     reusable presentation
  hooks/          cross-feature browser/UI hooks
  types/          shared TypeScript contracts and UI copy shapes
  utils/          formatting, numbers, errors, keys, and record helpers
```

Operational panels share only the neutral `shared/types/posOperations.ts` copy contract; they do not import `tools/` internals.
Shell-to-feature open commands and tool-tab navigation also use typed contracts from `shared/types/posOperations.ts`. Checkout never dispatches browser events or clicks another feature's DOM launcher.
Checkout UI text uses `shared/types/posCopy.ts`; cart and customer components do not import checkout-internal types.
Barcode and held-bill actions call `PosSaleProvider` actions directly; cart-add and draft-change browser events are forbidden.
Held bills persist a typed checkout snapshot from `shared/types/heldCheckout.ts` and restore it through registered React actions. They do not inspect the DOM or reload the application.

All features import the canonical `shared/api/apiClient` transport directly; there is no compatibility re-export.

## CSS rule

`styles/pos.css` is the only stylesheet entry point:

```text
tokens.css
base.css
layout.css
components.css
overlays.css
responsive.css
print.css
```

Each file owns one concern. The CSS audit rejects repeated selectors, cross-file ownership, and `!important`. Historical `phase-*`, `premium-*`, and versioned stylesheet aliases are not supported.

## Non-negotiable rules

1. No new `phase-*`, `premium-*`, `v2/v3` feature names.
2. Top-level features are composed only by `PosApplicationShell`.
3. Components render UI; feature hooks own feature state/API coordination.
4. HTTP endpoint strings belong in feature API boundaries, not large UI components.
5. Pure pricing/request validation belongs in pure modules such as `checkoutSale.ts`.
6. A feature must not import another feature's internal implementation just to mount it or borrow its types.
7. Do not add compatibility bridge files; migrate consumers to canonical modules.
8. Delete dead compatibility code with its final consumer.
9. Do not add another CSS override layer; migrate historical selectors toward semantic feature styles.
10. Trace UI → feature controller → API → backend before fixing a runtime issue.
