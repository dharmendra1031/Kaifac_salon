# POS screen structure

The authenticated POS has one public composition root:

```text
App
└── PosApplicationShell
    ├── PosTools                checkout + invoice history + POS tools
    └── PosFullStateBridge      external event/draft synchronization
```

The business features are composed as follows:

```text
PosTools                       held bills, barcode, customer benefits
└── InvoiceManagement          invoice history, refund, void
    └── PosCheckout            catalog, customer, cart, payment
```

## Where to make changes

- Checkout/catalog/cart/payment: `checkout/PosCheckout.tsx`
- Invoice history/refund/void: `invoices/InvoiceManagement.tsx`
- Held bills/barcode/customer benefits: `tools/PosTools.tsx`
- Sale draft state: `features/sale/PosSaleProvider.tsx`
- All POS styling: `styles/pos.css`

Do not introduce another numbered phase. Add a clearly named component under
the relevant feature folder instead.
