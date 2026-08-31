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
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 06 — 31 Aug 2026

### 1) Sequential partial return → rounding remainder → final return → payment/stock/report
- **Scenario/feature chain:** Posted invoice → partial return 1 → partial return 2 → final remaining quantity → refunds → stock → settlement → reports/audit.
- **Kya test hua:** per-line returned quantity aggregation, prior returned gross/adjustment/tax/total subtraction, non-final proportional currency rounding, final-quantity exact remainder, invoice refundable balance aur retry/idempotency interaction trace ki.
- **UI/button status:** Refund UI stale invoice par quantity choose kar sakti hai; backend remaining quantity authoritative hai. Processing lock same-tab repeat ko block karta hai; stale second terminal ko backend conflict milna chahiye.
- **Logic/API/backend/DB status:** Backend prior posted returns sum karta hai. Non-final partial return proportional rounded amount use karta hai; final remaining quantity original minus prior rounded values ka exact remainder consume karti hai. Return total remaining paid/refunded invariant se capped hai.
- **Issue/bug:** **No deterministic cumulative rounding-loss/over-refund source bug found.**
- **Root cause:** N/A; final-return remainder algorithm rounding drift absorb karta hai.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static money invariant passed; 2/3-decimal currencies, repeated 1-of-N returns, two-terminal stale quantity, 409/500/timeout replay **Runtime/manual verification needed**.
- **Remaining risk/next step:** Fixtures me all partial-return permutations ke baad sum(return totals/tax/adjustment) exact original line totals assert karo.

### 2) Non-cash refund → external reference → historical parent payment → reconciliation
- **Scenario/feature chain:** CARD/UPI/KNET/etc payment → refund form → parent payment → refund reference → invoice refund row → provider/manual reconciliation → reports/audit.
- **Kya test hua:** parent payment ownership, successful direction/status, remaining parent refundable amount, payment-method match, decimal validation, non-cash external-reference requirement, refund-row snapshots/idempotency trace ki.
- **UI/button status:** Non-cash historical payment ke refund me reference required hai; stale payment method disabled ho jaye tab bhi historical parent identity refund contract ka source hai.
- **Logic/API/backend/DB status:** Refund parent invoice payment se bind hota hai, requested sum remaining parent amount se exceed nahi kar sakta, method parent se match hona mandatory hai aur non-cash me external reference blank reject hota hai. Refund row historical method/provider snapshots preserve karta hai.
- **Issue/bug:** **No accounting-row bypass found; external provider success automatic verify nahi hota.** System manual successful refund record create karta hai.
- **Root cause:** Provider gateway settlement integration source contract ka part nahi dikhta; external reference evidence hai, provider confirmation nahi.
- **Fix:** Financial/provider policy invent nahi ki.
- **Files changed:** audit log only.
- **Verification status:** DB contract static pass; actual bank/provider refund success vs manual row, duplicate external reference and reconciliation report **Runtime/manual verification needed**.
- **Remaining risk/next step:** Provider-specific settlement import/webhook contract ho to refund row ko usse reconcile karo; warna operator SOP/approval define karo.

### 3) Refund/Void confirm open → permission revoke/session change → submit
- **Scenario/feature chain:** Invoice detail → refund/void dialog open → Admin role/branch permission revoke → user submits → API authorization → DB transaction → UI retry/logout.
- **Kya test hua:** frontend cached button permission, submit-time API request, backend access snapshot, branch permission enforcement, idempotency, 401/403/409 error path aur dirty modal state trace ki.
- **UI/button status:** Open dialog remote permission change push se close nahi hota; button stale reh sakta hai. Submit backend authority par depend karta hai.
- **Logic/API/backend/DB status:** `ReturnAsync`/`VoidAsync` request start par current access resolve karte hain aur invoice branch par refundable/voidable permission enforce karte hain before financial posting. Same-key retry guards remain.
- **Issue/bug:** **No normal stale-permission submit bypass found.** Request start ke baad exact micro-window permission revoke ka transactional re-read source me nahi hai.
- **Root cause:** Authorization snapshot request-scoped hai, transaction ke beech continuously re-read nahi hota.
- **Fix:** Auth policy/runtime contract bina extra DB authorization lock add nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Standard revoke-before-submit path static pass; revoke exactly during in-flight request, token invalidation 401 vs branch 403, zero financial writes **Runtime/manual verification needed**.
- **Remaining risk/next step:** Barrier test se permission revoke before request, after request start aur before SaveChanges teen timings verify karo.

### 4) Appointment employee reassignment → stale POS cart → Complete → attribution/audit
- **Scenario/feature chain:** Appointment service employee A → POS attaches appointment → Admin reassign employee B → payment review → Complete → invoice employee attribution → appointment/report/audit.
- **Kya test hua:** fresh appointment reload, service matching, appointment employee mapping vs requested POS employee, active/bookable constraints, stale UI and two-user edit race trace ki.
- **UI/button status:** POS cart stale employee A dikha sakta hai until refresh; remote Admin change push nahi hai.
- **Logic/API/backend/DB status:** Complete-time pricing fresh appointment/service graph reload karta hai. Appointment-linked line me requested POS employee ke bajay current appointment service employees map hote hain, so persisted attribution fresh appointment authority follow karti hai.
- **Issue/bug:** **No stale employee attribution backend bypass found**, lekin payment-review UI displayed employee vs final saved employee mismatch ho sakta hai.
- **Root cause:** UI cached context vs complete-time authoritative appointment reload.
- **Fix:** UX/business confirmation policy bina auto-refresh behavior change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Backend authority static pass; employee A→B reassign while modal open, 409/refresh UX and receipt/report attribution **Runtime/manual verification needed**.
- **Remaining risk/next step:** User ko final employee change visibly re-confirm karana required hai ya silent authoritative update acceptable hai, product decision lo.

### 5) Product active/branch availability/stock change after quote → Complete
- **Scenario/feature chain:** Product in cart → quote → Admin product deactivate/branch sale disable/price change + second terminal stock sale → Complete → payment → stock ledger → invoice.
- **Kya test hua:** complete-time fresh product, branch setting, price and stock lookup; quote stale state; serializable sale transaction; stock posting conflict mapping; money/stock consistency trace ki.
- **UI/button status:** Payment modal old product/price/availability temporarily show kar sakta hai; source me remote master-data push refresh nahi hai.
- **Logic/API/backend/DB status:** Complete fresh `PriceAsync` chalata hai. Inactive/deleted product ya inactive/unavailable branch setting selected product ko not-found/unavailable banata hai; latest override price use hota hai. Stock posting same transaction me hai aur inventory conflict mapped hai.
- **Issue/bug:** **No stale product availability completion bypass found.** Final UI may fail/requote when authority changed.
- **Root cause:** Cached quote intentionally final authority nahi hai.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static guards pass; last-unit two-terminal race, deactivate after quote, price change causing payment-total mismatch, rollback of invoice/payment/stock **Runtime/manual verification needed**.
- **Remaining risk/next step:** Last-unit barrier test and price-change re-quote UX verify karo.

### 6) Membership/package deactivate or midnight availability change → Complete
- **Scenario/feature chain:** Saved customer → membership/package quote → Admin deactivate / package AvailableTo boundary / branch date rollover → payment modal → Complete → purchased benefit → invoice.
- **Kya test hua:** saved customer requirement, current active/deleted plan/package state, branch availability, package date windows, branch business date validation, complete-time repricing and benefit posting transaction trace ki.
- **UI/button status:** Stale membership/package item payment modal me reh sakta hai; branch midnight push refresh source me nahi hai.
- **Logic/API/backend/DB status:** Complete fresh membership/package and branch availability reload karta hai. Package availability current business date enforce karti hai; request old business date ho to branch runtime date mismatch reject hota hai. Membership active/branch-active rechecked hota hai.
- **Issue/bug:** **No stale benefit sale bypass found.** Membership ke liye package jaisa explicit AvailableFrom/AvailableTo contract source me nahi mila; only active/branch-active + purchased validity policy hai.
- **Root cause:** Membership offering availability model package se different hai.
- **Fix:** Data/business policy bina membership effective-date fields invent nahi kiye.
- **Files changed:** audit log only.
- **Verification status:** Existing contract static pass; midnight India/Kuwait, deactivate after quote, retry with old idempotency key, zero benefit write on failure **Runtime/manual verification needed**.
- **Remaining risk/next step:** Confirm karo membership sale scheduling ko effective dates chahiye ya active toggle sufficient policy hai.

### 7) Catalog >200 items → search/barcode → cart → quote → complete
- **Scenario/feature chain:** Large Admin catalog → POS initial catalog load → user search/barcode → item selection → quote → payment → invoice/stock.
- **Kya test hua:** frontend load URL, local filtering, backend `search` support, per-type `Take(limit)`, merged final limit, async search/race possibility and stale catalog interaction trace ki.
- **UI/button status:** POS initial load hard-coded `limit=200` use karta hai aur visible search `catalog` local array ko filter karti hai. UI server search request nahi bhejti.
- **Logic/API/backend/DB status:** Backend catalog endpoint `query.Search` se service/product/barcode/membership/package server-side search support karta hai, lekin current checkout search us contract ko call nahi karti. Complete direct item IDs ko fresh DB se validate karta hai.
- **Issue/bug:** **Confirmed production gap:** 200 se zyada effective catalog items me valid item first 200 ke bahar ho to normal POS search se discover/add nahi hoga, even though backend search can find it.
- **Root cause:** Frontend client-only search + hard `limit=200`; backend search capability unwired hai.
- **Fix:** Source patch is run me nahi kiya because available repository write action large `PosCheckout.tsx` ko whole-file replace karta hai; partial/truncated source overwrite unsafe hai. Financial behavior touch nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Static mismatch confirmed. 201+ fixtures, barcode beyond first 200, server search debounce/abort/stale response and cart reconciliation **Runtime/manual verification needed**.
- **Remaining risk/next step:** Existing UI/design reuse karke debounced server search + AbortController/request-sequence wire karo; empty search baseline pagination/virtualization policy define karo.

### 8) Immutable historical receipt → branch/salon/tax identity snapshot contract
- **Scenario/feature chain:** Sale → receipt → Admin branch/salon/address/tax identity edit → historical invoice → reprint → refund/report/audit.
- **Kya test hua:** invoice snapshot fields vs workspace identity, current receipt dependency, country/currency/timezone snapshots, customer/item/payment/tax snapshots and historical reprint lifecycle trace ki.
- **UI/button status:** Historical receipt content invoice se aata hai, lekin header identity current workspace branch/salon se aa sakti hai.
- **Logic/API/backend/DB status:** Invoice country/currency/decimal/timezone/customer/item/payment/tax data snapshot karta hai; branch/salon legal/display identity snapshot equivalent source me prove nahi hua.
- **Issue/bug:** **Known material gap remains:** historical receipt business header mutable master data se change ho sakta hai.
- **Root cause:** Receipt identity snapshot data model/retention contract absent.
- **Fix:** Legal/fiscal required fields aur migration policy approval bina schema change nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Source gap confirmed; before/after master-edit print and required India/Kuwait tax identity fields **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** Immutable receipt snapshot contract approve karo, phir schema + invoice writer + reader + receipt component migration implement karo.

### 9) Register open/close → cash variance → dirty payment → two-terminal locking
- **Scenario/feature chain:** Register opening float → terminal A/B sales/refunds → dirty cash payment → close count → variance approval → reports/audit → next shift.
- **Kya test hua:** existing POS current-shift representation, sale/refund payment transactions, dirty draft lifecycle, branch/session changes and authoritative cash-control domain evidence trace ki.
- **UI/button status:** Current shift indicator present ho sakta hai, lekin enforceable open/close/count/variance workflow source me prove nahi hua.
- **Logic/API/backend/DB status:** Sale/refund/void financial records transactional hain, par register ownership/opening float/closing count/variance approval/two-terminal close lock ka authoritative persisted lifecycle source me nahi mila.
- **Issue/bug:** **Known production-readiness blocker for strict cash-control environments remains.**
- **Root cause:** Register/shift is currently not proven as financial aggregate/lifecycle.
- **Fix:** Business policy invent nahi ki; blind cash-control implementation nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source gap confirmed; required workflow **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** Register domain contract define karo: one/open register ownership, opening float, expected cash formula, refunds/voids, close lock, variance reason/approval and audit.

### 10) Refund/void activity date → original sale date → tax/report reconciliation
- **Scenario/feature chain:** Sale D1 → report/export → refund D2 / void D2 → refund payment + stock → sales/tax/payment reports → audit/close.
- **Kya test hua:** return local business date, invoice original business date, mutable refunded/status values, refund payment direction, tax snapshot/reversal representation, concurrent report read and closed-period expectations trace ki.
- **UI/button status:** Reports reload current DB projection dikhate hain; explicit accounting-close adjustment view source me prove nahi hua.
- **Logic/API/backend/DB status:** Return entity current runtime date snapshot karta hai, but sales reporting previously original invoice date + mutable refunded state use karti dikhi. Refund payment historical invoice context se linked hai. Explicit sale-date-vs-activity-date tax adjustment contract source me unresolved hai.
- **Issue/bug:** **Known reporting-policy gap remains:** late refund/void ko original sale-day restatement ya activity-day adjustment kis tarah report karna hai formally defined/proven nahi hai.
- **Root cause:** Operational transaction dates exist, but accounting/report presentation policy separate immutable contract nahi hai.
- **Fix:** Accounting policy bina query semantics change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source semantics traced; finance-approved expected outputs, concurrent read, tax reversal and exported closed-day reconciliation **Runtime/manual verification needed**.
- **Remaining risk/next step:** Separate metrics/contracts approve karo: gross sale activity, refund activity date, net historical sale, tax adjustment and optional closed-period snapshot.

## Deep Production Bug Hunt 06 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 60
- **Total audit units cumulative:** 140
- **New confirmed bugs/material gaps found this batch:** 1 — catalog >200 items server-search capability frontend me wired nahi hai, so item discoverability incomplete hai.
- **Known high material gaps revalidated:** immutable receipt business identity; authoritative register/shift cash close; late refund/void accounting/report activity-date policy.
- **Safe bugs fixed in code this batch:** 0. Large checkout source ko partial/truncated whole-file replacement se patch karna unsafe tha; financial/data-model policy blindly change nahi ki.
- **Focused regression tests added:** 0 — existing DB-backed POS integration harness source proof available nahi hua; fake infrastructure introduce nahi ki.
- **Current development changes since Hunt 05:** POS duplicate translation fragments removed and checkout central typed `i18n` dictionaries use karta hai; source-level checkout import is aligned, runtime EN/AR/HI screen pass still required.
- **Pending highest risks:** catalog >200 discoverability; real two-terminal stock/return races; provider/manual non-cash refund reconciliation; immutable receipt legal identity; missing register close/cash variance lifecycle; late-refund tax/report policy.
- **Next 10 deep scenario areas:** server-side catalog search implementation + stale response race; barcode exact-match beyond first page; sale completion permission revoke during in-flight transaction; split-payment rounding across 2/3 decimal currencies; cash tender/change after quote price change; appointment completion vs Admin service cancel at SaveChanges boundary; simultaneous membership/package purchase same customer; receipt reprint after refund/void localized status/i18n; inventory adjustment vs return restock concurrency; report export while refund transaction commits.