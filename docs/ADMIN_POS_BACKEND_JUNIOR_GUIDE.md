# Admin + POS + Backend: junior developer handover

**Source:** `development` branch, 8 October 2026. **Scope:** web Admin, web POS, ASP.NET Core API and SQL Server. This is a code navigation and test guide; deployment and end-to-end behavior must still be checked in the target environment. Never put real keys, passwords or customer data in this document.

## Pehle yahan se padhein: screen-by-screen walkthrough

Is part ko salon kholne se lekar bill close karne tak **screen ke order** mein padhein. Har screen par five cheezein milengi: screen, user action, API/function, SQL effect aur dummy test. `GET` ko data read samjhein; create/update/status ke bina business row nahi badalni chahiye. Detail contracts aur complete table/report lists neeche technical reference mein hain.

### 0. Pehli baar Admin kholna, setup aur login

1. Browser mein Admin root `/` kholein. App `GET /api/setup/status` chalata hai. Setup pending ho to `/setup`, complete ho to `/login` ya signed-in dashboard milta hai.
2. Fresh salon par wizard mein salon, first branch aur owner details bharein. Save `POST /api/setup/initialize` chalata hai; backend `InitialSetupEndpoints.InitializeAsync` se `InitialSetupService` tak jata hai. Main rows: `salons`, `branches`, `salon_settings`, `branch_settings`, owner `app_users` aur access/role tables. Setup key server par configured hoti hai; document mein actual key na likhein.
3. Login `POST /api/auth/login` se token leta hai; refresh par `GET /api/auth/me` current user/permissions/branches check karta hai. Branch switch `POST /api/auth/switch-branch` se new branch context deta hai. Backend: `AuthenticationEndpoints` -> `AuthenticationService`.
4. **Dummy test:** Disposable fresh DB par setup ek baar karein. Second setup aur wrong key reject hon. Wrong password reject ho; correct login ke baad assigned branch aaye. Unassigned branch ID ke saath switch fail ho. Network tab mein request/status dekhein, DB mein duplicate salon na ho.

### 1. Dashboard (`/dashboard`)

- **Screen:** Selected branch ki sales, appointments aur low-stock overview.
- **Action/API:** Branch/date filter ya Refresh par `getDashboardSnapshot` (`dashboardApi.ts`) parallel calls karta hai: `GET /api/reports/operational`, `GET /api/appointments`, `GET /api/inventory/balances?lowStockOnly=true`—permission ho tabhi request jati hai.
- **DB:** Sirf read: invoices/payments, appointments aur branch stock balance se figures. Dashboard open karne se invoice/stock row create nahi honi chahiye.
- **Dummy test:** Demo branch A/B alag select karke totals compare karein. Ek API temporarily fail ho to screen genuine error dikhaye; baaki cards ka data fake success se replace na ho.

### 2. Services (`/services`)

- **Screen:** Category list aur service list; category pehle banayein, phir service.
- **Action/API:** `createServiceCategory` -> `POST /api/service-categories`; `createSalonService` -> `POST /api/services`. Edit `PUT`, active/inactive `PATCH /{id}/status`. List `getServiceCategories` aur `getServices`. Backend `ServiceManagementEndpoints` -> `ServiceManagementService`.
- **DB:** Category `service_categories` mein, service `services` mein. Service request mein category, duration, price aur `branchIds` aate hain; branch availability ka effective data bhi check karein.
- **Dummy test:** `QA Hair` category aur `QA Cut` service branch A mein create karein. Refresh aur POS catalog mein A par dikhna chahiye; B par availability rule ke mutabik. Same name/invalid category test karein; inactive service sellable catalog se hatni chahiye.

### 3. Customers (`/customers`)

- **Screen:** Search, customer profile, add/edit/status, app activation.
- **Action/API:** `getCustomers` -> `GET /api/customers`; create `POST /api/customers`; edit `PUT /api/customers/{id}`; status `PATCH /status`; activation `POST /app-activation`. Backend `CustomerManagementEndpoints` -> customer management service.
- **DB:** Main profile `customers`; app activation sirf action par `customer_activations`. Existing customer ke invoices/appointments linked rehte hain.
- **Dummy test:** Fictional `QA Customer A` aur fake phone add karein. Search/refresh se ek profile aaye. Duplicate contact, invalid ID, inactive customer aur other-salon ID try karein. Activation bina click kiye activation row na bane.

### 4. Employees (`/employees`)

- **Screen:** Staff profile, branch assignment, skills, availability, shifts.
- **Action/API:** `/api/employees` create/edit/status; `/api/employee-availability` rule save/status; `/api/employee-shifts` shift save/status. Frontend `employeesApi.ts`, backend `EmployeeManagementEndpoints` -> `EmployeeManagementService.*.cs`.
- **DB:** `employees`, `employee_branch_assignments`, `employee_skills`, `employee_availability_rules`, `employee_shifts`.
- **Dummy test:** Fictional stylist A ko branch A aur `QA Cut` skill dein. Shift add karein; appointment editor mein available ho. Overlapping shift, inactive staff aur branch B booking test karein.

### 5. Attendance (`/attendance`)

- **Screen:** Daily attendance aur time-off requests/decision.
- **Action/API:** `GET/PUT /api/attendance`; `GET/POST /api/attendance/time-off`; `PATCH /time-off/{id}/decision`. Frontend `attendanceApi.ts`, backend `AttendanceEndpoints` -> `AttendanceManagementService`.
- **DB:** `attendance_records` aur `employee_time_off`.
- **Dummy test:** Stylist A ko ek date par mark karein; refresh par wahi record ho. Same day duplicate na bane. Approved time off wale din appointment slot/assignment conflict verify karein.

### 6. Inventory (`/inventory`)—tabs isi order mein

1. **Stock:** `GET /api/inventory/balances` aur `/movements`; adjustment `POST /api/inventory/adjustments`. Balance `branch_stock_balances`; movement/transaction history `stock_movements`, `stock_transactions`.
2. **Suppliers:** `/api/purchase/suppliers` list/create/edit/status; row `suppliers`.
3. **Purchase orders:** `/api/purchase/orders` draft/line save, then `/{id}/submit`, `/approve`, `/reject`, `/cancel`, `/close`; rows `purchase_orders`, `purchase_order_lines`, `purchase_order_status_history`. Order draft se stock **nahi** badhta.
4. **Goods receipts:** `/api/purchase/receipts` draft/lines, `/{id}/post` se stock update, `/{id}/void` reversal path. Rows `goods_receipts`, `goods_receipt_lines`, status history, and posted stock rows.
5. **Transfers:** `/api/inventory/transfers` draft, approve, ship, receive/cancel; `inventory_transfers`, `inventory_transfer_lines`, status history aur source/destination stock rows.
6. **Barcode labels:** `POST /api/inventory/barcode-labels` se printable labels milte hain; printing itself stock change nahi karti.

Frontend `inventoryApi.ts`; backend `InventoryPurchaseEndpoints` -> `PurchaseManagementService.*.cs` / `InventoryManagementService.*.cs`. **Dummy test:** QA product par opening balance note karein; order draft par same rahe, receipt post par increase ho, repeat post fail ho. Branch A se B transfer receive hone par dono balances aur movements reconcile karein.

### 7. Appointments (`/appointments`)

- **Screen:** Calendar/list, editor, available slots, detail/status actions.
- **Action/API:** `getAppointments` -> `GET /api/appointments`; `searchAvailableSlots` -> `POST /api/appointments/available-slots`; `createAppointment` -> `POST /api/appointments`; edit `PUT /api/appointments/{id}`. `changeAppointmentLifecycle` calls `POST /api/appointments/{id}/confirm`, `/check-in`, `/start`, `/complete`, `/cancel` or `/no-show` according to the button. Backend `AppointmentManagementEndpoints` -> `AppointmentManagementService.*.cs` plus availability service.
- **DB:** `appointments`, `appointment_services`, `appointment_service_employees`, `appointment_status_history`.
- **Dummy test:** QA customer + QA stylist + QA service ka free slot book karein. Same stylist/time overlap, approved time off, wrong branch aur invalid status transition reject hon. Lifecycle ke har step par status history dekhein.

### 8. Reports (`/reports`)

- **Screen:** Category -> report -> branch/date filters -> table -> CSV/PDF.
- **Action/API:** `GET /api/reports/catalog` se Ready/Setup status; Ready report `GET /api/reports/detail/{reportKey}`; export `/export/{reportKey}`; RDLC PDF `/print/{reportKey}`. `reportsApi.ts` -> `ReportEndpoints` -> `ReportService` -> `ReportsDataSet.xsd`/RDLC.
- **DB:** Read-only; invoices, appointments, stock, payroll, benefits etc. se filtered rows. Report dekhne se business data nahi badalta.
- **Dummy test:** Ek QA sale/appointment ke baad same branch/date aur `asOfUtc` se screen, CSV, PDF totals milayein. Setup report ko Ready na samjhein. Reports technical reference mein saare 239 keys/status hain.

### 9. Administration (`/administration`)

- **Screen:** Permission ke hisaab se Users, Branches, Roles & permissions, Modules aur Salon settings tabs. `GET /api/administration/overview` initial users/branches/roles/settings lata hai; Modules `GET /api/administration/modules` se aata hai.
- **Action/API:** Users: `POST /api/administration/users`, `PUT/PATCH /api/administration/users/{id}`; branches: `POST /api/administration/branches`, `PUT/PATCH /api/administration/branches/{id}`; roles: `POST /api/administration/roles`, `PUT/PATCH /api/administration/roles/{id}`. Status ke liye `PATCH` path mein `/{id}/status` lagta hai. Modules `PUT /api/administration/modules`. Settings `PUT /api/administration/settings/salon`, `/languages`, `/payment-methods`; detailed calls `/api/administration/foundation-settings/*`.
- **Backend/DB:** `AdministrationEndpoints`, `AdministrationModuleEndpoints`, `FoundationSettingsEndpoints` -> matching `AdministrationManagementService` classes. Main rows `app_users`, `user_branch_access`, `user_role_assignments`, `branches`, `roles`, `role_permissions`, salon/branch settings; logo file `wwwroot/uploads` mein aur URL setting mein.
- **Dummy test:** Cashier user ko sirf A branch aur POS role dein. Login/branch switch se B reject ho. Branch ka `posNo` change karke fresh POS session verify karein. Payment method disable karne par POS options update hon. Logo upload aur PDF header check karein. Detailed tab/API table turant niche hai.

#### Administration tabs: exact actions

`AdministrationPage.tsx` permission ke hisaab se **Users, Branches, Roles & permissions, Modules, Salon settings** tabs dikhata hai. Users, Branches, Roles aur Settings `GET /api/administration/overview` se initial data lete hain; Modules apna `GET /api/administration/modules` call karta hai. Tab hide hone ko backend permission ka proof na maanein.

| Tab | User action -> exact API | Main DB effect / dummy check |
|---|---|---|
| Users | Create `POST /api/administration/users`, edit `PUT /users/{id}`, activate/deactivate `PATCH /users/{id}/status` | `app_users`, `user_branch_access`, `user_role_assignments`. Fictional cashier ko A branch aur POS role dein; B branch ka data/API access reject ho. Employee link diya ho to same salon ka employee ho. |
| Branches | Create `POST /api/administration/branches`, edit `PUT /branches/{id}`, status `PATCH /branches/{id}/status` | `branches`, `branch_settings`. Unique code/name, timezone, `posNo`, disable ke baad auth/POS access test karein. |
| Roles & permissions | `POST /api/administration/roles`, `PUT /roles/{id}`, `PATCH /roles/{id}/status` | `roles`, `role_permissions`. Role mein permission hata kar fresh login/API call verify karein. |
| Modules | `GET/PUT /api/administration/modules` | Salon module settings/entitlements ke effective access ko check karein; dependent modules disabled/active behavior verify karein. |
| Salon settings | `PUT /api/administration/settings/salon`, `/languages`, `/payment-methods`; logo upload `POST /api/media/images`; detailed settings `/api/administration/foundation-settings/*` | `salon_settings`, `salon_languages`, `salon_payment_methods` and relevant setting/override/tax/template tables. Save ke baad public branding, POS payment options, branch timezone and PDF logo reload karein. |

Salon settings ke andar Foundation panel mein branch override (`PUT /branches/{branchId}`), booking policy (`PUT /branches/{branchId}/booking-policy`), branch features (`PUT /branches/{branchId}/features`), customer signup (`GET/PUT /customer-signup`), tax schemes/components/rates (`POST/PUT/PATCH /tax/*`) aur notification templates (`POST/PUT/PATCH /notifications/*`) use hote hain. In sab paths ka prefix `/api/administration/foundation-settings` hai. Source: `foundationSettingsApi.ts`, `FoundationSettingsEndpoints.cs`. Tax/setting version mismatch ko stale update ke roop mein test karein; failed save par old DB values intact rahni chahiye.


### 10. Membership Plans (`/membership-plans`)

- **Screen:** Plan list, Add/Edit, branch availability aur status.
- **Action/API:** `GET/POST /api/membership-plans`, `GET/PUT /{id}`, `PATCH /{id}/status`; `membershipPlansApi.ts` -> `MembershipPlanEndpoints` -> `MembershipPlanManagementService`.
- **DB:** `membership_plans`, `branch_membership_plans`. Plan create karne se customer subscription ya paid invoice nahi banta.
- **Dummy test:** QA plan A branch ke liye banayein; inactive/other branch par POS sellability check karein. Duplicate name aur stale version test karein.

### 11. Subscriptions (`/membership-subscriptions`)

- **Screen:** Customer subscriptions search/detail/history aur cancellation.
- **Action/API:** `GET /api/membership-subscriptions`, `GET /{id}`, `PATCH /{id}/cancel`. Admin ka `POST /` ya `POST /{id}/renew` endpoint direct sale/renew ko POS ki taraf bhejta hai. `membershipSubscriptionsApi.ts` -> `MembershipSubscriptionEndpoints`.
- **DB:** Paid POS sale se `membership_subscriptions` aur linked `salon_invoices`, `invoice_lines`, `invoice_payments`; cancel par subscription status. Read screen se row change nahi.
- **Dummy test:** QA customer ko POS se plan bechein, phir Admin history/expiry dekhein. Direct Admin sale reject ho; cancellation permission, wrong customer/branch aur refresh check karein.

### 12. Loyalty (`/loyalty`)

- **Screen:** Customer search, point balance aur manual transaction ledger.
- **Action/API:** `GET /api/loyalty/customers`, `GET /api/loyalty/accounts/{customerId}`, `GET /api/loyalty/transactions`; manual `POST /api/loyalty/transactions/earn`, `/redeem`, `/expire` or `/adjust`; reversal `POST /api/loyalty/transactions/{id}/reverse`. `loyaltyApi.ts` -> `LoyaltyEndpoints` -> `LoyaltyManagementService`.
- **DB:** `loyalty_accounts` balance aur `loyalty_transactions` immutable ledger/reversal linkage. POS automatic earn/redeem rule current source audit mein unimplemented hai; use working feature na maan lein.
- **Dummy test:** QA customer ko 10 points manually earn, 3 redeem; balance 7 hona chahiye. 8 redeem, repeated request, reverse aur other-salon customer ID reject/check karein.

### 13. Commissions (`/commissions`)

- **Screen:** Rules, earnings, Generate aur Reverse.
- **Action/API:** `GET /api/commissions/options|rules|earnings`, rule `POST/PUT /rules`, status `PATCH /rules/{id}/status`, `POST /generate`, `POST /earnings/{id}/reverse`. `commissionApi.ts` -> `CommissionEndpoints` -> `CommissionManagementService`.
- **DB:** `commission_rules` aur generated/reversed `employee_commissions`.
- **Dummy test:** QA stylist/service sale ke liye rule set karein, paid sale ke baad generate karein. Source invoice/employee/branch aur amount verify karein. Repeat generate duplicate na kare; unauthorized branch/reverse permission test karein.

### 14. Payroll (`/payroll`)

- **Screen:** Period list/detail, Recalculate, entry edit, Approve, Pay, Cancel.
- **Action/API:** `GET/POST /api/payroll/periods`; `POST /api/payroll/periods/{id}/recalculate`, `/approve`, `/pay` or `/cancel`; `PUT /api/payroll/periods/{periodId}/entries/{entryId}`. `payrollApi.ts` -> `PayrollEndpoints` -> `PayrollManagementService`.
- **DB:** `payroll_periods`, `payroll_entries`; period status/payment reference updated as lifecycle progresses.
- **Dummy test:** Ek QA period banayein. Attendance/commission input ke baad recalculate karein, entry totals dekhein. Stale version, second pay aur wrong permission reject hon.

### 15. Products (`/products`)

- **Screen:** Product list/profile, barcode, branch settings aur active status.
- **Action/API:** `GET/POST /api/products`, `GET/PUT /{id}`, `PATCH /{id}/status`; barcode `POST/PUT /{productId}/barcodes`, branch config `PUT /{productId}/branches/{branchId}`. `productsApi.ts` -> `ProductManagementEndpoints` -> `ProductManagementService`.
- **DB:** `products`, `product_barcodes`, `branch_product_settings`. Product master create karne se stock quantity nahi badhti; receipt/adjustment se balance badalta hai.
- **Dummy test:** QA shampoo product aur unique barcode banayein. Duplicate barcode, inactive product, A/B branch visibility aur stock zero case check karein.

### 16. Packages (`/service-packages`)

- **Screen:** Service bundle create/edit, included items aur branch prices.
- **Action/API:** `GET/POST /api/service-packages`, `GET/PUT /{id}`, `PATCH /{id}/status`; branch service price `/api/branch-service-prices` GET/POST/PUT/PATCH. `servicePackagesApi.ts` -> `ServicePackageEndpoints` -> `ServicePackageManagementService`.
- **DB:** `service_packages`, `service_package_items`, `branch_service_packages`, `branch_service_price_overrides`. Package sell/use ke customer balance rows POS flow mein bante hain.
- **Dummy test:** Do QA services ka package banayein. A branch price aur B branch availability compare karein; inactive included service aur duplicate bundle test karein.

### 17. POS cashier flow (`/pos/`)—ek sale end-to-end

1. **Login/branch:** POS `POST /api/auth/login`, refresh `GET /api/auth/me`, switch `POST /api/auth/switch-branch`. User ko `pos.view` aur branch assignment chahiye. DB business sale row abhi nahi banta.
2. **Register open:** Tools > Register, `GET /api/pos/register/current`, `POST /api/pos/register/open`; `cash_register_sessions` row. Opening cash note karein. Pending variance ke liye `GET /api/pos/register/variance/pending` manager permission se.
3. **Catalog/customer/appointment:** Checkout `GET /api/pos/workspace` aur `/catalog`; search `/customers`, employee `/employees`, appointment `/appointment-pages` aur `/appointments/{id}`. Ye reads hain. QA service/product/customer select karein; A branch ka record B mein nahi aana chahiye.
4. **Cart/quote:** Quantity, staff, discount, payment-related options select karein. `requestCheckoutQuote` -> `POST /api/pos/quote`; backend trusted price/tax/discount/totals calculate karta hai. Quote se `salon_invoices` row **nahi** banta. Quantity 1 vs 2 total compare karein, failed quote par fake total na dikhaye.
5. **Temporary cart/Hold:** `GET/PUT/DELETE /api/pos/temp-invoice-lines` -> `invoice_lines_temp`; Hold `POST /api/pos/held-bills` -> `pos_held_bills`, restore `POST /{id}/restore`. Refresh/branch switch par correct cart aur owner context test karein.
6. **Payment/Complete sale:** `postCheckoutSale` -> `POST /api/pos/sales` body mein `sale`, `payments`, `idempotencyKey`, optional held-bill ID/version. Backend `PosEndpoints.CompleteAsync` -> `PosManagementService` completion/posting. `salon_invoices`, `invoice_lines`, `invoice_payments`, tax/adjustment/stock/benefit rows applicable hone par transaction mein save hote hain. QA service + product bill se invoice total = payments, product stock once decrease, duplicate submit se second invoice na bane.
7. **Invoice/print/return:** Invoice history `GET /api/pos/invoices`, detail `GET /{id}`, PDF `GET /{id}/report` (RDLC invoice/receipt). Return ya Void button dabate hi niche khulne wala form screen par scroll hokar focus hona chahiye; sirf form kholne se DB write nahi hota. Return `POST /api/pos/returns`, void `POST /invoices/{id}/void` submit par chalte hain. `sales_returns`/lines/status histories aur allowed stock/payment reversals check karein.
8. **Register close:** `POST /api/pos/register/close`; `cash_register_sessions` mein close/variance. Opening cash + cash sales - eligible cash outflows se expected close reconcile karein. Manager `POST /variance/approve` se pending variance decide karta hai.

POS top-level screen `PosApplicationShell` checkout, Invoice History aur Tools ko kholta hai; Tools tabs **Held bills, Barcode, Benefits, Register** hain. Barcode `/api/pos/catalog` search karta hai; Benefits `/api/pos/customer-benefits` read karta hai. Tab open karna sale nahi karta. POS calls aur tables cashier steps mein diye gaye hain.

### POS mein red text kab dikhta hai?

Red text ka source screen ke hisaab se alag hai. Ek message dikhne ka matlab sale save ho gayi, aisa na maan lein. Browser Network tab mein failed request ka status/body aur usi branch ke DB rows check karein.

| Screen / jagah | Trigger aur API | Dummy test aur expected DB effect |
|---|---|---|
| Login | `GET /api/setup/status` fail ho ya setup pending ho; `POST /api/auth/login` fail ho; login ke baad kisi assigned branch mein `pos.view` na mile. | Wrong password ya POS permission bina QA user se try karein. Login error aaye; invoice/payment row na bane. |
| Checkout workspace | Temporary bill `GET /api/pos/temp-invoice-lines` ya workspace/catalog `GET /api/pos/workspace`, `/catalog` fail ho. Screen retry state dikhati hai. | QA API temporarily unavailable karke reload karein; restore karne par Retry se actual branch data aaye. |
| Checkout ke upar common red banner | Service ko appointment se lock hone par badalna, employee na chunna, customer ke bina membership/package add karna, stock limit cross karna, invalid discount/override, `POST /api/pos/quote` fail, branch switch fail, ya `POST /api/pos/sales` fail. | Zero-stock QA product ka quantity badhayein, employee ke bina service add karein, invalid discount dein. Quote fail ho to invoice/payment/stock write na ho. |
| Temporary bill banner | Auto-save `PUT /api/pos/temp-invoice-lines` fail; Retry button `persistNow()` chalata hai. | QA API unavailable karke cart change karein; restore karke Retry dabayein. Sirf `invoice_lines_temp` save ho, final invoice na bane. |
| Payment popup | Amount remaining se zyada, payment <= 0, cash tender amount se kam, ya `POST /api/pos/sales` fail. Popup khula ho to server error isi popup mein dikhta hai; close karne par checkout banner mein. | KWD 1.000 bill par 0.500 + 0.500 alag methods se add karein; invalid tender bhi try karein. Failed completion par final invoice/payment/stock row na bane. |
| Payment recovery banner | Sale request ka network result unknown ho (timeout/network/5xx). Same saved payload aur idempotency key Retry par replay hoti hai. | QA network interruption simulate karein; Retry se pehle invoice search karein. Ek request se ek hi invoice hona chahiye. |
| Sale ke baad print | Sale successful, lekin popup blocked ya `/api/pos/invoices/{id}/report` PDF fail. Success message green hai; print failure red hai. | Popups block karke sale complete karein. Invoice DB mein rahe; Print retry se PDF khule. |
| Bill options / customer | Invalid discount ya missing reason; customer search fail; new customer ke liye name/mobile missing, permission missing, ya `POST /api/customers` fail. | Blank reason/name/mobile se try karein. Invalid form par sale/customer write na ho. |
| Invoice History | `GET /api/pos/invoices`, detail ya report fail; return/void mein reason, quantity, refund allocation, permission, posted status validation fail; `POST /api/pos/returns` ya `/invoices/{id}/void` fail. | QA posted invoice par blank reason, over-return aur unauthorized void try karein. Reject hone par original invoice/stock/payment values same rahein. |
| Tools: Held bills | Empty bill, 25 active holds, load/save/restore/discard API failure ya incompatible old held bill. | Empty cart hold karein; rejected hold se `pos_held_bills` row na bane. |
| Tools: Barcode / Benefits | Barcode not found, out-of-stock product, catalog search failure; customer search/benefits load failure. | Unknown barcode aur zero-stock QA product scan karein. Cart/stock na badle; benefits read se sale na bane. |
| Tools: Register | Register disabled, negative/invalid cash, approval reason missing; register load/open/close/approval API failure. | Negative opening cash aur blank variance reason try karein. Rejected request se `cash_register_sessions` state na badle. |

**Screenshot wala KNET + WAMD error:** `POST /api/pos/sales` ke `DbUpdateException` catch se generic 409 text `The POS sale could not be completed because related data changed.` aata hai. Purana `ck_invoice_payments_method_code` constraint KNET allow nahi karta; migration `20261006114500_ExpandPosPaymentMethodConstraint` use add karti hai. VPS par migration/inner SQL error dekhe bina ise confirmed cause na likhein. Local DB mein migration applied hai; screenshot ke VPS transaction ka actual SQL error available nahi hai.

## Technical reference: system design

```text
Browser: Admin /                    Browser: POS /pos/
       |                                    |
       +----------- same /api/* ------------+
                         |
              ASP.NET Core 8 Salon.Api
                         |
             application/domain services
                         |
              EF Core SalonDbContext
                         |
                    SQL Server
```

Admin routes are in `admin/src/app/App.tsx`; sidebar order is in `admin/src/app/AdminShell.tsx`. POS starts at `pos/src/app/App.tsx`, then `features/shell/PosApplicationShell.tsx`. API registration lives in `backend/src/Salon.Api/Program.cs` and `backend/src/Salon.Api/Endpoints/`. Tables/entities are exposed in `backend/src/Salon.Infrastructure/Persistence/SalonDbContext.cs`. Search by endpoint handler name to find its service and query. The UI sends requests via `admin/src/core/apiClient.ts` or `pos/src/shared/api/apiClient.ts`. Browser validation never replaces backend permission, branch and ID validation.

For every feature below, use this test sequence: open screen; try empty, loading and failed API states; create/change a record; refresh; check the GET response; inspect the named DB rows; try a different authorized branch and an unauthorized branch; try duplicate submission and invalid IDs. A GET normally changes no business data. The DB effects below describe the intended write path, not permission to update tables manually.

### Code mein function kaise dhundhein

Example: Admin Services mein Save dabane par `admin/src/features/services/servicesApi.ts` ka `POST /api/services` call hota hai. `ServiceManagementEndpoints.cs` mein `MapPost("/", CreateServiceAsync)` dhoondhein. Handler request ko `IServiceManagementService` ko deta hai; implementation `backend/src/Salon.Infrastructure/Features/Services/ServiceManagementService.cs` mein hai. Wahan entity changes aur `SaveChangesAsync` dekhein; SQL table naam EF snapshot mein `services` hai. Isi chain ko har row par follow karein:

```text
Screen button -> frontend API function -> endpoint handler -> service method
              -> SalonDbContext entity -> SQL table -> GET/refresh result
```

| Feature family | Backend service implementation folder/file |
|---|---|
| Setup and sign-in | `Features/InitialSetup/InitialSetupService.cs`, `Features/Authentication/AuthenticationService.cs` |
| Branches, users, roles and settings | `Features/Administration/AdministrationManagementService.*.cs`, `AdministrationModuleManagementService.cs`, `FoundationSettingsManagementService.*.cs` |
| Services, packages and memberships | `Features/Services/ServiceManagementService.cs`, `Features/ServicePackages/ServicePackageManagementService.*.cs`, `Features/CustomerBenefits/MembershipPlanManagementService.cs`, `MembershipSubscriptionManagementService.cs` |
| Customers, employees and attendance | `Features/Customers/CustomerManagementService.cs`, `Features/Employees/EmployeeManagementService.*.cs`, `Features/EmployeeOperations/AttendanceManagementService.cs` |
| Appointments | `Features/Appointments/AppointmentManagementService.*.cs`, `AppointmentAvailabilityService.cs` |
| Products, purchases and stock | `Features/Products/ProductManagementService.cs`, `Features/Inventory/PurchaseManagementService.*.cs`, `InventoryManagementService.*.cs` |
| Loyalty, commission and payroll | `Features/Loyalty/LoyaltyManagementService.cs`, `Features/EmployeeOperations/CommissionManagementService.cs`, `PayrollManagementService.cs` |
| POS checkout, held bills and register | `Features/Pos/PosManagementService.*.cs`, `PosCashRegisterService.cs` |
| Reports | `Features/Reports/ReportService.cs`; PDF renderers in `backend/src/Salon.Api/Reports/` |

All `Features/` locations in this table are under `backend/src/Salon.Infrastructure/`. Some interfaces have scoped/guarded wrappers; start at the endpoint's injected interface and inspect its registration in `Program.cs` before assuming which implementation runs.

## Database design and isolation

### Ek database ya teen?

**Ek deployed salon site = ek configured SQL Server database.** Admin aur POS browser direct SQL se connect nahi karte; dono same `Salon.Api` ko call karte hain, aur API ka `SalonDbContext` us site ke `ConnectionStrings__DefaultConnection` database mein read/write karta hai. `admin/`, `pos/` aur `backend/` teen code applications hain, teen databases nahi. Dusre customer ki site ke liye alag SQL database configure karein.

```mermaid
flowchart LR
  A[Admin browser] --> API[Salon.Api]
  P[POS browser] --> API
  API --> EF[SalonDbContext]
  EF --> SQL[(One salon SQL database)]
  SQL --> T[Related tables below]
```

Niche diagrams **actual FK relationships ka readable subset** dikhate hain. `1` parent aur `many` child hai. Many tenant/branch relationships composite keys use karte hain, jaise `(BranchId, SalonId)`; diagram mein short label diya hai. Exact FK columns, nullability aur delete rule `backend/src/Salon.Infrastructure/Persistence/Configurations/` aur current EF snapshot mein dekhein.

**A. Salon, branch aur user access**

```mermaid
erDiagram
  salons ||--o{ branches : SalonId
  salons ||--o{ app_users : SalonId
  app_users ||--o{ user_branch_access : UserId
  branches ||--o{ user_branch_access : BranchId
  app_users ||--o{ user_role_assignments : UserId
  roles ||--o{ user_role_assignments : RoleId
  roles ||--o{ role_permissions : RoleId
  permissions ||--o{ role_permissions : PermissionId
```

**B. Customer booking se POS invoice tak**

```mermaid
erDiagram
  salons ||--o{ customers : SalonId
  salons ||--o{ services : SalonId
  branches ||--o{ appointments : BranchId_SalonId
  customers ||--o{ appointments : CustomerId_SalonId
  appointments ||--o{ appointment_services : AppointmentId_SalonId
  services ||--o{ appointment_services : ServiceId_SalonId
  appointment_services ||--o{ appointment_service_employees : AppointmentServiceId_SalonId
  employees ||--o{ appointment_service_employees : EmployeeId_SalonId
  branches ||--o{ salon_invoices : BranchId_SalonId
  customers ||--o{ salon_invoices : CustomerId_SalonId
  appointments ||--o{ salon_invoices : AppointmentId_SalonId_BranchId
  salon_invoices ||--o{ invoice_lines : InvoiceId_SalonId
  salon_invoices ||--o{ invoice_payments : InvoiceId_SalonId_BranchId
  salon_invoices ||--o{ sales_returns : InvoiceId_SalonId_BranchId
```

**C. Purchase aur stock**

```mermaid
erDiagram
  salons ||--o{ suppliers : SalonId
  branches ||--o{ purchase_orders : BranchId_SalonId
  suppliers ||--o{ purchase_orders : SupplierId_SalonId
  purchase_orders ||--o{ purchase_order_lines : PurchaseOrderId_SalonId
  products ||--o{ purchase_order_lines : ProductId_SalonId
  purchase_orders ||--o{ goods_receipts : PurchaseOrderId_SalonId_BranchId
  goods_receipts ||--o{ goods_receipt_lines : GoodsReceiptId_SalonId
  products ||--o{ goods_receipt_lines : ProductId_SalonId
  branches ||--o{ stock_movements : BranchId_SalonId
  products ||--o{ stock_movements : ProductId_SalonId
  branches ||--o{ branch_stock_balances : BranchId_SalonId
  products ||--o{ branch_stock_balances : ProductId_SalonId
```

Example: QA customer ka appointment banane par `appointments.CustomerId` customer se, `appointments.BranchId` branch se judta hai. Service child `appointment_services.AppointmentId` se appointment se judta hai. POS se checkout par `salon_invoices` mein optional `AppointmentId` aur `CustomerId` aate hain; invoice children `invoice_lines` aur `invoice_payments` invoice ID se judte hain. Is chain ko SQL read query ya GET endpoints se verify karein; ID ka number guess na karein.

| Parent table/key | Child table/FK | Iska matlab |
|---|---|---|
| `salons.id` | `branches.salon_id` | Branch kisi salon ki hai. |
| `branches.(id, salon_id)` | `appointments.(branch_id, salon_id)` | Appointment usi salon ki branch mein hai. |
| `customers.(id, salon_id)` | `appointments.(customer_id, salon_id)` | Booked customer same salon ka hai. |
| `appointments.(id, salon_id)` | `appointment_services.(appointment_id, salon_id)` | Booking ki service lines. |
| `salon_invoices.(id, salon_id)` | `invoice_lines.(invoice_id, salon_id)` | Bill ki item lines. |
| `salon_invoices.(id, salon_id, branch_id)` | `invoice_payments.(invoice_id, salon_id, branch_id)` | Payment usi bill aur branch ka hai. |
| `purchase_orders.(id, salon_id)` | `purchase_order_lines.(purchase_order_id, salon_id)` | Order ki product lines. |
| `goods_receipts.(id, salon_id, purchase_order_id)` | `goods_receipt_lines.(goods_receipt_id, salon_id, purchase_order_id)` | Received lines usi receipt aur order ki hain. |
| `products.(id, salon_id)` + `branches.(id, salon_id)` | `branch_stock_balances.(product_id, branch_id, salon_id)` | Har branch/product ka current stock. |

Customer optional ho sakta hai kuch invoice/appointment paths mein; nullable FK aur exact uniqueness current EF configuration se check karein.

**SQL mein kaise check karein (read-only):** Browser Network response se `salonId`, `branchId`, `invoiceId` aur `productId` lein. Niche `0` ko un IDs se replace karein; SQL Server Management Studio mein **same local test database** select karke queries run karein. Query ka result kisi aur branch/salon ka row include na kare.

```sql
DECLARE @SalonId bigint = 0;  -- API response se replace
DECLARE @BranchId bigint = 0; -- current branch se replace
DECLARE @InvoiceId bigint = 0; -- POST /api/pos/sales response se replace
DECLARE @ProductId bigint = 0; -- QA product se replace

SELECT id, salon_id, branch_id, customer_id, appointment_id,
       invoice_number, grand_total_amount, paid_amount, commercial_status
FROM salon_invoices
WHERE id = @InvoiceId AND salon_id = @SalonId AND branch_id = @BranchId;

SELECT id, invoice_id, salon_id, product_id, service_id
FROM invoice_lines
WHERE invoice_id = @InvoiceId AND salon_id = @SalonId;

SELECT id, invoice_id, salon_id, branch_id, amount
FROM invoice_payments
WHERE invoice_id = @InvoiceId AND salon_id = @SalonId AND branch_id = @BranchId;

SELECT branch_id, product_id, quantity_on_hand, quantity_reserved
FROM branch_stock_balances
WHERE salon_id = @SalonId AND branch_id = @BranchId AND product_id = @ProductId;
```

Sale se pehle aur baad stock query ka result compare karein. Invoice line/payment rows same `invoice_id` ke hon. Refund/void case mein separate return/history/movement rows bhi check karein; old row ko manually modify na karein.

`SalonDbContext` is the authoritative entity list; EF mappings and migrations define actual column types, keys, foreign keys and indexes. Major relationship chains:

```text
Salon -> Branch -> BranchSettings / BranchStockBalances / CashRegisterSessions
Salon -> ServiceCategory -> Service -> AppointmentService / InvoiceLine
Salon -> Customer -> Appointment / MembershipSubscription / LoyaltyAccount
Employee -> EmployeeBranchAssignment -> EmployeeShift / AttendanceRecord
Supplier -> PurchaseOrder -> PurchaseOrderLine -> GoodsReceipt -> StockMovement
Product -> ProductBarcode / BranchProductSetting -> BranchStockBalance
SalonInvoice -> InvoiceLine / InvoicePayment / SalesReturn
AppUser -> UserBranchAccess + UserRoleAssignment -> RolePermission
```

`SalonId` separates salons; `BranchId` scopes branch data. A requested branch and all supplied related IDs must be checked against the signed-in user's authorized salon/branch in the backend. On every write check both the main record and linked customer, employee, product, service or appointment. Do not infer isolation from a frontend filter. `DocumentSequences`, status histories, `AuditLogs`, `IdempotencyRecords` and the EF migration history support numbering, traceability, retries and schema evolution. For exact schema use the current migration plus `SalonDbContext`, never an old screenshot. Do not alter shared migrations; add a reviewed forward migration.

### Feature-wise SQL table map

Ye **actual SQL table names** current EF model snapshot (`backend/src/Salon.Infrastructure/Persistence/Migrations/SalonDbContextModelSnapshot.cs`) se liye gaye hain. `GET`/search/report requests business data save nahi karte. Niche write action ke main tables hain; optional benefit, tax, audit aur status rows request aur configured rules par depend karte hain. Har write ko endpoint -> service -> EF entity trace karke test karein.

| Screen / write action | Main SQL tables | DB mein kya verify karein |
|---|---|---|
| First setup | `salons`, `salon_settings`, `branches`, `branch_settings`, `app_users`, `user_branch_access`, `roles`, `role_permissions`, `user_role_assignments` | Ek salon/initial branch/owner aur valid access; second initialize se duplicate na bane. Foundation seed shared catalogs bhi populate karta hai. |
| Administration > Branches | `branches`, `branch_settings`; settings ke liye `branch_setting_values` | New/edit/status ke baad branch ID aur active state; dusre salon ka branch untouched. |
| Administration > Users | `app_users`, `user_branch_access`, `user_role_assignments` | User ke assigned branches/roles aur active state; new login mein wahi access. |
| Administration > Roles | `roles`, `role_permissions` | Permission rows aur role status; API permission change effective ho. |
| Administration > Modules/settings | `salon_module_settings`, `branch_module_overrides`, `salon_settings`, `salon_setting_values`, `salon_languages`, `salon_payment_methods`, `branch_payment_method_overrides`, `tax_schemes`, `tax_components`, `tax_rates`, `notification_templates` | Sirf edited setting/override badle; configured branch/salon scope aur public branding check karein. |
| Services > Category / Service | `service_categories`, `services` | Category/service name, duration, price, active state. |
| Packages / branch prices | `service_packages`, `service_package_items`, `branch_service_packages`, `branch_service_price_overrides` | Bundle item IDs aur branch price/availability. |
| Customers / app activation | `customers`; activation action par `customer_activations` | Customer fields/status; activation sirf explicit action par. |
| Membership plans / subscriptions | `membership_plans`, `branch_membership_plans`; paid POS flow par `membership_subscriptions` aur invoice tables | Plan details; subscription customer, period, branch aur paid invoice linkage. Admin direct sale/renew blocked hai. |
| Loyalty manual earn/redeem/adjust/reverse | `loyalty_accounts`, `loyalty_transactions` | Balance ledger se reconcile ho; reverse original transaction ko trace kare. |
| Employees / shifts / availability | `employees`, `employee_branch_assignments`, `employee_skills`, `employee_shifts`, `employee_availability_rules` | Staff ki branch, skill, time slot aur active state. |
| Attendance / time off | `attendance_records`, `employee_time_off` | Employee/date/branch aur time-off decision. |
| Appointments create/update/status | `appointments`, `appointment_services`, `appointment_service_employees`, `appointment_status_history` | Parent appointment, service/staff children aur lifecycle history. |
| Products / barcode / branch setting | `products`, `product_barcodes`, `branch_product_settings` | Barcode uniqueness, active state, branch configuration. Product create se physical stock automatically na maanein. |
| Supplier / purchase order | `suppliers`, `purchase_orders`, `purchase_order_lines`, `purchase_order_status_history` | Draft/approval status aur lines; stock balance draft order par na badle. |
| Goods receipt draft/post/void | `goods_receipts`, `goods_receipt_lines`, `goods_receipt_status_history`; post par `stock_transactions`, `stock_movements`, `branch_stock_balances` | Receipt status aur post once stock delta; void ke reversal ko reconcile karein. |
| Stock adjustment / transfer | `stock_transactions`, `stock_movements`, `branch_stock_balances`; transfer par `inventory_transfers`, `inventory_transfer_lines`, `inventory_transfer_status_history` | Source/destination balance, signed quantities aur status history. |
| POS temporary cart / hold | `invoice_lines_temp`, `pos_held_bills` | Branch, terminal (`posNo`), owner/context aur restore/discard state. |
| POS sale/payment | `salon_invoices`, `invoice_lines`, `invoice_payments`, `invoice_status_history`, `invoice_payment_status_history`, `document_sequences`; applicable case mein `invoice_adjustments`, `invoice_adjustment_allocations`, `invoice_line_employees`, `invoice_line_tax_components`, stock/benefit tables | One invoice for one successful checkout; server total = lines + tax/adjustments = payments; inventory/benefits once only. |
| POS package use | `customer_packages`, `customer_package_balances`, `customer_package_usage_transactions` plus invoice tables | Purchase/use ke baad remaining units aur linked invoice. |
| POS return / void | `sales_returns`, `sales_return_lines`, `sales_return_status_history`, `invoice_status_history`; relevant payment/stock rows | Returned quantity/amount, reversal and remaining invoice balance. |
| POS register open/close/variance | `cash_register_sessions` | Branch/terminal, opening cash, close totals, variance decision. |
| Commission rule/generate/reverse | `commission_rules`, `employee_commissions` | Rule version, employee/branch, source sale and reversal state. |
| Payroll period/recalculate/pay | `payroll_periods`, `payroll_entries` | Period dates/status, one entry per employee, approval/payment reference. |
| Reports, dashboard, catalog reads | **No business table write expected** | Source tables are queried; test filters and totals without new invoice/stock/appointment rows. |

Many writes also add `audit_logs`, `setting_change_history`, `outbox_messages` or `idempotency_records` when that specific service path uses them. Do not assume all four for every action. When a DB check fails, inspect the exact service's `SaveChangesAsync` transaction and the current migration mapping before documenting a more specific side effect.

## RDLC and reports

Report flow: `ReportCatalog` -> Admin `ReportsPage`/`reportsApi` -> `ReportEndpoints` -> `IReportService`/`ReportService` -> `ReportsDataSet.xsd` -> matching `.rdlc` in `backend/src/Salon.Api/Reports/` -> PDF renderer. Invoice/receipt templates include `PosInvoice.rdlc` and `PosReceipt.rdlc`. Management reports cover sales, tax, payments/refunds, customers, staff, appointments, products, purchases, stock, membership, packages and loyalty. Check the **catalog key and Ready status** before claiming a template is usable; an `.rdlc` file alone proves nothing.

To add or fix a report: find its catalog key, trace the query and branch/date/snapshot filters, match XSD dataset/field names and types with RDLC, ensure it is embedded in `Salon.Api.csproj`, map PDF rows, then compare screen/CSV/PDF for the same filters and `asOfUtc`. Check zero rows, long names, multi-page table headers, totals, currency decimals, logo and Arabic/English. `ReportContractValidator` validates embedded management RDLC contracts at API startup. Details: `docs/reporting/REPORT-DEVELOPER-GUIDE.md`.

### Report catalog ka actual status

`ReportCatalog.cs` mein is branch par **150 Ready** aur **89 Setup** entries hain. **Setup ka matlab report abhi usable/printable claim nahi hai.** UI mein category ke andar report select karke uska status dekhein; sirf `.rdlc` filename milne par report Ready na maan lein.

| Report category (screen order) | Ready | Setup | Junior developer ka test focus |
|---|---:|---:|---|
| Dashboard / Management | 9 | 5 | Day/branch sales aur collection vs invoices |
| Sales | 13 | 1 | Gross, net, tax, discount, return/void reconciliation |
| Branch-wise | 11 | 4 | Authorized branches, currency compatibility |
| Staff / Employee | 6 | 8 | Invoice employee allocation and commission source |
| Customer | 13 | 5 | Customer identity, sales/visit/benefit history |
| Appointment | 12 | 0 | Date, branch and status lifecycle |
| Service | 12 | 1 | Service quantity, revenue and discount |
| Product / Retail Sales | 11 | 1 | Product lines, returns and tax |
| Inventory | 15 | 7 | Stock movement and branch balance |
| Purchase | 9 | 3 | Posted receipt vs draft order |
| Payment / Collection | 12 | 2 | Payment method, refund and register reconciliation |
| Membership | 12 | 0 | Paid subscription and usage |
| Package | 10 | 0 | Sold package and remaining balance |
| Gift Voucher / Coupon | 0 | 8 | All marked Setup; do not test as working report |
| Expense | 0 | 11 | All marked Setup |
| Profit & Financial | 2 | 12 | Only Ready keys can be exercised |
| Marketing / Customer Analysis | 0 | 11 | All marked Setup |
| Audit / Security | 3 | 10 | Check Ready keys and permission |

For an exact report, use its stable `reportKey` from `GET /api/reports/catalog`. Then call `GET /api/reports/detail/{reportKey}?from=YYYY-MM-DD&to=YYYY-MM-DD&branchId=...`; use the same filters and returned `asOfUtc` for `/export/{reportKey}` and `/print/{reportKey}`. Compare row count and totals; PDF should open correctly. Report reads should not create business rows. Summary APIs (`/api/reports/sales-performance`, `/tax-summary`, `/payment-reconciliation`, etc.) have their own contracts in `reportsApi.ts`.

### Har report key ka status

Niche keys `ReportCatalog.cs` se li gayi hain. **Ready** ko screen/CSV/PDF mein test karein; **Setup** ko pending samjhein. Key endpoint URL mein use hoti hai. Yeh source status hai, deployed VPS par runtime proof nahi.

**Dashboard / Management Reports**

- Ready: `daily-sales-summary`, `monthly-sales-summary`, `branch-wise-sales-comparison`, `daily-collection-report`, `cash-card-knet-online-summary`, `top-performing-staff`, `top-selling-services`, `top-selling-products`, `outstanding-receivable-summary`
- Setup: `branch-wise-profitability`, `sales-target-vs-achievement`, `top-performing-branches`, `expense-summary`, `management-kpi-report`

**Sales Reports**

- Ready: `daily-sales`, `sales-summary`, `invoice-wise-sales`, `branch-performance`, `service-performance`, `product-wise-sales`, `staff-wise-sales`, `customer-wise-sales`, `discount-report`, `refund-return-report`, `void-invoice-report`, `tax-vat-sales-report`, `net-sales-vs-gross-sales`
- Setup: `cancelled-invoice-report`

**Branch-wise Reports**

- Ready: `branch-sales-comparison`, `branch-collection-report`, `branch-service-performance`, `branch-product-sales`, `branch-customer-count`, `branch-staff-performance`, `branch-inventory`, `branch-stock-movement`, `branch-stock-valuation`, `branch-wise-discount`, `branch-wise-payment-method`
- Setup: `branch-expense-report`, `branch-profit-loss`, `branch-new-vs-existing-customers`, `branch-target-vs-achievement`

**Staff / Employee Reports**

- Ready: `staff-sales-report`, `staff-wise-service-sales`, `staff-wise-product-sales`, `staff-commission-report`, `staff-attendance-report`, `staff-working-hours`
- Setup: `staff-incentive-report`, `staff-target-vs-achievement`, `staff-performance-ranking`, `staff-customer-count`, `staff-average-bill-value`, `staff-discount-given`, `staff-refund-cancel-transactions`, `staff-wise-daily-collection`

**Customer Reports**

- Ready: `customer-master-report`, `new-customers`, `existing-customer-report`, `customer-visit-history`, `customer-wise-sales-report`, `customer-wise-service-history`, `customer-wise-product-purchase`, `customer-loyalty-points`, `customer-membership-status`, `customer-membership-expiry`, `customer-outstanding`, `customer-frequency-report`, `customer-lifetime-value`
- Setup: `customer-birthday-report`, `customer-anniversary-report`, `inactive-customer-report`, `customer-retention-report`, `vip-customer-report`

**Appointment Reports**

- Ready: `daily-appointment-report`, `upcoming-appointment-report`, `completed-appointment-report`, `cancelled-appointment-report`, `no-show-report`, `rescheduled-appointment-report`, `staff-wise-appointment`, `branch-wise-appointment`, `service-wise-appointment`, `appointment-conversion-report`, `online-vs-walk-in-appointment`, `peak-hours-report`
- Setup: none

**Service Reports**

- Ready: `service-sales-report`, `service-wise-quantity`, `service-wise-revenue`, `service-wise-discount`, `service-wise-tax`, `staff-wise-service-performance`, `branch-wise-service-performance`, `most-popular-services`, `least-popular-services`, `service-category-wise-sales`, `average-service-value`, `service-usage-booking-trend`
- Setup: `service-profitability`

**Product / Retail Sales Reports**

- Ready: `product-sales-report`, `product-sales`, `brand-wise-sales`, `staff-wise-product-sales-retail`, `branch-wise-product-sales`, `top-selling-products-report`, `slow-moving-products`, `product-profitability`, `product-discount-report`, `product-return-report`, `product-tax-report`
- Setup: `category-wise-product-sales`

**Inventory Reports**

- Ready: `current-stock-report`, `branch-wise-stock`, `stock-valuation-report`, `stock-movement-report`, `stock-in-report`, `stock-out-report`, `stock-transfer-report`, `stock-adjustment-report`, `purchase-receipt-report`, `purchase-return-report-inventory`, `low-stock-report`, `out-of-stock-report`, `product-consumption-report`, `wastage-report`, `stock-ledger`
- Setup: `expiry-report`, `expired-product-report`, `batch-wise-stock`, `service-wise-product-consumption`, `damaged-stock-report`, `physical-stock-report`, `physical-vs-system-stock`

**Purchase Reports**

- Ready: `purchase-register`, `purchase-invoice-report`, `supplier-wise-purchase`, `branch-wise-purchase`, `product-wise-purchase`, `purchase-return`, `purchase-cost-report`, `purchase-tax-report`, `purchase-summary`
- Setup: `category-wise-purchase`, `supplier-outstanding`, `supplier-payment-report`

**Payment / Collection Reports**

- Ready: `payment-collection-report`, `cash-collection`, `knet-collection`, `card-collection`, `online-payment-collection`, `payment-method-summary`, `cashier-wise-collection`, `branch-wise-collection`, `daily-closing-report`, `cash-short-excess-report`, `refund-report`, `outstanding-collection-report`
- Setup: `bank-transfer-collection`, `staff-wise-collection`

**Membership Reports**

- Ready: `active-membership`, `expired-membership`, `membership-sold`, `membership-renewal`, `membership-utilization`, `membership-balance`, `membership-revenue`, `customer-wise-membership`, `branch-wise-membership`, `membership-expiry-upcoming`, `unused-membership-report`, `membership-discount-report`
- Setup: none

**Package Reports**

- Ready: `package-sales`, `active-packages`, `expired-packages`, `package-utilization`, `package-balance`, `package-wise-revenue`, `customer-wise-package`, `branch-wise-package`, `package-expiry-report`, `package-redemption-report`
- Setup: none

**Gift Voucher / Coupon Reports**

- Ready: none
- Setup: `gift-voucher-sold`, `gift-voucher-redeemed`, `gift-voucher-balance`, `expired-voucher`, `coupon-usage`, `coupon-wise-discount`, `branch-wise-coupon-usage`, `customer-wise-voucher`

**Expense Reports**

- Ready: none
- Setup: `daily-expense`, `monthly-expense`, `branch-wise-expense`, `expense-category-wise`, `expense-head-wise`, `supplier-vendor-expense`, `staff-expense`, `petty-cash-report`, `expense-approval-report`, `expense-vs-budget`, `recurring-expense-report`

**Profit & Financial Reports**

- Ready: `receivable-report`, `tax-vat-summary`
- Setup: `daily-profit-report`, `monthly-profit-report`, `branch-wise-profit`, `service-profitability-finance`, `product-profitability-finance`, `gross-profit-report`, `net-profit-report`, `revenue-vs-expense`, `branch-wise-pl`, `consolidated-pl`, `cash-flow-summary`, `payable-report`

**Marketing / Customer Analysis**

- Ready: none
- Setup: `customer-acquisition-report`, `new-customer-by-branch`, `repeat-customer-report`, `customer-retention`, `customer-churn`, `referral-report`, `campaign-performance`, `sms-whatsapp-campaign-report`, `coupon-campaign-performance`, `birthday-campaign-report`, `customer-reactivation-report`

**Audit / Security Reports**

- Ready: `user-login-history`, `user-activity-log`, `user-wise-activity`
- Setup: `invoice-modification-log`, `invoice-cancellation-log`, `discount-approval-log`, `refund-approval-log`, `deleted-record-log`, `price-change-log`, `stock-adjustment-log`, `stock-transfer-approval`, `branch-wise-activity`, `login-logout-report`

## Local setup and verification

From repo root on Windows: `./scripts/setup-project.ps1` for first setup, then `./scripts/start-development.ps1`. Normal local URLs: Admin `http://localhost:5173`, POS `http://localhost:5174`, API `https://localhost:7001` or `http://localhost:5001`. Use local test data only. For a source change run the narrow relevant build/check, then `./scripts/verify-development.ps1` before handover. `-IncludeBrowserTests` currently does not establish automated browser coverage if Playwright is absent; record manual browser evidence separately. Record exact request payload/response, branch, resulting row IDs and expected versus observed totals. Do not call source inspection a runtime pass.

### Dummy data safely kaise banayein

Use a disposable development LocalDB only. Repository command `./scripts/seed-kuwait-demo-data.ps1` accepts **only** `(localdb)` with database name exactly `KaifacSalon`; it refuses other names/schema states. It builds the API, seeds fictional Kuwait master and operational data, and prints a local demo login/password. Save that temporary password privately; a later seed can replace it. Before running, inspect your local `.env` connection string **without copying its secret into chat or a ticket**. If that DB contains any data to preserve, use a separate isolated audit DB and the guarded `--seed-kuwait-demo` procedure in `Program.cs` instead; never run demo seed against production or a customer VPS. The local demo includes two branches, services, customers, employees, products, appointments and sample transactions; select record IDs from current API results rather than assuming fixed IDs.

### Repeatable manual test cases

Make a small test log: case ID, date, branch, role, input record/amount, request URL and status, resulting IDs, DB evidence, pass/fail. Use browser DevTools Network for requests and a read-only SQL query or the screen's GET endpoint for persistence. Do not edit business tables by SQL to make a test pass. For writes, record counts and balances **before and after**. Run each case in a fresh browser session and avoid reusing an old held cart.

| Case | Dummy steps | Expected result / DB check |
|---|---|---|
| T01 setup/auth | On a fresh disposable DB open Admin `/`; initialize once; try wrong login then correct login; refresh. | Setup status changes once; wrong login rejected; `/api/auth/me` restores correct salon, branches and permissions. |
| T02 branch isolation | Login as user assigned to branch A. Load customers/appointments/POS; try branch B ID in API request; switch only to an assigned branch. | Unauthorized B request rejected or excluded. A's customer, stock, invoice and register data never appear in B. |
| T03 service/customer | Create a clearly named test category/service and customer; refresh; repeat same name/phone where duplicate rules apply; deactivate service. | One intended row per create; validation is visible; inactive service does not appear as sellable POS item. |
| T04 staff/appointment | Assign employee to branch A; create shift; search available slot; book fictional customer; try overlapping slot and employee time off; run confirm/check-in/start/complete. | Appointment child rows and status history match request; overlap/invalid transition fails; branch B cannot open it. |
| T05 product/purchase/stock | Create test product and barcode; purchase order -> approve -> receipt draft -> post; try post again; transfer stock to B then receive. | Draft does not increase stock. One receipt posting creates movements and increases A balance once. Transfer decreases A and increases B according to its lifecycle; no duplicate movement. |
| T06 POS quote/sale | Open A register; add one service and one stock product; quote quantity 1 then 2; pay with selected method; double-click submit or retry same request safely. | Quote changes totals without invoice. Completed sale creates one invoice with lines/payment/tax and expected stock movement; displayed amount equals backend invoice. |
| T07 held/cart recovery | Add cart lines, hold bill, refresh/login again, restore and discard once. | Intended pending/held state restores in A only. Discard removes it; another branch/cashier cannot take it unless authorized. |
| T08 return/void/close | Open invoice, print PDF, return eligible line or void permitted sale, then close register; attempt variance approval as unprivileged user. | Invoice/return histories and stock/payment effects reconcile; duplicate return rejected; close totals match register; unauthorized variance approval fails. |
| T09 benefits | Create plan/package in Admin; sell through POS to fictional customer; inspect subscriptions/package balance/loyalty ledger. | Paid invoice links to benefit; balances reflect actual use. Admin direct subscription sale/renew is rejected in favor of POS. Do not expect automatic loyalty earn/redeem until implemented. |
| T10 reports/RDLC | With sample sales, appointments, purchases and stock, filter one branch/date; open report screen, CSV and PDF; open POS receipt. | Same filtered snapshot and totals; PDF opens with logo/title/currency, no cut-off columns or blank extra pages. Wrong branch/permission rejected. |
| T11 errors/retries | Disconnect API briefly on a list and a save, restore it, retry; use invalid ID and duplicate submit. | Human-readable error, no fake success, no partial invoice/stock write, reload returns actual persisted state. |

For each failing case, trace the network request to its `Endpoints/*` handler, service and `SalonDbContext` entity. Do not fix a display-only symptom before checking the server response and stored rows.

## One URL on a Windows VPS: Admin + POS + API

This repository has a **Windows IIS** single-origin deployment path. Do not treat these commands as a Linux/Nginx recipe. The final URLs are `https://YOUR-DOMAIN/` (Admin), `https://YOUR-DOMAIN/pos/` (POS), and `https://YOUR-DOMAIN/api/*` (API). The API serves Admin files from `wwwroot` and POS files from `wwwroot/pos`.

```mermaid
flowchart TD
  U[One HTTPS domain] --> IIS[One IIS website and app pool]
  IIS --> API[Published Salon.Api]
  API -->|root and Admin routes| AD[wwwroot index.html]
  API -->|pos routes| POS[wwwroot pos index.html]
  API -->|api routes| DB[(Dedicated SQL database)]
  API -->|uploads routes| UP[Persistent wwwroot uploads]
```

1. Back up the existing site's database and `wwwroot/uploads` before an upgrade. For another customer, create a separate IIS site/app pool, physical folder, SQL database/login, `.env`, uploads folder, HTTPS binding and secrets. Confirm the actual site path and database name independently.
2. On the development machine, from repo root, build into a **new empty folder**: `./scripts/publish-single-site.ps1 -OutputPath '.artifacts/salon-site-YYYY-MM-DD'`. The script builds Admin API base `/`, POS base `/pos/`, publishes .NET Release, copies both frontends and checks package files. It excludes local `.env` and uploads.
3. On the VPS install IIS and .NET 8 Hosting Bundle, create HTTPS site with a separate **No Managed Code** app pool, and create dedicated SQL Server DB. Copy package **contents** to that site's physical path while its app pool is stopped. Preserve its production `.env` and `wwwroot/uploads` on updates. Remove/rename provider placeholder `default.aspx` if it hides Admin.
4. Create the site's own `.env` at its physical root: `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection`, `Jwt__Issuer`, `Jwt__Audience`, unique strong `Jwt__Key`, `Jwt__AccessTokenMinutes`, distinct `InitialSetup__Key`, and `Cors__AllowedOrigins__0=https://YOUR-DOMAIN`. Limit file read access; grant the app pool write access to `wwwroot/uploads`. Never copy a local or another customer's `.env`.
5. With the app pool stopped, from the **verified published site folder** run `dotnet .\Salon.Api.dll --seed-foundation --expected-database=NEW_CLIENT_DB_NAME`. Check exit code; this applies pending forward migrations and foundation seed to the explicitly verified database. Then start the app pool. New DB: finish one-time Admin setup using server key.
6. Check `/health/ready`, `/api/setup/status`, `/`, refreshed Admin deep route, `/pos/`, and `/uploads/nonexistent.png` (404). Browser network requests must go to the same HTTPS `/api/`, never localhost. Smoke test Admin login/branch, POS login/register/sale/receipt, one RDLC PDF, image upload and persistence after app pool recycle. Check the new customer's data does not appear on another site.

Full, current command details and site-specific cautions: `docs/deployment/windows-vps-single-origin.md`. Local development scripts are not the VPS deployment command.

## Handover checklist for each feature change

- Record screen route/tab, frontend component/API call, endpoint handler, service, entity and migration if changed.
- Record request/response fields, required permission, salon/branch scope and source of calculated values.
- Test validation, empty/loading/error/success, refresh, wrong branch, stale data, retries and partial failure.
- Check DB rows and histories after a write; reconcile money and stock against backend responses.
- Run relevant verification and state exact result. If browser, DB or VPS was unavailable, mark that layer **not verified**.

Related source guides: `docs/CODEBASE_GUIDE.md`, `docs/admin-panel-user-manual.md`, `docs/reporting/REPORT-DEVELOPER-GUIDE.md`, `docs/deployment/windows-vps-single-origin.md`, `docs/production-audit/production-readiness-master.md`.
