# Keifac Salon - Production Customer Audit

Branch: `development`

Purpose: Track only issues that a salon customer, cashier, manager, or admin can realistically hit while using the product, plus visible UI/UX gaps. Pure code-style issues are intentionally excluded.

## Current findings

| # | Priority | Area | Finding | Customer impact |
|---|---|---|---|---|
| 1 | P1 | POS / Cash Register | Cash sale is not strictly tied to an open cash-register session. | Cash can be collected outside the register window and reconciliation can mismatch. |
| 2 | P1 | POS / Register | Backend supports variance approval but there is no complete manager-facing approval workflow. | Register reconciliation can remain pending without a practical UI path. |
| 3 | P1 | POS / Employee assignment | POS can show an employee as eligible when service skill data is empty, while backend rejects unskilled/non-bookable staff. | Cashier can select staff successfully and then hit a checkout/quote error. |
| 4 | P1 | Appointment -> POS | POS allows extra service lines after attaching an appointment while backend validates appointment service lines strictly. | Common walk-in add-on service can fail at checkout. |
| 5 | P2 High | POS / Held Bills | Held bills are stored in browser localStorage instead of shared backend storage. | Held bill is terminal/browser-specific and can disappear after browser data loss. |
| 6 | P2 High | POS Catalog | Initial combined POS catalog is capped at 200 items. | Larger salons can have sellable items missing from normal browsing until searched. |
| 7 | UI | POS Catalog | Uploaded product/service images are not fully reflected in POS cards; generic type visuals dominate. | Admin-configured imagery does not produce a polished POS catalog. |
| 8 | P2 High | Admin / Appointments | Calendar/list relies on paginated appointment data with a 100-row page size. | Busy schedules can appear incomplete and may increase missed/double-booking risk. |
| 9 | UI | Admin / Appointments | Important cancellation/no-show reasons use browser prompt dialogs. | Workflow feels unfinished and inconsistent on desktop/mobile. |
| 10 | P2 | Inventory / Purchase Orders | Purchase-order list is capped around 200 records without a complete pagination workflow. | Older/current PO records can become unavailable in normal browsing. |
| 11 | P1/P2 | Inventory / Goods Receipt | Goods-receipt PO selection loads only limited approved/partially-received PO sets. | A valid PO can be impossible to select when it falls outside the loaded set. |
| 12 | P2 | Inventory / Stock | Stock balances/movements are capped while top metrics are calculated from the partial client arrays. | Tracked count, low-stock count, stock value, and movement metrics can be incorrect. |
| 13 | P2 | Inventory / Transfers | Transfer history is capped and cancellation uses a browser prompt. | History can be incomplete and cancellation UX is rough. |
| 14 | P2 | Inventory / Suppliers | Supplier browsing is capped without a complete pagination flow. | Large supplier directories can hide records from normal browsing. |
| 15 | P2 | Reports / Business Date | Report default dates are derived from browser timezone rather than branch business timezone. | Remote admins can land on the wrong business date around midnight boundaries. |
| 16 | P2 | Attendance | Attendance UTC timestamps are converted using browser timezone rather than branch timezone for editing. | A remote admin can see/edit misleading local times for another-country branch. |
| 17 | UI / Localization | POS / Cash Register | Cash-register workflow still contains hard-coded English labels/notices. | Arabic/Hindi POS can show mixed-language register UI. |

## Fix order

### Batch 1 - Production blockers
1. Enforce open cash-register session for cash sales where required by the business rules.
2. Complete manager variance approval workflow.
3. Align POS employee eligibility with backend service-skill/bookability rules.
4. Support appointment add-on services cleanly through POS/backend rules.
5. Make Goods Receipt PO selection complete and reliable.

### Batch 2 - Data completeness and multi-terminal reliability
1. Move held bills to backend/shared persistence.
2. Remove silent 100/200 row truncation from operational screens.
3. Calculate inventory summary metrics on the server or from complete result sets.
4. Make POS catalog browsing complete for large catalogs.

### Batch 3 - Timezone and UI polish
1. Use branch business timezone for report and attendance workflows.
2. Replace browser prompt dialogs with proper product dialogs.
3. Finish POS localization and catalog imagery/presentation.

## Audit rule going forward

For every feature, trace and test:

`UI -> user action -> frontend validation/state -> API request -> backend authorization/validation -> database write/read -> API response -> UI refresh/error state`

Keep this document focused on customer-visible/runtime defects. Add newly confirmed findings here before fixing them so the production-readiness checklist remains traceable.
