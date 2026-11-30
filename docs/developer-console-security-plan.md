# Developer Console — implementation contract

Status: permission boundary groundwork only. No developer login or account is enabled by this batch.

## Access boundary

- Separate /developer/ console and technical authentication scheme; require MFA, revocable short-lived sessions, rate limiting and secure provisioning by deployment operators.
- Keep developer identities outside the salon-managed role and user lifecycle. No default credentials, universal password, hidden bypass, or automatic owner grants.
- Reserve developer.* permission codes. Existing salon setup, owner synchronization, role editing and business JWTs must not grant these permissions.
- Developer tokens must not authenticate business endpoints; business tokens must not authenticate technical endpoints. Verify issuer/audience, identity type and explicit policies server-side.
- Developer technical access is scoped to authorized installations/salons/branches. No business transaction changes, unrestricted SQL, secrets or customer data exports.
- Existing settings and module services must be reused with a verified developer authorization boundary and audit attribution before moving technical controls out of Admin.

## Implementation order

1. Isolate identity, provisioning, MFA, session revocation, route and API policies. Prove negative authorization cases before enabling a developer login.
2. Add console UI using existing design system; module catalog, salon entitlement and branch configuration with dependency checks and audited versioned saves.
3. Transfer technical settings from Admin without deleting business settings or changing existing configured values. Prevent direct API bypass.
4. Expose effective feature access to Admin, POS and apps. Hide disabled menus/search/widgets and skip disabled requests; keep historical records and normal billing working. Fix appointment error classification and loading terminal states.
5. Add redacted read-only diagnostics, audit history, report configuration, licence and app access controls only where supported.
6. Run fresh and existing database tests, token crossover and privilege escalation tests, tenant/branch isolation, revocation, MFA, module toggle and pending transaction regression tests, browser QA and normal POS/printing checks.

No production deployment is authorized by this document.
