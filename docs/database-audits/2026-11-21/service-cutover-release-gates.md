# Keifac and Shams — November 2026 service-cutover release gates

**Target branch:** `development`. **Status:** NOT APPROVED FOR PRODUCTION. Both sites have independent live SQL databases; do not cross-copy IDs or run a single unscoped data migration.

## Verified data and reference boundaries

This is a migration review based on November 21 supplied read-only SQL outputs, original schema exports, and local rehearsal notes, **not** a direct production SQL execution.

| Item | Keifac Audit_Merge | Shams Audit_Merge |
| --- | ---: | ---: |
| Total service rows | 222 | 102 |
| Active masters after earlier rehearsal | 49 | 97 |
| Active branch-service assignments | 204 | 102 |
| Remaining duplicate English-name groups | 2 | 13 |
| Existing report alias rows | 307 | 1 |
| `AddServiceReportAliases` on these rehearsal copies | Applied | Applied |
| Original schema export has `branch_service_id_map` | Yes | No |
| Original schema export has `service_report_aliases` | No | No |

The `*_Audit_Merge` copies have **already undergone previous consolidation rehearsals**: do not use their active-master counts as pristine restored-backup counts. Original local databases and the original VPS snapshots must be distinguished.

### Keifac remaining candidates

- `Haircut`: active IDs 20–29; canonical **candidate** 20; one branch per legacy ID, branch IDs 1–10, duration 30, price 1.500 KWD; 9 move candidates.
- `Razor Head Shave`: active IDs 40–49; canonical **candidate** 40; one branch per legacy ID, branch IDs 1–10, duration 30, price 1.000 KWD; 9 move candidates.
- Identical English/Arabic names, category, duration, image paths and listed prices **do not** prove safe consolidation. Verify open POS lines, held bills, `employee_skills`, conflicting service maps, alias rows, schedules and package/appointment references. Never rewrite posted invoice snapshots or invoice service IDs.
- Existing 190 legacy-to-branch ID mappings in Keifac require careful transitive report alias mapping; do not drop `branch_service_id_map`.

### Shams remaining conflicting groups

13 duplicate groups remain: Beard Shave (19/89), Children Haircut (3/71), Face Mask (22/94), Hair Conditioning (15/86), Hair Dye (6/74), Hair Gel Styling (8/76), Hair Henna (10/77), Hair Highlighting (7/75), Hair Mask (23/101), Hair Wash & Blow Dry (5/73), Regular Haircut (1/69), Scrub (66/98), Threading (30/97).

In the supplied data **all 13 groups have different image paths**. Ten groups have different durations; three have different categories; seven have different base prices; four have different Arabic names. The latter three counts are based on the original read-only output. **Image-path differences are now explicitly approved for consolidation**: one shared service image is selected deterministically from the group's existing images; category, duration, Arabic name, descriptions, display order, skills and operational references remain separate blockers. Identical English names **do not imply functionally interchangeable services**.

**Current runtime supports one service-master category, duration, image and names plus branch-specific pricing.** POS catalogs and appointment availability read the master duration and image. User approved using one available image for each merged group on 21 November 2026; **this approval does not extend to losing other branch-specific attributes**. Do **not** consolidate conflicting Shams services without either (a) a reviewed business decision declaring them separate, genuinely named service variants, or (b) a fully implemented branch-specific-details feature across Admin, POS, Appointments, Customer apps and reports.

## Implemented guardrails in development

- New creates reject matching active salon-wide English/Arabic names even for disjoint branches. Existing disjoint legacy records can still be edited without renaming; branch-overlap conflicts remain rejected.
- Admin form searches all accessible pages for a matching master and directs the operator to edit/assign it rather than create a duplicate.
- `consolidate-equivalent-services.sql` now **fails the whole Apply=1 transaction** if any non-image blocker remains. Per user approval, it picks **the canonical (lowest ID) service's nonblank image; otherwise the lowest-ID group's nonblank image**, and shows the chosen image/source ID in the dry run. Image differences alone are no longer blockers; canonical target references are not incorrectly treated as source references.
- `compare-service-branch-behavior.sql` includes descriptions, image path and display order, in addition to branch-effective price, category, duration, names and employee skill **row IDs**, proficiency, custom duration, and bookable flag. For a genuinely merged group, it expects precisely the approved deterministic shared image; unrelated image changes still fail.
- The consolidation dry run now outputs all current employee skill rows and **WOULD_GAIN / WOULD_LOSE** branch eligibility differences. It refuses a group with duplicate target/sibling skills (including inactive rows), orphan active skills, or any projected change to effective employee skills. Only a safe group can remap all non-deleted active and inactive skill records onto the canonical master while preserving their IDs, active states, proficiency, custom duration, bookability, creation metadata and historic financial rows. Each changed skill's updated timestamp and version are intentionally advanced. The script verifies the number of remapped skill rows and the exact post-merge branch/employee/skill matrix **inside the same transaction before COMMIT**.
- The new service report alias EF migration has no safe automatic downgrade once aliases exist. Restore a verified pre-cutover backup to roll back.

## Required isolated rehearsal sequence

1. Identify each site's actual IIS application, deployed API build, connection string and SQL database name without sharing credentials.
2. Make fresh, untouched restored candidates **separate** from the already-used `*_Audit_Merge` databases. Record SHA/backup identity, creation time, row counts and EF migration history.
3. Apply only missing EF migrations to clones, particularly `20261121120000_AddServiceReportAliases`; ensure the API is not deployed before this table exists.
4. Run the existing preview, then `sqlcmd -b -v Apply=0` for **each clone**. Review all blocked groups, the chosen image/source ID, open bills, and the skill mapping table (employee ID, skill ID, old service ID, new service ID, active state, proficiency, custom duration, bookability). **No WOULD_GAIN/WOULD_LOSE rows may be accepted silently.** Verify target-skill collisions and date-specific price rules. Verify the selected image URL/path actually resolves on the intended website's server and remains available after source services retire.
5. Run `Apply=1` **only on a sacrificial, isolated, fully backed-up rehearsal clone** after all blockers are resolved; the script's database-name guard must be deliberately reviewed rather than removed. Do not run it on the original local databases or VPS.
6. From `master`, run `compare-salon-history.sql` and `compare-service-branch-behavior.sql` against an untouched baseline and the candidate. Both must pass. Compare all invoice/payment totals, per-branch employee skill IDs/attributes/eligibility, branch service counts and current/future price rules. The historical check covers ten financial tables, **not** all operational dependencies.
7. With API connected only to a disposable clone, verify service create, cross-branch assignment, custom-price save and reset, rename/duplicate validation, inactive/reactivation behavior, employee skill selection, appointment slots, POS cart, held drafts, posted sale, idempotent retry and service-filtered reports in both branches. Check English, Arabic, desktop and mobile UI.
8. Check current development CI and cloud UI suites. Any failing required workflow must be investigated, not waived by a successful SQL query. Recheck original backups and a tested restore plan before production.
9. Deploy the matching SQL schema first, then the matching API and Admin/POS assets site-by-site during approved maintenance. Verify both sites independently and monitor logs. Do not treat a schema-only export as a migration script.

### Safe dry run from PowerShell at repository root (never SSMS T-SQL editor)

```powershell
$script = '.\scripts\migrations\consolidate-equivalent-services.sql'
Test-Path $script  # must return True
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d KeifacSalonDB_Audit_Merge -v Apply=0 -i $script
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d saloonshams_Audit_Merge -v Apply=0 -i $script
```

These commands output blocked groups and proposed moves then roll back. **Do not change Apply=0 to 1** until the gated rehearsal has been approved.

### Release decision

**NO-GO** while Shams has unresolved attribute conflicts, Keifac's remaining 18 move candidates are unverified against open work, any required backend/UI check fails, or the exact deployed schemas and source revisions are not matched. New-create guardrails alone do not consolidate historic records or guarantee a live cutover.
