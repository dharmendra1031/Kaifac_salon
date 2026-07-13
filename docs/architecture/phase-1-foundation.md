# Phase 1 - Architecture and Foundation

## Goal

Create a stable, multi-branch and MySQL-ready foundation before business modules are implemented.

## Backend Boundaries

- Domain contains business entities and rules only.
- Application contains use-case contracts and interfaces.
- Infrastructure contains MySQL persistence and third-party adapters.
- API contains HTTP, JWT authentication, request context, and authorization policies.

## Multi-Branch Rules

- Salon is the top-level business boundary.
- Branch-owned records must store `BranchId`.
- A central customer profile may be shared, while visits and transactions remain branch-specific.
- The backend must validate that the authenticated user is assigned to the requested branch.
- A `BranchId` received from a client must never be trusted without permission validation.

## Shared Foundations

- Payment methods are configuration records, not hard-coded UI options.
- Tax settings are configurable and not hard-coded.
- WhatsApp, SMS, and push notifications use one notification abstraction.
- Important configuration and security changes are audit logged.

## Initial Payment Codes

- CASH
- KNET
- VISA
- MASTERCARD
- APPLE_PAY

## Phase 1 Completion Criteria

- MySQL development environment is available.
- Backend projects restore and build in CI.
- Database context and initial entities are ready for migration.
- JWT startup validation is active.
- Roles, permissions, user-branch mapping, payment settings, tax settings, notification templates, and audit records have a database foundation.
- Admin, POS, and mobile applications have documented boundaries before UI development begins.
