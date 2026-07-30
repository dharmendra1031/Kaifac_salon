# Kaifac Salon Postman API Tests

## Files

- `KaifacSalon.postman_collection.json` — executable collection with request examples and test scripts.
- `KaifacSalon.local.postman_environment.json` — local variables and secret placeholders.
- `../scripts/generate-postman-collection.mjs` — regenerates both JSON files from the current backend source and `backend/http` contracts.

The workspace contains 236 YAML artifacts: 219 executable requests and 17 collection/folder definitions. The generated JSON collection contains the same 219 requests:

- 129 rich request examples sourced from `backend/http/*.http`.
- 4 focused health/security contract tests.
- 86 source-inventory requests covering mapped endpoints without a rich `.http` example.

Together, the rich examples and inventory cover every endpoint mapping currently discovered by the generator in `KaifacSalon.Api/Endpoints`. Some routes appear more than once because the collection includes both business examples and negative/contract tests.

## Import and configure

1. Import both JSON files into Postman.
2. Select the **Kaifac Salon - Local** environment.
3. Set `baseUrl` to `http://localhost:5001` while the backend is running.
4. The local environment defaults `ownerLogin` to `admin@keifac.com`. Enter its password in the secret `ownerPassword` field.
5. Run **authentication → Owner login** first when executing a folder manually. A complete collection run orders authentication first automatically and stores `accessToken`, the legacy `token` alias, and `branchId`.
6. Run **00 - Contract and security tests**.
7. Run read-only module requests, then mutation folders only against a disposable test database.

Do not export or commit an environment after entering a password or access token.

## Automated assertions

Rich business requests assert:

- no HTTP 5xx response;
- response time below 5 seconds;
- JSON bodies are parseable when the response declares JSON;
- successful login produces and stores an access token.

The focused contract/security folder additionally asserts:

| Test case | Expected result |
| --- | --- |
| Liveness | `GET /health/live` returns `200` and `healthy` |
| Database readiness | `GET /health/ready` returns `200` and `sqlserver-connected` |
| Missing authentication | `GET /api/auth/me` without a token returns `401` |
| Invalid credentials | Login with invalid credentials returns `401` |

Source-inventory requests assert that an endpoint does not crash (`< 500`), is not unexpectedly anonymous (`!= 401`), returns a supported contract status, provides structured JSON for application-level errors, and responds within 5 seconds. Valid empty GUIDs are used so GUID-constrained handlers are reached. These remain negative/contract tests; replace generated `{}` bodies with valid fixtures before treating them as positive business-flow tests.

## Recommended execution order

1. Contract and security
2. Authentication
3. Initial setup status (do not initialize an already configured database)
4. Administration/reference data
5. Services, products, customers, employees
6. Memberships, subscriptions, loyalty, packages
7. Appointments and attendance
8. Inventory and purchase
9. POS
10. Reports

Create/update/status requests change database state. Run the entire collection only on a disposable database snapshot and reset it after the run.

## Regenerate

From the repository root:

```powershell
node scripts/generate-postman-collection.mjs
```

Regeneration preserves no manually entered secrets because the generated environment contains empty secret values.
