# Document audit implementation plan

## Goal

Address every actionable POS/Admin point in the reviewed Google Doc while preserving branch isolation, posted invoice identity, payment correctness, and appointment behavior.

## Dependencies and order

1. **Invoice lifecycle:** Reserve when a sale-capable POS workspace opens so the number is visible before any service is added. Keep one reservation through item removal and explicit Clear Bill until a sale posts. Reset on successful posting, branch change, or checkout context replacement. Check reload, held bills, retries, concurrent terminals, and displayed versus posted number.
2. **POS correctness:** Separate service work eligibility from appointment bookability; reject duplicate split methods in UI and backend. Check quote and completion use the same rules.
3. **POS customer and checkout UI:** Reproduce customer clear/select issues, verify held bills for multiple customers, add discount reason selection with optional custom text, improve split payment entry and invoice display.
4. **Admin reporting and service selection:** Make sales totals visible with explicit branch/date filters and verify backend report scoping. Check existing select-all flow before editing.
5. **Feature controls:** Add branch-aware settings for cash register requirement, employee availability/shifts, and appointments. Enforce switches in backend operations and match Admin/POS visibility.
6. **Final verification:** Run focused tests, backend build, Admin/POS checks, repository verification gate, and browser tests where available. Review schema, branch security, retries, old settings defaults, and existing data.

## Cross-feature risks

- Invoice number must never be reassigned after reservation or successful posting; a new explicit bill must receive a fresh key.
- Held-bill restore and branch switches must not inherit another bill's reservation.
- A disabled appointment feature must not block ordinary POS sales or employee service work.
- Cash register policy must affect both cash sale and cash refund; noncash methods must continue working.
- Split payment validation must agree between UI quote and backend completion.
- Reporting must use authorized branch filters and business dates rather than the current branch by accident.

## Scope decisions

- Preserve existing database relationships for invoice lines, employees, payments, and histories; their `invoice_id` joins to `salon_invoices` are intentional.
- Do not modify shared migrations or unrelated `pos_old` deletions.
- Keep a committed reservation through remove/re-add and Clear Bill before posting. Gaps may still occur when a POS session is abandoned; avoiding every gap while displaying an exact number before sale completion requires a different numbering policy.

## Current batch status

- Implemented pre-service invoice display and reservation retention through Clear Bill, POS work eligibility independent of appointment booking flags, duplicate split method rejection, and a branch/date dashboard filter backed by authorized report queries.
- POS tests/build, Admin lint/build, and backend build passed. The repository gate currently stops at existing code structure limits in `ReportService.cs`, Admin long-file count, and `UserAdministrationPanel.tsx`.
- Branch feature settings now cover cash register enforcement in sale/refund, appointment access and POS picker visibility, and employee shift/availability rules in both appointment creation and available-slot search. Existing behavior remains the default when settings are unset.
- Added a branch discount-reason list using existing setting-value tables, with Admin editing and POS preset selection plus optional custom text for bill and line discounts. POS clears a stale appointment selection when a branch turns appointments off.
- Local API readiness confirmed SQL Server connectivity. Chrome browser extension blocked the local POS URL, so interaction checks remain unverified. POS now surfaces temporary-bill load/save errors and prevents checkout until draft hydration succeeds; dead commented code in that flow was removed.
- Operational dashboard report now uses the existing branch-scoped report permission check, not only branch assignment.
- Direct Google Docs read confirmed all four tabs and the original POS/Admin wording. An isolated numeric SQL Server audit database passed migrations, foundation seed, owner login, empty-cart invoice reservation with same-key retry, and multi-branch smoke (150 reports). The configured Salon database is legacy GUID and was not changed.
- Corrected discount custom-note typing and overlapping preset names. Held-bill capture now reads the current reservation key when Hold is clicked, including while the reservation response is pending. POS workspace and payment completion share one country payment-method policy.
- Cash register off now blocks opening a new drawer in backend and disables the POS Open control. Closing a drawer already open remains available for reconciliation.
- Invoice reservations and held-bill restore now include POS number in their session context. A terminal number change cannot reuse a reservation from the prior POS; same cashier and POS keep the held bill's number. Customer search clears stale suggestions when the query changes.
- Discount reason input now respects the backend's 1000-character combined limit when a preset and note are joined. Dashboard partial-data errors show their actual API message. The full repository gate still stops at the existing code-structure limits before builds/tests; focused POS/Admin checks pass.
- Overlapping discount reason names now restore the longest matching preset when a custom note is present; focused regression test, POS build, and lint pass.
- A fresh runtime smoke attempt against the isolated audit database was rejected by automatic command review before execution. No audit or configured database values changed. Checkout workspace no longer carries a commented, unused catalog reconciliation parameter; the live appointment reconciliation path remains and POS build/tests pass.
- POS now waits for temporary-bill checkout context restoration before reserving an invoice number, calculating a quote, or completing payment. This prevents a reload with a saved bill from allocating a new number before restoring its original key. POS build, lint, formatting, and focused rules pass; browser interaction remains unverified.
- Branch feature settings now update the draft synchronously when switching branches and warn before discarding unsaved changes, avoiding a rapid Save against the previous branch. Admin build, lint, formatting, and diff checks pass.
- Admin and POS access tokens now expire after 15 days, with login sessions in local storage so browser restarts preserve them until expiry or revocation. Existing sessions need a fresh login. Chrome opened both local frontends, but their configured production API URL was unreachable, so authenticated browser flows remain unverified. Backend and both frontend builds pass. The branch feature form now updates normalized discount reasons after save to avoid a false unsaved-change warning.
- Split payment method changes and rapid Add actions now check the current React state inside the state updater. This prevents a stale render from briefly allowing duplicate methods before backend rejection. POS build, lint, and focused checkout rules pass.
- Invoice lifecycle source audit reconfirmed empty-workspace reservation, preservation through Clear Bill and line removal, held-bill reservation restore for the same cashier/POS, and reset after confirmed sale. Runtime visual verification remains outstanding. POS-wide Prettier check reports 41 existing style warnings, including files outside this batch; the build, lint and focused tests pass.
- Remaining work: browser/runtime checks for invoice/customer/held-bill flows, Admin employee screen visibility, split payment usability, and final verification.
