# Backend feature map

This folder is organized by business feature. Start from the API endpoint/interface, then open the responsibility file named for the operation you are debugging. Do not add wrapper/decorator services just to hide safeguards; keep authorization, policy and transaction rules explicit in the owning feature.

## Administration

`AdministrationManagementService` is the direct `IAdministrationManagementService` implementation.

- Branch create/update/status: `Administration/AdministrationManagementService.Branches.cs`
- Branch lifecycle/default-access rules: `Administration/AdministrationManagementService.BranchPolicies.cs`
- Roles: `Administration/AdministrationManagementService.Roles.cs`
- Role activation/self-lockout rules: `Administration/AdministrationManagementService.RolePolicies.cs`
- Users: `Administration/AdministrationManagementService.Users.cs`
- User branch/role assignment helpers: `Administration/AdministrationManagementService.UserAssignments.cs`
- Salon/language/payment settings: `Administration/AdministrationManagementService.Settings.cs`
- Settings/language integrity and permission rules: `Administration/AdministrationManagementService.SettingsPolicies.cs`
- Overview read model: `Administration/AdministrationOverviewReader.cs`
- Shared persistence/query helpers: `Administration/AdministrationManagementService.Support.cs`
- Result mapping: `Administration/AdministrationManagementService.Mapping.cs`

## Inventory

`InventoryManagementService` is the direct `IInventoryManagementService` implementation.

- Balance/movement reads: `Inventory/InventoryManagementService.Queries.cs`
- Manual stock adjustments: `Inventory/InventoryManagementService.Adjustments.cs`
- Transfer list/details: `Inventory/InventoryManagementService.TransferQueries.cs`
- Transfer create/update drafts: `Inventory/InventoryManagementService.TransferDrafts.cs`
- Approve/ship/receive/cancel transfers: `Inventory/InventoryManagementService.TransferLifecycle.cs`
- Shared inventory persistence/query helpers: `Inventory/InventoryManagementService.Persistence.cs`
- Mapping: `Inventory/InventoryManagementService.Mapping.cs`

`StockLedgerService` is the single stock-accounting invariant boundary.

- Stock posting/reversal and balance-cost rules: `Inventory/StockLedgerService.Posting.cs`
- Stock/document sequence allocation: `Inventory/StockLedgerService.Numbering.cs`

Do not bypass `StockLedgerService` when an operation changes on-hand stock.

## Purchases and goods receipts

`PurchaseManagementService` is the direct `IPurchaseManagementService` implementation.

- Purchase workspace options: `Inventory/PurchaseManagementService.Options.cs`
- Supplier management: `Inventory/PurchaseManagementService.Suppliers.cs`
- Purchase-order list/details: `Inventory/PurchaseManagementService.PurchaseOrderQueries.cs`
- Purchase-order create/update: `Inventory/PurchaseManagementService.PurchaseOrderDrafts.cs`
- PO submit/approve/reject/cancel/close: `Inventory/PurchaseManagementService.PurchaseOrderLifecycle.cs`
- PO construction, lookup and idempotency: `Inventory/PurchaseManagementService.OrderSupport.cs`
- Goods-receipt list/details: `Inventory/PurchaseManagementService.ReceiptQueries.cs`
- Goods-receipt create/update: `Inventory/PurchaseManagementService.ReceiptDrafts.cs`
- Goods-receipt stock posting: `Inventory/PurchaseManagementService.ReceiptPosting.cs`
- Goods-receipt stock reversal/void: `Inventory/PurchaseManagementService.ReceiptVoiding.cs`
- Receipt line/idempotency helpers: `Inventory/PurchaseManagementService.ReceiptSupport.cs`
- Purchase/receipt integrity policies: `Inventory/PurchaseManagementService.Policies.cs`
- Generic transaction/save/audit helpers: `Inventory/PurchaseManagementService.Persistence.cs`
- Mapping: `Inventory/PurchaseManagementService.Mapping.cs`

## POS

`PosManagementService` is the direct `IPosManagementService` coordinator.

- Workspace/catalog/quote/invoice reads: `Pos/PosManagementService.Reads.cs`
- Sale completion transaction: `Pos/PosManagementService.Completion.cs`
- Invoice header, receipt snapshots and completion idempotency: `Pos/PosManagementService.InvoiceHeader.cs`
- Invoice lines, employees, taxes and adjustment rows: `Pos/PosManagementService.InvoiceLines.cs`
- Payment validation and payment rows: `Pos/PosManagementService.Payments.cs`
- Sale stock deduction: `Pos/PosManagementService.Stock.cs`
- Appointment/customer/audit posting side effects: `Pos/PosManagementService.Posting.cs`

POS pricing remains one trusted pricing boundary but is separated by responsibility:

- Entry/totals: `Pos/PosSalePricingService.Entry.cs`
- Customer/appointment identity: `Pos/PosSalePricingService.Identity.cs`
- Catalog and line resolution: `Pos/PosSalePricingService.Lines.cs`
- Taxes: `Pos/PosSalePricingService.Taxes.cs`
- Discounts/allocation: `Pos/PosSalePricingService.Discounts.cs`
- Employee assignment validation: `Pos/PosSalePricingService.Employees.cs`

Purchased benefits are coordinated by `PosBenefitPostingService`:

- Membership purchase/renewal and serialization lock: `Pos/PosBenefitPostingService.Memberships.cs`
- Package purchase, balances and opening usage rows: `Pos/PosBenefitPostingService.Packages.cs`

POS returns and voids are separated because refund, stock and benefit reversal have different failure modes:

- Return orchestration/calculation: `Pos/PosReturnService.Returns.cs`
- Invoice void orchestration: `Pos/PosReturnService.Void.cs`
- Refund payment posting: `Pos/PosReturnService.Refunds.cs`
- Return restock / sale-stock reversal: `Pos/PosReturnService.Stock.cs`
- Membership/package/loyalty reversal: `Pos/PosReturnService.Benefits.cs`
- Shared idempotency, invoice loading and status helpers: `Pos/PosReturnService.Support.cs`

## Debugging rule

Trace a feature in this order:

1. API endpoint/request mapping.
2. Application interface/contract.
3. The responsibility-named management-service file.
4. Policy/access/runtime service if the operation is rejected.
5. Stock/pricing/financial boundary if money or inventory changes.
6. EF entity/configuration only after the application flow is understood.

Keep new files responsibility-named. Avoid `V2`, `Phase`, `Modern`, `Safe`, `Guarded` or generic wrapper names unless the type represents a real, durable business concept.
