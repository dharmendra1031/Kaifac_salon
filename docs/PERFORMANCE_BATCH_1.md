# Performance batch 1

## Source-level changes
- Operational dashboard: reuse daily SQL aggregates for range totals; 8 to 7 explicit data queries, excluding authorization and any provider-specific commands. No API contract changes. Empty date ranges retain zero totals.
- POS catalog: skip the product, membership and package database calls when their existing module gates are disabled; skip price override query when no service IDs are returned. No changes to pricing, ordering or filtering.
- Admin dashboard: propagate AbortSignal to its four existing GET requests; abort superseded requests during effect cleanup.
- Owner app: changed date ranges may replace an in-flight dashboard load; same pending range stays deduplicated; stale results and errors are ignored by version check. Actual network cancellation is not added for mobile.

## Verification status
These changes require Project CI, SQL business smoke, RDLC rendering and cloud browser acceptance. No runtime baseline, SQL plans, live server timings or financial reconciliation results were available when preparing this change. The query-count improvement above is a source-level count, not a latency benchmark. No production deployment is authorized by this change.

## Baseline and comparison protocol
Run the previous and candidate commits on the same isolated Windows/IIS + SQL Server environment with equivalent sanitized historical data, identical indexes/configuration and separate restored databases for mutation workloads. Do not run write load against production.
- Use warm and cold starts separately; test 1, 5, 20 and representative peak concurrent users; capture at least 100 successful samples per read endpoint per scenario, reporting errors/timeouts separately.
- Record route template, HTTP status, p50/p95/p99 wall-clock duration, payload bytes, SQL query count, SQL duration/logical reads, CPU, RAM, waits and blocking. Obtain actual execution plans in staging for the highest-cost queries. Do not log tokens, credentials, customer data or SQL parameter values.
- Rank the ten slowest endpoints by p95 and report throughput and error rate. For POS record login, workspace/catalog, customer search, employee/service selection, quote, held bill, complete, return/refund and register/day closing separately.
- Measure Admin route/navigation and first useful content; capture owner dashboard and branch/date switches on a physical iPhone. Record network latency independently.
- For RDLC record dataset retrieval, render/export, PDF bytes and time to physical print separately. Keep A4/80mm and Arabic layouts.
- Compare dashboard and report values (gross, discounts, tax, refunds, net, invoice count, payments, employee attribution) for empty, single-day, multi-day and multi-branch authorized ranges; compare identical posted invoices and refunds before/after. Verify permissions and financial transaction invariants.

## Deferred until measured
Detailed report SQL paging/materialization, index changes, authentication round trips, progressive loading, response compression, server configuration, remaining POS endpoints, RDLC rendering optimization and real-device timings. No speculative indexes, unsafe cache or isolation changes.
