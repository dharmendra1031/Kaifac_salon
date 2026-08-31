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
- **Deep Production Bug Hunt 03:** previous `development` audit-log revision before this batch.
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 04 — 31 Aug 2026

### 1) Held sale → versioned snapshot migration → restore → quote/payment
- **Scenario/feature chain:** Customer→Appointment→POS line employee/discount/override→Hold Bill→old/new stored snapshot→Restore→Quote→Payment.
- **Kya test hua:** Batch 03 ke confirmed context-loss ko migration angle se deepen kiya: existing held payload base `PosSaleDraft` hai, jabki transactional checkout context alag component state me hai; old held records ko future richer schema me safely migrate/validate karna padega.
- **UI/button status:** Hold/Restore operator ko schema/version mismatch ya partial restore warning nahi deta; stale/old payload restore ka explicit compatibility UX nahi hai.
- **Logic/API/backend/DB status:** Held state browser-local hai; API/DB version row nahi hai. Final quote backend stale customer/appointment/catalog ko reject/re-price karega, par silently lost employee/discount/override ko reconstruct nahi kar sakta.
- **Issue/bug:** **Confirmed material gap remains** — full transactional held-sale snapshot/version contract missing.
- **Root cause:** Persisted held model checkout ke full state graph se chhota hai aur schema version absent hai.
- **Fix:** Data contract + backward-compatibility policy clear bina blind persisted-format change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Source/design mismatch confirmed; **Runtime/manual verification needed** for old fixtures/private-mode/quota/corrupt JSON.
- **Remaining risk/next step:** `HeldSaleSnapshotV2` style explicit version, validation, atomic restore, old V1 migration/invalid-state warning define karke regression fixtures add karo.

### 2) POS New Customer → same mobile two terminals → unique DB constraint → immediate membership/appointment
- **Scenario/feature chain:** New Customer modal→POST customer→same normalized mobile concurrently→select customer→membership/package/appointment→POS.
- **Kya test hua:** UI same-tab submit lock ke beyond service pre-check, DB unique key aur write-conflict mapping trace kiya.
- **UI/button status:** Existing modal double-click lock useful hai; second terminal independent request bhej sakta hai.
- **Logic/API/backend/DB status:** Service `MobileExistsAsync` pre-check karta hai; DB me `(SalonId, MobileNormalized)` filtered unique index hai; SQL unique violations 2601/2627 deterministic customer conflict me map hote hain.
- **Issue/bug:** **No source bug found.** TOCTOU duplicate-create window DB constraint se closed hai; expected one success + one conflict.
- **Root cause:** N/A; frontend lock process-local hai, authoritative uniqueness DB me correctly enforced hai.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static DB/service invariant passed; exact concurrent HTTP 409/message **Runtime/manual verification needed**.
- **Remaining risk/next step:** Barrier-sync two create calls, audit-log count aur immediate benefit-item selection run karo; failed request ka orphan audit/customer row na bane verify karo.

### 3) Quote with discount/override → role/branch permission revoke → Complete
- **Scenario/feature chain:** Dirty sale→discount/price override→Quote→Admin role/branch change→Payment review→Complete→invoice/stock/audit.
- **Kya test hua:** stale client `workspace.branch.canApplyDiscount/canCreateSale` ke against complete-time access refresh aur re-pricing trace ki.
- **UI/button status:** UI permission snapshot stale reh sakta hai aur button visible/enabled reh sakta hai until refresh; draft/payment state locally retained ho sakta hai.
- **Logic/API/backend/DB status:** `CompleteAsync` har request par `GetAccessAsync` se DB-backed current branches/roles/permissions resolve karta hai, `EnsureSaleCreatable` lagata hai aur sale ko current `DiscountApplicableBranchIds` ke saath re-price karta hai. Server old quote privilege trust nahi karta.
- **Issue/bug:** **No backend authorization bypass found.** Stale UI UX gap hai, DB authorization invariant source se strong hai.
- **Root cause:** SPA permission snapshot long-lived hai, lekin backend per-request authority current DB state hai.
- **Fix:** Auth policy behavior change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Static backend authorization passed; exact 401/403/404 mapping after auth-version/session revoke **Runtime/manual verification needed**.
- **Remaining risk/next step:** Quote→revoke `pos.apply_discount`, `pos.create_sale`, branch access separately; invoice/payment/stock/audit zero-write assert karo.

### 4) Complete sale → server commits → client timeout/lost response → same-key retry → receipt
- **Scenario/feature chain:** Quote→payment→Complete→DB commit→timeout/lost response→Retry→invoice reader→receipt.
- **Kya test hua:** frontend idempotency-key lifecycle, backend request hash, unique DB index, serializable retry path aur post-timeout behavior trace kiya.
- **UI/button status:** `completeSale` same idempotency key ref ko catch ke baad retain karta hai; successful response ke baad hi key clear hoti hai. `isCompleting` same-tab double submit rokti hai.
- **Logic/API/backend/DB status:** Backend `(SalonId, CompletionIdempotencyKey)` unique hai; same key/same request existing invoice return karta hai, same key/different request conflict karta hai. Complete transaction me invoice/payment/stock/benefit/appointment/customer/audit/outbox ek commit boundary me hain.
- **Issue/bug:** **No deterministic retry-duplication bug found.** Static exactly-once intent strong hai.
- **Root cause:** N/A.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static idempotency/DB invariant passed; real timeout-after-commit fault injection **Runtime/manual verification needed**.
- **Remaining risk/next step:** Commit ke baad response drop inject karke retry same payload/key aur changed payload/same key dono run karo; exactly one invoice/payment/stock/audit assert karo.

### 5) POS cash/change → currency precision → split payment → rounding edge
- **Scenario/feature chain:** Priced lines→invoice rounding→cash/split rows→cash tender→change→receipt/refund totals.
- **Kya test hua:** currency digits 0–4, HALF_UP/HALF_EVEN/DOWN/UP, split total equality, cash precision, over-tender change aur frontend JS rounding trace ki.
- **UI/button status:** Frontend payment total `roundCurrency(..., digits)` se compare karta hai; cash tender amount se kam ho to block hota hai; displayed total quote authority se aata hai.
- **Logic/API/backend/DB status:** Backend payment amounts aur cash tender ko currency precision se validate karta hai; split sum currency-rounded grand total ke exactly equal hona chahiye. Cash change `tender - payment amount` hai; dono operands same validated decimal precision ke hain. Invoice DB money precision 19,4 aur total constraints present hain.
- **Issue/bug:** **No confirmed money invariant bug found.** Browser floating-point display edge runtime me still test-worthy hai.
- **Root cause:** N/A.
- **Fix:** Financial rounding policy ko bina failing runtime vector change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Static decimal invariant passed; 0/2/3/4 digit currencies and midpoint vectors **Runtime/manual verification needed**.
- **Remaining risk/next step:** 0.005, 1.005, negative refund rounding, multi-row 0.1+0.2-style UI inputs aur receipt/refund reconciliation run karo.

### 6) Tax inclusive/exclusive config → mixed catalog lines → discounts → invoice snapshots
- **Scenario/feature chain:** Branch tax config→service/product/membership/package mixed bill→line/invoice discount→quote→complete→invoice/report.
- **Kya test hua:** tax scheme effective rates, branch override precedence, inclusive/exclusive mode mismatch, allocation rounding aur DB line formulas trace kiye.
- **UI/button status:** UI tax math invent nahi karta; server quote totals display karta hai, so stale/misconfigured tax server quote/error se surface hona chahiye.
- **Logic/API/backend/DB status:** Effective tax scheme ka `PricesIncludeTax` branch runtime mode se mismatch ho to backend conflict karta hai; one branch runtime mode all lines par snapshot hota hai. Inclusive tax gross se extract hota hai; exclusive tax add hota hai; invoice-line DB checks formulas enforce karte hain.
- **Issue/bug:** **No mixed-mode silent-calculation bug found.** Conflicting scheme configuration fail-fast hoti hai.
- **Root cause:** N/A.
- **Fix:** Tax/business policy untouched.
- **Files changed:** audit log only.
- **Verification status:** Static pricing + DB formulas passed; actual configured tax fixtures and 409/error UX **Runtime/manual verification needed**.
- **Remaining risk/next step:** Inclusive/exclusive separate branches, multi-component tax, discount allocation remainder, effective-date rollover and config change between quote/complete run karo.

### 7) Appointment checked-in/in-service → POS complete → downstream failure → rollback
- **Scenario/feature chain:** Customer→Appointment→service match→POS→Payment→stock/benefit→appointment Completed→audit/outbox.
- **Kya test hua:** appointment identity/date/status/service matching, completion mutation timing, stock/payment/customer/audit save and transaction boundary trace ki.
- **UI/button status:** Appointment picker only checked-in/in-service options dikhata hai; stale selected appointment complete par server re-resolve/revalidate hota hai.
- **Logic/API/backend/DB status:** Complete path serializable transaction me appointment tracked entity ko Completed karta hai, services complete karta hai, phir single `SaveChangesAsync` and commit hota hai. Payment/stock/benefit/customer/audit/outbox same transaction unit me prepared hote hain; failure before commit rollback expected hai.
- **Issue/bug:** **No static partial-appointment commit bug found.** External side effect evidence nahi mila; DB operations transaction-scoped hain.
- **Root cause:** N/A.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static rollback architecture passed; injected stock/benefit/SaveChanges 409/500/timeout **Runtime/manual verification needed**.
- **Remaining risk/next step:** Fail after appointment mutation but before SaveChanges/commit; appointment/services original state, no invoice/payment/stock/audit/outbox assert karo.

### 8) Selected customer dirty draft → customer deactivate/update/merge → Complete
- **Scenario/feature chain:** Customer select→dirty cart/benefit/appointment→Admin customer status/edit→POS quote/complete.
- **Kya test hua:** customer active filter, unique mobile/version concurrency, complete-time customer resolution aur customer visit update trace kiya.
- **UI/button status:** POS selected customer object stale ho sakta hai; current checkout automatically customer status-change push receive nahi karta.
- **Logic/API/backend/DB status:** Pricing `ResolveCustomerAsync` only active, non-deleted customer accept karta hai; complete re-prices, so deactivated customer stale draft se post nahi hota. Customer edits use version checking; mobile uniqueness DB-backed hai. Explicit merge workflow/contract source proof is run me nahi mila.
- **Issue/bug:** **Deactivate path backend-safe; merge path incompletely specified.** Stale UI error handling remains runtime concern.
- **Root cause:** Client cached identity vs server current master-data state; merge business policy not proven.
- **Fix:** Merge/remap behavior blindly implement nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Deactivate/update static behavior passed; merge/remap and exact error UX **Runtime/manual verification needed**.
- **Remaining risk/next step:** Deactivate after quote, mobile/name update, deleted/merged target, appointment-linked customer and membership/package draft matrix run karo.

### 9) Inventory adjustment → same product POS last unit → concurrent complete
- **Scenario/feature chain:** Admin inventory adjustment/stock posting→POS stale qty→Quote→Complete→stock ledger→invoice/report.
- **Kya test hua:** POS `Serializable` transaction, stock balance read/write, negative/reserved guard, stock idempotency and competing transaction risk trace ki.
- **UI/button status:** POS catalog quantity only snapshot hai; stale UI product add kar sakta hai, final authority backend hai.
- **Logic/API/backend/DB status:** POS complete serializable transaction me `StockLedgerService.PostAsync` current balance update karta hai; insufficient/under-reserved stock conflict hota hai; stock posting key sale idempotency key se derived hai. Inventory adjustment service ki exact competing transaction/isolation path ko live barrier ke bina fully prove nahi kiya.
- **Issue/bug:** **No oversell source bug confirmed**, par adjustment-vs-sale and two-terminal lock behavior production-high-risk remains.
- **Root cause:** Multi-writer stock balance concurrency DB isolation/locking behavior par depend karta hai.
- **Fix:** Reservation/locking policy blindly change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** POS stock guards passed statically; **Runtime/manual verification needed** for barrier concurrency/deadlock/retry.
- **Remaining risk/next step:** Qty=1 with POS sale vs -1 adjustment and two POS terminals; one valid outcome, no negative stock, no duplicate movement, deterministic 409/retry verify karo.

### 10) Sale failure/retry → invoice/payment/stock → reports/audit/outbox consistency
- **Scenario/feature chain:** Customer→POS→Payment→Complete failure/retry→Receipt→Reports/Inventory/Audit/Outbox.
- **Kya test hua:** complete transaction ordering, idempotent invoice return, audit/outbox insertion, DB invoice constraints and retry collision handling trace ki.
- **UI/button status:** Failed complete error surface hota hai aur same key retry possible hai; success receipt server invoice result se aati hai.
- **Logic/API/backend/DB status:** `POS_INVOICE_POSTED` audit + outbox same DbContext transaction me invoice/payment/stock/customer/appointment changes ke saath save hote hain. Unique completion key duplicate invoice ko block karta hai; DbUpdate failure ke baad existing idempotent invoice lookup recovery hai. Report query/runtime projection ko is run me full live dataset se prove nahi kiya.
- **Issue/bug:** **No duplicate-audit/invoice source bug found.** Report visibility/timing and outbox consumer delivery are runtime/material gap, not enough proof for code change.
- **Root cause:** DB transaction consistency strong; downstream read/consumer timing separate concern hai.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static transaction/audit consistency passed; report and outbox end-to-end **Runtime/manual verification needed**.
- **Remaining risk/next step:** 400/401/403/409/500/timeout matrix + same-key retry; invoice/report/payment/stock/audit/outbox counts and totals reconcile karo.

## Deep Production Bug Hunt 04 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 40
- **Total audit units cumulative:** 120
- **Confirmed/material bugs or gaps found this batch:** 3 material/incomplete gaps carried/deepened (held-sale versioned full snapshot; merge/remap stale-customer contract; inventory-adjustment-vs-sale runtime concurrency). Stale permission UI is a UX/runtime gap, but backend authorization bypass source se nahi mila.
- **Safe bugs fixed in code this batch:** 0
- **Verified strong invariants:** customer-mobile DB uniqueness + conflict mapping; complete-time DB-backed permission re-check/re-pricing; sale idempotency key + request hash + unique index; cash/payment decimal validation; tax mode fail-fast + DB formulas; appointment/customer/stock/audit/outbox transaction boundary.
- **Why no business source fix committed:** is batch ke remaining risks persisted-contract/business-policy ya runtime concurrency/fault-injection proof maangte hain. Financial/auth/data-model behavior ko blind change nahi kiya.
- **Audit log changed:** `docs/production-audit/admin-pos-hourly-audit.md` on existing `development` branch.
- **Pending highest risks:** held-sale V2 migration/full-context restore; workspace/barcode races from prior batch; multi-tab draft ownership; customer merge/remap policy; stock adjustment-vs-sale/two-terminal runtime concurrency; report/outbox end-to-end after timeout/retry.
- **Next 10 deep scenario areas:** refund-after-timeout idempotency and stock reversal; void vs refund two-user race; appointment cancel/reschedule vs POS payment review; membership/package purchase vs customer deactivate; receipt reprint after customer/master-data edits; shift/register close vs dirty payment; branch switch while payment modal open; Admin payment-method edit vs POS workspace refresh; tax-rate effective-date rollover at business-day boundary; report daily close vs late refund/void concurrency.
