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
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 07 — 31 Aug 2026

### 1) Catalog item #201+ → text search → add → quote → payment → invoice
- **Scenario/feature chain:** Admin large catalog → POS baseline first 200 → text search for item outside baseline → server catalog search → cart → quote → complete → invoice/stock.
- **Kya test hua:** UI search input, debounce, remote result state, backend `query.Search`, branch filters, add-to-cart, fresh complete-time pricing/availability, payment and stock authority trace ki.
- **UI/button status:** 2+ chars par server search hoti hai; result count remote result set follow karta hai; Add existing card/component hi reuse karta hai. Search clear par baseline wapas aata hai.
- **Logic/API/backend/DB status:** `/api/pos/catalog?...&search=` current branch access + active/available records use karta hai. Complete direct item ID ko fresh DB se re-resolve karta hai; client search financial authority nahi hai.
- **Issue/bug:** **Fixed:** first 200 ke bahar valid item normal search se discover nahi hota tha.
- **Root cause:** Client-only filter hard `limit=200` baseline par chal raha tha despite backend search support.
- **Fix:** Debounced server search wire ki, `AbortController` + request sequence add ki, remote result display state separate rakhi.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static contract/fix verified; 201+ fixture, 400/401/403/500/timeout, actual sale + DB stock/invoice **Runtime/manual verification needed**.
- **Remaining risk/next step:** Very broad search >200 matching results ke liye pagination/product UX separately decide/test karo.

### 2) Barcode-only product outside first 200 → search result → stock-safe sale
- **Scenario/feature chain:** Product barcode → item outside baseline → server search barcode match → POS card → cart → quote → stock posting → receipt.
- **Kya test hua:** Backend barcode search, frontend remote result filtering, type filter sibling interaction, product stock display, add button stock limit, complete-time stock race guard trace ki.
- **UI/button status:** Remote result ko local name/code filter dobara apply nahi hota, isliye barcode-only match visible rehta hai. Product stock button existing disabled/limit behavior follow karta hai.
- **Logic/API/backend/DB status:** Backend product query active barcode + branch availability filter karta hai. Quote/complete latest branch product/stock state use karte hain; stock ledger remains final transaction authority.
- **Issue/bug:** **Fixed:** server barcode match local name/code re-filter se hide ho sakta tha / baseline ke bahar unreachable tha.
- **Root cause:** Search response ko baseline-local filtering semantics se treat karna.
- **Fix:** Server-result mode me only selected type filter apply hota hai; name/code local filter bypass kiya.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static path verified; exact barcode scan, last-unit two-terminal conflict and timeout **Runtime/manual verification needed**.
- **Remaining risk/next step:** Barcode tool ke independent async path ke saath duplicate add/race bhi live verify karo.

### 3) Rapid search A→AB→ABC → out-of-order response → branch/session change
- **Scenario/feature chain:** Search typing → multiple delayed requests → old/new responses → branch switch/session token refresh → visible catalog → add.
- **Kya test hua:** debounce cleanup, abort, sequence counter, branch dependency, reset lifecycle, stale result state, retry and error fallback trace ki.
- **UI/button status:** New query old result ko replace karta hai; branch reset par remote result/searching state clear hoti hai. No new UI component introduced.
- **Logic/API/backend/DB status:** Request captures branch/token; cleanup aborts previous request and sequence mismatch old response ko state write se rokta hai. Backend access still branch-authoritative hai.
- **Issue/bug:** **Fixed material race:** slow old search response newer query/branch catalog ko overwrite kar sakta tha if server search naively wired hoti; implementation now guarded hai.
- **Root cause:** Async search needs explicit latest-request ownership.
- **Fix:** `catalogSearchRequestSequenceRef` + per-effect `AbortController` + branch/token dependencies.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static stale-response guard passed; network throttling + 401/403 + branch switch while request in-flight **Runtime/manual verification needed**.
- **Remaining risk/next step:** Browser devtools slow/fast response inversion se visible result exact newest query assert karo.

### 4) Catalog search 400/401/403/500/timeout → baseline fallback → retry
- **Scenario/feature chain:** Baseline catalog loaded → search request fails → existing catalog remains usable → query edit/retry → quote/complete.
- **Kya test hua:** loading state, empty/error behavior, abort handling, request error isolation, session/permission failures, sibling refresh button and checkout continuity trace ki.
- **UI/button status:** Search failure full workspace ko unavailable nahi banata; baseline remains available. Searching indicator latest request ke saath settle hota hai.
- **Logic/API/backend/DB status:** Search is read-only discovery; failure does not mutate cart/payment/DB. Complete remains backend-authoritative with current access checks.
- **Issue/bug:** **Fixed resilience gap:** optional catalog search error checkout ko hard-fail ya stale result me leave kar sakta tha.
- **Root cause:** Search and workspace availability ko same failure domain banana unsafe hota.
- **Fix:** Search catch baseline state retain karta hai; abort/stale responses silently ignored.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static error isolation verified; all HTTP fault injections **Runtime/manual verification needed**.
- **Remaining risk/next step:** 401 global session expiry UX apiClient level par expected logout behavior se reconcile karo.

### 5) Search-added #201 item → clear search → manual Refresh → cart reconciliation → Complete
- **Scenario/feature chain:** Remote item search → Add → clear query → Refresh → baseline cap 200 → dirty cart → quote/payment → complete.
- **Kya test hua:** remote item baseline merge, draft preservation, `reconcileCatalog`, refresh interaction, stale product metadata, final DB availability/price/stock checks trace ki.
- **UI/button status:** Search-added item cart me rehta hai after query clear/refresh; cart buttons same behavior maintain karte hain.
- **Logic/API/backend/DB status:** Added remote item local baseline me merge hota hai. Refresh baseline with current draft lines merge karke reconciliation ko capped list se false-drop karne se bachata hai. Complete fresh DB pricing/availability authority rakhta hai.
- **Issue/bug:** **Fixed:** first-200 ke bahar search-added cart line later baseline refresh/reconcile me stale/missing treat ho sakti thi.
- **Root cause:** Discovery list cap aur cart identity lifecycle coupled the.
- **Fix:** `mergeCatalogItems` helper + add-time baseline preservation + refresh-time draft merge.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static state invariant verified; remote product deactivate/price/stock change after add **Runtime/manual verification needed**.
- **Remaining risk/next step:** Refresh cannot refresh metadata of an off-page item unless searched; final backend blocks stale sale, but pre-payment UX should be live-tested.

### 6) Appointment service outside first 200 → attach → hydrate → employee → quote
- **Scenario/feature chain:** Checked-in appointment → service outside baseline → Attach appointment → exact service server lookup → customer identity → cart → employee attribution → quote/complete.
- **Kya test hua:** appointment details API, service code search, exact ID match, catalog merge, line quantity, employee map, stale appointment selection, complete-time appointment/service matching trace ki.
- **UI/button status:** Existing appointment picker remains; successful attach now can include off-page service instead of silently omitting it.
- **Logic/API/backend/DB status:** Missing service is fetched from same branch catalog endpoint and exact appointment service ID matched. Backend complete still reloads appointment and requires POS service lines to match authoritative appointment list.
- **Issue/bug:** **Fixed:** appointment service first 200 ke bahar ho to frontend silently skip kar raha tha.
- **Root cause:** `selectAppointment` only local capped catalog me `find` karta tha.
- **Fix:** Missing appointment services server se hydrate + merge kiye before cart mutation.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static cross-feature path verified; real appointment with >200 service catalog, 404/409, employee reassignment race **Runtime/manual verification needed**.
- **Remaining risk/next step:** Multiple missing services with same/similar codes and slow responses live fixture se verify karo.

### 7) Appointment service deactivate/missing during hydration → no false success/partial attach
- **Scenario/feature chain:** Appointment detail references service → Admin deactivates/unavailable → attach → lookup cannot resolve → error → previous appointment/cart state.
- **Kya test hua:** lookup failure, exact ID resolution, selected appointment rollback, customer/cart mutation ordering, context notice, async sequence and branch/session changes trace ki.
- **UI/button status:** Missing service par success notice nahi dikhta; prior selected appointment ID restore hota hai and error notice shown.
- **Logic/API/backend/DB status:** Hydration happens before customer identity/cart service mutations. Unresolved required service throws and skips attach mutations; backend would also reject stale appointment/service at complete.
- **Issue/bug:** **Fixed:** prior behavior silently skipped missing service yet could show appointment-services-added success.
- **Root cause:** `if (!item) return` inside service loop without aggregate failure.
- **Fix:** All missing services resolve first; any unresolved service aborts attach before mutation.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static ordering verified; server timeout mid-multi-service hydration and no partial mutation **Runtime/manual verification needed**.
- **Remaining risk/next step:** Two missing service requests where one succeeds and one fails live verify karo.

### 8) Repeated manual Refresh → out-of-order workspace/catalog response → newest wins
- **Scenario/feature chain:** POS loaded → Refresh click A → Refresh click B → B finishes → A finishes late → workspace/payment methods/catalog → dirty cart.
- **Kya test hua:** refresh button, loading state, request ownership, workspace/payment methods/catalog writes, error/finally race, branch/session interaction and cart reconciliation trace ki.
- **UI/button status:** Existing Refresh button reused. Latest request alone workspace/error/loading state settle kar sakti hai.
- **Logic/API/backend/DB status:** `workspaceRequestSequenceRef` stale earlier success/error/finally ko state mutation se block karta hai. API/DB read behavior unchanged.
- **Issue/bug:** **Fixed deterministic async race:** manual refresh calls had independent controllers but older response could overwrite newer workspace state.
- **Root cause:** Effect abort only unmount/dependency change handle karta tha; repeated button calls latest-request guard ke bina the.
- **Fix:** Workspace request sequence added across success/catch/finally.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static latest-wins proof passed; response inversion + 500 old request/new success **Runtime/manual verification needed**.
- **Remaining risk/next step:** Refresh during payment modal intentionally quote/payment reset nahi karta; stale payment-method UX separately runtime verify karo.

### 9) Repeated Refresh → stale appointment/employee context response → newest context wins
- **Scenario/feature chain:** Refresh A loads workspace then appointments/employees slowly → Refresh B loads newer context → A context finishes late → appointment picker/employee selector.
- **Kya test hua:** sibling async calls, loading flags, notices, branch/date scope, appointment/employee state, stale response and reset lifecycle trace ki.
- **UI/button status:** Appointment and employee selectors should reflect newest refresh only; stale context cannot overwrite newer list/notices.
- **Logic/API/backend/DB status:** Dedicated `contextOptionsRequestSequenceRef` ties appointment/employee result to latest workspace refresh; reset invalidates in-flight context.
- **Issue/bug:** **Fixed:** workspace latest-wins alone enough nahi tha; nested context async call late finish karke newer data overwrite kar sakti thi.
- **Root cause:** Secondary `Promise.allSettled` lifecycle had no request ownership token.
- **Fix:** Context sequence passed into `loadContextOptions` and checked before state writes.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static guard verified; A/B inverted appointment+employee responses, branch/session change **Runtime/manual verification needed**.
- **Remaining risk/next step:** Loading flags under aborted old/new requests visually verify karo.

### 10) Search-added product → Admin price/stock/deactivate → Refresh/Complete → money/stock authority
- **Scenario/feature chain:** Search off-page product → add → Admin changes price/availability/stock or terminal B sells last unit → local refresh → payment review → complete → invoice/stock/audit.
- **Kya test hua:** preserved local cart metadata vs fresh backend quote/complete, product branch setting, last-unit concurrency, payment total mismatch, transaction rollback, retry/idempotency trace ki.
- **UI/button status:** Off-page line can retain old display metadata until re-search/requote; Pay depends on server quote. Complete failure surfaces sale error and no client-side fake success.
- **Logic/API/backend/DB status:** Backend complete fresh product/branch price/availability resolves and stock posting remains transaction authority. Client preservation only prevents false cart loss; it does not authorize stale price/stock.
- **Issue/bug:** **No financial bypass found after fix.** Remaining UX risk: off-page item metadata may look stale before server re-quote/complete.
- **Root cause:** Initial catalog intentionally capped; preservation cannot itself refresh an item not returned in baseline.
- **Fix:** Financial semantics unchanged; safe cart preservation only. No blind stock/price policy change.
- **Files changed:** `pos/src/features/checkout/PosCheckout.tsx`, audit log.
- **Verification status:** Static backend authority passed; last-unit two-terminal, 409/500/timeout and exact money/stock rollback **Runtime/manual verification needed**.
- **Remaining risk/next step:** Consider targeted revalidation of dirty off-page cart IDs before payment modal only after runtime UX proof.

## Bug / material-gap status after Hunt 07

### Fixed safely in this run
- >200 catalog normal search discoverability.
- Barcode-only server search result hidden/unreachable outside baseline.
- Appointment service outside first 200 silently skipped.
- Missing appointment service could produce partial/false-success attach behavior.
- Repeated workspace refresh stale-response overwrite.
- Nested appointment/employee context stale-response overwrite.
- Search-added off-page cart item baseline refresh/reconciliation loss risk.

### Still pending — policy/runtime proof required, not blindly changed
- Immutable historical receipt branch/salon/legal-tax identity snapshot contract.
- Authoritative register/shift open-close, opening float, expected cash, variance approval and two-terminal close lock.
- Late refund/void accounting activity-date vs original-sale-date + tax/closed-period report policy.
- Non-cash external provider refund success/reconciliation contract.
- In-flight permission revoke micro-window and multi-terminal DB barrier outcomes.

## Deep Production Bug Hunt 07 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 70
- **Total audit units cumulative:** 150
- **Confirmed bugs/material gaps found/revalidated this batch:** 7 safe frontend/state/API defects around capped catalog + async refresh/appointment interactions; 5 policy/runtime high-risk areas remain pending.
- **Safe bugs fixed in code this batch:** 7 interaction defects fixed in `PosCheckout.tsx` without changing financial/data-model policy.
- **Code commits this run:** `79b96befdcd9eefb6437c86bfb8b6cd72d0dc3a5`, `5d118a8859eaf4647f1ecef04acdc2c41eaba788`.
- **Focused regression tests added:** 0 — POS has Playwright E2E script but no focused unit runner; connected environment me browser/backend runtime available nahi tha, fake test nahi add ki.
- **Verification:** Source diff and backend authority paths statically verified. Build/lint/E2E and live DB/concurrency/fault injection **Runtime/manual verification needed**.
- **Pending highest risks:** immutable receipt legal identity; missing register/cash-close lifecycle; late-refund tax/report policy; provider refund reconciliation; real multi-terminal/in-flight auth concurrency.
- **Next 10 deep scenario areas:** split-payment rounding 2/3 decimals; cash tender/change after quote price change; sale permission revoke at SaveChanges boundary; appointment service cancel at complete boundary; simultaneous membership/package purchase same customer; inventory adjustment vs return restock; held-bill restore with off-page item; receipt reprint after refund/void localized status; report export during refund commit; branch switch while catalog search + dirty payment both in-flight.
