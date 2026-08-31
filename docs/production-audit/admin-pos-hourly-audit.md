# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Deep rule: har run me exactly 10 production scenarios audit honge. Har scenario me isolated flow + cross-feature interaction + stale state/concurrency + failure/retry + permission/branch/session change + DB/business invariant dekha jayega. Static source proof ko runtime proof nahi maana jayega; jahan live browser/API/DB proof nahi hai wahan `Runtime/manual verification needed` rahega.

## Audit history index
- **Batch 01–04 detailed history:** commit `3f36bec15d1adecde84127fd2425eea2822f5e01`.
- **Batch 05 detailed history:** commit `84a2486a00c5d7bae39e6174b4744d7668ba37ba`.
- **Batch 06 detailed history:** commit `6a997901c297455f52255364f797d7e26723f6d7`.
- **Batch 07 detailed history:** commit `1c701501300a3e3b024a40ea71a01515e1bbf564`.
- **Batch 08 detailed history:** commit `c431e3fe4bc6e4d43ba514b55017c303f2287607`.
- **Deep Production Bug Hunt 01 detailed history:** commit `29c1d9687ed9456ddf024a4775ef42bf5117b695`.
- **Base feature audit cumulative:** 80 distinct Admin/POS features.
- **Targeted Admin Settings concurrency hotfix:** `09dc77e7a8db6c345482509d102e5ed61d81b662`; regression spec isolation head `2591f938d52df09f7e8778bbd3bbfbc429db7c74`.
- Current file latest deep-production batch ko rakhta hai; old detailed batches immutable commits se traceable hain.

## Deep Production Bug Hunt 02 — 31 Aug 2026

### 1) POS — Partial refund → second refund → timeout/retry → historical payment method
- **Kya test/audit hua:** first partial return ke baad same invoice ka second valid return, remaining line quantity/amount, split payment remaining amount, disabled historical payment method, same-click/double-click aur timeout retry trace kiya.
- **UI/button status:** Pehle first refund ke baad `refundedAmount > 0` se Refund button permanently disable hota tha; Select All original quantity leta tha. Ab returnable line/payment bache ho to Refund enabled rehta hai, editor max remaining quantity use karta hai aur zero-remaining line disable hoti hai.
- **Logic/API/backend/DB status:** Backend `PosInvoiceReader` posted returns/refunds se `ReturnableQuantity/ReturnableAmount` aur `RefundableAmount` deta hai; `PosReturnService` Serializable transaction me prior returns count karke over-return aur parent-payment over-refund reject karta hai. DB settlement PARTIALLY_REFUNDED→REFUNDED safe hai.
- **Issue/bug:** 5 deterministic frontend defects mile: repeat partial refund UI block, original qty/amount use, parent payment original amount reuse, current workspace payment-method identity dependency, aur retry par naya idempotency key/same-tick double submit risk.
- **Root cause:** UI older one-refund assumption par thi, jabki backend contract repeated partial returns ke liye evolve ho chuka tha.
- **Fix:** Returnable qty/amount + refundable payment use kiya; historical `salonPaymentMethodId` use kiya; refund/void intent key retry tak stable rakhi; form edit par key reset; synchronous processing ref lock add kiya.
- **Files changed:** `pos/src/core/types.ts`, `pos/src/features/invoices/InvoiceManagement.tsx`.
- **Verification status:** Source/API contract re-fetch verified. Existing POS tests only Playwright e2e runtime fixtures use karte hain; live API/browser fixture ke bina blind regression test add nahi kiya.
- **Remaining risk/next step:** Do terminals se same invoice par overlapping partial returns, request timeout-after-commit aur disabled non-cash method case runtime run karo. **Runtime/manual verification needed**.

### 2) POS — Void vs refund same invoice race
- **Kya test/audit hua:** terminal A refund aur terminal B void same time, stale version, duplicate retry, 401/403/409 aur settlement/status transition inspect kiya.
- **UI/button status:** Void partial refund ke baad disabled hai; processing lock same terminal duplicate click rokti hai. Stable void idempotency retry key bhi add hua.
- **Logic/API/backend/DB status:** Refund aur void dono Serializable transaction me current invoice reload karte hain. Void exact `VersionNumber`, no prior return/refund aur POSTED state require karta hai; refund current remaining values re-check karta hai. Winner ke baad loser conflict hona chahiye, duplicate stock/payment reversal nahi.
- **Issue/bug:** Backend race invariant me deterministic defect nahi mila; frontend void retry pehle nayi idempotency key banata tha, jo current fix me corrected hai.
- **Root cause:** UI operation identity request attempt ke saath recreate ho rahi thi.
- **Fix:** Void intent stable key + same-tick submit lock scenario 1 ke patch me included.
- **Files changed:** `pos/src/features/invoices/InvoiceManagement.tsx`.
- **Verification status:** Static concurrency guard strong; actual SQL isolation two-terminal proof pending.
- **Remaining risk/next step:** Refund/void ko barrier-synchronized parallel POST se run karke one-success/one-conflict, single reversal, exact payment totals prove karo. **Runtime/manual verification needed**.

### 3) Membership/package purchase → benefit use/renew → refund/void rollback
- **Kya test/audit hua:** membership/package POS purchase, later benefit use/renew, then original purchase return/void; sibling customer/appointment/POS interactions aur DB benefit ledgers inspect kiye.
- **UI/button status:** Membership/package return quantity full original line hona required hai. UI generic conflict message backend se surface karega; consumed/renewed reason ka richer guided recovery absent hai.
- **Logic/API/backend/DB status:** Membership renewed-from relation ya membership invoice adjustment use ho to original purchase return/void blocked hai. Package me unreversed Consume usage ho to blocked; unused remaining package cancel transaction ke saath zero hota hai. Transaction rollback financial + benefit state ko atomic rakhta hai.
- **Issue/bug:** Deterministic DB inconsistency nahi mila. Material UX/policy risk: used benefit ke baad commercial refund ka alternate workflow/manager override defined nahi hai.
- **Root cause:** Integrity intentionally strict hai; exception-handling business policy separate formalized nahi hai.
- **Fix:** Financial/business policy guess karke override add nahi kiya.
- **Files changed:** None.
- **Verification status:** Source invariant passed.
- **Remaining risk/next step:** Unused, partially consumed, fully consumed, renewed membership/package cases live DB me 409 vs success aur rollback ledger rows verify karo. **Runtime/manual verification needed**.

### 4) Loyalty earn/redeem → partial/full refund/void
- **Kya test/audit hua:** sale-earned points, later spend, line-level vs invoice-level loyalty effects, partial/full return, void, reversal idempotency aur account nonnegative invariant trace kiya.
- **UI/button status:** POS refund form loyalty impact preview nahi dikhata; backend conflict hi operator ko batata hai ki earned points spend ho chuke hain.
- **Logic/API/backend/DB status:** Already-reversed loyalty entries skip hote hain. Partial refund invoice-level loyalty effect ko reject karta hai; fully returned line ke line-level effects reverse hote hain. Earned points spend ho kar reversal se balance negative hota ho to refund/void 409 conflict hota hai.
- **Issue/bug:** Ledger corruption source level par nahi mila. Material business risk: legitimate cash refund earned-points-spent condition me hard blocked hai aur operator remediation path nahi hai.
- **Root cause:** Nonnegative loyalty invariant strong hai, lekin clawback/debt/manager-adjustment policy absent hai.
- **Fix:** Loyalty accounting policy bina runtime/business approval change nahi ki.
- **Files changed:** None.
- **Verification status:** Static ledger invariant strong.
- **Remaining risk/next step:** Earn→spend→refund and manual loyalty adjustment concurrent cases test karo; desired policy decide karo. **Runtime/manual verification needed**.

### 5) Appointment reschedule/edit while attached POS draft open
- **Kya test/audit hua:** checked-in/in-service appointment POS me attach, second user appointment services/time/branch/status edit kare, old POS draft quote/complete kare; stale async/customer/employee validation inspect kiya.
- **UI/button status:** POS selected appointment/cart client state me reh sakta hai; appointment change push/invalidation nahi hai. Final failure par draft recoverable hai, lekin guided refresh/re-attach UX weak hai.
- **Logic/API/backend/DB status:** Final pricing current appointment re-load karta hai, same branch/date/customer/status require karta hai aur current non-cancelled service list se line match karta hai. Current active employee/skill/assignment bhi re-check hota hai. Isliye stale draft silent wrong invoice me post nahi hona chahiye.
- **Issue/bug:** Material stale-draft UX gap: backend fail-safe hai, par operator ko appointment changed/reload action clear nahi milta.
- **Root cause:** POS draft me appointment version/token snapshot ya cross-screen invalidation contract nahi hai.
- **Fix:** Appointment/POS business contract guess karke auto-mutate draft nahi kiya.
- **Files changed:** None.
- **Verification status:** Backend stale-write protection source level par passed.
- **Remaining risk/next step:** Two-user reschedule/service-change/cancel while POS draft dirty live test karo; 409 recovery me explicit Reload Appointment option consider karo. **Runtime/manual verification needed**.

### 6) Goods receipt post → downstream sale/reservation → receipt void
- **Kya test/audit hua:** GRN post stock-in, product sale/reservation consume, later receipt void, PO received quantity/status rollback, stock ledger reversal/idempotency aur negative stock/value checks trace kiye.
- **UI/button status:** Posted receipt void lifecycle backend-governed hai; downstream consumption ka pre-preview UI me nahi hai, so void conflict submit ke baad milega.
- **Logic/API/backend/DB status:** Void Serializable + version checked hai. Exact original stock movement reverse hota hai; resulting on-hand <0, reserved>after ya stock value negative ho to StockLedger conflict karta hai. Successful reversal PO received quantity decrement + status history + audit/outbox same transaction me karta hai.
- **Issue/bug:** Active product case me deterministic stock corruption nahi mila.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification status:** Static stock/PO invariant strong.
- **Remaining risk/next step:** GRN 10 → sell 7 → void should conflict; sell 0 → void should exactly reverse; concurrent sale-vs-void barrier test karo. Product deactivation interaction scenario 7 me separate risk hai. **Runtime/manual verification needed**.

### 7) Product deactivate while POS cart / historical stock reversal exists
- **Kya test/audit hua:** product active cart me add, Admin deactivate, POS final quote/complete, inventory stock balance aur historical GRN/transfer/refund reversal path cross-check kiya.
- **UI/button status:** Dirty POS cart auto-remove nahi hota; final quote/complete inactive product reject karta hai, so silent sale blocked hai.
- **Logic/API/backend/DB status:** POS pricing current `Product.IsActive` + branch availability re-check karta hai. Lekin `StockLedgerService.PostAsync` har stock line me active stock-tracked product require karta hai, including reversal operations that call the same posting primitive.
- **Issue/bug:** Material lifecycle gap: product deactivate karne ke baad historical goods-receipt/transfer/other stock reversal operationally block ho sakta hai, chahe reversal accounting-wise valid ho.
- **Root cause:** New-stock-mutation eligibility aur historical-reversal eligibility ek hi `IsActive` guard share karte hain.
- **Fix:** Inventory accounting policy/runtime proof ke bina reversal guard relax nahi kiya.
- **Files changed:** None.
- **Verification status:** Cross-service source mismatch confirmed.
- **Remaining risk/next step:** Stock-holding product deactivate → GRN void/transfer reversal/customer return cases run karo; likely reversal-specific historical-product allowance chahiye. **Runtime/manual verification needed**.

### 8) Employee deactivate while active appointment / POS draft assigned
- **Kya test/audit hua:** booked/confirmed/checked-in/in-service appointment assigned employee, Admin employee deactivate, appointment lifecycle and manual/appointment POS billing inspect kiya.
- **UI/button status:** Employee status action currently active appointment dependency pre-check nahi dikhata. POS manually selected inactive employee final pricing me reject hota hai.
- **Logic/API/backend/DB status:** `ChangeEmployeeStatusAsync` version/permission/audit ke baad direct `IsActive` toggle karta hai; non-terminal appointment relation guard absent hai. POS requested employees current active+bookable+branch assignment+skill require karte hain.
- **Issue/bug:** Material lifecycle gap: employee active appointment रहते deactivate ho sakta hai; later scheduling/billing recovery dependent on whether appointment employee snapshot path uses current status.
- **Root cause:** Employee lifecycle aur appointment/POS lifecycle ke beech cross-aggregate deactivation policy missing hai.
- **Fix:** Customer guard jaisa rule blindly copy nahi kiya; employee offboarding may legitimately require reassignment workflow.
- **Files changed:** None.
- **Verification status:** Source gap confirmed; exact client policy needed.
- **Remaining risk/next step:** Every non-terminal appointment status + POS attached/manual employee case runtime test; block vs auto-unassign/reassign policy define karo. **Runtime/manual verification needed**.

### 9) Branch deactivate with open appointments/inventory/POS state
- **Kya test/audit hua:** branch deactivate permissions/version, active user access, open operational records, current POS session/draft, fallback default branch aur API runtime resolution trace kiya.
- **UI/button status:** Admin branch deactivate flow user-access conflict handle karta hai, lekin open appointments/stock/PO/GRN/POS draft summary preflight nahi dikhata. Existing POS tab branch deactivate ke baad next API request par fail karega.
- **Logic/API/backend/DB status:** Backend at least one active branch enforce karta hai aur other-user active branch access ho to deactivate block karta hai. Open appointment/inventory/business-document guards absent hain. POS runtime active branch require karta hai, so deactivated branch immediately not-found ho jati hai.
- **Issue/bug:** High material lifecycle gap: branch operational liabilities/state रहते deactivate ho sakti hai after user access cleanup, potentially stranding documents/stock and dirty terminals.
- **Root cause:** Branch lifecycle preflight user-access centric hai; operational aggregate closure contract formalized nahi hai.
- **Fix:** Broad business-policy change blindly nahi kiya.
- **Files changed:** None.
- **Verification status:** Cross-feature source gap confirmed.
- **Remaining risk/next step:** Open appointment, positive/reserved stock, draft/approved PO, posted receipt, in-progress POS session matrix define karo; deactivation preflight + safe blocking rules likely required. **Runtime/manual verification needed**.

### 10) Admin currency/tax/timezone/rounding change while active POS session/draft exists
- **Kya test/audit hua:** Admin settings save, branch overrides, active POS workspace/draft, quote→complete delay, currency/tax/rounding/timezone runtime refresh aur session/permission change trace kiya.
- **UI/button status:** POS workspace startup snapshot display karta hai; settings changed event/push ya dirty-draft revalidation banner nahi hai. Quote stale guard cart edits cover karta hai, Admin-side settings mutation notification nahi.
- **Logic/API/backend/DB status:** `PosBranchRuntimeResolver` har backend quote/complete call par current DB branch/salon settings read karta hai. Final sale current currency digits, timezone, tax and rounding se re-price hoti hai; invalid tax/include-tax combination conflict hota hai. Backend stale frontend totals trust nahi karta.
- **Issue/bug:** Material operator-risk: long-lived POS draft settings change ke baad visible catalog/workspace assumptions aur final total/currency/tax suddenly change/fail kar sakte hain without explicit settings-changed recovery.
- **Root cause:** Settings version/snapshot POS workspace/draft contract me exposed nahi hai.
- **Fix:** Financial settings locking/version policy bina runtime proof add nahi ki.
- **Files changed:** None.
- **Verification status:** Server authority strong; UX/runtime behavior pending.
- **Remaining risk/next step:** Open draft under config A → Admin changes tax/rounding/timezone/currency override → quote/complete under config B test karo; settings version mismatch banner/reload strategy decide karo. **Runtime/manual verification needed**.

## Deep Production Bug Hunt 02 summary
- **Exactly deep scenarios audited:** 10
- **Base distinct feature audit:** 80
- **Deep scenarios cumulative:** 20
- **Total audit units:** 100 (80 feature audits + 20 cross-feature deep scenarios)
- **Material bugs/gaps found in this deep batch:** 10
- **Safe bugs fixed in this deep batch:** 5
- **Safe fixes:** repeated partial-refund UI unlock; remaining line amount/quantity correctness; remaining parent-payment + historical method identity; stable refund/void idempotency across timeout retry; same-tick duplicate financial submit lock.
- **Historical counters incl. previous batches + targeted Settings hotfix + deep batches:** 73 bugs/material gaps found, 17 safe fixes.
- **Highest pending risks:** product deactivation blocking historical stock reversal; employee deactivation with non-terminal appointment; branch deactivation with operational state; loyalty earned-points-spent refund policy; appointment/settings stale POS draft recovery; duplicate appointment-service row identity from Deep Hunt 01.
- **Next 10 deep scenario areas:** refund RESTOCK vs simultaneous stock adjustment/transfer; split-payment refund with provider/reference failure; membership renewal across branches/day-boundary; package consume reversal vs appointment cancellation; loyalty manual adjustment concurrent with POS refund; appointment complete vs cancel/no-show two-user race; commission/payroll/report impact after refund/void; service/product price-tax change while cart dirty; branch timezone/day-boundary invoice/report sequencing; role/permission revoke during POS payment/refund confirm.
