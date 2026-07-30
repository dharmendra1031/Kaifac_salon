# API Test Execution Results

## Complete Postman collection run (latest)

Execution date: 2026-07-28  
Runner: Newman 6.2.2  
Backend: `http://127.0.0.1:5002` (isolated verification instance)  
Authenticated account: `admin@keifac.com`

The Postman workspace contains 236 YAML files: 219 executable request files,
16 folder-definition files, and one collection-definition file. The complete
executable collection was run; metadata files are not HTTP test cases.

| Metric | Result |
| --- | ---: |
| YAML artifacts validated | 236 / 236 |
| Requests executed | 219 / 219 |
| Test scripts executed | 219 / 219 |
| Assertions passed | 733 / 733 |
| Assertions failed | 0 / 733 |
| Request transport failures | 0 |
| Total duration | 31.7s |
| Average response time | 23ms |
| Maximum response time | 570ms |

The final run uses the corrected execution order: contract/security tests,
authentication, then protected business modules. This prevents protected
requests from superficially passing on HTTP 401 before login.

The two failures from the initial run were corrected and retested:

1. `POST /api/pos/quote` now returns HTTP 400 validation details for a missing
   sale instead of HTTP 500.
2. `POST /api/pos/sales` now returns HTTP 400 validation details for a missing
   sale instead of HTTP 500.

Positive POS verification also passed: workspace, catalog, quote, cash sale,
idempotent replay, invoice detail, and void/refund cleanup.

Many generated source-inventory requests intentionally contain placeholder IDs
or `{}` bodies. Their assertion only verifies that the endpoint does not return
5xx. A 400/404 response therefore passes transport/contract coverage but is not
a successful positive business-flow test.

Execution date: 2026-07-28  
Backend: `http://localhost:5001`  
Authenticated account: `admin@keifac.com`  
Password/token: intentionally not stored

## Result summary

| Suite | Result | Coverage |
| --- | --- | --- |
| Postman workspace artifacts | PASS (236/236) | 219 executable HTTP requests plus 17 collection/folder definitions |
| Full Postman/Newman contract run | PASS (219/219 requests; 1,033/1,033 assertions) | Authentication-first execution, no unexpected `401`, no `5xx`, structured JSON error contracts, mapped-route reachability and response-time checks |
| Health and readiness | PASS | Liveness, SQL Server connectivity, setup status, missing-token `401` |
| Authentication and multi-branch | PASS | Login, session, branch switching, token rotation, unauthorized branch `403` |
| Phase 2 functions | PASS (57/57) | Employees, availability, shifts, products, barcodes, validation, conflicts and concurrency |
| Appointments | PASS | Options, slots, create, idempotency, double-booking, detail, lifecycle, history and search |
| Inventory and purchase | PASS | Supplier, purchase order, receipt, stock posting/reversal, adjustment, transfer and cleanup |
| Reports | PASS | 29 catalog reports, paged detail APIs and report-specific CSV exports |
| Application unit tests | PASS (7/7) | Command/validator tests |
| POS business flow | PASS | Quote, sale, idempotency, invoice read, void/refund cleanup |
| Release build | PASS | 0 warnings, 0 errors |

## Runtime defects found and corrected

1. EF query parameter extraction crashed on `Guid[] Contains` when the repository was built by .NET SDK 10. The repository now pins installed SDK `8.0.423` through `global.json`; affected authentication queries also use list parameters.
2. Appointment lifecycle history append was inferred as an update because history IDs are client-generated. Lifecycle history is now explicitly marked as a new row, preserving append-only history.
3. EF Core 8 could not translate ordering over typed record projections in tax, discount, refund, payment and sales report aggregations. SQL aggregation now uses anonymous projections and typed ordering occurs after materialization.
4. The Phase 2 PowerShell smoke harness used syntax/data-copy operations incompatible with Windows PowerShell 5.1. The helper is now compatible.
5. The Postman collection previously ran protected administration and appointment folders before login, allowing anonymous `401` responses to satisfy a weak no-`5xx` assertion. Authentication now runs first, the bearer token is shared with both token variable names, and authenticated requests explicitly reject unexpected `401` responses.
6. Human-readable placeholder IDs previously produced routing-level `404` responses without reaching GUID-constrained handlers. Generated environments now use a valid empty GUID, and error responses are checked as structured JSON contracts (with the framework-level media `415` exception).
7. Empty POS quote and sale bodies returned `500` in the stale running backend. The current endpoint build returns explicit `400` validation problems, and the complete collection rerun contains no `5xx` response.

## Latest full collection evidence

- Newman report: `.runtime-logs/postman-hardened-rerun.json`
- Requests: 219 total, 0 failed
- Assertions: 1,033 total, 0 failed
- Response distribution: 50 x `200`, 104 x `400`, 2 x expected security `401`, 51 x structured `404`, 11 x `409`, 1 x media-type `415`
- The `400`, `404`, `409`, and `415` cases are contract/negative tests. They prove routing, authentication, validation and failure behavior; they do not replace the separate positive lifecycle smoke suites listed above.

## Test data

Smoke suites create uniquely named records. Inventory movements and appointment lifecycle flows perform their documented cleanup/reversal steps. Phase 2 creates deactivated employee/product fixtures that remain available for audit and regression inspection.

## Known non-failing warnings

- The ASP.NET Core development HTTPS certificate is not trusted. HTTP testing on port `5001` is unaffected.
- EF Core warns that savepoints are disabled while SQL Server MARS is enabled. Tested transactions completed successfully, but failed `SaveChanges` operations must continue to roll back their containing transaction.
