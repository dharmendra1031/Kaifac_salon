# Customer API completion plan

This document is the source-of-truth checklist for replacing every customer-app
demo state with salon-scoped, customer-owned backend data.

## Delivery cycle (repeat for every feature)

1. Confirm the screen and endpoint list.
2. Audit ownership, authorization, validation, concurrency, idempotency and lifecycle rules.
3. Implement Application contracts, Infrastructure service, API endpoints and backend tests.
4. Implement Flutter domain models, repository, controller and presentation states.
5. Run backend and Flutter tests; exercise loading, empty, error and success states.
6. Remove demo data and review naming, dependencies and folder placement.

## Existing customer APIs

| Capability | Endpoint | Auth | App integration | Status |
| --- | --- | --- | --- | --- |
| Sign in | `POST /api/auth/login` | Anonymous | Session repository | Complete |
| Activate account | `POST /api/customer-app/activate` | Anonymous | Session repository | Complete |
| Browse catalog | `GET /api/customer-app/catalog` | Anonymous | Catalog repository/controller | Complete |
| Read profile | `GET /api/customer-app/profile` | Customer | Profile repository/controller | Complete |
| Update profile | `PUT /api/customer-app/profile` | Customer | Profile repository/controller | Complete |

## Required customer APIs

Implementation progress (2026-08-04): all capabilities listed below are implemented
in the API and Flutter app. The app uses live booking, benefits, loyalty, offers,
notifications, account-security, review and favourite data. Online card/bank payment
is intentionally not advertised because no payment gateway exists; customer bookings
are confirmed as pay-at-salon bookings.

### 1. Booking (first implementation slice)

| Capability | Endpoint | Notes |
| --- | --- | --- |
| Booking options | `GET /api/customer-app/bookings/options?branchId=` | Active services and bookable employees only. No staff permissions exposed. |
| Available slots | `POST /api/customer-app/bookings/available-slots` | Server-calculated branch time, shifts, availability and conflicts. |
| Create booking | `POST /api/customer-app/bookings` | Customer id comes from JWT identity; source forced to `CUSTOMER_APP`; idempotency required. |
| List my bookings | `GET /api/customer-app/bookings?scope=upcoming|past&page=&pageSize=` | Always filter by authenticated customer id and salon id. |
| Booking details | `GET /api/customer-app/bookings/{id}` | Return 404 for another customer's booking. |
| Reschedule booking | `PUT /api/customer-app/bookings/{id}/schedule` | Booked/confirmed only; optimistic concurrency required. |
| Cancel booking | `POST /api/customer-app/bookings/{id}/cancel` | Booked/confirmed only; reason and version required. |

Booking audit rules:

- Never accept customer id, salon id, source, status or price from the app.
- Resolve customer identity from the authenticated active `CUSTOMER` user.
- Enforce active salon, branch, service, employee, skill, shift and availability records.
- Recalculate duration, employee assignment and effective branch price on the server.
- Prevent past dates and overlapping employee reservations.
- Make create idempotent and reject reuse of a key with a different request.
- Hide internal notes, staff-only history metadata and unrelated customer details.
- Do not permit customer reschedule/cancel after check-in, completion, cancellation or no-show.
- Preserve concurrency tokens and return `409` on stale writes.
- Return `404`, not authorization detail, for cross-customer identifiers.

### 2. Customer benefits

| Capability | Endpoint |
| --- | --- |
| Benefits summary | `GET /api/customer-app/benefits` |
| Membership details/history | `GET /api/customer-app/memberships` |

The response must be read-only and scoped to the authenticated customer. Pricing,
discounts and expiry are server snapshots; the app must not calculate entitlement.

### 3. Loyalty

| Capability | Endpoint |
| --- | --- |
| Wallet summary | `GET /api/customer-app/loyalty` |
| Transaction history | `GET /api/customer-app/loyalty/transactions?page=&pageSize=` |

Customer endpoints are read-only. Earn, redeem, expire, adjust and reverse remain
staff/POS operations.

### 4. Offers and coupons

| Capability | Endpoint |
| --- | --- |
| Available offers | `GET /api/customer-app/offers?branchId=` |
| Validate coupon | `POST /api/customer-app/coupons/validate` |

Coupon validation must be branch-, service-, customer-, date- and usage-aware.
No discount value supplied by the app is trusted.

### 5. Notifications and device registration

| Capability | Endpoint |
| --- | --- |
| List notifications | `GET /api/customer-app/notifications?page=&pageSize=` |
| Mark one read | `POST /api/customer-app/notifications/{id}/read` |
| Mark all read | `POST /api/customer-app/notifications/read-all` |
| Register device | `PUT /api/customer-app/devices/{installationId}` |
| Remove device | `DELETE /api/customer-app/devices/{installationId}` |

Device tokens must be replaceable, revocable and unique per installation. Notification
reads and device mutations are customer-owned and idempotent.

### 6. Account and security

| Capability | Endpoint |
| --- | --- |
| Request password reset | `POST /api/customer-app/password-reset/request` |
| Verify reset code | `POST /api/customer-app/password-reset/verify` |
| Complete password reset | `POST /api/customer-app/password-reset/complete` |
| Change password | `POST /api/customer-app/password/change` |
| Delete/deactivate account | `POST /api/customer-app/account/deactivate` |

Reset responses must not disclose whether an account exists. Codes need expiry,
attempt limits, one-time consumption and rate limiting. Deactivation must preserve
financial and appointment audit records.

### 7. Reviews and favourites

| Capability | Endpoint |
| --- | --- |
| Submit/update appointment review | `PUT /api/customer-app/bookings/{id}/review` |
| List favourites | `GET /api/customer-app/favourites?targetType=` |
| Add favourite | `PUT /api/customer-app/favourites/{targetType}/{targetId}` |
| Remove favourite | `DELETE /api/customer-app/favourites/{targetType}/{targetId}` |

Reviews require a completed appointment owned by the customer and one review per
appointment. Favourite services/employees must be active and belong to the same salon.

## App demo data that must be removed

- Hard-coded staff in `customer_booking_flow_pages.dart`.
- Hard-coded morning/afternoon/evening slots in `customer_booking_flow_pages.dart`.
- `CustomerBookingPreview` sample appointments in `customer_booking_management_pages.dart`.
- Simulated online card/bank payment and payment-success claims.
- Static loyalty balance/history, offers, notifications and favourites.
- Static recovery/OTP success flow, contact information and account actions.

## Clean folder target

Each feature uses:

```text
features/<feature>/
  data/<feature>_repository.dart
  domain/<feature>_models.dart
  presentation/<feature>_controller.dart
  presentation/<screen>.dart
```

Backend customer capabilities use:

```text
Application/Features/CustomerApp/<Capability>Contracts.cs
Infrastructure/Features/CustomerApp/<Capability>Service.cs
Api/Endpoints/CustomerApp/<Capability>Endpoints.cs
tests/.../<Capability>Tests.cs
```

Presentation code must not contain API paths, JSON parsing, pricing rules or demo
business data. Repositories own transport mapping; controllers own asynchronous UI
state; backend services own all identity, permission and business invariants.
