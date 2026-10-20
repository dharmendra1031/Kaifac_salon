# Dashboard / Management reports (read-only, no database migrations)

The four original Dashboard / Management report keys are backed only by **existing database entities**.
No tables, columns, migration files, stored procedures, seeding, or existing Sales report datasets/RDLCs were modified.

| Management report | What the report measures | Important limitation |
| --- | --- | --- |
| Branch-wise Profitability | Posted invoice sales, recorded sold-product costs and earned commissions, by branch and date | **Net Profit and Profit % are N/A** until complete payroll, service material, overhead, tax and return-cost adjustments are available. Missing product-cost snapshots also make the Product Cost column N/A instead of displaying a misleading zero or partial total. |
| Sales Target vs Achievement | Existing `EmployeeProfile.Target` summed over current authorized branch assignments, vs primary assigned service-line sales over chosen date range | The existing staff target has **no target period field**. A ratio compares values with potentially different periods; it is not a certified period-wise target attainment. It excludes non-staff product sales. |
| Expense Summary | Known direct costs: saved sold-product cost snapshots and earned staff commissions, by branch/category and day | **Not a complete expense ledger.** No general expenses table exists. Product purchases are not treated as expenses to avoid double-counting inventory acquisitions. |
| Management KPI Report | Posted invoices, net revenue, refunds, average net invoice, product COGS, earned commissions and known-cost contribution | Uses existing financial snapshots and excludes unrecorded costs. |

Existing permission enforcement and authorized-branch currency guards are reused. The reports support Summary,
Details, filters, pagination, CSV, and PDF printing via the common portrait RDLC (it is not edited).
English/Arabic titles and column headings are added only for the four management report keys.

## Verification checklist

1. `git diff BASE HEAD --name-only` has **no** files in Migrations, no Sales-specific RDLC,
   and no entity/DbContext/table configuration changes.
2. Build the backend: `dotnet build backend/src/Salon.Api/Salon.Api.csproj`.
3. Run unit tests: `dotnet test backend/tests/Salon.Security.Tests/Salon.Security.Tests.csproj`.
4. Run Admin build: `cd admin && npm run build`.
5. Test each management report in Summary/Details for current and authorized All Branches,
   date ranges, empty data, English and Arabic PDF, CSV, and printed totals.
6. Recheck Sales Reports Summary/Details and PDF unchanged against baseline `e8247fdc`.

**Do not run** `dotnet ef database update`, any seed script, or any other schema/data write for this feature.
