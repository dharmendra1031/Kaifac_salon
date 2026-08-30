# Admin + POS Production Audit Log

> Scope: sirf Admin Panel aur POS. Branch: `development`. New branch create nahi karni.
> Rule: har batch me exactly 10 naye/adhure features audit karne hain. Static code audit ko runtime test nahi maana jayega; jahan browser/API/DB run proof nahi mila wahan `Runtime/manual verification needed` likha jayega.

## Audit history index
- **Batch 01–04 detailed history:** immutable Git commit `3f36bec15d1adecde84127fd2425eea2822f5e01` par available hai (`docs/production-audit/admin-pos-hourly-audit.md`).
- **Batch 01–04 cumulative audited features:** 40.
- **Batch 01–04 safe fixes:** Arabic receipt POSTED translation, Dashboard Arabic sales copy, Customer Signup retry/stale-response guard, Held Bill catalog metadata restore.
- Current file ko is run se compact index + latest detailed batches format me continue kiya ja raha hai taaki audit history Git commit reference se traceable rahe aur latest production blockers clear dikhen.

## Batch 05 — 31 Aug 2026

### 1) POS — Barcode Scan / Add
- **Kya test/audit hua:** POS catalog search, searchable fields, product catalog item code/barcode exposure aur add-to-cart flow static review kiya.
- **UI/button status:** Catalog search aur Add action available hai; code/name search hota hai. Dedicated scanner capture/focus-buffer/Enter-to-add flow source me confirm nahi hua.
- **Logic/API/backend/DB status:** POS catalog endpoint se product code/metadata load hota hai aur selected catalog item normal `addItem` flow se cart me jata hai.
- **Issue/bug:** Dedicated barcode scanner workflow missing/incomplete hai; hardware scanner se exact barcode scan karke single deterministic add path production-ready prove nahi hai.
- **Root cause:** Current catalog UX generic text search centric hai; scanner-specific input/event handling separate feature ke roop me present nahi mila.
- **Fix:** Hardware behaviour guess karke key-buffer handler add nahi kiya; scanner suffix, focus rules, duplicate quantity policy aur exact barcode uniqueness runtime contract chahiye.
- **Files changed:** None.
- **Verification:** Static feature gap confirmed.
- **Remaining risk/next step:** USB/HID scanner se exact barcode, rapid repeated scans, unknown barcode, modal-open scan aur duplicate barcode cases test/implement karo. **Runtime/manual verification needed**.

### 2) POS — Product Stock Guard
- **Kya test/audit hua:** cart add quantity guard, tracked-stock available quantity, quote/post path, backend serializable sale transaction aur stock-ledger posting review kiya.
- **UI/button status:** Tracked product zero stock ya cart quantity available quantity tak pahunchne par `Stock limit reached` error dikhata hai.
- **Logic/API/backend/DB status:** UI catalog snapshot se guard karta hai. Final sale backend `Serializable` transaction me re-price karta hai aur `StockLedgerService.PostAsync` se negative sale posting karta hai; inventory conflicts POS conflict me map hote hain.
- **Issue/bug:** Deterministic oversell bug static source me confirm nahi hua. UI stock snapshot stale ho sakta hai, lekin backend authoritative conflict path present hai.
- **Root cause:** Multi-terminal inventory naturally race-prone hai; final correctness stock-ledger DB checks par depend karti hai.
- **Fix:** No speculative stock logic change.
- **Files changed:** None.
- **Verification:** Static frontend + server transaction guard passed; actual simultaneous-terminal proof pending.
- **Remaining risk/next step:** Do terminals se last unit same time sell karke one-success/one-conflict behaviour aur UI recovery verify karo. **Runtime/manual verification needed**.

### 3) POS — Quote Recalculation / Race Protection
- **Kya test/audit hua:** draft/customer/appointment/employee/discount/override changes, quote debounce, stale response invalidation, payment reset aur sale idempotency-key refresh review kiya.
- **UI/button status:** Draft change par old quote/payment review clear hote hain aur 220ms debounce ke baad fresh quote calculate hota hai.
- **Logic/API/backend/DB status:** `quoteRequestSequenceRef` har relevant state change par invalidate hota hai; `calculateQuote` apna sequence capture karke stale success/error response ko state me apply nahi karta.
- **Issue/bug:** Is pass me quote race ka deterministic defect confirm nahi hua; sequence protection current implementation me present hai.
- **Root cause:** N/A.
- **Fix:** No code change.
- **Files changed:** None.
- **Verification:** Static stale-response protection passed.
- **Remaining risk/next step:** Slow quote A + fast cart change + quote B, branch switch during quote aur permission/price change during quote/post ko network throttling ke saath verify karo. **Runtime/manual verification needed**.

### 4) POS — New Customer Modal Validation
- **Kya test/audit hua:** required name/mobile, optional WhatsApp/email/gender/DOB/notes, submit lock, API field errors, create-and-select flow aur whitespace input review kiya.
- **UI/button status:** Bilingual modal, browser required/type validation, busy lock aur API alert present hain.
- **Logic/API/backend/DB status:** `/api/customers` POST se trimmed payload create hota hai; backend field errors UI me map hote hain.
- **Issue/bug:** HTML `required` whitespace-only value ko non-empty maan sakta tha, isliye `"   "` name/mobile API tak ja sakte the aur unnecessary backend validation round-trip hota tha.
- **Root cause:** Submit se pehle semantic required check raw browser validity par depend tha; trimmed identity explicitly validate nahi thi.
- **Fix:** `fullName` aur `mobile` ko trim karke API call se pehle reject kiya; English/Arabic validation copy add ki aur simple Hinglish developer comment se rule explain kiya.
- **Files changed:** `pos/src/features/checkout/NewCustomerModal.tsx`.
- **Verification:** Safe source-level validation fix committed on `development`; payload ab validated trimmed values reuse karta hai. Browser smoke test pending.
- **Remaining risk/next step:** spaces-only, duplicate normalized mobile, invalid email, permission denied aur create-then-benefit flow browser/API par test karo. **Runtime/manual verification needed**.

### 5) POS — Receipt Reprint / Printer UX
- **Kya test/audit hua:** invoice-history detail, receipt component reuse, reprint action, bilingual receipt content, historical invoice snapshot and print entry point review kiya.
- **UI/button status:** Invoice history me receipt/reprint action available hai; selected historical invoice detail se printable receipt render hota hai.
- **Logic/API/backend/DB status:** Reprint current live catalog totals recalculate nahi karta; persisted invoice snapshot/detail read karta hai, jo historical correctness ke liye sahi direction hai.
- **Issue/bug:** Printer-dialog success, popup/browser print policy, thermal paper width aur failed/cancelled print operator feedback static code se prove nahi hota.
- **Root cause:** Browser printing external UI/device boundary hai.
- **Fix:** Printer-specific API/driver guess karke change nahi kiya.
- **Files changed:** None.
- **Verification:** Static reprint path present; physical/browser print proof pending.
- **Remaining risk/next step:** Chrome print cancel/retry, 58/80mm preview, Arabic RTL, long item names aur disconnected printer behaviour test karo. **Runtime/manual verification needed**.

### 6) Administration — Branch CRUD Validation
- **Kya test/audit hua:** create/edit/status, code/name/timezone required validation, optional email/phone/address, image fields, last-active-branch protection, submit lock and current-branch deactivation behaviour review kiya.
- **UI/button status:** Shared FormCard/SaveBar/Field controls reuse hote hain; email browser validation aur last active branch warning present hai.
- **Logic/API/backend/DB status:** Normalized payload create/update APIs ko jata hai; update version number carry karta hai. Last active branch client-side deactivate se protected hai.
- **Issue/bug:** Deterministic CRUD defect confirm nahi hua. Timezone free-text hai, isliye typo server validation ke quality par depend karta hai; concurrent branch status change bhi runtime proof maangta hai.
- **Root cause:** Timezone controlled catalog selector ke bajay text input hai.
- **Fix:** Supported timezone catalog contract ke bina arbitrary client allow-list add nahi ki.
- **Files changed:** None.
- **Verification:** Static form/status guards passed.
- **Remaining risk/next step:** invalid timezone, duplicate code, stale version update, two-admin last-branch deactivate race aur current-branch deactivate logout test karo. **Runtime/manual verification needed**.

### 7) Administration — User Branch Assignment
- **Kya test/audit hua:** active assignable branches, default branch invariant, branch toggle, branch-scoped role cleanup, duplicate role scope, protected owner/current user and create/update payload review kiya.
- **UI/button status:** User ko at least one selected/default branch + at least one valid role ke bina save nahi kar sakte; invalid/duplicate assignments visible alerts se block hote hain.
- **Logic/API/backend/DB status:** Branch assignments payload me `isDefault` snapshot jata hai; branch remove karne par us branch ke scoped roles local draft se remove hote hain.
- **Issue/bug:** Existing inactive branch assignments edit draft me active assignable set se filter ho sakti hain; inactive user ko baad me edit/save karte waqt historical inactive assignment silently drop hone ka risk hai.
- **Root cause:** `assignableBranchIds` sirf active branches se banta hai aur edit normalization existing assignments ko isi set se filter karta hai.
- **Fix:** Inactive branch assignment preservation business/security policy clear kiye bina change nahi kiya.
- **Files changed:** None.
- **Verification:** Static data-loss risk path identified; server/UAT policy pending.
- **Remaining risk/next step:** Inactive branch wali inactive user profile edit/save karke confirm karo ki assignment preserve/remove expected policy ke mutabik ho. **Runtime/manual verification needed**.

### 8) Administration — Role Permission Editing
- **Kya test/audit hua:** role create/edit, permission grouping/toggle, protected OWNER role, required permission set, status toggle, version number and submit lock review kiya.
- **UI/button status:** Permission module groups checkbox UI me hain; OWNER role protected/read-only hai; empty permission role save blocked hai.
- **Logic/API/backend/DB status:** Create/update payload permission IDs + version number carry karta hai; status mutation separate API use karti hai.
- **Issue/bug:** Deterministic safe defect confirm nahi hua. High-risk case current admin apni effective permissions indirect role edit se remove kare aur active session UI stale rahe—runtime authorization behaviour verify karna hai.
- **Root cause:** Role catalog mutation aur current session claim refresh alag lifecycle hain.
- **Fix:** Auth/session contract ko blindly change nahi kiya.
- **Files changed:** None.
- **Verification:** Static editor guards passed.
- **Remaining risk/next step:** Self-role downgrade, concurrent role version conflict, last management permission removal aur inactive role reactivation integration test karo. **Runtime/manual verification needed**.

### 9) Administration — Audit Trail Visibility
- **Kya test/audit hua:** Admin navigation/features me audit viewer search aur backend POS mutation audit persistence review kiya.
- **UI/button status:** Dedicated operator-facing Audit Trail/Audit Log screen current Admin feature search me confirm nahi hua.
- **Logic/API/backend/DB status:** Backend POS sale `AuditLog` entry (`POS_INVOICE_POSTED`) persist karta hai; broader system me audit entity/persistence evidence present hai.
- **Issue/bug:** Audit data write ho raha hai lekin Admin se searchable/readable audit trail visibility incomplete/missing hai; production support aur compliance investigation weak hoti hai.
- **Root cause:** Write-side auditing implemented hai, read-side Admin viewer/report complete nahi hua.
- **Fix:** Permission model, retention, sensitive metadata redaction aur pagination contract ke bina ad-hoc viewer expose nahi kiya.
- **Files changed:** None.
- **Verification:** Static read-side gap confirmed.
- **Remaining risk/next step:** `audit.view`-style permission, server paging/filter by date/user/entity/action/branch, safe metadata display and immutable detail screen implement/test karo. **Runtime/manual verification needed**.

### 10) Admin — Reports CSV Export / Filtering
- **Kya test/audit hua:** report catalog/category selection, date draft vs applied range, page/page-size reset, loading counter, specialized report fetch, tabular fetch, export permission and CSV download flow review kiya.
- **UI/button status:** From/To, Rows, report/category controls, Apply action and permission-gated `Export CSV` present hain; invalid date range Apply se blocked hai.
- **Logic/API/backend/DB status:** Export server `exportReport` endpoint se Blob leta hai; browser local table ko CSV me stringify nahi karta, isliye CSV escaping/backend authority server par centralized hai.
- **Issue/bug:** Export-in-progress dedicated busy lock/feedback state nahi hai, isliye operator repeated click se parallel exports start kar sakta hai. Ye UX/duplicate-request risk hai, data corruption bug nahi.
- **Root cause:** Page loading counter report fetches cover karta hai, export action ka separate state nahi rakha gaya.
- **Fix:** Is batch me customer validation fix ko priority di; report export UX change ko browser regression proof ke bina combine nahi kiya.
- **Files changed:** None.
- **Verification:** Static filtering/export permission path passed; actual downloaded CSV encoding/content pending.
- **Remaining risk/next step:** Large CSV, Arabic text, commas/quotes/newlines, 401/403, repeated-click export, category switch + stale page and from>to browser tests karo. **Runtime/manual verification needed**.

## Batch 05 Production-readiness summary
- **Batch audited features:** 10
- **Cumulative audited features:** 50
- **Bugs / material gaps found in this batch:** 6 (barcode scanner flow missing, whitespace-only new-customer validation, user inactive-branch assignment preservation risk, audit viewer missing, report export duplicate-request UX, printer/device verification gap)
- **Bugs fixed safely in this batch:** 1
- **Code fix:** POS New Customer modal ab trimmed full name/mobile ko API hit se pehle validate karta hai; bilingual error + simple Hinglish developer comment added.
- **Confirmed strong guards:** quote stale-response sequence protection; tracked-stock UI guard + serializable server stock posting/conflict path; branch/role submit guards.
- **Pending high risks:** real scanner integration, multi-terminal last-stock race proof, printer/thermal validation, inactive-branch user assignment policy, role/session downgrade behaviour, Admin audit viewer, export UX/content verification.
- **Next 10 feature area:** POS Catalog 200-item limit/pagination, POS Catalog stale availability reconciliation, POS Branch Switch with unsaved draft, POS Complete-sale idempotency retry, POS payment/post failure recovery, Administration optimistic-concurrency UX, Administration image upload validation/recovery, Reports catalog fallback/setup-required states, Reports pagination/range stale-data handling, POS global error/offline recovery.
