# POS developer map

## Start here

Authenticated POS composition is intentionally flat:

```text
App
└── PosApplicationShell
    ├── CheckoutPage
    ├── InvoiceHistory
    ├── PosTools
    └── PosFullStateBridge
```

Top-level features are siblings. Checkout does not live inside invoices, and invoices do not live inside tools.

`PosCheckout.tsx` and `InvoiceManagement.tsx` remain tiny compatibility bridges for older imports only. The old `CheckoutWorkspace.tsx` and `InvoiceWorkspace.tsx` monoliths have been removed from the branch.

## Feature ownership

```text
features/
  checkout/
    CheckoutPage.tsx       checkout composition
    useCheckout.ts         cross-feature screen coordination
    checkoutApi.ts         checkout HTTP/API boundary
    checkoutSale.ts        pure sale request + adjustment rules
    checkoutTypes.ts       checkout contracts
    checkoutUtils.ts       pure generic checkout helpers

  catalog/
    CatalogPanel.tsx       catalog rendering
    useCatalog.ts          catalog search/filter state

  cart/
    CartPanel.tsx          bill composition
    CartLine.tsx           one bill line
    LineOptionsDrawer.tsx  employee/discount/price override UI
    BillOptionsDialog.tsx  bill discount + notes
    useCart.ts             line adjustment state

  customers/
    CustomerPanel.tsx
    CustomerSearch.tsx
    NewCustomerModal.tsx

  appointments/
    AppointmentSelector.tsx
    useAppointments.ts

  payments/
    PaymentDialog.tsx
    SplitPaymentList.tsx
    usePayments.ts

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
    posToolsTypes.ts       tools navigation contract only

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

## Shared code

```text
shared/
  api/            HTTP transport
  components/     reusable presentation
  hooks/          cross-feature browser/UI hooks
  types/          shared TypeScript contracts
  utils/          pure shared helpers
```

Operational panels share only the neutral `shared/types/posOperations.ts` copy contract; they do not import `tools/` internals.

`core/apiClient.ts` is a compatibility bridge. New code imports `shared/api/apiClient`.

## CSS rule

`styles/pos.css` is the only stylesheet entry point:

```text
tokens.css
base.css
components.css
legacy.css
```

Invoice and POS-tools base styles now have semantic ownership:

```text
styles/modules/invoice-history.css
styles/modules/pos-tools.css
```

The old `phase-four.css` and `phase-five.css` files were removed. Legacy class aliases are still present in markup because later historical premium/modern/responsive layers target them. Remove those aliases only while migrating the corresponding later selectors; do not add another override layer.

## Non-negotiable rules

1. No new `phase-*`, `premium-*`, `v2/v3` feature names.
2. Top-level features are composed only by `PosApplicationShell`.
3. Components render UI; feature hooks own feature state/API coordination.
4. HTTP endpoint strings belong in feature API boundaries, not large UI components.
5. Pure pricing/request validation belongs in pure modules such as `checkoutSale.ts`.
6. A feature must not import another feature's internal implementation just to mount it.
7. Compatibility bridge files contain no business logic.
8. Delete dead compatibility code after its final consumer is migrated.
9. Do not add another CSS override layer; migrate historical selectors toward semantic feature styles.
10. Trace UI → feature controller → API → backend before fixing a runtime issue.
