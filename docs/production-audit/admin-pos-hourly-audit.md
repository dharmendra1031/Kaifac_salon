# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Rule: har batch me exactly 10 naye/adhure features audit karne hain. Static code audit ko runtime test nahi maana jayega; jahan browser/API/DB run proof nahi mila wahan `Runtime/manual verification needed` likha jayega.

## Batch 01 — 30 Aug 2026

### 1) Admin — Services catalog
- **Kya test/audit hua:** Services route permission, category/service list, Active/All tabs, search debounce, category filter, add/edit/status buttons, loading/error/empty states aur stale-request protection code review.
- **UI/button status:** Existing shared `AdminPage`, `IndexTable`, `FilterBar`, `ActionButton` components reuse ho rahe hain. Busy state me mutations/buttons guard kiye gaye hain.
- **Logic/API/backend/DB status:** Frontend `getServiceCategories`, `getServices`, category/service status APIs use karta hai. Existing requirement audit ke hisab se service categories, CRUD, bilingual names, duration, branch price aur employee eligibility backend/data path present hai.
- **Issue/bug:** Is pass me koi safe deterministic code bug confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static code audit passed.
- **Remaining risk/next step:** Create/edit/deactivate service ko real API + DB ke saath test karna hai; inactive category ke under service activation conflict verify karna hai. **Runtime/manual verification needed**.

### 2) Admin — Customers
- **Kya test/audit hua:** permission guard, customer list pagination, search debounce, birthday filter, Active/All tabs, view/edit flow, single/bulk activate/deactivate, options retry, loading/error/empty states aur request sequence guards review kiye.
- **UI/button status:** Shared admin components use ho rahe hain; list failure ke liye Try again aur customer settings failure ke liye dedicated reload action hai.
- **Logic/API/backend/DB status:** Frontend customer options/list/detail/status APIs se wired hai. Existing audit me global customer model, mobile normalization/search aur customer profile/history API present documented hai.
- **Issue/bug:** Bulk status update `Promise.all` use karta hai; partial server success ke baad ek request fail ho to UI generic failure dikhayega aur kuch rows already update ho sakti hain.
- **Root cause:** Bulk operation transactional endpoint ke bajay multiple independent status requests bhejti hai.
- **Fix:** Is run me blindly change nahi kiya, kyunki backend atomic bulk contract check/runtime proof chahiye.
- **Files changed:** None.
- **Verification:** Static risk confirmed; production impact runtime data par depend karta hai.
- **Remaining risk/next step:** Bulk customer activate/deactivate ke partial-failure behaviour ko API integration test se verify karo; zarurat par dedicated bulk endpoint ya per-row result UI add karo. **Runtime/manual verification needed**.

### 3) Admin — Employees
- **Kya test/audit hua:** route-level `employees.view` permission aur existing implementation coverage review ki.
- **UI/button status:** Employee module Admin navigation me protected route ke through available hai.
- **Logic/API/backend/DB status:** Existing requirement audit ke mutabik employee profile, user linkage, photo, active status, branch assignment, skills, availability, shifts aur soft-disable paths implemented hain.
- **Issue/bug:** Final business decision one employee = one active branch ke against current data model multiple branch assignments allow karta hai.
- **Root cause:** Earlier flexible multi-branch employee design final requirement ke saath fully align nahi hua.
- **Fix:** Data migration risk ki wajah se is run me schema/business rule force nahi kiya.
- **Files changed:** None.
- **Verification:** Requirement mismatch confirmed by existing implementation audit.
- **Remaining risk/next step:** Existing production data inspect karke safe migration + validation plan banana hoga. **Runtime/manual verification needed**.

### 4) Admin — Attendance
- **Kya test/audit hua:** route permission aur attendance implementation coverage review ki.
- **UI/button status:** Attendance Admin protected route me available hai.
- **Logic/API/backend/DB status:** Attendance check-in/out, editing, time-off aur reporting paths existing audit me implemented hain.
- **Issue/bug:** Dedicated attendance edit-history visibility Admin UI me missing hai; general audit persistence hone ke baad bhi operator ko attendance-specific history directly nahi dikhti.
- **Root cause:** Audit persistence aur attendance management UI ke beech dedicated read/view flow nahi bana.
- **Fix:** No code change; audit-log viewer bhi broader pending requirement hai.
- **Files changed:** None.
- **Verification:** Functional gap confirmed by requirements audit.
- **Remaining risk/next step:** Attendance edit-history endpoint/UI ko audit-log viewer design ke saath align karke implement karna hai. **Runtime/manual verification needed**.

### 5) Admin — Commissions
- **Kya test/audit hua:** route-level `commission.view` permission aur current commission feature coverage review ki.
- **UI/button status:** Module protected Admin route me present hai.
- **Logic/API/backend/DB status:** Commission rules, generation, approval/reversal-related states, earnings aur reporting existing audit me implemented documented hain.
- **Issue/bug:** Commission ko monthly employee target/bonus ka replacement nahi maana ja sakta; target achievement aur management-approved bonus workflow missing hai.
- **Root cause:** Target/bonus requirement commission module se separate domain feature hai aur abhi implemented nahi.
- **Fix:** No unsafe cross-domain implementation in this batch.
- **Files changed:** None.
- **Verification:** Requirement gap confirmed.
- **Remaining risk/next step:** Target entity/calculation aur approved bonus transaction ko separate clean module me design karna hai; product sales target me count nahi honi chahiye. **Runtime/manual verification needed**.

### 6) Admin — Payroll
- **Kya test/audit hua:** route-level `payroll.view` permission aur existing payroll lifecycle coverage review ki.
- **UI/button status:** Protected Admin route present hai.
- **Logic/API/backend/DB status:** Payroll periods, recalculation, approval, payment, cancellation aur employee payroll entries existing audit me implemented hain.
- **Issue/bug:** Is pass me deterministic code defect confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static implementation evidence available.
- **Remaining risk/next step:** Recalculate → approve → pay → cancel permission matrix, double-click/idempotency aur closed-period mutation real API/DB par verify karni hai. **Runtime/manual verification needed**.

### 7) Admin — Products
- **Kya test/audit hua:** route-level `products.view` permission aur product/inventory coverage review ki.
- **UI/button status:** Product module protected route me present hai; inventory route products/inventory/purchase permissions me se any-of allow karta hai.
- **Logic/API/backend/DB status:** Product CRUD, barcode, branch pricing/availability, stock, supplier/purchase/receipt/transfer/adjustment flows existing audit me implemented hain.
- **Issue/bug:** Dedicated product-category entity/management path requirement ke against missing hai.
- **Root cause:** Product model category master ke bina implement hua.
- **Fix:** Schema + UI + migration wala feature hone ki wajah se is batch me ad-hoc field add nahi kiya.
- **Files changed:** None.
- **Verification:** Requirement gap confirmed.
- **Remaining risk/next step:** Product category business rule approve/clarify karke clean entity/API/Admin management flow banana hai. **Runtime/manual verification needed**.

### 8) POS — Sale checkout/posting
- **Kya test/audit hua:** Existing implementation audit ke through cart/customer/employee attribution, discounts, tax, price override, split payment, idempotent posting aur sale transaction design review kiya.
- **UI/button status:** POS workspace me customer/catalog/cart/payment/print/new-sale flows documented present hain.
- **Logic/API/backend/DB status:** Atomic posting, invoice numbering, payment rows, idempotency keys, returns/refunds/void aur normalized invoice structures implemented documented hain.
- **Issue/bug:** Required exact commercial lifecycle `Open/Partial` current `Draft/Posted/Voided` + settlement model se match nahi karta; generic Payment Link/Other methods bhi exact requirement ke hisab se unresolved hain.
- **Root cause:** Current domain state machine aur later requirement wording me mismatch.
- **Fix:** Financial state machine ko bina migration/UAT ke change karna unsafe tha, isliye no code change.
- **Files changed:** None.
- **Verification:** Architecture/requirement mismatch confirmed; transaction runtime proof pending.
- **Remaining risk/next step:** Exact accepted invoice lifecycle lock karo, phir API/domain/UI migration plan ke saath implement/test karo. **Runtime/manual verification needed**.

### 9) POS — Hold / resume bill
- **Kya test/audit hua:** Existing POS hold/resume architecture aur simultaneous-terminal requirement compare kiya.
- **UI/button status:** Browser-local active draft, hold aur resume workflow present documented hai.
- **Logic/API/backend/DB status:** Final posting server-side atomic/idempotent hai, lekin held/open carts browser `localStorage` me store hote hain; durable server-side draft invoice nahi hai.
- **Issue/bug:** Same held bill dusre terminal/user se reliably resume nahi ho sakta; browser storage clear/device failure par held cart loss ka risk hai.
- **Root cause:** Hold state server persistence/versioning ke bajay client-local storage based hai.
- **Fix:** Is run me localStorage ko ad-hoc API call se replace nahi kiya; proper draft entity, endpoint, concurrency version aur authorization chahiye.
- **Files changed:** None.
- **Verification:** Production-blocking architecture gap confirmed by existing audit.
- **Remaining risk/next step:** Server-side held/open invoice CRUD + optimistic concurrency + 3-user acceptance test implement karna hai. **Runtime/manual verification needed**.

### 10) POS — Printable receipt / Arabic status
- **Kya test/audit hua:** Receipt header, branch contact, invoice/date/customer/cashier, lines, totals, payment rows, cash change, status mapping, English/Arabic labels aur RTL output static review kiya.
- **UI/button status:** Printable receipt bilingual structure present hai; Arabic/English locale mapping cleanly separated hai.
- **Logic/API/backend/DB status:** Receipt posted invoice/workspace snapshot data consume karta hai. Full branch branding fields (logo/social/tax/footer/template/prefix) abhi requirement ke hisab se incomplete hain.
- **Issue/bug:** Arabic `POSTED` status `مرحلة` tha, jiska matlab “stage” hota hai; receipt par invoice status galat meaning dikh raha tha.
- **Root cause:** Arabic status translation mapping me wrong literal value.
- **Fix:** `POSTED` ko `مرحّلة` kiya aur mapping ke paas simple Hinglish developer comment add kiya.
- **Files changed:** `pos/src/features/invoices/PrintableReceipt.tsx`.
- **Verification:** Static code verification done; change display-only hai aur financial logic touch nahi hua.
- **Remaining risk/next step:** Browser print preview me Arabic font/RTL/paper width test karo; full branch receipt branding abhi pending hai. **Runtime/manual verification needed**.

## Batch 01 Production-readiness summary
- **Total audited features:** 10
- **Bugs / material gaps found:** 7 (1 direct display bug + 6 requirement/architecture/operational risks)
- **Bugs fixed safely in this batch:** 1
- **Code fix:** Arabic POS receipt `POSTED` status translation corrected.
- **Pending high risks:** server-side held bills, target/bonus domain, one-branch employee rule migration, product categories, attendance edit history, exact POS lifecycle, full branch receipt branding.
- **Next 10 feature area:** Dashboard, Membership Plans, Membership Subscriptions, Loyalty, Service Packages, Appointments, Inventory/Purchase, Reports, Administration/Branches, Administration/Users & Roles.

## Batch 02 — 31 Aug 2026

### 1) Admin — Dashboard
- **Kya test/audit hua:** branch business-date range, permission-aware cards/actions, refresh state, partial-error handling, KPI cards, 7-day sales chart, appointment list, empty/loading states aur locale output static review kiya.
- **UI/button status:** Shared `AdminPage`, `ActionButton`, `InlineAlert` aur dashboard components use ho rahe hain; refresh/add/view actions permission-based hain.
- **Logic/API/backend/DB status:** `getDashboardSnapshot` operational report, appointments aur low-stock data ko selected branch/date context me load karta hai. Existing implementation audit me sales, tax, discounts, refunds, invoices, top items/employees aur low-stock metrics backend side present hain.
- **Issue/bug:** Sales chart ke report-permission fallback, no-sales empty state aur 7-day total label hard-coded English the; Arabic mode me English text leak hota tha. Saath hi monthly employee target/near-target widgets requirement ke hisab se abhi missing hain kyunki target domain hi absent hai.
- **Root cause:** `SalesChart` ko locale translator pass nahi kiya gaya tha; target cards ka root cause separate missing EmployeeTarget domain hai.
- **Fix:** Safe UI fix kiya: `t` helper `SalesChart` ko pass karke teen hard-coded labels localize kiye; simple Hinglish comment add kiya. Target widgets ko ad-hoc fake data se nahi banaya.
- **Files changed:** `admin/src/features/dashboard/DashboardPage.tsx`.
- **Verification:** Updated source re-read karke static verification passed; calculations/API untouched. Arabic translation keys ka actual rendered text browser me verify karna abhi pending hai.
- **Remaining risk/next step:** Arabic browser pass aur future target-domain implementation ke baad target cards/chart add karna hai. **Runtime/manual verification needed**.

### 2) Admin — Membership Plans
- **Kya test/audit hua:** view/manage permission split, salon-scoped master-management restriction, branch options, search debounce, active/inactive filtering, plan detail loading, add/edit/status actions, busy guards, empty/error states aur plan list output review kiya.
- **UI/button status:** Shared table/filter/button system reuse ho raha hai. Add button active-manageable branches na hone par disabled hai; edit/status busy state me guarded hain.
- **Logic/API/backend/DB status:** Plan options/list/detail/status APIs wired hain; bilingual names, price, validity, discount, branch availability aur operational state list me represented hain.
- **Issue/bug:** Screen ka zyada operator text hard-coded English hai, jabki Admin me locale infrastructure available hai; Arabic mode me inconsistent mixed-language UX ka risk hai.
- **Root cause:** Membership module older/non-localized UI path par bana hai aur `useLocale()` consistently use nahi karta.
- **Fix:** Is batch me poori screen ka mass string migration nahi kiya, kyunki translation dictionary coverage aur visual regression check chahiye.
- **Files changed:** None.
- **Verification:** Static UI inconsistency confirmed from page source.
- **Remaining risk/next step:** Membership Plans ko existing translation helper/dictionary ke through incremental localize karo aur Arabic RTL table/form smoke test karo. **Runtime/manual verification needed**.

### 3) Admin — Membership Subscriptions
- **Kya test/audit hua:** feature structure review me subscription page, create/edit form, cancel dialog, API client aur typed contracts present mile; plan/subscription navigation separation bhi confirm hua.
- **UI/button status:** Dedicated form aur cancel dialog hone se destructive action main list se separate hai; actual busy/confirmation behaviour browser me run proof ke bina final pass nahi maana gaya.
- **Logic/API/backend/DB status:** Membership subscription feature ke separate types/API path present hain; existing requirements audit membership/package additions ko integrated extra scope ke roop me document karta hai.
- **Issue/bug:** Is static pass me koi safe deterministic code defect confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Module structure/API wiring evidence present; transaction behaviour runtime pending.
- **Remaining risk/next step:** New subscription → renewal/update → cancellation → POS/customer benefit eligibility ko real API/DB par test karo, especially duplicate active subscription aur cancellation-after-use edge cases. **Runtime/manual verification needed**.

### 4) Admin — Loyalty
- **Kya test/audit hua:** Loyalty page, movement dialog, reversal dialog, API/types structure aur adjustment/reversal separation review ki.
- **UI/button status:** Movement aur reversal ke dedicated dialogs available hain; destructive reversal ka separate flow UI clarity ke liye sahi pattern hai.
- **Logic/API/backend/DB status:** Loyalty API/types ke dedicated layer hone se page direct transport logic me tightly coupled nahi hai; exact ledger atomicity runtime proof pending hai.
- **Issue/bug:** Is pass me safe deterministic defect confirm nahi hua; main production risk duplicate manual adjustment/reversal ya concurrent balance mutation ka runtime behaviour hai.
- **Root cause:** Static source se DB transaction/idempotency result prove nahi kiya ja sakta.
- **Fix:** No speculative change.
- **Files changed:** None.
- **Verification:** Static structure acceptable.
- **Remaining risk/next step:** Same customer par parallel earn/redeem/manual-adjust/reverse requests ka API integration test aur permission matrix verify karo. **Runtime/manual verification needed**.

### 5) Admin — Service Packages
- **Kya test/audit hua:** Dedicated `servicePackages` Admin feature/page existence, route integration evidence aur requirements audit me POS membership/package additions coverage review ki.
- **UI/button status:** Package management separate feature route ke through organized hai; detailed create/edit/consume interaction browser run ke bina production-pass mark nahi kiya.
- **Logic/API/backend/DB status:** Existing implementation evidence packages ko service-sale flow ke saath integrated batata hai; package consumption/history ka exact transaction proof is run me execute nahi hua.
- **Issue/bug:** Is pass me direct safe bug confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static module presence confirmed.
- **Remaining risk/next step:** Package create/edit/deactivate, branch restriction, entitlement consumption, partial use, expiry aur refund/void ke baad entitlement restoration end-to-end test karo. **Runtime/manual verification needed**.

### 6) Admin — Appointments
- **Kya test/audit hua:** Dedicated large Appointments page, typed appointment model/API layer, dashboard integration, appointment status tone mapping aur permission-aware dashboard actions review kiye.
- **UI/button status:** Dashboard se appointment list/view/add navigation present hai; status badges `CONFIRMED`, `CHECKED_IN`, `IN_SERVICE`, `COMPLETED`, `CANCELLED`, `NO_SHOW` jaise states ko distinguish karte hain.
- **Logic/API/backend/DB status:** Requirements audit appointments ko implemented batata hai; operational dashboard current-branch daily schedule consume karta hai.
- **Issue/bug:** Is pass me deterministic source bug confirm nahi hua; scheduling overlap, stale version conflict aur double status transition runtime risk remain karta hai.
- **Root cause:** Appointment state transition correctness server responses/concurrent actors ke bina static UI se prove nahi hoti.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static integration confirmed.
- **Remaining risk/next step:** Create → confirm → check-in → in-service → complete, cancel/no-show, reschedule overlap aur two-user concurrent edit test karo. **Runtime/manual verification needed**.

### 7) Admin — Inventory / Purchase
- **Kya test/audit hua:** Product/inventory requirements coverage me suppliers, purchase orders, goods receipts, stock ledger, transfer, adjustment, low-stock, valuation, movement aur barcode label flows review kiye.
- **UI/button status:** Dedicated inventory feature exists aur product/inventory/purchase permissions ke through protected access documented hai.
- **Logic/API/backend/DB status:** Requirement audit normalized stock/purchase paths ko implemented batata hai; branch-aware product settings aur stock balances present hain.
- **Issue/bug:** Is pass me safe deterministic UI bug confirm nahi hua; critical production risk goods receipt/transfer/adjustment ke duplicate-submit aur concurrent stock mutation behaviour ka unproven runtime result hai.
- **Root cause:** Inventory correctness DB transaction + concurrency + idempotency proof demand karti hai.
- **Fix:** No speculative financial/stock change.
- **Files changed:** None.
- **Verification:** Static implementation coverage strong hai, runtime transactional proof pending.
- **Remaining risk/next step:** Same PO double receive, concurrent transfer/adjustment, negative-stock policy aur rollback-on-failure integration tests run karo. **Runtime/manual verification needed**.

### 8) Admin — Reports
- **Kya test/audit hua:** Reports feature/API/types existence aur requirements audit ke 29 report definitions, date/branch filtering, paging, CSV export, sales/finance/appointments/services/customers/employees/inventory groups review kiye.
- **UI/button status:** Dashboard se Full report navigation permission-aware hai; dedicated Reports page present hai.
- **Logic/API/backend/DB status:** Key sales, branch, tax, discount, refund, payment, service/product, employee, attendance aur commission reports implemented documented hain.
- **Issue/bug:** Dedicated employee target-achievement/bonus report aur user-facing audit report missing hain.
- **Root cause:** Target/bonus domain absent hai aur Admin audit-log viewer/reporting flow implement nahi hua.
- **Fix:** Fake/derived report rows add nahi kiye; required source domains ke bina report banana unsafe/incorrect hota.
- **Files changed:** None.
- **Verification:** Requirement gap confirmed by implementation audit.
- **Remaining risk/next step:** Target domain ke baad target/bonus report add karo; general `AuditLog` persistence ko filtered Admin report/view/export se expose karo. **Runtime/manual verification needed**.

### 9) Administration — Branches
- **Kya test/audit hua:** Administration feature structure me Branch Administration, branch override settings, tax/settings panels aur requirement audit me branch CRUD/isolation/pricing/authorized branch switching review kiya.
- **UI/button status:** Dedicated `BranchAdministrationPanel` aur related settings panels present hain; branch management generic monolithic page me buried nahi hai.
- **Logic/API/backend/DB status:** Branch code/name/contact/address/timezone/status/currency/tax aur branch-aware records implemented documented hain.
- **Issue/bug:** Full receipt branding fields—branch logo, social/website, tax registration, footer, paper size/template, explicit invoice prefix—abhi incomplete hain. Existing audit me duplicate branch names par selector truncation/disambiguation UX issue bhi noted hai.
- **Root cause:** Branch operational settings aur immutable receipt-branding requirement fully unify nahi hue.
- **Fix:** Schema/migration/receipt-history impact ki wajah se ad-hoc fields add nahi kiye.
- **Files changed:** None.
- **Verification:** Functional gap confirmed by requirement audit.
- **Remaining risk/next step:** Branding model + invoice branding snapshot design karo; duplicate branch names ke selector UX ko browser screenshots ke saath polish karo. **Runtime/manual verification needed**.

### 10) Administration — Users & Roles
- **Kya test/audit hua:** Dedicated User/Role administration panels, role/permission model, authorized branches, route/API permission checks aur auth-session behaviour requirement audit se review kiya.
- **UI/button status:** Users aur Roles ke separate administration panels present hain; access RBAC based hai, hard-coded role-only approach nahi.
- **Logic/API/backend/DB status:** Hashed password/JWT, roles, permissions, branch assignments aur permission policies implemented hain. Token validation current permissions refresh karta hai.
- **Issue/bug:** Role/user-type/branch changes ke baad session invalidation fully hardened prove nahi hai; audit document ke mutabik stale claims ka risk bacha hai aur auth-version integration coverage missing hai.
- **Root cause:** Token/session validation all identity-changing claims/version transitions ko end-to-end assert nahi karta.
- **Fix:** Authentication contract ko bina integration tests ke change nahi kiya.
- **Files changed:** None.
- **Verification:** Security hardening gap documented; exploit/runtime proof nahi kiya gaya.
- **Remaining risk/next step:** User disable, role removal, branch access removal aur permission downgrade ke active-session tests add/run karo; auth-version migration consistency bhi separately fix/verify karni hai. **Runtime/manual verification needed**.

## Batch 02 Production-readiness summary
- **Batch audited features:** 10
- **Cumulative audited features:** 20
- **Bugs / material gaps found in this batch:** 5 (Dashboard Arabic localization leak, Membership localization inconsistency, missing target/audit reports, incomplete branch receipt branding/branch selector UX, session invalidation hardening gap)
- **Bugs fixed safely in this batch:** 1
- **Code fix:** Dashboard sales fallback/empty/summary text existing locale helper se localize kiya.
- **Pending high risks:** target/bonus domain, membership Arabic UX, loyalty/inventory concurrency proof, package entitlement lifecycle, appointment concurrent transitions, missing audit report/viewer, branch receipt branding, auth/session invalidation.
- **Next 10 feature area:** Administration Settings/Foundation, Tax Settings, Booking Policies, Notification Templates, Customer Signup Settings, POS Invoice Management, POS Void/Refund, POS Customer Search/Create, POS Employee Attribution, POS Discounts/Price Override.

## Batch 03 — 31 Aug 2026

### 1) Administration — Settings / Foundation
- **Kya test/audit hua:** Foundation tabs, refresh behaviour, overview loading/error state, branch/booking/signup/tax/notification composition aur backend overview permission policy static review ki.
- **UI/button status:** Existing `FormCard`, `PageTabs`, `ActionButton` aur `InlineAlert` reuse ho rahe hain; refresh loading state guarded hai aur feature-specific panels isolated hain.
- **Logic/API/backend/DB status:** Frontend `/api/administration/foundation-settings/` overview consume karta hai. Backend overview endpoint `BranchSettingsManage`, `TaxManage` aur `NotificationTemplatesManage` teenon claims ek saath demand karta hai, jabki write endpoints feature-wise alag permission enforce karte hain.
- **Issue/bug:** Split-permission admin role ke liye overview 403 ho sakta hai aur allowed sub-feature bhi UI me load nahi hoga. Ye permission-model mismatch risk hai.
- **Root cause:** Aggregate overview endpoint all-or-nothing authorization use karta hai, lekin mutation endpoints granular RBAC use karte hain.
- **Fix:** Authorization contract ko bina role/UAT proof ke relax nahi kiya; data exposure boundaries change ho sakti hain.
- **Files changed:** None.
- **Verification:** Static policy mismatch confirmed; affected real roles ka proof pending hai.
- **Remaining risk/next step:** Role matrix se verify karo ki koi user partial foundation permissions rakhta hai ya nahi. Agar rakhta hai to permission-aware overview DTO ya separate read endpoints design karo. **Runtime/manual verification needed**.

### 2) Administration — Tax Settings
- **Kya test/audit hua:** scheme/component/rate create-edit-status flows, effective date validation, branch scope, percentage/order bounds, inactive context guard, version-number concurrency aur API contracts review kiye.
- **UI/button status:** Shared tables/forms/save bars use ho rahe hain; busy guard + confirmation status actions present hain. Invalid enabled rate context ke liye visible alert hai.
- **Logic/API/backend/DB status:** Tax CRUD `/tax/schemes`, `/tax/components`, `/tax/rates` endpoints se wired hai aur backend dedicated `TaxManage` permission enforce karta hai. Update payloads version number carry karte hain.
- **Issue/bug:** Is static pass me safe deterministic tax-calculation defect confirm nahi hua. Main risk overlapping effective-dated rates aur simultaneous edits ka runtime conflict behaviour hai.
- **Root cause:** Static UI/source se DB overlap constraint aur final POS runtime tax resolution prove nahi hota.
- **Fix:** No speculative financial/tax change.
- **Files changed:** None.
- **Verification:** Frontend validation/API wiring static pass; transactional/effective-date proof pending.
- **Remaining risk/next step:** Same component/scope par overlapping effective dates, branch deactivate + enabled rate, tax-inclusive/exclusive rounding aur concurrent version conflict integration test karo. **Runtime/manual verification needed**.

### 3) Administration — Booking Policies
- **Kya test/audit hua:** branch selector, online enable, staff-selection mode, any-staff rule, payment/deposit combination, notice windows, advance days, confirmation, coupons/loyalty aur save busy state audit kiya.
- **UI/button status:** Policy form branch-scoped hai; invalid combinations visible alert aur disabled save ke through blocked hain.
- **Logic/API/backend/DB status:** `updateBookingPolicy` branch endpoint ko full typed policy bhejta hai; backend `BranchSettingsManage` permission enforce karta hai.
- **Issue/bug:** Is pass me deterministic UI/backend contract bug confirm nahi hua. Booking policy change ka actual customer booking eligibility/scheduling enforcement runtime proof pending hai.
- **Root cause:** Admin setting save aur customer booking engine consumption alag runtime paths hain.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static validation and endpoint wiring passed.
- **Remaining risk/next step:** Deposit + PAY_AT_SALON invalid combinations, hidden staff mode, notice boundary minute, timezone/day rollover aur disabled online booking ko real customer flow par test karo. **Runtime/manual verification needed**.

### 4) Administration — Notification Templates
- **Kya test/audit hua:** salon/branch scope, enabled language restriction, active branch restriction, WhatsApp/SMS/PUSH channel, subject/banner/body fields, status toggle, optimistic version and provider-boundary messaging audit ki.
- **UI/button status:** Existing admin editor/table/image upload/save bar components reuse ho rahe hain; inactive language/branch edits ke liye visible guidance hai.
- **Logic/API/backend/DB status:** Create/update/status endpoints dedicated `NotificationTemplatesManage` permission use karte hain. Template code/body validation frontend me present hai; provider delivery intentionally separate boundary hai.
- **Issue/bug:** Live provider dispatch/placeholder validation static admin editor se guaranteed nahi hai; malformed unsupported placeholders production delivery me fail kar sakte hain.
- **Root cause:** Template editor stable-placeholder convention mention karta hai, lekin dispatcher/provider schema validation is screen par enforce nahi hoti.
- **Fix:** Provider contract ke bina arbitrary placeholder parser add nahi kiya.
- **Files changed:** None.
- **Verification:** Template CRUD wiring static pass; live channel delivery unverified.
- **Remaining risk/next step:** Approved placeholder catalog, preview/test-send and provider response handling add/test karo. **Runtime/manual verification needed**.

### 5) Administration — Customer Signup Settings
- **Kya test/audit hua:** initial loading, API failure, OTP/activation-code switches, minimum-one-method validation, save state aur backend get/update endpoints review kiye.
- **UI/button status:** Save guard already present tha, lekin initial GET failure par screen dead-end thi aur user ke paas retry action nahi tha.
- **Logic/API/backend/DB status:** `/customer-signup` GET/PUT `BranchSettingsManage` permission se protected hain. Updated UI stale async response ko current retry/token state overwrite karne se guard karti hai.
- **Issue/bug:** Load failure ke baad retry button missing tha; token/retry change ke baad old request resolve ho kar newer state overwrite kar sakti thi.
- **Root cause:** Load effect me active-request guard aur reload trigger nahi tha.
- **Fix:** `Try again` action, clean reload state aur stale-response guard add kiya. Relevant async behaviour ke paas simple Hinglish developer comment add kiya.
- **Files changed:** `admin/src/features/administration/CustomerSignupSettingsPanel.tsx`.
- **Verification:** Updated `development` source re-read karke static verification passed; save contract untouched.
- **Remaining risk/next step:** Browser me failed GET → retry success, token refresh during load aur both signup methods disable validation test karo. **Runtime/manual verification needed**.

### 6) POS — Invoice Management
- **Kya test/audit hua:** invoice history open/close, date/search filters, pagination, list/detail request sequencing, branch reset, detail selection, receipt/reprint, loading/error/empty state and permissions audit kiye.
- **UI/button status:** Modal focus trap, Escape behaviour, body-scroll lock, bilingual copy, refresh/search/date controls and selected-detail panel present hain.
- **Logic/API/backend/DB status:** `/api/pos/invoices` list and `/api/pos/invoices/{id}` detail endpoints `pos.view` permission se protected hain. UI request-sequence refs stale list/detail responses ko ignore karne ke liye use karta hai.
- **Issue/bug:** Is static pass me deterministic invoice-history defect confirm nahi hua. Search/date paging and branch switch race browser execution ke bina fully prove nahi hue.
- **Root cause:** UI has defensive sequencing but actual network timing/server paging needs runtime test.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static request-state and permission wiring acceptable.
- **Remaining risk/next step:** Slow list + fast branch switch, date range edge, page > totalPages after search, invoice reprint and Arabic modal keyboard navigation smoke test karo. **Runtime/manual verification needed**.

### 7) POS — Void / Refund
- **Kya test/audit hua:** refund/void permissions, posted-only eligibility, reason requirement, return quantities, membership/package full-return rule, non-cash refund reference, payment-method mapping and destructive action states audit kiye.
- **UI/button status:** Refund and void separate modes hain; processing guard, validation messages and bilingual confirmations present hain.
- **Logic/API/backend/DB status:** Backend `/api/pos/returns` requires `pos.view + pos.refund`; `/api/pos/invoices/{id}/void` requires `pos.view + pos.void`. UI workspace capability flags ke saath permission claims bhi check karta hai.
- **Issue/bug:** Existing UI earlier partial refund ke baad further partial return ko explicitly unsupported batata hai. Ye operator limitation/production workflow gap hai, direct calculation bug nahi.
- **Root cause:** Current return screen single prior-refund-safe workflow tak limited hai; cumulative remaining-return calculation UI me generalized nahi hai.
- **Fix:** Financial return logic ko runtime ledger proof ke bina expand nahi kiya.
- **Files changed:** None.
- **Verification:** Permission and frontend validation static pass; atomic ledger/stock restoration proof pending.
- **Remaining risk/next step:** Partial refund → second valid return, non-cash reference, full void after payment, stock restock/damaged disposition, membership/package entitlement restoration and duplicate-submit idempotency integration test karo. **Runtime/manual verification needed**.

### 8) POS — Customer Search / Create
- **Kya test/audit hua:** 2-character search debounce/cancel, active customer filtering, selected-customer state, new-customer modal, permission guard, required name/mobile, optional WhatsApp/email/gender/DOB/notes and create-select flow audit kiye.
- **UI/button status:** Search loading/error/empty states present hain; create modal bilingual hai, submit lock use karta hai aur current bill छोड़े bina customer create/select karta hai.
- **Logic/API/backend/DB status:** POS search active customers tak scope hota hai; backend salon/branch access enforce karta hai. New customer `/api/customers` POST normal customer management endpoint use karta hai aur field errors UI me map hote hain.
- **Issue/bug:** Is pass me safe deterministic customer create/search bug confirm nahi hua. Duplicate normalized mobile and permission mismatch ka actual server response browser se verify karna baaki hai.
- **Root cause:** Duplicate/mobile normalization source backend-driven hai aur static modal code se final behaviour prove nahi hota.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static search/create wiring passed.
- **Remaining risk/next step:** Existing mobile duplicate create, Arabic/English names, invalid phone/email, customer permission denied, slow search cancellation and create-then-benefit-load test karo. **Runtime/manual verification needed**.

### 9) POS — Employee Attribution
- **Kya test/audit hua:** branch-scoped employee load, active/bookable filtering, service skill filtering, unassigned state, line-level employee selection and sale request attribution mapping review ki.
- **UI/button status:** Employee selector sirf service line par dikh raha hai; eligible staff list branch/bookable/skill context se filter hoti hai.
- **Logic/API/backend/DB status:** Backend employees query active branch assignment, employee active/bookable and active/bookable service skills filter karta hai. Sale request service line par selected employee ko primary attribution ke roop me send karta hai.
- **Issue/bug:** Skill-less active employee current UI rule me every service ke liye eligible ban sakta hai because `activeSkills.length === 0` ko universal eligibility maana gaya hai. Ye business-rule ambiguity hai, deterministic defect tabhi hai jab no-skill employee ko service assign nahi hona chahiye.
- **Root cause:** Empty skill list ka semantic `all services` vs `no services` requirements me runtime/UAT se lock nahi hua.
- **Fix:** Business rule confirm kiye bina eligibility condition flip nahi ki.
- **Files changed:** None.
- **Verification:** Static frontend/backend filtering path confirmed.
- **Remaining risk/next step:** No-skill employee expected behaviour lock karo; wrong-branch employee, deactivated skill, appointment-assigned employee and concurrent employee status change ke against quote/post test karo. **Runtime/manual verification needed**.

### 10) POS — Discounts / Price Override
- **Kya test/audit hua:** invoice discount, line discount, percentage/amount validation, required reasons, line price override, adjustment permission, quote recalculation and sale payload mapping audit kiye.
- **UI/button status:** Adjustment controls permission-gated hain; invalid values/reason errors quote/payment ko block karte hain. Price override drawer existing POS design reuse karta hai.
- **Logic/API/backend/DB status:** Quote/post request line override amount + reason and invoice/line discounts structured payload me bhejte hain; final totals backend quote/sale path se authoritative rahte hain.
- **Issue/bug:** Price-override reason input ka placeholder discount-reason translation reuse karta hai, isliye operator ko semantic hint thoda misleading milta hai. Financial calculation defect confirm nahi hua.
- **Root cause:** UI copy key reuse hua, dedicated price-override reason label/copy nahi hai.
- **Fix:** Large checkout file ko sirf cosmetic placeholder ke liye blindly replace nahi kiya; next UI localization/polish pass me dedicated bilingual copy key add karna safer hai.
- **Files changed:** None.
- **Verification:** Validation/payload static pass; final authorization/totals runtime pending.
- **Remaining risk/next step:** 100% discount, discount > subtotal, zero/negative override, override equal catalog price, permission-denied quote/post and rounding combinations integration test karo. **Runtime/manual verification needed**.

## Batch 03 Production-readiness summary
- **Batch audited features:** 10
- **Cumulative audited features:** 30
- **Bugs / material gaps found in this batch:** 6 (foundation permission aggregation risk, notification placeholder/provider validation gap, customer-signup retry/stale-response bug, repeat partial-refund limitation, employee skill-empty ambiguity, price-override copy polish gap)
- **Bugs fixed safely in this batch:** 1
- **Code fix:** Customer Signup Settings me failed-load retry + stale async response guard add kiya.
- **Pending high risks:** partial foundation RBAC compatibility, live notification provider/placeholder validation, refund/void idempotency + repeat partial returns, employee skill eligibility rule, POS financial/stock runtime proof.
- **Next 10 feature area:** Administration Payment Methods, Administration Languages/RTL, Branch Override Settings, POS Payment Methods/Split Payment, POS Cash Tender/Change, POS Register/Workspace Access, POS Appointment Attach/Billing, POS Membership Benefits, POS Package Benefits, POS Held Bill full-state restore.
