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
- **Deep Production Bug Hunt 08:** `aa4e4c1816079aa9fa3958b44770bcd9187e8232`.
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 09 — 31 Aug 2026

### 1) Held bill v2 context/version migration → legacy restore → quote/payment
- **Scenario/feature chain:** Customer/appointment → service/product/membership/package → employee + line discount/override → Hold → app reload/version upgrade → Restore → Quote → Complete.
- **Kya test hua:** held localStorage key, payload shape, branch isolation, legacy parse, active draft sanitize, customer/appointment/employee/line adjustment ownership, stale catalog, retry and restore-after-upgrade flow trace ki.
- **UI/button status:** Hold/Restore list branch-scoped hai aur replace confirmation hai, lekin held record me schema version/migration indicator nahi hai.
- **Logic/API/backend/DB status:** `HeldBill` sirf `draft: PosSaleDraft` persist karta hai. Saved customer ID, appointment ID, employee map, line discounts/overrides checkout-local state hain; DB ko restore tak koi authoritative context nahi milta.
- **Issue/bug:** **Confirmed material gap:** existing held payload versionless aur incomplete hai; future v2 fields add karne par deterministic migration contract bhi nahi hai.
- **Root cause:** Hold feature cart draft ko business transaction context samajh raha hai.
- **Fix:** Blind partial persistence nahi ki. Versioned `HeldSaleContext` + legacy migration + stale-entity validation contract required.
- **Files changed:** audit log only.
- **Verification status:** Static payload mismatch confirmed; legacy v1 fixture → v2 restore → complete **Runtime/manual verification needed**.
- **Remaining risk/next step:** Customer identity, appointment, employees, line discounts/overrides ko versioned atomic held context me define karo.

### 2) Complete sale → branch/session switch → late success/timeout response ownership
- **Scenario/feature chain:** Branch A quote/payment review → Complete starts → branch/session changes → Branch B workspace → A response success/409/timeout → receipt/retry.
- **Kya test hua:** `isCompleting`, branch selector disable rules, `handleBranchChange`, request payload branch binding, idempotency key lifetime, completed invoice state, token change and stale response ownership trace ki.
- **UI/button status:** Confirm button `isCompleting` me locked hai, par branch selectors only `isSwitchingBranch` par disabled hain; complete ke dauran branch change explicitly blocked nahi hai.
- **Logic/API/backend/DB status:** Backend sale Branch A payload aur idempotency key se commit hoti hai. Client late success ko branch/session ownership token ke bina `completedInvoice` me set karta hai.
- **Issue/bug:** **Confirmed async lifecycle risk:** committed Branch A invoice Branch B workspace/receipt context ke saath surface ho sakti hai.
- **Root cause:** Search/workspace requests latest-request guarded hain, sale completion response nahi.
- **Fix:** Minimal branch-disable alone recovery semantics solve nahi karta; committed-sale recovery + response ownership contract ke bina partial patch nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Static race confirmed; success-before-switch, switch-before-success, timeout-then-retry barriers **Runtime/manual verification needed**.
- **Remaining risk/next step:** Completion operation ko branch/session identity se bind karo aur switch ko pending financial completion ke dauran controlled block/recovery do.

### 3) Payment modal open → Admin role/permission change → refresh/retry/403
- **Scenario/feature chain:** Cashier opens payment → Admin removes `pos.create_sale`/discount permission → stale modal → Confirm → backend authorization → UI recovery/session refresh.
- **Kya test hua:** cached session permissions, workspace `canCreateSale`, `/auth/me` refresh lifecycle, 401/403 event, dirty payment state, retry, branch role change and sibling discount controls trace ki.
- **UI/button status:** POS session `/auth/me` startup/token change par refresh hoti hai; remote role change ke liye live push/poll refresh nahi hai, isliye modal/button temporary stale ho sakte hain.
- **Logic/API/backend/DB status:** New sale request backend current access `EnsureSaleCreatable` se guard hoti hai; stale UI financial authority nahi hai. 401 global session discard path hai; 403 normal API error ke roop me surface hota hai.
- **Issue/bug:** **No authorization bypass found.** UX/state gap: 403 ke baad stale payment modal automatically permission-refresh/close nahi karti.
- **Root cause:** UI permissions session snapshot hain, backend permissions request-time authoritative hain.
- **Fix:** Permission polling/push semantics blindly add nahi ki; auth/product contract required.
- **Files changed:** audit log only.
- **Verification status:** Source authorization path safe; revoke while modal open + 401/403 + restore flow **Runtime/manual verification needed**.
- **Remaining risk/next step:** Decide karo 403 par `/auth/me` refresh karke modal close/retain payment draft ka expected UX kya hoga.

### 4) Same completion idempotency key → two terminals/tabs → identical payload
- **Scenario/feature chain:** Same cart/payment intent → terminal A/B same idempotency key + identical request → concurrent Complete → invoice/payment/stock/benefits/appointment.
- **Kya test hua:** pre-transaction lookup, serializable transaction retry lookup, unique DB index `(SalonId, CompletionIdempotencyKey)`, request hash equality, DbUpdate catch/re-read, stock/payment child keys and duplicate side effects trace ki.
- **UI/button status:** Normal UI har quote intent ke liye key generate karti hai; timeout retry same key retain karti hai. Cross-terminal manually duplicated key client concern nahi, backend guard karta hai.
- **Logic/API/backend/DB status:** Invoice completion key salon-scoped unique hai. Same key + same hash existing invoice return karta hai; same key + different hash conflict karta hai. Child stock/payment posting invoice transaction ke andar hai.
- **Issue/bug:** **No deterministic duplicate-invoice bypass found.** Exact simultaneous unique-index loser/re-read path live DB par prove nahi hua.
- **Root cause:** Correctness unique index + transaction + retry handling par depend karti hai.
- **Fix:** None required from static proof; financial idempotency semantics unchanged.
- **Files changed:** audit log only.
- **Verification status:** Static idempotency contract strong; two-connection same-millisecond barrier + 500/timeout **Runtime/manual verification needed**.
- **Remaining risk/next step:** Assert exactly one invoice, one stock transaction, one benefit posting set, same API invoice result both callers ko.

### 5) Same-plan membership renewal → two terminals → subscription chain barrier
- **Scenario/feature chain:** Existing active membership → A/B same plan purchase → latest expiry read → renewed-from chain → invoice commit → benefits screen.
- **Kya test hua:** latest subscription query, expiry+1 start rule, serializable sale transaction, same customer/plan concurrent reads, deadlock/conflict retry, invoice idempotency and package sibling flow trace ki.
- **UI/button status:** Benefits UI stale active plan dono terminals par dikha sakti hai; purchase initiation front-end se mutually exclusive nahi hai.
- **Logic/API/backend/DB status:** Posting latest non-cancelled subscription read karke new start/expiry calculate karta hai. Duplicate same-plan purchase ko business-level unique constraint block karta hua static source me prove nahi hua.
- **Issue/bug:** **Concurrency/policy risk remains:** serializable isolation protection intent hai, lekin exact range-lock/deadlock winner aur whether two valid renewals should both chain sequentially runtime/product proof maangta hai.
- **Root cause:** Renewal rule exists, simultaneous same-plan business contract explicit nahi hai.
- **Fix:** Unique constraint ya duplicate block blindly add nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Source transaction trace passed; two-terminal same customer/plan barrier **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** Expected outcome define karo: both sequential renewals valid, ya second confirmation/conflict.

### 6) Return RESTOCK → transfer shipment/receipt same product → stock balance barrier
- **Scenario/feature chain:** Product sale → return RESTOCK → Admin transfer ship/receive same SKU → stock transaction/movement → balance/report.
- **Kya test hua:** shared `StockLedgerService`, balance read-before-write, negative/reserved guards, immutable movements, stock idempotency, transaction caller boundaries, concurrent product ordering and failure rollback trace ki.
- **UI/button status:** Refund and inventory transfer separate requests/screens hain; UI cross-operation lock nahi hai.
- **Logic/API/backend/DB status:** Ledger computes `before/after` from tracked `BranchStockBalance` and appends immutable movement. Correct concurrent result depends on surrounding transaction isolation/concurrency handling; service itself explicit row lock nahi dikhata.
- **Issue/bug:** **No static ledger mutation bypass found**, but lost-update/deadlock behavior same SKU concurrent workflows ke liye runtime proof pending hai.
- **Root cause:** Multiple transactional features same balance entity par converge karte hain.
- **Fix:** Lock hints/concurrency token blindly change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Stock invariants source pass; return-vs-ship, return-vs-receive, timeout/deadlock **Runtime/manual verification needed**.
- **Remaining risk/next step:** Final quantity = opening + every committed movement aur movement before/after chain contiguous assert karo.

### 7) Cashier rename/deactivate → historical invoice reprint
- **Scenario/feature chain:** Cashier A sale → Admin rename/deactivate cashier A → cashier B invoice history → reprint/refund/void → audit.
- **Kya test hua:** invoice `CreatedByUserId`, detail reader user lookup, active/deleted filtering, receipt fallback, current operator change and historical display trace ki.
- **UI/button status:** Receipt original creator name prefer karti hai; creator missing ho to current operator fallback hota hai.
- **Logic/API/backend/DB status:** `PosInvoiceReader` reprint time par `AppUsers.FullName` live query karta hai; `IsActive` filter nahi hai, so deactivate-only name ko retain karta hai, lekin rename historical output mutate karta hai.
- **Issue/bug:** **Confirmed historical integrity bug:** cashier rename ke baad old receipt par new name aa jayega; hard-missing user par current operator fallback aur bhi misleading ho sakta hai.
- **Root cause:** Creator ID snapshot hai, creator display-name snapshot invoice par nahi hai.
- **Fix:** Data-model historical snapshot required; migration/retention policy bina live name copy field add nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Static rename behavior confirmed; rename/deactivate/delete-retention fixtures **Runtime/manual verification needed**.
- **Remaining risk/next step:** `CashierNameSnapshot` immutable contract + backfill policy approve karo.

### 8) Receipt legal identity → branch/salon rename/address/tax config change → reprint
- **Scenario/feature chain:** Invoice issued → Admin branch/salon name/address/phone/tax settings change → old invoice reprint → refund/void → legal audit.
- **Kya test hua:** invoice currency/country/timezone snapshots, receipt business header source, current workspace branch, payment/item snapshots, status/refund and legal identity retention trace ki.
- **UI/button status:** Receipt line/payment/currency historical fields invoice se aate hain, par salon name, branch name/code, address, phone/email current `workspace.branch` se render hote hain.
- **Logic/API/backend/DB status:** Invoice entity kuch fiscal/runtime snapshots rakhti hai, lekin receipt-required full business/legal identity snapshot current API result me nahi hai.
- **Issue/bug:** **Confirmed historical/legal identity gap:** master-data edit old receipt header ko mutate kar sakta hai.
- **Root cause:** Receipt historical document aur live workspace master data mix karta hai.
- **Fix:** Legal/tax snapshot fields jurisdiction/accounting contract bina blindly add nahi kiye.
- **Files changed:** audit log only.
- **Verification status:** Static source mismatch confirmed; Kuwait/India legal invoice requirements + historical reprint **Runtime/manual/legal verification needed**.
- **Remaining risk/next step:** Required immutable invoice header/tax-registration snapshot fields legal/finance se lock karo.

### 9) Paginated Admin report → page/export during refund/sale writes → snapshot consistency
- **Scenario/feature chain:** Reports page range/filter → page 1 → concurrent sale/refund → page 2 / CSV export → totals/reconciliation.
- **Kya test hua:** page/report metadata guard, pending request loading, stale response suppression by metadata, export lock, independent API calls, range/page reset, permission, concurrent financial writes and read consistency trace ki.
- **UI/button status:** Tabular rows tab/report/range/page/pageSize metadata match na kare to stale response render nahi hota. Export button duplicate-click locked hai.
- **Logic/API/backend/DB status:** Pagination and export independent read requests hain; source me cross-page snapshot/version token nahi dikhta. Concurrent committed write page boundaries/totals ko between requests shift kar sakti hai depending DB read isolation.
- **Issue/bug:** **Material reporting consistency risk:** multi-page user journey ek immutable report snapshot guarantee nahi karti; CSV single request may still be internally consistent depending backend query transaction.
- **Root cause:** UI request ownership solve karta hai, temporal dataset snapshot contract nahi.
- **Fix:** Snapshot/version/as-of policy finance/runtime proof bina add nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Frontend stale-response guard passed; insert/refund between page1/page2/export and exact totals **Runtime/manual verification needed**.
- **Remaining risk/next step:** Decide/report `asOfUtc` snapshot semantics ya clearly refresh-on-write behavior.

### 10) Register close → opening float + cash sales − cash refunds → expected cash → variance/ownership
- **Scenario/feature chain:** Cashier/register open → opening float → cash/split sales → cash refunds/voids → handover/close → expected drawer cash → variance approval → report/audit.
- **Kya test hua:** POS “current shift” UI, payment cash/change snapshots, refund direction, user/branch ownership, two-terminal close, retry/idempotency, branch/session change and close-time money invariant source search ki.
- **UI/button status:** POS rail/quick status shift-like current date/branch info dikhata hai, but authoritative open/close register workflow/button/data source audit me nahi mila.
- **Logic/API/backend/DB status:** Repository source search me register/shift opening float, expected cash, declared cash, variance approval, close lock ya cashier-register ownership model/service nahi mila.
- **Issue/bug:** **Confirmed production-readiness material gap:** displayed “current shift” authoritative cash-register lifecycle nahi hai.
- **Root cause:** Payment ledger implemented hai, cash drawer operational control layer missing/incomplete hai.
- **Fix:** Financial policy/model blindly create nahi kiya; opening/closing ownership and variance rules business contract hain.
- **Files changed:** audit log only.
- **Verification status:** Missing source capability confirmed by scoped search; end-to-end register day close **Runtime/manual/product/finance verification needed**.
- **Remaining risk/next step:** Register entity/session ownership, opening float, expected-cash formula, declared cash, variance approval, one-open-register and two-terminal close rules define karo.

## Deep Production Bug Hunt 09 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 90
- **Total audit units cumulative:** 170
- **Bugs/material gaps found/revalidated:** held-bill version/context gap; complete-vs-branch response race; stale permission UX; cashier rename historical mutation; live legal receipt identity; report temporal snapshot gap; missing authoritative register-close lifecycle; membership/stock concurrency runtime gaps.
- **Safe bugs fixed in code this batch:** 0 — confirmed issues either require recovery semantics, data-model migration, legal/finance/business policy, or live DB concurrency proof; no blind financial/auth/data-model patch kiya.
- **Focused regression tests added:** 0 — no scoped deterministic code fix hua; fake concurrency/legal tests add nahi kiye.
- **Verification:** Source-level UI→API→service→DB traces complete. Live browser/build/lint, SQL barrier concurrency, 400/401/403/409/500/timeout injection and legal/finance acceptance **Runtime/manual verification needed**.
- **Pending highest risks:** authoritative register/cash-close; immutable cashier/business/legal receipt snapshots; held-bill full-context/version migration; complete-sale branch/session ownership; permission revoke boundary; report/refund accounting snapshot semantics; provider refund reconciliation; live stock/membership contention.
- **Next 10 deep scenario areas:** cash drawer split-cash change formula across refunds; provider non-cash refund retry/reconciliation; invoice void after cashier/branch deactivation; customer merge/deactivate while POS draft/appointment dirty; appointment completion vs no-show/cancel two-user race; product barcode reassignment during held/off-page restore; tax-rate change between quote and refund/void; report permissions revoked during export; document-sequence contention across two terminals; logout/session-expiry while Complete/Refund request is in-flight.
