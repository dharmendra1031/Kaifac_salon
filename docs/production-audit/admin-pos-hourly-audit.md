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
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 03 — 31 Aug 2026

### 1) POS workspace refresh → catalog reconcile → dirty cart → out-of-order async response
- **Kya test/audit hua:** manual Refresh + automatic load, dirty cart, stock/catalog changes, branch/session token change aur do fast refresh requests trace kiye.
- **UI/button status:** Refresh button repeated click ko request sequence se protect nahi karta; loading state global hai.
- **Logic/API/backend/DB status:** `/api/pos/workspace` aur `/api/pos/catalog` parallel load hote hain; latest catalog `reconcileCatalog` se cart stock/price sync karta hai. Backend final quote authority re-check karta hai, isliye stale UI directly DB post proof nahi hai.
- **Issue/bug:** **Confirmed frontend async race** — older refresh response newer response ke baad resolve hokar workspace/catalog/cart reconciliation ko stale data se overwrite kar sakta hai.
- **Root cause:** `loadWorkspace` me request-sequence guard nahi hai, jabki appointment/quote flows me sequence guards already use ho rahe hain.
- **Fix:** Is run me source file whole-file integrity proof ke bina partial overwrite nahi kiya. Safe fix direction: `workspaceRequestSequenceRef` + stale-response ignore + matching context-load sequence.
- **Files changed:** audit log only.
- **Verification status:** Static source proof confirmed; runtime race reproduction pending.
- **Remaining risk/next step:** Slow-first/fast-second mocked responses, branch switch during refresh, 401/403/500/timeout run karo. **Runtime/manual verification needed**.

### 2) Barcode lookup → quick second scan → cart add → stock/branch stale response
- **Kya test/audit hua:** scan A then scan B before A response, repeated Enter/click, branch/session change, product stock stale aur exact-vs-multiple match behavior trace kiya.
- **UI/button status:** `isScanning` state hai, lekin `submitBarcode` me request sequence/abort guard nahi dikha; old result state/add action ko protect nahi karta.
- **Logic/API/backend/DB status:** `/api/pos/catalog?...search=` response se single match directly `POS_ADD_ITEM_EVENT` dispatch hota hai. Cart add frontend stock snapshot check karta hai; final backend quote/complete current stock re-check expected hai.
- **Issue/bug:** **Confirmed stale-response risk** — older barcode request later resolve hokar wrong/old scan item cart me add kar sakta hai.
- **Root cause:** Barcode flow benefits/appointment/quote jaisi request identity tracking use nahi karta.
- **Fix:** Runtime/browser regression proof ke bina source write nahi kiya; safe fix direction: barcode request sequence + AbortController + branch/token invalidation.
- **Files changed:** audit log only.
- **Verification status:** Source-level gap confirmed.
- **Remaining risk/next step:** A/B delayed response, 404-like empty, 500, timeout, branch switch aur product deactivation matrix run karo. **Runtime/manual verification needed**.

### 3) Hold Bill → selected customer/appointment → employee/line discount/price override → restore
- **Kya test/audit hua:** Customer→Appointment→cart→employee assignment→line discount/override→Hold Bill→restore→quote/payment chain inspect ki.
- **UI/button status:** Hold/Restore buttons base draft ko localStorage me move karte hain aur page reload karte hain; restore ke baad operator ko lost context warning nahi milti.
- **Logic/API/backend/DB status:** HeldBill me sirf `PosSaleDraft` persist hota hai. `selectedCustomer`, `selectedAppointmentId`, `lineEmployeeIds`, `lineDiscounts`, `lineOverrides` checkout component state me separate hain aur held payload ka part nahi hain.
- **Issue/bug:** **Confirmed material data-loss/state-loss gap** — held bill restore base lines/name/mobile laata hai par appointment link, customer entity id, employee assignment, line discount aur price override silently lose ho sakte hain. Membership/package bill customerId null ke saath invalid ho sakta hai.
- **Root cause:** Hold model checkout ke full transactional draft ko represent nahi karta; sirf shared base draft save hota hai.
- **Fix:** Blind frontend-only patch nahi kiya kyunki persisted draft contract/versioning aur old held-bill migration decide karna padega.
- **Files changed:** audit log only.
- **Verification status:** Cross-component source mismatch confirmed.
- **Remaining risk/next step:** Versioned `HeldSaleSnapshot` contract banao; backward compatibility + restore validation + runtime fixture chahiye. **Runtime/manual verification needed**.

### 4) Held bills → two tabs/two terminals same browser → hold/restore/delete concurrency
- **Kya test/audit hua:** same salon+branch ke do tabs me held list open, dono hold/delete/restore, stale list aur localStorage failure trace kiya.
- **UI/button status:** UI current React `heldBills` snapshot se next array banata hai; cross-tab storage event reconciliation/locking absent hai.
- **Logic/API/backend/DB status:** Held bills browser localStorage-only hain; server/DB row, version number ya optimistic concurrency token nahi hai.
- **Issue/bug:** **Confirmed lost-update risk** — tab A aur tab B stale arrays se save karein to ek tab doosre ka held bill overwrite/delete kar sakta hai. Restore pe held entry remove hone ke baad active-draft write failure silent data loss bhi possible hai because active draft writer storage error swallow karta hai.
- **Root cause:** Multi-tab workflow ke liye read-modify-write atomicity/versioning nahi hai.
- **Fix:** Architecture decision ke bina localStorage locking scheme blindly add nahi ki; server-held-bill vs browser-only policy decide karni hai.
- **Files changed:** audit log only.
- **Verification status:** Source-level concurrency gap confirmed.
- **Remaining risk/next step:** Storage event + version/CAS style strategy ya backend persistence choose karo; quota/private-mode failure inject karo. **Runtime/manual verification needed**.

### 5) Active POS draft → two tabs → simultaneous cart/notes/discount edit → reload
- **Kya test/audit hua:** same branch do tabs, tab A product add, tab B notes/discount edit, both `writeStoredPosDraft`, reload/hold/payment flow trace kiya.
- **UI/button status:** Current tab custom `POS_DRAFT_CHANGED_EVENT` only same window event bus hai; browser `storage` event listener nahi hai.
- **Logic/API/backend/DB status:** Active draft key branch-based localStorage record hai, version/timestamp/user/terminal identity nahi hai. Backend only quote/complete par current request validate karega.
- **Issue/bug:** **Material stale-draft/lost-update gap** — last localStorage writer silently wins; reload par doosre tab ki cart edits disappear ho sakti hain.
- **Root cause:** Draft ownership single-tab assumption par hai.
- **Fix:** Business decision pending: one active draft per terminal/tab vs shared branch draft. Blind synchronization nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source model confirms no cross-tab concurrency control.
- **Remaining risk/next step:** Terminal/session scoped draft key + revision metadata evaluate karo; same-user two-tab runtime test. **Runtime/manual verification needed**.

### 6) New POS customer → same mobile concurrent create → immediate benefit item/appointment attach
- **Kya test/audit hua:** two terminals same trimmed mobile se create, double submit, 400/409, permission revoke mid-submit, create success ke turant baad membership/package add trace kiya.
- **UI/button status:** Modal same-tab double submit `submitLock` se safe hai; whitespace-only name/mobile client-side reject hote hain; API field errors surface hote hain.
- **Logic/API/backend/DB status:** POST `/api/customers` current access token ke saath hota hai. Frontend duplicate-mobile outcome backend contract par dependent hai; is run me DB unique-index/runtime collision proof complete nahi hua.
- **Issue/bug:** Same-terminal duplicate submit ka defect nahi mila. Cross-terminal duplicate identity behavior **incompletely proved** hai.
- **Root cause:** Frontend lock process-local hai; true uniqueness DB/service policy se aani chahiye.
- **Fix:** Customer identity policy/DB constraint guess karke change nahi kiya.
- **Files changed:** None beyond audit log.
- **Verification status:** UI lock passed; DB collision proof pending.
- **Remaining risk/next step:** Barrier-synchronized duplicate create run karo; one success + deterministic 409/validation expected. **Runtime/manual verification needed**.

### 7) Discount + price override → permission revoked after quote → complete/payment
- **Kya test/audit hua:** invoice discount, line discount, price override, reason validation, quote response, then admin permission/session change before payment/complete inspect kiya.
- **UI/button status:** Client adjustment validation percentage ≤100, nonnegative override aur reason enforce karti hai; `canAdjust` UI gate current session snapshot par based hai.
- **Logic/API/backend/DB status:** Quote request adjustment data server ko bhejta hai; quote change par payment reset/idempotency key reset hota hai. Permission revoke after quote ke exact complete-time re-authorization ko live request se prove karna pending hai.
- **Issue/bug:** Client stale permission snapshot material risk hai agar complete endpoint current authorization re-check na kare; static frontend se DB corruption conclude nahi kiya.
- **Root cause:** Long-lived SPA session + admin-side permission changes asynchronous hain.
- **Fix:** Auth/business policy bina backend runtime proof change nahi ki.
- **Files changed:** None beyond audit log.
- **Verification status:** Frontend validation strong; authorization TOCTOU **Runtime/manual verification needed**.
- **Remaining risk/next step:** Quote as adjust-capable user → revoke permission/auth version → complete should 401/403 and no invoice/payment/stock rows.

### 8) Split payment → payment method disabled/changed after quote → retry/idempotency → receipt
- **Kya test/audit hua:** cash + non-cash split, exact total, cash tender, external reference, payment method availability change, timeout-after-submit aur retry chain inspect ki.
- **UI/button status:** Payment rows quote se initialize hote hain; cash tender/external reference rules client enforce karta hai; max 10 rows hai.
- **Logic/API/backend/DB status:** Sale idempotency key quote lifecycle se tied hai aur draft/quote changes par reset hota hai. Current payment method may become stale between quote and complete; backend current method validity/branch mapping must be runtime proved.
- **Issue/bug:** Deterministic frontend arithmetic defect is batch me nahi mila; **material runtime contract risk** payment method disable/change after quote hai.
- **Root cause:** Payment UI workspace snapshot aur backend complete-time state ke beech TOCTOU window.
- **Fix:** Financial method fallback/auto-substitute policy blindly add nahi ki.
- **Files changed:** None beyond audit log.
- **Verification status:** Client validation source passed; backend transaction/idempotency proof pending.
- **Remaining risk/next step:** Disable non-cash method after quote; timeout-after-commit retry same key; verify exactly one invoice/payment/receipt. **Runtime/manual verification needed**.

### 9) Product stock → two terminals same last unit → quote/complete → inventory/report consistency
- **Kya test/audit hua:** catalog shows qty 1 to terminal A/B, both add, quote/complete overlap, held/reloaded stale stock, refund/report downstream expectation trace ki.
- **UI/button status:** Catalog/add/change quantity available snapshot se cap karta hai; workspace refresh reconcile zero-stock line remove kar sakta hai.
- **Logic/API/backend/DB status:** Frontend snapshot reservation nahi hai. Final stock authority backend transaction/stock ledger hona chahiye; prior batches stock ledger invariants strong mile the but same last-unit POS barrier run is batch me runtime nahi hua.
- **Issue/bug:** UI oversell prevention alone sufficient nahi hai; no new deterministic source bug concluded. Concurrency invariant needs live DB proof.
- **Root cause:** Expected optimistic catalog UX + transactional backend authority model.
- **Fix:** Reservation policy bina runtime/business requirement change nahi ki.
- **Files changed:** None beyond audit log.
- **Verification status:** Static client behavior traced; **Runtime/manual verification needed**.
- **Remaining risk/next step:** Qty=1, two complete requests barrier-sync; exactly one success, one conflict, on-hand never negative, report/invoice totals consistent.

### 10) Admin localization refactor → shared controls → dirty forms/session/permission/errors
- **Kya test/audit hua:** latest `development` commits ke shared locale context/control refactor ko Admin forms/actions ke loading/error/permission state ke saath regression-risk perspective se inspect kiya.
- **UI/button status:** Recent commits `extract shared locale context`, `share locale context with UI controls`, `localize shared UI text` hain. Structural refactor production behavior ko change nahi karna chahiye, par modal/action text + disabled/loading/error states cross-language verify hone chahiye.
- **Logic/API/backend/DB status:** Localization layer business API/DB contract change nahi honi chahiye; no financial/data-model migration recent head commits me indicated nahi hai.
- **Issue/bug:** Is static pass me confirmed business-logic defect nahi mila; risk mainly regression/a11y/error-message mapping ka hai.
- **Root cause:** Shared UI text refactor wide surface touch karta hai even when domain logic unchanged ho.
- **Fix:** Irrelevant refactor/polish nahi kiya.
- **Files changed:** None beyond audit log.
- **Verification status:** Recent commit intent reviewed; full admin browser smoke pending.
- **Remaining risk/next step:** EN/AR/HI-style locale switching where supported, dirty modal, 400/401/403/409/500, permission-hidden actions aur loading buttons browser me run karo. **Runtime/manual verification needed**.

## Deep Production Bug Hunt 03 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 30
- **Total audit units cumulative:** 110
- **Confirmed/material bugs or gaps found this batch:** 7 (workspace refresh stale response, barcode stale response, hold-context loss, held-bill cross-tab lost update/data-loss risk, active-draft cross-tab lost update, plus 2 material TOCTOU/runtime contract gaps around auth/payment)
- **Safe bugs fixed in code this batch:** 0
- **Why no source fix committed:** confirmed frontend fixes need complete-file write integrity and regression proof; connector write path is whole-file replacement, so large source files ko partial/truncated content se overwrite karna unsafe tha. Financial/auth/data-model policy changes intentionally blind nahi kiye.
- **Audit log changed:** `docs/production-audit/admin-pos-hourly-audit.md` on existing `development` branch.
- **Pending highest risks:** Hold Bill full-context preservation; multi-tab draft ownership; workspace/barcode async races; payment-method/auth change after quote; last-unit stock concurrency.
- **Next 10 deep scenario areas:** held-sale versioned snapshot migration; customer duplicate DB constraint; quote→complete auth-version invalidation; payment timeout-after-commit; POS cash/change rounding edge; tax inclusive/exclusive mixed lines; appointment complete vs POS failure rollback; customer deactivate/merge while draft dirty; inventory adjustment vs sale race; report/audit consistency after failed/retried sale.
