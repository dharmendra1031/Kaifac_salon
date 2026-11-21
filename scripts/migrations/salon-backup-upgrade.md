# Salon backup migration rehearsal

## Service consolidation rehearsal

The Service Save release and catalog consolidation are separate changes. The consolidation build requires EF migration `20261121120000_AddServiceReportAliases` on each database before the API serves service-filtered reports. This migration creates report mapping storage. The catalog rehearsal itself runs only against `KeifacSalonDB_Audit_Merge` and `saloonshams_Audit_Merge`.

Run `consolidate-equivalent-services.sql` using `sqlcmd -b -v Apply=0` for the blocked-group reasons and the proposed branch moves. Use `Apply=1` on the isolated copies for a transactional rehearsal. The script preserves posted rows, verifies branch assignments and current prices before commit, and leaves ineligible groups in place. Compare candidate dates and branch filters against the baseline, then run both comparison scripts from `master` with the baseline and candidate database names.

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -d master -E -b -i scripts/migrations/compare-salon-history.sql -v "BeforeDatabase=$baseline" "AfterDatabase=$candidate"
sqlcmd -S '(localdb)\MSSQLLocalDB' -d master -E -b -i scripts/migrations/compare-service-branch-behavior.sql -v "BeforeDatabase=$baseline" "AfterDatabase=$candidate"
```

The branch comparison checks all active service assignments, effective prices on the Kuwait business date, categories, durations, names, descriptions, display order, the approved consolidated image choice, and active skill eligibility and attributes. For an approved service merge, prefer the canonical master's existing nonblank image; if absent choose the lowest-ID member's nonblank image, and keep other service attributes and historical financial rows unchanged. In the November rehearsal it matched 204 branch-service rows and 494 branch-employee skill rows in Keifac, and 98 branch-service rows and 425 branch-employee skill rows in Shams.

The November rehearsal merged 18 Keifac groups (154 moved branch assignments) and Shams Beard Trim 2 (92 into 58, branch 4). Shams Branch 4 gains the shared service image where the old branch service had no image. Both sets of ten historical tables matched their baselines. Daily Sales Detail returned the same historical rows with retired and shared IDs in the sampled branches (five rows in Keifac branch 5 and one in Shams branch 4). The report filter options query exposes the shared ID for those historical sales. A new sale for each sampled shared ID passed catalog and quote pricing, invoice and payment read-back, idempotent retry, Daily Sales and receipt PDF verification.

The Keifac Branch 3 Safra draft was remapped from 172 to 170, retaining the employee and checkout payload on both the line and context rows. Two Branch 6 service lines still reference employees without an active assignment in that branch. Resolve those selections in POS before attempting their merge. The remaining 13 Shams groups retain their branch-specific service details and skills. A shared catalog identity for these variants would require branch-specific details throughout service editing and downstream consumers.

## Service Save release baseline

The November 21, 2026 backups of KeifacSalonDB and saloonshams both contain all 11 migrations through `20261007121850_AuditModelSync20261007`. The current EF model matches its migration snapshot. On isolated LocalDB candidates, EF reports that both databases are current. Keep both catalog storage patterns for this release.

| Check | KeifacSalonDB | saloonshams |
| --- | ---: | ---: |
| Active service records | 203 | 98 |
| Active service-to-branch assignments | 204 | 102 |
| Active services assigned across multiple branches | 1 | 0 |
| Legacy-to-branch service mappings | 190 | No mapping table |
| Posted or historical invoice records | 1,479 | 3,034 |
| Invoice service lines | 2,275 | 3,256 |

Keifac already uses the previous branch-service cutover for 190 service IDs. There are 2,049 invoice lines using a mapped branch service and none using a mapped new ID in the wrong branch. Preserve the `BS{branchId}-S{oldServiceId}` codes because the current report filter uses those codes with the invoice's salon and branch. The active shared service can remain assigned through the availability table.

Shams already assigns its active services to individual branches and has no encoded branch-service codes. Four active assignment rows and four active employee skill rows point to inactive services. The POS catalog and checkout and the appointment staff lookup require an active service. Preserve the inactive service records for existing references. The older `keifac_branch_services_production.sql` script was written for the October Keifac dataset and is inapplicable to both November backups.

## Report rehearsal results

The current backend report service returned identical results between the baseline and candidate for each salon. The comparison used an authorized branch, a seven-day historical window, the same snapshot time, and every result page. It covered Daily Sales Summary, Daily Sales Detail with a service filter, Service Sales Summary with a service filter, and Staff-wise Service Sales Detail with a service filter. For the sampled Keifac service, its legacy ID and mapped ID returned the same Daily Sales Detail rows.

This checked the report service against both restored copies. Comparing with the deployed application and exercising the Admin screens remain separate deployment checks.

In separate write-test copies, the current service management backend saved a new service with the requested price, duration and single branch assignment in both catalogs. The saved service was visible when filtering by its assigned branch and absent when filtering by a second branch. The ten historical tables still matched their baselines after each catalog write.

## Rehearse a later release

Keep the live backup files in approved private storage. On a Windows workstation with SQL Server LocalDB, `sqlcmd`, the .NET SDK and the EF CLI, run from the checkout you intend to deploy.

```powershell
.\scripts\migrations\test-salon-backup-upgrade.ps1 -BackupPath 'C:\private\KeifacSalonDB.bak' -Name KeifacSalonDB
.\scripts\migrations\test-salon-backup-upgrade.ps1 -BackupPath 'C:\private\saloonshams.bak' -Name saloonshams
```

Each run restores two new databases to `(localdb)\MSSQLLocalDB`, prints their names, applies the checkout's EF migrations to the candidate, and compares historical rows with the baseline. The source backups and existing databases are preserved. To select a different backup set within a file, supply `-BackupSet`. To restore on another drive, pass an existing private folder outside the Git worktree as `-DataDirectory`. Allow space for two full-size copies of the database and log files. Keep the rehearsal databases private and remove them when the work is done.

For a separately reviewed data change, use the generated candidate name as the target, then rerun the read-only service audit and history comparison. Substitute the actual generated database names using only letters, numbers and underscores.

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -d $candidate -E -b -i scripts/migrations/audit-salon-service-storage.sql
sqlcmd -S '(localdb)\MSSQLLocalDB' -d master -E -b -i scripts/migrations/compare-salon-history.sql -v "BeforeDatabase=$baseline" "AfterDatabase=$candidate"
```

The history check compares all baseline columns by row ID in ten tables covering invoices, invoice lines, employee allocations, invoice adjustments, taxes, payments, status histories and commissions. Any changed, removed or added history row fails the check. Keep posted amounts, taxes, customer/service name snapshots, historical service IDs, and payments as originally saved. Use an explicit branch-scoped mapping if a later release genuinely requires a new service identity.

Before deploying a future change, compare report output from the deployed version against the candidate version for the same historical dates, branch, service, employee and payment filters. Check unfiltered totals as well as mapped service drill-downs, and exercise one new service sale in a separate candidate copy. Row comparison establishes that storage stayed the same, while the report comparison checks calculation and filtering behavior.
