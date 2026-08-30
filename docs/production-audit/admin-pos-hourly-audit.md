# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Rule: har batch me exactly 10 naye/adhure features audit karne hain. Static code audit ko runtime test nahi maana jayega; jahan browser/API/DB run proof nahi mila wahan `Runtime/manual verification needed` likha jayega.

## Audit history index
- **Batch 01–04 detailed history:** commit `3f36bec15d1adecde84127fd2425eea2822f5e01` par available hai.
- **Batch 05 detailed history:** commit `84a2486a00c5d7bae39e6174b4744d7668ba37ba` par available hai.
- **Batch 01–05 cumulative audited features:** 50.
- **Batch 01–05 safe fixes:** Arabic receipt POSTED translation, Dashboard Arabic sales copy, Customer Signup retry/stale-response guard, Held Bill metadata restore, POS new-customer trimmed validation.
- Current file latest detailed batch ko rakhta hai; purane batches immutable Git commits se traceable hain.

## Batch 06 — 31 Aug 2026

### 1) POS — Catalog 200-item limit / discoverability
- **Kya test/audit hua:** checkout workspace catalog load, backend catalog query, type merge/order aur local search/filter path review kiya.
- **UI/button status:** Catalog tabs, search, result count aur Refresh button present hain. Search current loaded array par client-side filter hota hai.
- **Logic/API/backend/DB status:** POS frontend `/api/pos/catalog?branchId=...&limit=200` call karta hai. Backend services/products/memberships/packages ko query karta hai aur final merged result par `Take(query.Limit)` lagata hai.
- **Issue/bug:** 200 se zyada sellable catalog items hone par item initial payload ke bahar ho sakta hai aur current local search se operator usko dhoondh nahi paayega. Backend search capability hai, frontend usse checkout search me use nahi kar raha.
- **Root cause:** Checkout catalog ek fixed 200-record snapshot load karta hai aur search server-side discovery ko call nahi karta.
- **Fix:** Pagination/search interaction contract aur large-catalog UX ko bina browser/API regression proof ke patch nahi kiya.
- **Files changed:** None.
- **Verification:** Static limit path confirmed.
- **Remaining risk/next step:** 201+ mixed catalog dataset par item #201 search/add test karo; preferred fix server-backed debounced search ya proper pagination/infinite catalog hai. **Runtime/manual verification needed**.

### 2) POS — Catalog stale availability / reconciliation
- **Kya test/audit hua:** stored/held draft restore, `reconcileCatalog`, latest price/stock metadata replacement aur missing catalog item behaviour review kiya.
- **UI/button status:** Refresh workspace current catalog ko reload karta hai aur tracked-stock cards latest loaded quantity dikhate hain.
- **Logic/API/backend/DB status:** `reconcileCatalog` same type+id milne par latest catalog data se draft line replace karta hai; zero-stock tracked product remove hota hai. Lekin latest map me item missing ho to old draft line preserve hoti hai.
- **Issue/bug:** Fixed 200 catalog snapshot ki wajah se valid item sirf limit ke bahar hone par bhi reconcile me `missing` dikhega; isliye old stored price/availability metadata line me preserve ho sakta hai. Final quote/post server authoritative reprice karta hai, par cart preview stale reh sakta hai.
- **Root cause:** Reconciliation `missing = unavailable` assume nahi karta (sahi safety), par limited snapshot complete catalog authority bhi nahi hai.
- **Fix:** Missing line ko blindly remove nahi kiya kyunki woh genuinely active item ho sakta hai jo 200-limit ke bahar hai.
- **Files changed:** None.
- **Verification:** Static stale-preview risk confirmed; server quote authority present.
- **Remaining risk/next step:** Held bill me item >200, changed price, changed stock aur deactivated item cases run karke catalog completeness/search contract fix karo. **Runtime/manual verification needed**.

### 3) POS — Branch switch with unsaved draft
- **Kya test/audit hua:** draft-data detection, branch selector, switch confirmation, branch-scoped stored draft aur failure recovery review kiya.
- **UI/button status:** Multiple branches par selector enabled hota hai; switch busy state selector disable karta hai. Draft present ho to confirmation dialog aata hai.
- **Logic/API/backend/DB status:** `hasDraftData` lines/customer/guest/notes/discount/appointment/employee/adjustment state cover karta hai. `onSwitchBranch` fail ho to current workspace/draft retained rehta hai aur error show hota hai. Branch-wise localStorage key separate hai.
- **Issue/bug:** Deterministic unsaved-draft loss defect is pass me confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static guard passed.
- **Remaining risk/next step:** Cancel/confirm switch, network failure during switch aur branch A/B stored draft restore browser par verify karo. **Runtime/manual verification needed**.

### 4) POS — Complete-sale idempotency retry
- **Kya test/audit hua:** quote generation, idempotency key lifecycle, complete-sale retry aur draft mutation invalidation review kiya.
- **UI/button status:** Completing state duplicate submit ko block karta hai; failed sale error ke baad operator same review flow se retry kar sakta hai.
- **Logic/API/backend/DB status:** Successful quote par key create hoti hai. `completeSale` existing key reuse karta hai; catch/failure me key clear nahi hoti. Draft/quote-invalidating change par key reset hoti hai; success par key null hoti hai.
- **Issue/bug:** Same unchanged sale retry ke liye deterministic duplicate-post defect confirm nahi hua; client correctly same idempotency key preserve karta hai.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static idempotency lifecycle passed; backend duplicate-request proof runtime pending.
- **Remaining risk/next step:** Response-lost/timeout simulation me same key se retry karke exactly-one invoice/payment/stock post prove karo. **Runtime/manual verification needed**.

### 5) POS — Payment / post failure recovery
- **Kya test/audit hua:** split/simple payment validation, non-cash reference, cash tender, post error handling, payment-review state aur retry behaviour review kiya.
- **UI/button status:** Payment totals mismatch, reference/tender validation, completing lock aur visible sale error available hain. Failed post par payment/draft data reset nahi hota.
- **Logic/API/backend/DB status:** POST failure catch sirf error set karta hai; quote/payments/idempotency key intact rehte hain. Success ke baad completed receipt state aata hai.
- **Issue/bug:** Deterministic client data-loss defect confirm nahi hua. Ambiguous network timeout me operator ko `payment may already be posted, retry safely` jaisa explicit state nahi milta; correctness backend idempotency par depend karti hai.
- **Root cause:** Generic error UX transport failure aur authoritative business rejection ko operator-facing level par differentiate nahi karta.
- **Fix:** Provider/payment state guess karke financial messaging/flow change nahi kiya.
- **Files changed:** None.
- **Verification:** Static retry-preservation passed.
- **Remaining risk/next step:** 409/422/500/network timeout/response-lost cases run karo aur ambiguous outcome ke liye invoice lookup/retry UX define karo. **Runtime/manual verification needed**.

### 6) Administration — Optimistic concurrency UX
- **Kya test/audit hua:** Branch edit/status flow ko representative Admin versioned mutation ke roop me review kiya; version number payload, submit lock, error rendering aur data refresh path check kiya.
- **UI/button status:** Submit busy lock aur InlineAlert present hain. Edit draft original `versionNumber` carry karta hai.
- **Logic/API/backend/DB status:** Update/status APIs version number ke saath mutation bhejte hain; request failure ApiError ke roop me screen par dikh sakta hai.
- **Issue/bug:** Stale-version/concurrency conflict ke liye dedicated `someone else changed this record -> reload latest` recovery action current Branch editor me nahi hai. Generic error ke baad old draft/version wahi rehta hai, operator same stale save repeat kar sakta hai.
- **Root cause:** Optimistic concurrency backend contract UI me generic request error ke roop me surface hota hai; refresh/rebase workflow absent hai.
- **Fix:** Common 409/412 contract sab Admin modules ke liye verify kiye bina ek panel-specific workaround nahi add kiya.
- **Files changed:** None.
- **Verification:** Static UX gap identified.
- **Remaining risk/next step:** Do admin sessions se same Branch edit karke exact status/problem response verify karo; common conflict alert + Reload latest action design-system level par add karo. **Runtime/manual verification needed**.

### 7) Administration — Image upload validation / recovery
- **Kya test/audit hua:** shared image picker, accepted MIME types, 5 MB copy, upload API error path, retry/reset behaviour aur backend media validation cross-check kiya.
- **UI/button status:** Preview, Upload/Change, Remove, busy state aur inline error present hain. Same file retry ke liye input value finally reset hoti hai.
- **Logic/API/backend/DB status:** Backend max 5 MB, JPEG/PNG/WebP allow-list, signature validation, permissions, rate limit aur storage quota enforce karta hai.
- **Issue/bug:** Client label 5 MB/type rule batata tha lekin upload se pehle file size/type explicitly validate nahi karta tha; invalid/oversize file unnecessary request/rate-limit slot consume kar sakti thi.
- **Root cause:** `<input accept>` ko UX filter maana gaya tha, semantic preflight validation missing thi.
- **Fix:** Shared `ImageUploadField` me JPEG/PNG/WebP MIME allow-list aur 5 MB preflight add ki; invalid file par clear inline error aur input reset hota hai. Simple Hinglish developer comment add kiya, server ko final authority rakha.
- **Files changed:** `admin/src/shared/ImageUploadField.tsx`.
- **Verification:** Source-level fix re-fetched on `development`; backend constants/rules se exact match verified. Browser smoke pending.
- **Remaining risk/next step:** 0-byte, renamed fake image, 5 MB boundary, 429 quota/rate-limit aur same-file retry browser/API par test karo. **Runtime/manual verification needed**.

### 8) Admin Reports — Catalog fallback / setup-required states
- **Kya test/audit hua:** report catalog fetch, fallback sales definitions, category tabs, availability/setup message aur export gating review kiya.
- **UI/button status:** Catalog milne par unavailable report option me `Setup required` dikh sakta hai aur info alert render hota hai.
- **Logic/API/backend/DB status:** `getReportCatalog` failure silently `catalog=[]` karta hai; UI fallback sales reports ko sab `isAvailable: true` ke saath synthesize karta hai.
- **Issue/bug:** Catalog API temporarily fail ho to genuinely setup-required sales report fallback me available dikh sakta hai; operator real configuration state aur catalog-load failure distinguish nahi kar paata.
- **Root cause:** Transport failure aur intentional fallback same empty-catalog state me collapse ho rahe hain.
- **Fix:** Availability ko guess karke disable nahi kiya; catalog error state/Retry UX ko separate safe follow-up chahiye.
- **Files changed:** None.
- **Verification:** Static fallback ambiguity confirmed.
- **Remaining risk/next step:** Catalog 500/offline + setup-required report scenario test karo; catalog load warning + Retry aur last-known/explicit fallback state add karo. **Runtime/manual verification needed**.

### 9) Admin Reports — Pagination / range stale-data handling
- **Kya test/audit hua:** draft dates vs applied range, page reset, page-size change, tabular request lifecycle, mounted guard, total rows/pages aur loading state review kiya.
- **UI/button status:** Invalid range Apply disabled hai; Apply/loading guard aur Previous/Next controls present hain.
- **Logic/API/backend/DB status:** New request old response ko unmounted guard se state me overwrite nahi karne deta. Lekin request start par previous `tabularReport` clear nahi hota; `totalRows` sirf `reportKey` match check karta hai.
- **Issue/bug:** Range/page/pageSize change ke dauran old rows aur old total temporarily naye selected controls ke neeche render ho sakte hain jab tak fresh request return na kare. Ye stale-data UX bug hai; financial data mutate nahi hota.
- **Root cause:** Request identity me range/page/pageSize state bind nahi hai aur loading ke waqt previous table snapshot visible rehta hai.
- **Fix:** Full Reports component regression test bina is run me state lifecycle patch combine nahi kiya.
- **Files changed:** None.
- **Verification:** Static stale-render path confirmed.
- **Remaining risk/next step:** Slow network par Page 1→2, 25→100 rows aur date Apply test karo; request-key matched response state ya loading-time table reset/skeleton use karo. **Runtime/manual verification needed**.

### 10) POS — Global error / offline recovery
- **Kya test/audit hua:** `navigator.onLine`, online/offline listeners, workspace load failure retry, catalog refresh, sale errors aur network status presentation review kiya.
- **UI/button status:** Sidebar/profile/quickbar me online/offline indicator hai. Initial workspace failure dedicated Retry screen deta hai; loaded workspace me generic alert + Refresh available hai.
- **Logic/API/backend/DB status:** Offline event sirf status state update karta hai; quote/sale actions automatically queue nahi hote aur explicit offline transaction mode present nahi hai.
- **Issue/bug:** Loaded POS offline hone par operator payment/confirm flow attempt kar sakta hai aur generic request failure milega; clear `online required` action guard/retry guidance nahi hai. Agar product intended online-only hai to UX incomplete hai, data corruption static source me confirm nahi hui.
- **Root cause:** Connectivity indicator presentation aur transactional action policy separate hain.
- **Fix:** Offline sales queue/cache jaisa high-risk architecture blindly add nahi kiya.
- **Files changed:** None.
- **Verification:** Static online-only recovery gap identified.
- **Remaining risk/next step:** Checkout open karke network disconnect, quote, complete sale, reconnect aur Refresh/Retry test karo; online-only policy ho to pay/confirm par explicit offline guard add karo. **Runtime/manual verification needed**.

## Batch 06 Production-readiness summary
- **Batch audited features:** 10
- **Cumulative audited features:** 60
- **Bugs / material gaps found in this batch:** 7
- **Bugs fixed safely in this batch:** 1
- **Safe fix:** shared Admin image uploader ab invalid MIME/oversize file ko request se pehle reject karta hai; backend validation final authority hai.
- **Confirmed strong guards:** unsaved branch-switch confirmation, branch-scoped stored drafts, quote/sale idempotency-key retry preservation, payment draft preservation after post failure, backend media signature/size/type enforcement.
- **Pending high risks:** large catalog >200 discoverability, limited-snapshot stale cart preview, ambiguous payment timeout UX, Admin concurrency conflict recovery, Reports catalog-failure ambiguity, Reports stale rows during request, explicit POS offline transaction policy.
- **Next 10 feature area:** POS barcode tools exact-match/duplicate handling, POS held-bill storage isolation, POS invoice history pagination/search, POS refund quantity/amount validation, Admin media gallery upload validation, Admin session/token-expiry recovery, Admin destructive-action confirmation consistency, Reports export busy/duplicate-click guard, Reports locale/currency formatting, Admin/POS accessibility keyboard-focus/error-summary pass.
