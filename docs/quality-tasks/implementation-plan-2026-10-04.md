# Numeric-ID Production Readiness Implementation Plan

**Goal:** Keep the current numeric-ID domain and close the confirmed Admin, POS, and Backend gaps in the 04-10-2026 audit.

**Constraints:** Work on `development`; preserve existing changes and shared migrations; never recreate the configured legacy `Salon` database; validate branch access and backend authority for money and stock.

## Batches

1. **POS financial retry safety:** Persist the exact pending sale request and idempotency key, restore it after reload, reconcile by replay, and block edits until outcome is known. Verify timeout/reload and committed replay.
2. **POS catalog:** Add complete paged browsing with category metadata and images, show search errors, preserve branch authorization, and verify >200 items and branch switching.
3. **Admin appointment calendar:** Fetch the complete selected range for calendar view while retaining list pagination. Verify >100 bookings across dates.
4. **Inventory:** Add date filters and paging to purchase/receipt/transfer/supplier/stock screens; derive stock summary from complete server data. Verify large and old datasets plus branch isolation.
5. **Time and localization:** Use branch timezone for attendance entry and local-day reports, fix register amount precision and POS register copy. Verify timezone boundary cases and INR/KWD precision.
6. **Appointment add-on:** Design and implement transactional add-on service linkage across appointment, quote, invoice, commission and retry. Verify duplicate/retry and wrong-branch cases.
7. **Product master:** Add Brand Master, one preferred supplier per product, expiry on each goods-receipt stock batch, and one-step primary barcode. Use additive numeric-ID migrations and salon-scoped validation.
8. **Module reauthentication and UX:** Require reauthentication when changing module settings, preserve session drafts and review remaining Arabic/Hindi labels and affected layouts.
9. **Verification:** Run narrow checks per batch, then `scripts/verify-development.ps1`; resolve the structure gate and run browser checks when Chromium is available. Report any unverified deployed behavior separately.

## First batch details

- Inspect `pos/src/features/checkout/useCheckoutPaymentFlow.ts`, `pendingSaleRecovery.ts`, `PosSaleProvider.tsx`, and backend idempotent `CompleteAsync`.
- Add a failing behavioral test for pending-request storage/reload/replay, then implement recovery without changing the backend sale contract.
- Confirm that commit clears both pending storage and server temporary draft; deterministic validation errors release the lock; uncertain network/5xx errors retain the exact request.

