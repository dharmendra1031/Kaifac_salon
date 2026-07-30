# Point of Sale

React-based responsive POS application.

Implemented responsibilities:

- Secure session foundation
- Current branch context
- Shared API client
- Customer, service, product, cart, and payment state boundaries
- Barcode-assisted product entry
- Trusted backend quote, payment and invoice posting
- Invoice history, returns and voids
- Shared English/Arabic receipt rendering for sale confirmation and reprints
- Browser printing with an 80 mm thermal receipt layout

The receipt includes salon and branch identity, branch contact/address details,
invoice and business-date metadata, cashier and customer identity, item prices,
discount, tax, rounding, payments, cash change and refund state. Native printer
drivers and cash-drawer commands remain deployment integrations outside the web
application.

The POS must not calculate trusted totals only on the client. Final totals, tax, discount permissions, stock updates, loyalty, packages, payments, and commission will be validated and committed by the backend transaction.
