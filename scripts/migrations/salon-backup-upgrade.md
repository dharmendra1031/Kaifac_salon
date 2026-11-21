# Salon backup migration rehearsal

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
