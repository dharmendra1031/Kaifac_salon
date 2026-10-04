# Burhan Salon Reporting – Developer Pattern

This document defines the required pattern for every management report.

## Core rule

A report is not considered **Ready** until all of these exist and match:

1. Stable `reportKey` in `ReportCatalog`
2. Canonical query in `ReportService`
3. Alias mapping in `ReportKeys` only when the business calculation is genuinely identical
4. Proper named table in `ReportsDataSet.xsd`
5. RDLC with the same dataset name and the same field names/types
6. Embedded RDLC resource in `Salon.Api.csproj`
7. PDF mapping in `SalesReportPdf` or `TabularReportPdf`
8. Screen, CSV and PDF use the same snapshot/filter rules
9. Permission and branch authorization are enforced in the backend
10. Layout is checked for header, spacing, page width, totals, long text and multi-page output

## Flow

```text
ReportCatalog
  -> ReportsPage
  -> reportsApi
  -> ReportEndpoints
  -> IReportService
  -> ReportService
  -> report result
  -> ReportsDataSet.xsd
  -> RDLC
  -> PDF renderer
```

## Dataset naming

Use a clear report-specific dataset name.

Examples:

```text
DailySalesRows
InvoiceWiseSalesRows
DailyAppointmentRows
StaffWiseAppointmentRows
ProductPerformanceRows
StockMovementRows
```

Do not create anonymous datasets such as `DataSet1`, `Table1` or `Result`.

Field names must describe the value:

```text
AppointmentNumber
CustomerName
ServiceCount
NetSales
TaxAmount
QuantityOnHand
AverageUnitCost
```

Avoid vague fields such as `Value1`, `Value2`, `Col1`.

## Reuse rules

Reuse a canonical query/RDLC only when the calculation and row shape are the same.

Example:

```text
Product-wise Sales
Product Sales Report
Top Selling Products
    -> product-performance
```

Do not reuse a report just because the titles sound similar.

## Branch rules

- Branch reports must support authorized branch filtering.
- Head Office may use **All Branches** only across branches the logged-in user is authorized to view.
- Backend authorization is mandatory even when the frontend hides unauthorized branches.
- Consolidated money reports must reject incompatible branch currencies.

## Snapshot rule

Screen, CSV and PDF must all use the same `asOfUtc` snapshot so totals cannot change between viewing and printing.

## RDLC layout rules

- Use the shared salon header/logo treatment.
- Use consistent page margins and spacing.
- Pick portrait or landscape according to column width.
- Repeat table headers on multi-page reports.
- Right-align numeric/currency columns.
- Use salon currency and configured decimal digits.
- Show report title, branch scope and date range.
- Avoid clipped columns, overlapping text and unnecessary blank space.
- English and Arabic layouts must remain readable.

## Contract validation

`ReportContractValidator` runs at API startup.

It validates every embedded management RDLC against `ReportsDataSet.xsd`.
If a dataset or field is renamed on only one side, startup fails with a clear contract mismatch error.

This is intentional: a broken report contract must be found during development/deployment, not by a customer while printing.

## Ready checklist

Before changing `Setup(...)` to `Ready(...)` in `ReportCatalog`, verify:

- Query returns correct business data
- Date filter is correct
- Branch scope is correct
- Pagination is stable
- Snapshot is applied
- XSD fields match RDLC fields
- Data types match
- PDF opens and prints cleanly
- CSV contains the same filtered rows
- Screen/PDF totals match
- No fake/default business values were invented
- No dead/commented implementation is left behind
