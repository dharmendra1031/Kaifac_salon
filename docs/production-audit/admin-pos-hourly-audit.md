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
