# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Deep rule: har run me exactly 10 production scenarios audit honge. Har scenario me isolated flow + cross-feature interaction + stale state/concurrency + failure/retry + permission/branch/session change + DB/business invariant dekha jayega. Static source proof ko runtime proof nahi maana jayega; jahan live browser/API/DB proof nahi hai wahan `Runtime/manual verification needed` rahega.

## Audit history index
- **Batch 01–04 detailed history:** commit `3f36bec15d1adecde84127fd2425eea2822f5e01`.
- **Batch 05 detailed history:** commit `84a2486a00c5d7bae39e6174b4744d7668ba37ba`.
- **Batch 06 detailed history:** commit `6a997901c297455f52255364f797d7e26723f6d7`.
- **Batch 07 detailed history:** commit `1c701501300a3e3b024a40ea71a01515e1bbf564`.
- **Batch 08 detailed history:** commit `c431e3fe4bc6e4d43ba514b55017c303f2287607`.
- **Base feature audit cumulative:** 80 distinct Admin/POS features.
- **Targeted Admin Settings concurrency hotfix:** `09dc77e7a8db6c345482509d102e5ed61d81b662`; regression spec isolation head `2591f938d52df09f7e8778bbd3bbfbc429db7c74`.
- Current file latest deep-production batch ko rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 01 — 31 Aug 2026

### 1) POS — Completed sale receipt → history reprint → print/share recovery
- **Kya test/audit hua:** completed-sale receipt, invoice-history detail/reprint, receipt data snapshots, refund-visible totals aur 80mm print CSS trace kiya.
- **UI/button status:** Completed sale par Print + New Billing hai. Invoice history se receipt dubara load/reprint hoti hai. Dedicated share/download/PDF recovery action nahi hai.
- **Logic/API/backend/DB status:** History invoice backend snapshot data se aata hai; original payment rows aur refunded amount separately map hote hain. Print CSS receipt-only visibility aur 80mm page use karta hai.
- **Issue/bug:** Arabic mode me item ka `nameArabic` blank/missing hua to receipt item-name blank ho sakta tha. Share/download recovery bhi absent hai.
- **Root cause:** Receipt presentation Arabic field ko unconditional use karti thi; print workflow browser print par dependent hai.
- **Fix:** Arabic name missing ho to English snapshot fallback add kiya. Financial/invoice data untouched.
- **Files changed:** `pos/src/features/invoices/PrintableReceipt.tsx`.
- **Verification status:** Source re-fetch level fix verified; physical thermal printer/browser print/share runtime pending.
- **Remaining risk/next step:** 80mm printer, Arabic glyphs, reprint after partial refund aur print-dialog failure manually verify karo. Share/PDF product requirement decide karo. **Runtime/manual verification needed**.

### 2) POS — Tax + rounding + invoice/line discount + price override interaction
- **Kya test/audit hua:** quote, final sale re-price, percentage/amount discounts, line/invoice adjustment limits, override reason/permission, effective tax rate aur branch rounding flow trace kiya.
- **UI/button status:** Invalid discount/override aur missing reason UI se block hote hain; quote stale-response guard present hai.
- **Logic/API/backend/DB status:** Final sale old quote trust nahi karti; Serializable completion ke andar current catalog/tax/discount se re-price hota hai. Percentage >100, adjustment eligible amount se zyada, unauthorized discount/override aur tax-enabled-without-effective-rate backend reject karta hai.
- **Issue/bug:** Static trace me deterministic money-calculation defect confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification status:** Source invariants strong.
- **Remaining risk/next step:** KWD 3-decimal combinations: inclusive/exclusive tax, HALF_UP/HALF_EVEN/DOWN/UP, invoice + line discount, override + tax ke generated/runtime cases run karo. **Runtime/manual verification needed**.

### 3) POS + Inventory — Two terminals sell last stock concurrently
- **Kya test/audit hua:** stale catalog availability, quote-to-complete delay, two sale completions, stock ledger negative/reserved guard aur sale idempotency inspect kiya.
- **UI/button status:** Cart current snapshot se stock cap dikhata hai, lekin final authority backend hai; failed completion draft/payment state preserve karta hai.
- **Logic/API/backend/DB status:** Sale completion Serializable hai, final transaction me stock dubara post hota hai, `QuantityOnHand` zero se neeche aur reserved quantity se neeche jaana blocked hai. Idempotency same retry ko duplicate sale nahi banne deta.
- **Issue/bug:** Deterministic negative-stock race source level par confirm nahi hua.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification status:** Static concurrency guard passed.
- **Remaining risk/next step:** Do terminals par available=1 product ko same moment complete karke prove karo: ek invoice success, doosra conflict; duplicate invoice/payment/stock movement nahi. **Runtime/manual verification needed**.

### 4) Appointment → check-in/in-service → POS billing → cancel/no-show interaction
- **Kya test/audit hua:** appointment service rows, cart attach logic, customer/status matching, POS final completion, appointment lifecycle concurrency aur invoice-line appointment linkage trace kiya.
- **UI/button status:** POS sirf checked-in/in-service appointment select karta hai; appointment attach services cart me add karta hai.
- **Logic/API/backend/DB status:** POS completion appointment ko same Serializable transaction me Completed karta hai. Backend har sale service line ko ek unused `AppointmentServiceId` se match karta hai.
- **Issue/bug:** Same appointment me same service multiple separate rows ho to POS cart `type + itemId` identity se rows collapse/quantity merge kar sakta hai, jabki backend distinct appointment-service rows consume karna chahta hai. Billing conflict/incorrect attribution possible hai.
- **Root cause:** Cart line identity catalog item based hai; appointment line identity `AppointmentServiceId` based hai. Invoice line model ek appointment-service link rakhta hai.
- **Fix:** Data-model/cart identity ko guess karke quick patch nahi kiya.
- **Files changed:** None.
- **Verification status:** Cross-feature source mismatch confirmed.
- **Remaining risk/next step:** Appointment with same service twice (same/different employee/time) create → check-in → POS attach → complete test karo. Fix me cart line ko appointment-service identity preserve karni hogi. **Runtime/manual verification needed**.

### 5) Customer deactivate/reactivate → active appointment → POS billing
- **Kya test/audit hua:** Admin status toggle, customer active flag, appointment lifecycle aur POS active-customer lookup cross-check kiya.
- **UI/button status:** Pehle Admin active appointment wale saved customer ko bhi deactivate kar sakta tha.
- **Logic/API/backend/DB status:** Appointment lifecycle inactive customer ko automatically cancel nahi karti; POS saved customer resolution `IsActive=true` require karta hai. Isliye service chalne ke baad billing dead-end possible tha.
- **Issue/bug:** Non-terminal appointment रहते customer deactivate ho sakta tha aur baad me POS us customer ko bill nahi kar pata.
- **Root cause:** Customer status lifecycle aur appointment/POS lifecycle ke beech integrity guard missing tha.
- **Fix:** `AppointmentAwareCustomerManagementService` add karke deactivation se pehle same-salon non-terminal appointment check kiya; Completed/Cancelled/NoShow ke baad deactivation allowed. DI me decorator wire kiya. Explicit SQL-translatable terminal comparisons rakhe.
- **Files changed:** `backend/src/Salon.Infrastructure/Features/Customers/AppointmentAwareCustomerManagementService.cs`, `backend/src/Salon.Infrastructure/DependencyInjection.cs`.
- **Verification status:** Source + DI wiring re-check needed after final branch fetch; live API/DB test pending.
- **Remaining risk/next step:** BOOKED/CONFIRMED/CHECKED_IN/IN_SERVICE each status par deactivate 409, terminal statuses par success, reactivate normal—runtime verify karo. **Runtime/manual verification needed**.

### 6) Inventory transfer — approve → ship → receive concurrency/idempotency/business date
- **Kya test/audit hua:** transfer state machine, source stock-out, destination stock-in, version concurrency, stock idempotency, duplicate lifecycle requests aur dates inspect kiye.
- **UI/button status:** Lifecycle transitions backend-governed hain; shipped transfer cancel nahi ho sakta.
- **Logic/API/backend/DB status:** DRAFT→APPROVED→IN_TRANSIT→RECEIVED; ship/receive Serializable + version checked hain. Stock transactions transfer-specific idempotency use karte hain.
- **Issue/bug:** Destination receive stock transaction `LocalBusinessDate` me original `transfer.LocalTransferDate` use karta hai; actual receive date field/API nahi hai. Next-day receipt previous day inventory ledger me post ho sakta hai.
- **Root cause:** Transfer schema me separate local shipped/received business date absent hai.
- **Fix:** Schema/API/report semantics decide kiye bina date invent nahi ki.
- **Files changed:** None.
- **Verification status:** Source-level accounting-date gap confirmed.
- **Remaining risk/next step:** Aug-31 ship / Sep-01 receive runtime case se daily stock reports verify karo; separate receipt business date contract/migration likely chahiye. **Runtime/manual verification needed**.

### 7) Purchase order — partial receipts → additional receipt/void → close consistency
- **Kya test/audit hua:** PO lifecycle, receipt creation/post, over-receive guard, stock posting/reversal, received quantity recalculation aur close rule trace kiya.
- **UI/button status:** Partial receipt supported hai; receipt posting/void audited lifecycle hai.
- **Logic/API/backend/DB status:** Receipt Serializable hai, accepted qty remaining order se exceed nahi kar sakti, void stock + received qty reverse karta hai. Close only RECEIVED state se allowed hai aur all lines fully received check bhi hai.
- **Issue/bug:** Supplier short-ships/discontinues remainder to PARTIALLY_RECEIVED PO ko short-close/cancel-with-balance path nahi hai; document indefinitely open reh sakta hai despite `CloseReason` field existing.
- **Root cause:** State machine PARTIALLY_RECEIVED→RECEIVED only rakhta hai; controlled short-close business rule implement nahi hua.
- **Fix:** Remaining qty cancellation/accounting policy ke bina lifecycle change nahi kiya.
- **Files changed:** None.
- **Verification status:** Workflow gap source level par confirmed.
- **Remaining risk/next step:** Client policy define karo: short-close reason, cancelled remaining quantity snapshot, approval permission, supplier reporting effect. **Runtime/manual verification needed**.

### 8) Notification templates — placeholders + scope/language + delivery failure interaction
- **Kya test/audit hua:** Admin template editor, backend code/channel/body validation, enabled language, branch/salon scope, provider boundary aur retry visibility compare kiya.
- **UI/button status:** Template body hint stable placeholders use karne ko kehta hai; UI allowed-placeholder catalog/preview/invalid-placeholder error nahi dikhata.
- **Logic/API/backend/DB status:** Backend code/channel/length/scope/language/version validate karta hai, lekin body placeholder names/syntax validate nahi karta. Delivery provider/retry operations template editor se separated hain.
- **Issue/bug:** Typo/unknown placeholder template successfully save/activate ho sakta hai aur future dispatcher me unresolved text/failure de sakta hai. Operator delivery-failure visibility bhi incomplete hai.
- **Root cause:** Placeholder contract/renderer catalog abhi formalized nahi hai.
- **Fix:** Unknown placeholder list invent karke restrictive validation add nahi ki.
- **Files changed:** None.
- **Verification status:** Validation gap source level par confirmed.
- **Remaining risk/next step:** Per event/channel allowed placeholders define karo; backend parser + Admin live preview + activation-time validation + safe delivery error view add karo. **Runtime/manual verification needed**.

### 9) Reports — active filters → table → CSV export + Arabic locale
- **Kya test/audit hua:** active report key, committed date range, tabular paging, export API params, export button state aur number/money formatting inspect kiya.
- **UI/button status:** CSV current `reportKey` + committed `range.from/to` use karta hai, so page-size/page export mismatch nahi mila. Export button me dedicated `isExporting` lock/progress nahi hai.
- **Logic/API/backend/DB status:** Detail/export endpoints same report key/date range contract use karte hain. UI money/count formatting hardcoded `Intl.NumberFormat("en")` hai.
- **Issue/bug:** Rapid double-click multiple CSV downloads/requests kar sakta hai. Arabic Admin me report numbers/money English formatting me reh sakte hain.
- **Root cause:** Export operation state absent; formatter UI locale se connected nahi.
- **Fix:** Large Reports screen ko partial patch se regress nahi kiya; next focused UI patch + regression test me handle karna hai.
- **Files changed:** None.
- **Verification status:** Deterministic frontend gaps confirmed.
- **Remaining risk/next step:** `isExporting` lock + locale-aware formatter add karo; English/Arabic same raw values aur CSV row parity verify karo. **Runtime/manual verification needed**.

### 10) Admin — dirty form → global branch switch / permission-session change
- **Kya test/audit hua:** AdminShell branch selector, `switchBranch`, keyed Outlet remount, local form drafts aur stale-permission session invalidation cross-check kiya.
- **UI/button status:** Global branch selector directly switch karta hai; unsaved-form warning/dirty registry nahi hai.
- **Logic/API/backend/DB status:** Successful branch switch current branch ID change karta hai aur `<Outlet key={currentBranchId}>` child page remount karta hai. Role permission stale token server reject karta hai, which can clear session.
- **Issue/bug:** Branch-specific editor me unsaved draft ho aur global branch switch ho to draft silently lose ho sakta hai. Permission revoke/session expiry ke time bhi dirty changes recoverable nahi hain.
- **Root cause:** App-level dirty-form contract/navigation blocker absent hai; forms local state independently manage karte hain.
- **Fix:** One page par ad-hoc confirm add nahi kiya; shared dirty-state registry/navigation guard chahiye. Earlier Settings sibling-save stale-version bug targeted hotfix se already fixed hai.
- **Files changed:** None in this scenario.
- **Verification status:** Deterministic remount/data-loss path source level par confirmed.
- **Remaining risk/next step:** Shared `useDirtyForm`/registry se branch switch, navigation, logout ko warn/block karo; successful save/reset par clean state clear ho. **Runtime/manual verification needed**.

## Deep Production Bug Hunt 01 summary
- **Exactly deep scenarios audited:** 10
- **Base distinct feature audit:** 80
- **Deep scenarios cumulative:** 10
- **Total audit units:** 90 (80 feature audits + 10 cross-feature scenarios; deep scenarios distinct features nahi hain)
- **Material bugs/gaps found in this deep batch:** 10
- **Safe bugs fixed in this deep batch:** 2
- **Safe fixes:** Arabic receipt missing-name fallback; active appointment रहते customer deactivation blocked.
- **Historical counters incl. previous batches + targeted Settings hotfix + this deep batch:** 63 bugs/material gaps found, 12 safe fixes (historic audit counters; gaps and confirmed bugs combined).
- **Highest pending risks:** repeated appointment-service billing identity, transfer receipt business-date semantics, partial-PO short-close, notification placeholder contract, Reports Arabic/export lock, global dirty-form branch/session protection, POS receipt share/download recovery.
- **Next 10 deep scenario area:** POS return-after-partial-refund concurrency; void-vs-refund race; membership/package purchase→benefit consume→refund rollback; loyalty earn/redeem→void/refund; appointment reschedule while POS draft attached; inventory goods-receipt void after downstream stock sale; product deactivate while held/cart draft exists; employee deactivate while appointment/POS draft assigned; branch deactivate with open appointments/inventory/POS state; setup/admin settings changes while active POS sessions are open.
