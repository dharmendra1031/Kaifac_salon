# Phase 2 Automated Function Smoke Tests

The repository includes a one-command runtime suite for the Phase 2 employee, scheduling, product, barcode and branch-stock foundation.

## Prerequisites

1. Pull `feature/phase2-master-data-scheduling`.
2. Apply committed migrations and run the foundation seed.
3. Start the backend API.
4. Use an OWNER account, or another account with full salon-level `employees.view`, `employees.manage`, `products.view` and `products.manage` permissions and at least one manageable branch.
5. At least one active service must exist because employee skill assignment is tested.

## Run with interactive login

```powershell
.\scripts\run-phase2-functions.ps1 `
  -BaseUrl "https://localhost:7001"
```

The runner securely prompts for the owner email/phone and password.

`run-phase2-functions.ps1` explicitly loads the bilingual test suite as UTF-8. Use this entry point on Windows PowerShell 5.1, where UTF-8 files without a BOM may otherwise be parsed using the local ANSI code page.

## Run with credentials

```powershell
.\scripts\run-phase2-functions.ps1 `
  -BaseUrl "https://localhost:7001" `
  -Login "owner@example.com" `
  -Password "your-password"
```

Prefer interactive login on shared machines so the password is not stored in PowerShell history.

## Run with an existing token

```powershell
.\scripts\run-phase2-functions.ps1 `
  -BaseUrl "https://localhost:7001" `
  -AccessToken "paste-access-token"
```

PowerShell 7 can also execute `test-phase2-functions.ps1` directly because it reads UTF-8 source files correctly by default.

## Coverage

The suite checks:

- login and authenticated-user retrieval
- employee options and list
- required branch arrays and exactly-one-primary validation
- employee create, get, update, duplicate identity and stale-version rejection
- second employee creation for immutable-reference tests
- availability create, list, update, overlap, stale-version and immutable-employee rejection
- shift create, list, update, overlap, stale-version and immutable-employee rejection
- inactive employee availability/shift reactivation protection
- product options and list
- salon currency precision validation
- product create, get, update, duplicate code and stale-version rejection
- barcode creation, primary switching, duplicate rejection, update and status lifecycle
- inactive-primary barcode protection
- product-list primary-barcode projection when no active primary exists
- branch product setting create/update and stale-version rejection
- zero on-hand, reserved and available stock initialization
- product deactivation

## Result

Every check prints `PASS` or `FAIL`. The script exits with code `1` when any check fails, so it can also be used in a local CI or release-validation command.

The suite intentionally creates uniquely named test records and deactivates the main employee and product records at the end. Phase 2 exposes no hard-delete endpoint, preserving the audit trail by design.
