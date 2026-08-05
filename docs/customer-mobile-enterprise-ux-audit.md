# Customer Mobile App — Enterprise UX Audit

Audit date: 5 August 2026  
App: `apps/kaifac_salon_customer`  
Physical device: CPH2381, Android 14, portrait  
Primary goal: make the customer journey reliable, easy to understand, visually attractive, and ready for production use.

## Evidence reviewed

- 15 physical-device navigation captures and one contact sheet in
  `.artifacts/mobile-device-audit-2026-08-04/`.
- Dedicated physical captures for Home and populated Bookings in
  `.artifacts/mobile-device-audit-2026-08-04/physical-gallery/`.
- 37 automated route/state captures in
  `.artifacts/mobile-device-audit-2026-08-04/automated-states/`.
- Flutter page implementations under `apps/kaifac_salon_customer/lib/features/`.

The physical captures are the authority for real rendering and device behaviour.
Automated captures prove route/state coverage, but deeper booking and payment
screens still require final physical-device verification.

## Executive verdict

The app has a good foundation: a recognisable salon identity, a strong Home
screen, consistent bottom navigation, a complete booking route structure, and
useful account destinations. It is not yet enterprise-ready because failure,
loading, and empty states are too weak; the booking/payment funnel lacks enough
trust and progress feedback; and several secondary screens feel unfinished.

The highest-value work is not a visual redesign. It is to make every customer
state recoverable, make the booking funnel predictable, and then add consistent
premium polish.

## Implementation status — 5 August 2026

Implemented in the customer Flutter app:

- Reusable branded loading, empty, and recoverable error states.
- Friendly customer copy in place of raw API/exception messages.
- Service details with branch, expectations, policy context, and a clear booking CTA.
- Four-step booking progress, preserved service/staff context, grouped time slots,
  no-slot alternatives, and retryable availability requests.
- Booking review with branch, payment timing, cancellation context, explicit total,
  and duplicate-submit protection.
- Booking processing with safe retry guidance and detailed success information.
- Improved Bookings, Offers, Benefits, Loyalty, Notifications, Favourites, Account,
  Help, Contact, password recovery, and global exception states.
- Unified semantic blue brand treatment across Home and bottom navigation.
- English/Arabic RTL widget coverage, large-text responsive coverage, and semantic
  live-region announcements for loading/error states.
- Removed legacy unused Home widget trees and obsolete translation entries.

Verification completed:

- Flutter analyzer reports no issues.
- Full customer test suite passes (21 tests), including responsive, RTL, booking,
  checkout, recovery, shell, and visual-audit coverage.
- Android debug APK builds successfully.
- LAN API build installed and launched on physical CPH2381 / Android 14; Home and
  Service details were captured without Flutter fatal errors or RenderFlex overflow.

Server-side payment reconciliation, analytics events, real online payment providers,
and real branch-hours/ratings require backend/product data and remain integration
work rather than UI-only changes.

## Release blockers

| Priority | Area | Evidence | Required outcome |
|---|---|---|---|
| P0 | API failure handling | Bookings and Benefits show only “The request could not be completed.” | Friendly contextual error, Retry action, retained navigation, and diagnostic logging. |
| P0 | Indefinite loading | Offers, Notifications, Loyalty activity, and Favourites can remain on a spinner. | Timeout, skeleton for initial load, inline retry on failure, pull-to-refresh, and cached last-known data. |
| P0 | Booking/payment integrity | Automated routes exist, but physical end-to-end proof is incomplete. | Verify service → staff → date → time → summary → payment → confirmation on a physical device, including duplicate-tap protection. |
| P0 | Payment outcome clarity | Failure states are generic and processing/success captures need real-device validation. | Unique booking/reference ID, paid/unpaid state, amount, retry rules, receipt, and support path. Never create an ambiguous booking. |
| P1 | Empty states | Offers and favourites are mostly blank text/space. | Illustration/icon, useful explanation, and a relevant CTA such as Explore services or Refresh. |
| P1 | Help behaviour | Physical audit returns to the device launcher during the Help path. | Keep Help in-app; use explicit Contact, WhatsApp/call/email actions with graceful fallback. |
| P1 | Visual consistency | Primary blue automated states and teal physical navigation feel like separate systems. | One semantic colour system, one button treatment, one icon family, and consistent card radii/spacing. |

## Screen-by-screen recommendations

### 1. Home

What is working:

- Strong hero, salon imagery, prominent booking CTA, branch selector, search,
  category shortcuts, and popular services.
- Clear four-destination navigation and a useful guest sign-in prompt.

Improve:

- Make branch availability and “open now / closes at” visible near the selector.
- Add ratings, review count, and “from” pricing to service cards for trust.
- Keep one dominant CTA above the fold; avoid competing blue/teal actions.
- Add recently viewed/rebook and personalised recommendations for signed-in users.
- Use skeleton cards instead of a full-screen spinner during refresh.
- Search should support service, category, and staff names and show recent searches.

Acceptance: a new user can identify the branch, find a service, understand price
and duration, and start booking within 10 seconds.

### 2. Service details

What is working:

- Service name, description, duration, price, and availability are present.

Improve:

- Replace the generic “Signature service” artwork with a real service/category image.
- Show final price semantics clearly: fixed price, “from”, tax included/excluded.
- Add what is included, preparation notes, cancellation terms, and available staff.
- Keep a labelled sticky CTA: `Book this service`.
- Remove customer-facing “Active”; that is an administrative status.

### 3. Staff selection

- Add photo, role/speciality, rating, languages, next available time, and price
  variation where applicable.
- Keep “Any professional” first and explain that it gives the earliest slot.
- Preserve the customer’s selection when navigating back.
- Provide a meaningful no-staff state with Change date and Change branch actions.

### 4. Date and time selection

- Show timezone and branch working hours.
- Disable unavailable dates with an explanation; do not silently show empty days.
- Group slots into Morning, Afternoon, and Evening.
- Mark the earliest available slot and keep selected staff/service visible in a
  compact booking summary.
- When no slots exist, offer next available date, another staff member, and
  another branch instead of a dead end.

### 5. Booking summary and coupon

What is working:

- Service, stylist, date, time, subtotal, and total have a clear hierarchy.

Improve:

- Show branch address, tax/fees, cancellation policy, and payment timing.
- Add Edit actions beside service, staff, and schedule rather than requiring Back.
- Validate coupons inline and explain eligibility; never erase entered text after
  a failed validation.
- Disable the final CTA after the first tap and show progress to prevent duplicates.
- Use an explicit CTA such as `Confirm and pay KWD 12.000`.

### 6. Payment method, processing, success, and failure

- “Pay at salon” is clear, but online methods should show recognised provider/card
  branding and security reassurance when enabled.
- Processing must be non-dismissible only while required, explain what is
  happening, and safely reconcile status after app restart or network loss.
- Success must show booking/reference ID, service, branch, staff, date/time,
  amount/payment status, Add to calendar, Directions, and View booking.
- Failure must distinguish declined, timeout, offline, and unknown status. Provide
  safe Retry, Choose another method, and Contact support actions.
- Track payment attempts server-side with idempotency keys.

### 7. My bookings

Observed issue: physical capture showed a raw request failure.

- Replace raw error text with an error card: `We couldn't load your bookings`,
  Retry, and a non-blocking support link.
- Keep Upcoming/Past tabs, but include count, status chips, and nearest appointment
  first.
- Empty Upcoming should offer `Book an appointment`; empty Past can offer Explore.
- Booking cards need branch, service, staff, date/time, payment status, and a clear
  View details action.
- Support pull-to-refresh and cache the last successful list.

### 8. Booking details, reschedule, cancel, and review

- Show a chronological status timeline and the booking/reference ID.
- Reschedule should compare old and new time before confirmation and preserve the
  original slot until the server confirms the change.
- Cancellation must show refund/fee consequences before the destructive action,
  require a reason where useful, and provide a cancellation receipt.
- Review should allow rating service and staff separately, optional comments, and
  clear moderation/privacy guidance.

### 9. Offers and coupons

Observed issue: the physical empty state is almost blank.

- Use a branded empty-state icon and explain how offers become available.
- Add `Explore services` and Refresh actions.
- Offer cards need value, minimum spend, expiry, eligible branch/service, usage
  status, and a single Apply/Book action.
- Show expired/redeemed offers separately; do not simply remove history.

### 10. Benefits and loyalty wallet

Observed issues: Benefits showed a raw request error; Loyalty activity showed a
spinner with no recovery.

- Explain points value in plain language and show earning/redemption rules.
- Provide current balance, expiring points, tier progress, and transaction history.
- Use signed amounts, dates, booking references, and pending/confirmed status.
- On failure, keep the last-known balance with a “may be out of date” timestamp.

### 11. Notifications

- Replace the indefinite spinner with skeleton → content/empty/error states.
- Group by Today/Earlier, distinguish unread items, and allow Mark all as read.
- Every notification needs a useful deep link to its booking, offer, or action.
- Add notification preference controls and explain permission status.

### 12. Favourite services and staff

Observed issue: both screens can remain on a centred spinner in mostly empty space.

- Use grids/cards consistent with Home, not a blank list.
- Empty state should offer Browse services or Meet our team.
- Allow removal with Undo and optimistic UI; restore on API failure.
- Staff cards should show photo, speciality, rating, and earliest availability.

### 13. Account and profile

What is working:

- Information architecture is understandable: rewards, favourites, security, and
  support are grouped.

Improve:

- Add a proper profile header with name, verified phone/email, avatar, and Edit.
- Surface branch/language/notification preferences.
- Keep Sign out secondary and Delete account visually isolated with a clear data
  consequence and confirmation flow.
- Do not place a loading spinner behind bottom navigation after an account action.

### 14. Authentication and password recovery

- Use country-code selection and phone formatting instead of a single example.
- Explain whether the OTP is sent by SMS or WhatsApp, mask the destination, show a
  resend countdown, and support paste/autofill.
- Preserve the phone number across steps and provide Change number.
- Password requirements should be visible before submission with live validation.
- Add rate-limit and expired-code states without revealing whether an account exists.

### 15. Help, contact, terms, and privacy

- Keep a searchable in-app help centre with booking, payment, cancellation, loyalty,
  and account categories.
- Show support hours and expected response time.
- Call, email, and WhatsApp actions need confirmation/fallback when an external app
  is unavailable; returning to the app must preserve state.
- Terms and Privacy need Last updated date, readable typography, anchors/search,
  and business contact/legal identity.

### 16. Global error states

What is working:

- Dedicated offline, session-expired, branch-closed, unavailable staff, invalid
  coupon, no-slots, payment-failed, and timeout routes exist.

Improve:

- Avoid repeating the same title/message twice on one screen.
- Give every error one primary recovery action and, where needed, one secondary
  escape action.
- Preserve entered booking data and clearly say it is safe.
- Session expiry should return to the same journey after sign-in.
- Branch closed should show next opening time and Change branch.
- Accessibility services must announce the error and focus the heading/action.

## Enterprise design-system rules

- Use semantic colours: brand, surface, primary action, success, warning, danger,
  and disabled. Do not mix unrelated blue and teal action systems.
- Use an 8-point spacing grid; minimum 44–48 px touch targets; consistent 12/16/24
  px radii by component type.
- Keep one heading scale and support system font scaling to at least 200%.
- Meet WCAG AA contrast, add semantic labels, logical focus order, and non-colour
  status indicators.
- Support English and Arabic, including RTL layout, mirrored navigation icons,
  localized dates/numbers, and KWD formatting.
- Use skeletons for initial content, pull-to-refresh for lists, and small inline
  progress for actions. Every loader needs timeout and recovery.
- Disable repeated submissions, make server operations idempotent, and preserve
  customer input across retry/navigation.
- Add analytics for search, service view, booking-step abandonment, coupon failure,
  payment outcome, reschedule/cancel, and error recovery—without storing secrets or
  sensitive payment data.

## Recommended delivery order

### Phase 1 — Reliability (release gate)

1. Replace raw API errors and indefinite spinners across all screens.
2. Complete a real-device booking/payment/state-recovery run.
3. Add duplicate-submit protection and payment reconciliation.
4. Fix Help navigation and verify every external action returns safely.

### Phase 2 — Conversion and usability

1. Improve empty states and contextual CTAs.
2. Add progress/persistent summary to the booking funnel.
3. Enrich service, staff, booking, loyalty, and offer cards with decision-making data.
4. Add retry, cached content, and pull-to-refresh to customer lists.

### Phase 3 — Premium polish

1. Unify colour, typography, icons, spacing, cards, and button treatments.
2. Add Arabic/RTL, accessibility, and large-text validation.
3. Add personalization, rebooking, trust signals, and lifecycle analytics.

## Final QA gate

Release only after the complete journey passes on a physical Android device at
normal and large text sizes, in English and Arabic/RTL, on good/slow/offline
networks, with success/empty/error states and back-navigation verified. No screen
may show a raw backend message, an indefinite spinner, clipped content, an
unrecoverable dead end, or an ambiguous payment/booking result.
