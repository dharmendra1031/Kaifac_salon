# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Deep rule: har run me exactly 10 production scenarios audit honge. Har scenario me UI/button, frontend state/validation, API/backend/DB, permission/session/branch change, stale state/async race, retry/idempotency, concurrency, lifecycle aur business invariant cross-feature context ke saath dekha jayega. Static source proof runtime proof nahi hai; jahan live browser/API/DB evidence nahi hai wahan `Runtime/manual verification needed` rahega.

## Audit history index
- **Batch 01–04 detailed history:** commit `3f36bec15d1adecde84127fd2425eea2822f5e01`.
- **Batch 05:** `84a2486a00c5d7bae39e6174b4744d7668ba37ba`.
- **Batch 06:** `6a997901c297455f52255364f797d7e26723f6d7`.
- **Batch 07:** `1c701501300a3e3b024a40ea71a01515e1bbf564`.
- **Batch 08:** `c431e3fe4bc6e4d43ba514b55017c303f2287607`.
- **Deep Production Bug Hunt 01:** `29c1d9687ed9456ddf024a4775ef42bf5117b695`.
- **Deep Production Bug Hunt 02:** `3ffc58134f6050112ac9d7fa07b805eb90a0d5da`.
- **Deep Production Bug Hunt 03:** prior immutable `development` revision.
- **Deep Production Bug Hunt 04:** `44d683dd7d8200b5c0f5ce88e33112e292c490de`.
- **Deep Production Bug Hunt 05:** `4335896023b6b1a82951c15f7a718d7e8437b35a`.
- **Deep Production Bug Hunt 06:** `a2008f6d7e703c26f248e5bc3124c54865e3776f`.
- **Deep Production Bug Hunt 07:** `2360812aeffdbeba3aead645170282c68a21a986`.
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 08 — 31 Aug 2026

### 1) Split payment → 2/3-decimal currency rounding → Complete → receipt/refund
- **Scenario/feature chain:** Cart → Quote → CASH/CARD/UPI/KNET split → Use remaining → payment review → Complete → invoice payments → receipt → later refund.
- **Kya test hua:** amount input step, frontend currency rounding, exact payment-total equality, backend decimal validation, payment-method availability, retry/idempotency, 400/409/500/timeout aur 2/3-decimal money invariants trace kiye.
- **UI/button status:** `Use remaining` selected currency digits par round karta hai; payment review tabhi open hota hai jab rounded split total bill total ke equal ho aur har row valid ho.
- **Logic/API/backend/DB status:** Backend har payment amount ko branch currency precision se validate karta hai aur `PosMoney.Currency(sum) == grandTotal` exact enforce karta hai. Invoice/payment posting same serializable sale transaction me hai.
- **Issue/bug:** **No deterministic split under/over-payment bypass found.** Browser me manual over-precision aaye bhi to backend reject karta hai.
- **Root cause:** N/A; frontend convenience aur backend financial authority aligned hain.
- **Fix:** None required; financial semantics unchanged.
- **Files changed:** audit log only.
- **Verification status:** Static money contract passed; INR 2-digit + KWD 3-digit split permutations, 400/409/500/timeout retry **Runtime/manual verification needed**.
- **Remaining risk/next step:** 3-way split with repeating fractions aur refund allocation exact DB totals se assert karo.

### 2) Cash tender/change → quote ke baad Admin price change → Complete rollback
- **Scenario/feature chain:** Product/service quote → cash amount/tender enter → Admin price/availability change → payment review remains open → Complete → fresh pricing → payment validation → invoice/stock.
- **Kya test hua:** stale quote/payment state, cash tender >= cash amount, change formula, complete-time repricing, payment-total mismatch, transaction rollback, retry/idempotency aur two-terminal price/stock interaction trace ki.
- **UI/button status:** Local draft edit quote/payments reset karta hai; remote Admin price change push-based modal close nahi karti. Cash change UI current payment draft se calculate hota hai.
- **Logic/API/backend/DB status:** Complete fresh `PriceAsync` chalata hai, phir new grand total ke against payments validate karta hai. Mismatch par invoice/payment/stock writes se pehle conflict hota hai. Stored cash change `tender - amount` hai aur backend precision validate karta hai.
- **Issue/bug:** **No stale-price financial commit bypass found.** Stale payment-review UX fail/requote demand kar sakta hai.
- **Root cause:** Remote master-data change cached quote ko proactively invalidate nahi karta; backend final authority hai.
- **Fix:** No blind auto-refresh/payment mutation; runtime UX proof ke bina financial behavior change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Static rollback path passed; price change while modal open, last-unit stock race, 409/500/timeout **Runtime/manual verification needed**.
- **Remaining risk/next step:** Failure ke baad user ko refreshed total/tender re-entry clearly milti hai ya nahi browser me verify karo.

### 3) Sale permission revoke → request starts → SaveChanges boundary
- **Scenario/feature chain:** Payment review → cashier has `pos.create_sale` → Admin revokes role/branch permission → submit/in-flight transaction → invoice/payment/stock/audit.
- **Kya test hua:** frontend cached button permission, request-start access snapshot, backend `EnsureSaleCreatable`, serializable transaction, permission change timing, 401/403/409, idempotency and dirty payment state trace ki.
- **UI/button status:** Remote permission change push se payment modal/button instantly update nahi hota. New request backend permission authority par depend karta hai.
- **Logic/API/backend/DB status:** `CompleteAsync` transaction se pehle current access resolve/check karta hai, lekin transaction start hone ke baad SaveChanges boundary par permission re-read nahi karta.
- **Issue/bug:** **Confirmed auth timing risk:** request-start check ke baad revoke hone ka micro-window source me open hai.
- **Root cause:** Authorization request-scoped snapshot hai, transaction-scoped lock/re-read nahi.
- **Fix:** Auth semantics blindly change nahi ki; mid-transaction revoke cancel karna ya request-start authorization honor karna product/security contract hai.
- **Files changed:** audit log only.
- **Verification status:** Normal revoke-before-submit safe; exact before-request / after-access-check / before-SaveChanges barrier **Runtime/manual verification needed**.
- **Remaining risk/next step:** Security policy approve karke barrier test se expected winner define karo.

### 4) Appointment service cancel/edit → POS Complete boundary → appointment/invoice consistency
- **Scenario/feature chain:** Checked-in/in-service appointment → POS attached services → payment review → Admin service cancel/edit → Complete → invoice lines → appointment completion/history.
- **Kya test hua:** fresh appointment reload, allowed status/date/customer/service matching, cancelled-service exclusion, employee mapping, serializable transaction, concurrent Admin edit and 409/concurrency path trace ki.
- **UI/button status:** Payment modal stale service list temporarily dikha sakti hai; remote Admin edit push nahi hai.
- **Logic/API/backend/DB status:** `PriceAsync` fresh appointment graph reload karta hai and POS lines authoritative non-cancelled appointment services se match honi chahiye. Same sale transaction appointment ko completed karta hai.
- **Issue/bug:** **No static stale-service completion bypass found.** Exact cancel-after-read race database locking/concurrency behavior par depend karti hai.
- **Root cause:** Two writers same appointment/service lifecycle ko overlap kar sakte hain.
- **Fix:** Appointment business policy blindly change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source guards passed; cancel/edit at three barrier points, zero partial invoice/payment/appointment writes **Runtime/manual verification needed**.
- **Remaining risk/next step:** Admin cancel-first aur POS-complete-first order dono live run karo.

### 5) Same customer → simultaneous membership/package purchase → benefit lifecycle
- **Scenario/feature chain:** Customer → terminal A/B same membership/package → Quote → Complete concurrently → subscription/package rows → invoice → customer benefits.
- **Kya test hua:** saved-customer requirement, fresh plan/package checks, membership previous-expiry chaining, package balance opening transactions, idempotency, serializable transaction and two-terminal concurrency trace ki.
- **UI/button status:** Dono terminals valid stale customer/benefit view se purchase initiate kar sakte hain; cross-terminal authority backend transaction hai.
- **Logic/API/backend/DB status:** Membership posting latest active subscription read karke renewal start calculate karta hai; package purchase separate package/balance rows banata hai. Complete serializable hai and all benefit writes invoice transaction ke saath commit hote hain.
- **Issue/bug:** **No deterministic partial benefit write found**, lekin same-plan simultaneous renewal me range-lock/deadlock/winner behavior live prove nahi hua; multiple package purchase allowed/forbidden policy bhi explicit nahi hai.
- **Root cause:** Concurrency outcome DB isolation + product benefit policy par depend karta hai.
- **Fix:** Unique constraint/duplicate blocking blindly add nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Transaction boundary source pass; same-plan membership + same-package two-terminal barrier **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** Decide karo duplicate same-day package purchase valid hai ya confirmation/block chahiye.

### 6) Inventory adjustment/transfer → same product return restock → stock ledger consistency
- **Scenario/feature chain:** Posted product sale → refund with RESTOCK → same time Admin inventory adjustment/transfer/receipt → stock balance → movement ledger → reports/audit.
- **Kya test hua:** refund transaction, restock quantity/disposition, stock posting idempotency, immutable stock history, concurrent inventory writer and rollback/conflict expectations trace ki.
- **UI/button status:** Refund form restock disposition/quantity capture karta hai; second Admin inventory action independent screen/request se aa sakta hai.
- **Logic/API/backend/DB status:** Return financial/stock work transaction me hota hai and stock movements immutable hain. Inventory subsystem bhi ledger-based hai; exact same-balance concurrent update winner/lock behavior runtime DB proof maangta hai.
- **Issue/bug:** **No static lost-ledger mutation path found; real same-product write contention unproven.**
- **Root cause:** Separate transactional workflows shared stock balance par converge karte hain.
- **Fix:** Financial/stock locking strategy runtime proof bina alter nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Ledger immutability/source transaction passed; adjustment-vs-restock and transfer-vs-restock barriers **Runtime/manual verification needed**.
- **Remaining risk/next step:** Exactly one final balance = opening + all posted movements assert karo; deadlock retry outcome bhi verify karo.

### 7) Held bill → off-page item + saved customer/appointment/employee/adjustment → restore
- **Scenario/feature chain:** Customer/appointment → off-page service/product/membership/package → employee/discount/override → Hold bill → reload/another action → Restore → Quote → payment.
- **Kya test hua:** localStorage held payload, active draft schema, off-page catalog metadata, restore overwrite confirmation, customer/appointment/employee/line-adjustment state, branch isolation and stale master-data reconciliation trace ki.
- **UI/button status:** Hold/Restore branch-scoped list and replace confirmation work karte hain; off-page cart line itself sanitized draft me survive karti hai.
- **Logic/API/backend/DB status:** Held payload only `PosSaleDraft` persist karta hai: branch, guest fields, notes, lines, invoice discount. Saved customer ID, appointment ID, line employee, line discounts/price overrides checkout-local state hain aur restore me persist nahi hote.
- **Issue/bug:** **Confirmed material held-bill context-loss bug:** membership/package saved-customer bill restore ke baad customer identity lose kar sakta hai; appointment/employee/line adjustment context bhi drop hota hai.
- **Root cause:** Hold contract cart draft ko persist karta hai, full checkout business context ko nahi.
- **Fix:** Partial hack nahi ki; versioned held-sale context + backward migration/validation contract define karna zaroori hai.
- **Files changed:** audit log only.
- **Verification status:** Source mismatch confirmed; real legacy held records and restore-to-complete **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** `HeldSaleContext v2` fields/validation define karke customer, appointment, employees, line discounts/overrides atomically persist/restore karo.

### 8) Refund/Void → historical receipt reprint → localized status + original cashier
- **Scenario/feature chain:** Sale by cashier A → refund/void → invoice detail refresh → cashier B opens history → Reprint → localized status/payment/refund → audit.
- **Kya test hua:** refund/void success response, detail status/refunded amount, status localization EN/AR/HI, payment snapshots, historical cashier source, current session change and branch identity dependency trace ki.
- **UI/button status:** Receipt localized POSTED/VOIDED/PAID/PARTIALLY_REFUNDED/REFUNDED statuses and refunded amount render karti hai. Reprint current invoice detail use karta hai.
- **Logic/API/backend/DB status:** Invoice already `CreatedByUserId` store karta hai and `AppUsers.FullName` available hai. Detail API ab original creator name return karta hai; receipt current operator ke bajay original cashier prefer karti hai.
- **Issue/bug:** **Fixed:** historical reprint cashier B ka naam dikha sakta tha jab original sale cashier A tha. Separate known gap: salon/branch/address/legal-tax identity abhi current workspace se aati hai.
- **Root cause:** Receipt ko current session `cashierName` prop mil raha tha; invoice detail creator name expose nahi karta tha.
- **Fix:** `PosInvoiceSummaryResult.CashierName`, `PosInvoiceReader` creator lookup, receipt original-cashier fallback added. DB schema change nahi hua.
- **Files changed:** `backend/src/Salon.Application/Features/Pos/PosContracts.cs`, `backend/src/Salon.Infrastructure/Features/Pos/PosInvoiceReader.cs`, `pos/src/features/invoices/PrintableReceipt.tsx`, audit log.
- **Verification status:** Static API→DB→UI trace passed; cashier rename/deactivate, old invoice fallback, EN/AR/HI print and refund/void reprint **Runtime/manual verification needed**.
- **Remaining risk/next step:** Legal business identity snapshot remains separate approved data-model task.

### 9) Report/export read → refund transaction commits concurrently → no partial financial view
- **Scenario/feature chain:** D1 sale → Admin/POS report/export read → D2 refund transaction starts → payment/return/stock/audit commit → report read completes/reloads.
- **Kya test hua:** refund transaction atomicity, invoice refunded/status updates, payment refund, stock reversal, report concurrent read, retry/idempotency, 500/timeout and accounting date semantics trace ki.
- **UI/button status:** Reports/exports read persisted DB state; no client partial refund object should be authoritative before API success.
- **Logic/API/backend/DB status:** Refund related writes same DB transaction me commit hote hain, so source intent pre-commit or post-commit visibility hai, not half-written return/payment/stock. Exact report isolation snapshot behavior runtime DB setting par depend karta hai.
- **Issue/bug:** **No static partial-commit report path found.** Known policy gap remains: late refund original sale date restate kare ya refund activity date adjustment dikhaye.
- **Root cause:** Atomic transaction solves write consistency, accounting presentation policy alag concern hai.
- **Fix:** Report/tax semantics finance approval bina change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Transaction source pass; long-running export during commit, deadlock/timeout and closed-period expected figures **Runtime/manual verification needed**.
- **Remaining risk/next step:** Finance-approved gross-sale, refund-activity, net-sale, tax-adjustment metrics lock karo.

### 10) Branch switch → catalog search + dirty payment + in-flight Complete response
- **Scenario/feature chain:** Branch A dirty cart/payment → server catalog search in-flight → Confirm sale request starts → user branch switch → Branch B workspace → late A search/sale response.
- **Kya test hua:** branch confirmation, search AbortController/sequence, draft reset, quote/payment reset, complete submit lock, branch selector state, response ownership, session change and DB commit semantics trace ki.
- **UI/button status:** Search request branch/token changes par abort/latest-sequence protected hai. Dirty draft branch switch confirmation exists. Branch selector `isSwitchingBranch` se disable hota hai, lekin source me `isCompleting` ke dauran branch switch explicitly blocked nahi hai.
- **Logic/API/backend/DB status:** Sale request payload Branch A bind karta hai and backend A authority/transaction follow karega. Branch B switch old sale request ko server par cancel nahi karta; late success client state me `completedInvoice` set kar sakta hai.
- **Issue/bug:** **Confirmed material async lifecycle risk:** in-flight successful Branch A sale ke baad UI Branch B workspace context ke saath completed receipt/state dikha sakta hai if switch overlaps completion.
- **Root cause:** Catalog requests have latest-request ownership, but sale-completion response branch/session ownership token se guarded nahi hai and branch switch is not gated by `isCompleting`.
- **Fix:** Large checkout lifecycle ko partial blind patch nahi kiya; safe contract should block branch switch while completion pending and/or ignore late response only after reconciling committed invoice.
- **Files changed:** audit log only.
- **Verification status:** Static race confirmed; commit-before-switch/commit-after-switch/timeout then retry **Runtime/manual verification needed**.
- **Remaining risk/next step:** Response ownership + committed-sale recovery design implement karo, then two-branch browser test run karo.

## Deep Production Bug Hunt 08 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 80
- **Total audit units cumulative:** 160
- **Bugs/material gaps found/revalidated:** original cashier reprint bug; held-bill full-context loss; in-flight Branch A complete vs Branch B switch race; in-flight permission-revoke micro-window; live membership/stock concurrency still unproven.
- **Safe bugs fixed in code this batch:** 1 — historical receipt now original invoice creator/cashier prefer karti hai without DB migration.
- **Code commits this run:** `78157759a0b8d55737f6b53bb279aa00f9bae8c3`, `a196d57784ccd9879338b22d10c8905b57380a98`, `5468c2ba91aadf5b5ab89922d6611903b472e0ea`.
- **Focused regression tests added:** 0 — repository me Application unit test project hai, lekin DB-backed `PosInvoiceReader` Infrastructure integration harness source me nahi mila; fake DB test infrastructure introduce nahi ki.
- **Verification:** API/DB/UI source trace and scoped diffs statically verified. Build/lint/Playwright, live DB barriers and fault injection **Runtime/manual verification needed**.
- **Pending highest risks:** held-bill full business-context persistence/versioning; branch switch during in-flight complete; permission revoke transaction boundary; immutable branch/salon/legal-tax receipt identity; register/cash-close lifecycle; late-refund tax/report policy; provider refund reconciliation; live multi-terminal stock/benefit contention.
- **Next 10 deep scenario areas:** held-bill v2 context/version migration; complete-sale branch/session response ownership; payment modal permission refresh after role change; same idempotency key from two terminals with identical payload; same-plan membership renewal DB barrier; return restock vs transfer shipment/receipt barrier; cashier rename/deactivate historical receipt behavior; immutable receipt legal-identity snapshot contract; paginated report/export snapshot consistency during writes; register-close expected-cash formula and ownership contract.
