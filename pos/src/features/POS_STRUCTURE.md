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
    useCheckout.ts         cross-feature checkout coordination
    checkoutTypes.ts       checkout contracts
    checkoutUtils.ts       pure checkout helpers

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
    InvoiceHistory.tsx     invoice screen/dialog composition
    InvoiceDetail.tsx      invoice detail + refund/void forms
    useInvoiceHistory.ts   list/detail/refund/void state and API coordination
    invoiceTypes.ts        invoice feature contracts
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
    posToolsTypes.ts       tools tab contract

  shell/
    PosApplicationShell.tsx
    PosHeader.tsx
    PosSidebar.tsx
```

## How to trace a change

1. Start at `shell/PosApplicationShell.tsx` to identify the top-level feature.
2. Open that feature's composition component.
3. Open the feature hook for state/API behavior.
4. Follow HTTP calls through `shared/api/apiClient.ts` to the backend endpoint.
5. Keep business rules out of presentation components and keep feature-local state out of the app shell.

For checkout specifically, use `CheckoutPage → feature component/hook → useCheckout only when coordination is cross-feature`.
For invoices, use `InvoiceHistory → InvoiceDetail/useInvoiceHistory → invoiceUtils → API`.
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

`core/apiClient.ts` is a compatibility bridge. New code imports `shared/api/apiClient`.

## CSS rule

`styles/pos.css` is the only stylesheet entry point:

```text
tokens.css
base.css
components.css
legacy.css
```

`legacy.css` still contains the historical phase/premium/modern import chain. This is remaining technical debt: migrate selectors into semantic feature styles instead of adding another override layer.

## Non-negotiable rules

1. No new `phase-*`, `premium-*`, `v2/v3` feature names.
2. Top-level features are composed only by `PosApplicationShell`.
3. Components render UI; feature hooks own feature state/API coordination.
4. A feature must not import another feature's internal implementation just to mount it.
5. Compatibility bridge files contain no business logic.
6. Delete dead compatibility code after its final consumer is migrated.
7. Do not add another CSS override layer; migrate legacy selectors toward semantic feature styles.
8. Trace UI → feature hook/controller → API → backend before fixing a runtime issue.
