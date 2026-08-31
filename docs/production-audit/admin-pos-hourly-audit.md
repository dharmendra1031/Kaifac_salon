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
- **Deep Production Bug Hunt 04:** commit `44d683dd7d8200b5c0f5ce88e33112e292c490de` contains the previous audit-log state.
- **Base distinct Admin/POS features audited:** 80.
- Current file latest deep batch rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 05 — 31 Aug 2026

### 1) Refund → server commit → response timeout → same-key retry → stock/report/audit
- **Scenario/feature chain:** Posted invoice → Refund form → `/api/pos/returns` → DB commit → response lost/timeout → same form retry → refund payment → product restock → customer/benefit reversal → audit/outbox → reports.
- **Kya test hua:** frontend submit lock, refund idempotency-key lifecycle, changed financial draft par key reset, backend outer/inner retry lookup, request hash, parent-payment remaining amount, exact refund total, stock posting key aur single transaction trace ki.
- **UI/button status:** Processing ke dauran repeat submit blocked hai. Failure/timeout par same refund key retained rehti hai; amount/line/disposition/reason change karne par key clear hoti hai. Success ke baad invoice refresh hota hai.
- **Logic/API/backend/DB status:** `ReturnAsync` current permission resolve karta hai, `Serializable` transaction me invoice reload karta hai, same key/same hash replay return karta hai, same key/different payload conflict karta hai. Refund, stock, benefit/customer update, invoice settlement, audit/outbox ek transaction boundary me save hote hain.
- **Issue/bug:** **No deterministic duplicate-refund or duplicate-restock source bug found.**
- **Root cause:** N/A; retry contract frontend + backend + DB transaction me aligned hai.
- **Fix:** None required.
- **Files changed:** audit log only for this scenario.
- **Verification status:** Static source invariant passed; commit-after-response-drop, 400/401/403/409/500/timeout fault injection **Runtime/manual verification needed**.
- **Remaining risk/next step:** Same-key timeout replay me exactly one `SalesReturn`, refund payment, stock movement, audit/outbox aur correct report net assert karo.

### 2) Refund user vs Void user → same invoice → concurrent submit
- **Scenario/feature chain:** Posted paid invoice → terminal A partial/full refund → terminal B void → refund payments → stock reversal → settlement/status history → reports.
- **Kya test hua:** two-user stale invoice, void version check, prior-return/refund guards, return refundable-value guard, serializable transaction aur concurrency exception mapping trace ki.
- **UI/button status:** Dono users stale detail par action button dekh sakte hain; local `isProcessing` sirf same tab double-click rokti hai, cross-user authority backend hai.
- **Logic/API/backend/DB status:** Void fresh invoice par `POSTED`, exact version, no posted return/refund verify karta hai. Return fresh invoice par `POSTED` + remaining refundable value verify karta hai. Dono serializable transaction use karte hain, isliye one-winner intent strong hai.
- **Issue/bug:** **No static double-refund/void bypass found**, lekin SQL lock/deadlock outcome live barrier ke bina fully proven nahi hai.
- **Root cause:** Multi-writer race database isolation/locking behavior par depend karti hai.
- **Fix:** Financial lifecycle policy blindly change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source guards passed; two-session barrier concurrency **Runtime/manual verification needed**.
- **Remaining risk/next step:** Refund-first aur void-first dono order run karo; loser deterministic 409/concurrency de, duplicate refund/stock/audit na bane.

### 3) Appointment checked-in/in-service → POS payment review → Admin cancel/reschedule/update
- **Scenario/feature chain:** Customer → Appointment → POS attach → service/employee cart → Quote → payment review open → Admin appointment mutation → Complete.
- **Kya test hua:** Admin update version + scheduling mutability, POS stale appointment state, complete-time re-pricing, appointment status/date/customer/service match, permission/session change aur rollback path trace ki.
- **UI/button status:** Payment modal stale appointment details temporarily dikha sakta hai; branch/draft changes modal reset karte hain, lekin remote Admin mutation push-based UI refresh nahi karti.
- **Logic/API/backend/DB status:** POS complete fresh pricing chalata hai. `ResolveAppointmentAsync` sirf current `CHECKED_IN/IN_SERVICE`, same branch/business date, same customer aur matching appointment-service lines accept karta hai. Admin appointment writes version-checked/serializable hain.
- **Issue/bug:** **No backend stale-appointment completion bypass found.** Stale UI/error recovery runtime concern hai.
- **Root cause:** Client cached appointment vs authoritative backend lifecycle.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static revalidation passed; cancel/reschedule/service-edit during payment review with 409/404 and zero invoice/payment/stock writes **Runtime/manual verification needed**.
- **Remaining risk/next step:** Checked-in and in-service states separately mutate karke exact error UX, cart preservation aur re-quote path verify karo.

### 4) Membership/package cart → quote → customer deactivated by Admin → Complete
- **Scenario/feature chain:** Saved customer → membership/package add → Quote → Admin customer deactivate/delete/update → payment → Complete → purchased benefit → invoice/customer history.
- **Kya test hua:** benefit line saved-customer requirement, fresh customer lookup, plan/package branch availability, stale selected customer, permission and transaction rollback trace ki.
- **UI/button status:** POS selected customer stale reh sakta hai aur payment modal open reh sakta hai; remote customer status push nahi hai.
- **Logic/API/backend/DB status:** Complete re-prices. `ResolveCustomerAsync` active + non-deleted customer hi accept karta hai; membership/package branch availability bhi fresh DB se resolve hoti hai. Customer invalid hone par benefit posting/invoice commit start nahi hona chahiye.
- **Issue/bug:** **Deactivate/delete path backend-safe.** Stale UI recovery and any future merge/remap policy still incomplete.
- **Root cause:** Cached frontend identity vs current master-data state.
- **Fix:** Customer/business policy change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Static guard passed; deactivate/delete/update after quote, then 404/409 and zero benefit/invoice writes **Runtime/manual verification needed**.
- **Remaining risk/next step:** Membership and package separately; customer reactivate, plan deactivate, branch availability change and retry matrix run karo.

### 5) Historical receipt reprint → customer/item/payment/branch master edits
- **Scenario/feature chain:** Sale → invoice snapshots → receipt → later Admin customer/service/product/payment/branch identity edit → invoice history → reprint.
- **Kya test hua:** Receipt fields ko invoice snapshot vs live workspace source ke against trace kiya, refund/void status re-read aur historical display stability dekhi.
- **UI/button status:** Customer/item/payment name historical invoice result se render hote hain; reprint current selected invoice detail use karta hai. Receipt header current `workspace.branch` salon/branch name, address, phone, email use karta hai.
- **Logic/API/backend/DB status:** Invoice customer/item/payment/tax/price snapshots persist hote hain, isliye master edits un values ko rewrite nahi karte. Branch/salon receipt identity ka equivalent immutable invoice snapshot source proof nahi mila.
- **Issue/bug:** **Confirmed material historical-document gap:** branch/salon master edit ke baad purane receipt ka header change ho sakta hai.
- **Root cause:** Receipt business identity current workspace se aati hai, immutable invoice snapshot se nahi.
- **Fix:** Data-model/document-retention policy clear bina schema fields add nahi kiye.
- **Files changed:** audit log only.
- **Verification status:** Source mismatch confirmed; legal/fiscal immutable-receipt requirement and before/after print **Runtime/manual verification needed**.
- **Remaining risk/next step:** Required receipt identity snapshot fields define karo (salon/branch name, address, tax identity, contact) aur migration/reprint policy approve karke implement karo.

### 6) Dirty POS payment → shift/register close → cash reconciliation
- **Scenario/feature chain:** Cart → cash/split payment draft → shift/register close → pending sale → cash drawer/report/audit → next shift.
- **Kya test hua:** POS UI me current-shift indicator, backend feature search, dirty payment lifecycle, branch/session change aur close-time financial invariant trace ki.
- **UI/button status:** UI `Current Shift` status dikhati hai, lekin authoritative open/close/register settlement action ka production workflow source me nahi mila.
- **Logic/API/backend/DB status:** Scoped search me shift/register close entity/service/API/transaction evidence nahi mila; sale payment transactions independent POS invoice flow me hain.
- **Issue/bug:** **Confirmed production-readiness material gap:** authoritative register/shift open-close + cash reconciliation lifecycle prove/implement nahi hai.
- **Root cause:** Current UI shift representation business transaction contract se backed nahi dikhti.
- **Fix:** Cash-control/business policy invent nahi ki; blind financial workflow add nahi kiya.
- **Files changed:** audit log only.
- **Verification status:** Source gap confirmed; required register ownership, opening float, close count, variance approval and dirty-sale policy **Runtime/manual/product verification needed**.
- **Remaining risk/next step:** Shift/register domain contract define karke POS complete/refund/void/report linkage aur two-terminal close locking design karo.

### 7) Payment modal open → dirty draft → branch switch/session branch refresh
- **Scenario/feature chain:** Branch A cart → Quote → payment/split modal → branch selector → confirm dirty switch → Branch B workspace/catalog → old payment response/race.
- **Kya test hua:** dirty-draft confirmation, provider branch draft separation, quote request sequence, payment state/idempotency reset, customer/appointment/employee context reset aur backend branch permission trace ki.
- **UI/button status:** Dirty data par branch switch confirmation aata hai. Branch change effect quote/payments/payment-review/payment/split modal close karta hai aur sale idempotency key clear karta hai.
- **Logic/API/backend/DB status:** New workspace branch-scoped load hota hai; complete request sale branch carry karta hai aur backend current DB access + branch runtime re-check karta hai. Request sequence stale quote response ko ignore karta hai.
- **Issue/bug:** **No source cross-branch payment submission bug found.**
- **Root cause:** N/A; branch transition cleanup explicitly implemented hai.
- **Fix:** None required.
- **Files changed:** audit log only.
- **Verification status:** Static state reset passed; branch switch during in-flight quote/workspace/complete and 401/403 response race **Runtime/manual verification needed**.
- **Remaining risk/next step:** Slow network ke saath Branch A modal → Branch B switch; old response UI/receipt/active draft me leak na ho verify karo.

### 8) Admin payment-method enable/disable → POS workspace refresh → select method → Complete
- **Scenario/feature chain:** Admin payment configuration → POS workspace → payment modal → selected country-approved method → Admin disable/branch override → Complete → invoice payment snapshot.
- **Kya test hua:** seeded country payment catalog, workspace allow-list, final completion validation, branch override, enabled/active flags, stale payment selection and error path compare kiya.
- **UI/button status:** Workspace India me `CASH/CARD/UPI/NET_BANKING/WALLET` aur Kuwait me `CASH/CARD/WAMD/KNET/VISA/MASTERCARD/APPLE_PAY` expose kar sakta tha. Before fix UI-listed extended method final submit par unavailable fail ho sakta tha.
- **Logic/API/backend/DB status:** **Confirmed bug:** `ValidatePaymentsAsync` purani smaller allow-list use kar raha tha, jabki workspace/seeder full country contract use karte the. Complete-time enabled/active/branch-override recheck otherwise correct hai.
- **Issue/bug:** **Fixed deterministic production bug** — workspace-visible valid methods completion backend reject kar sakta tha.
- **Root cause:** Country payment allow-list do backend paths me drift ho gayi thi.
- **Fix:** Completion validator ko same IN/KW country-approved set aur unsupported-country fail-fast contract par sync kiya; concise Hinglish developer comment add kiya. Unrelated accidental diff same run me clean kiya.
- **Files changed:** `backend/src/Salon.Infrastructure/Features/Pos/PosManagementService.cs`, audit log.
- **Verification status:** Source contract now aligned. Existing tests me Infrastructure/DB POS integration test project nahi mila, isliye fake focused test add nahi kiya. Har payment method + disable-after-modal + 404 UX **Runtime/manual verification needed**.
- **Remaining risk/next step:** IN/KW each method complete, split-payment mixed methods, branch override disable after quote, retry same idempotency key and invoice payment snapshot verify karo.

### 9) Tax effective-date rollover → quote before boundary → Complete after branch business date/rate change
- **Scenario/feature chain:** Admin tax rate effective date → branch timezone/business date → POS quote → midnight/effective-date rollover → payment review → Complete → invoice tax snapshots → tax report.
- **Kya test hua:** Admin date/version validation + submit lock, branch-scoped rate context, POS current business-date validation, fresh complete-time pricing/tax resolution, rounding/tax snapshots and stale quote risk trace ki.
- **UI/button status:** Admin rate form invalid ranges/status context block karta hai; however new rate ka default `effectiveFrom` browser local date se banta hai, branch runtime date se nahi. POS payment modal server quote show karta hai.
- **Logic/API/backend/DB status:** POS `PriceAsync` branch runtime `TodayLocalDate` authority use karta hai aur manual sale ko current business date se bind karta hai; Complete fresh runtime + tax pricing dobara resolve karta hai. Invoice tax components/rates snapshot hote hain.
- **Issue/bug:** **No tax calculation source bypass found**, par remote-admin browser-date vs branch-date default aur quote-to-midnight UX material edge hai.
- **Root cause:** Admin default date browser timezone based hai; financial authority backend branch timezone based hai.
- **Fix:** Financial effective-date policy bina runtime/product proof change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Static authority path passed; India/Kuwait timezone boundary, rate activation/deactivation, 409/requote behavior and midpoint rounding **Runtime/manual verification needed**.
- **Remaining risk/next step:** Quote boundary ke dono sides complete karo; invoice tax snapshot, displayed total, payment total mismatch recovery aur tax report reconciliation verify karo.

### 10) Daily sales/report view → late refund/void → closed-day totals and payment/tax reconciliation
- **Scenario/feature chain:** Sale day D → report viewed/exported → day D+1 refund/void → invoice refunded/status mutation → stock → payments → sales/tax/operational reports.
- **Kya test hua:** report queries ka invoice status/date source, `RefundedAmount` net calculation, refund payment direction, void exclusion, tax snapshot aggregation aur concurrent read/write semantics trace ki.
- **UI/button status:** Reports fresh load par current DB projection dikhate hain; immutable “day closed” snapshot/lock UI evidence nahi mila.
- **Logic/API/backend/DB status:** Sales aggregates `POSTED` invoices ko original `LocalBusinessDate` par group karke current `GrandTotalAmount - RefundedAmount` use karte hain, so late refund historical sale-day net restate karta hai. Void invoice `POSTED` query se disappear hota hai. Operational payment rows refunds ko negative karte hain but invoice business date se bucket karte hain. Tax summary original posted invoice tax components read karti hai; explicit return-tax activity/closed-period adjustment model source proof nahi mila.
- **Issue/bug:** **Confirmed material reporting-policy gap/inconsistency risk:** late refund/void ka “original sale day restatement vs refund activity day” contract aur immutable daily-close behavior defined/proven nahi hai.
- **Root cause:** Reports live mutable invoice state project karte hain; accounting close/activity-date policy separate persisted contract nahi dikhti.
- **Fix:** Financial/reporting policy bina product/accounting approval change nahi ki.
- **Files changed:** audit log only.
- **Verification status:** Source semantics confirmed; expected accounting policy, concurrent report read during refund/void, tax reversal and exported-day reconciliation **Runtime/manual verification needed**.
- **Remaining risk/next step:** Decide/report separately `sale-date net`, `refund activity`, `tax adjustment`, and optional closed-period snapshot; then late refund/void fixtures se reconcile karo.

## Deep Production Bug Hunt 05 summary
- **Exactly deep scenarios audited this run:** 10
- **Base distinct audited features:** 80
- **Deep scenarios cumulative:** 50
- **Total audit units cumulative:** 130
- **Confirmed bugs/material gaps found this batch:** 4 — payment-method workspace/completion contract drift; historical receipt branch/salon identity not snapshotted for stable reprint; authoritative shift/register close + cash reconciliation workflow not proven; late refund/void reporting/day-close semantics unresolved. Tax browser-date vs branch-date is an additional runtime-sensitive edge, not promoted to financial bug without proof.
- **Safe bugs fixed in code this batch:** 1 — final sale completion now accepts the same country-approved payment method set exposed by workspace/seeder.
- **Focused regression tests added:** 0 — current backend test tree has Application tests but no existing Infrastructure/DB POS integration setup for this service; fake coverage nahi add ki.
- **Verified strong invariants:** refund timeout same-key replay intent; return/void serializable fresh-state guards; appointment/current-customer complete-time revalidation; branch-switch payment state cleanup; invoice customer/item/payment/tax snapshots; complete-time payment enabled/override recheck; complete-time branch-date tax re-pricing.
- **Code commits this run:** `e5776e13806f55dad324af5c633c6f0cba16acd3` (payment fix) + `7f21978faf67c3ba08cb4657a6e9c633073b5bba` (removed accidental unrelated/invalid history-field drift; final effective source diff remains scoped).
- **Pending highest risks:** real timeout-after-commit refund replay; refund-vs-void SQL barrier race; immutable receipt business identity contract; missing register/shift close financial lifecycle; branch-timezone tax rollover UX; accounting/report policy for late refunds/voids.
- **Next 10 deep scenario areas:** sequential partial-return rounding remainder; non-cash refund external-reference/provider reconciliation; refund/void permission revoke while confirm dialog open; appointment employee reassignment vs POS employee attribution; product deactivate/branch availability change after quote; membership/package plan deactivate or expiry at midnight before complete; catalog >200 items + server search/pagination; immutable receipt branch/tax identity snapshot design; authoritative register open-close/cash variance/two-terminal locking; report activity-date vs original-sale-date tax/refund reconciliation.
