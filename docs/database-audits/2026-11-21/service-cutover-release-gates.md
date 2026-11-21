# Keifac and Shams — November 2026 service-cutover release gates

**Target branch:** `development`. **Status:** NOT APPROVED FOR PRODUCTION. Both sites have independent live SQL databases; do not cross-copy IDs or run a single unscoped data migration.

## Revised master identity rule (approved 21 Nov 2026)

- A service category is a salon-level master. A service master is unique **within its category in that salon**, not globally by English or Arabic name.
- Example: `Men > Haircut` and `Kids > Haircut` are two valid distinct master service identities, even in the same branch.
- The *same* `Men > Haircut` should be reused across branches with `branch_service_availability`, with independent branch prices in `branch_service_price_overrides`.
- Admin lookup, backend duplicate-name checks, and the consolidation/diagnostic/verification SQL are now category-scoped. Changing a service's category checks the destination category for an existing master. Activation is category-scoped as well.
- The old November 21 V3 audit counted same-name services across different categories together. **Its reported 13 duplicate groups and 12 blocked groups are historical outputs under the previous policy**, not valid release totals under this changed code. Re-run current dry-run scripts before drawing any numeric conclusion.
- Shams `Hair Conditioning` (15/86), `Hair Mask` (23/101) and `Scrub` (66/98) have different `service_category_id` values; under the new rule these are **separate masters**, not automatic consolidation candidates. Their category names and business definitions must still be verified if an operator believes the master categories themselves were accidentally duplicated.
- Differences in duration, Arabic label, descriptions or display order **inside the same category** are still real blockers. This rule does not authorize rewriting appointments, POS drafts, employee skills, invoices or prices.
- Neither production migration's Apply=1 gate is enabled, and no live data has been changed.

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

### Actual 2026-11-21 15:18 local dry-run findings (uploaded ZIP)

- `KeifacSalonDB_Audit_Merge`: 2 / 2 duplicate groups blocked, 0 proposed safe branch moves, 0 WOULD_GAIN / WOULD_LOSE. Haircut 20 and Razor Head Shave 40 each have `Open POS line requires review` and the older `Employee has duplicate target or sibling skills` blocker.
- The overlapping Keifac rows are **inactive**: Employee 2 skill 20 (Haircut, old service 25) vs active skill 476 (service 21); Employee 3 skill 39 (Haircut, old service 25) vs active skill 495 (service 23); Employee 2 skill 22 (Razor, old service 45) vs active skill 478 (service 41); Employee 3 skill 41 (Razor, old service 45) vs active skill 497 (service 43). All four inactive rows were also marked non-bookable. The updated migration may safely soft-delete these redundant inactive rows in a *future, approved rehearsal* but must still block the unverified POS sessions.
- `saloonshams_Audit_Merge`: 13 / 13 duplicate groups blocked, 0 proposed safe branch moves, 0 WOULD_GAIN / WOULD_LOSE. All 13 report `Service details differ`; Scrub 66 also has a branch-name conflict. Do not force these into one global duration/category.
- These findings are from a **prior Apply=0 run**. New code (inactive-skills and POS-sentinel check) has **not** been run against the user's local databases yet.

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
- The consolidation dry run outputs current employee skill rows, **WOULD_GAIN / WOULD_LOSE** branch-eligibility differences, and a deterministic plan for inactive skill collisions. For the November Keifac reports, Employee IDs 2 and 3 each have one redundant inactive Haircut skill (IDs 20, 39) and one inactive Razor Head Shave skill (IDs 22, 41) alongside active skills. The script now **soft-deletes only redundant inactive non-deleted skill rows**, leaving their original IDs, old service mapping and creation metadata auditable. It never soft-deletes an active skill to resolve an overlap. It remaps the remaining active/inactive source skills to the canonical master, preserving ID, proficiency, custom duration, bookability and active status, and advances update version/timestamp. Multiple **active** skills for the same merged employee/service, orphan active skills, or any WOULD_GAIN/WOULD_LOSE branch access still block the full migration. It verifies moved and soft-deleted row counts plus exact branch/employee/skill eligibility **inside the transaction before COMMIT**. POS checkout session employee assignments are checked even if stored in sentinel draft-context rows.
- The new service report alias EF migration has no safe automatic downgrade once aliases exist. Restore a verified pre-cutover backup to roll back.

## Required isolated rehearsal sequence

1. Identify each site's actual IIS application, deployed API build, connection string and SQL database name without sharing credentials.
2. Make fresh, untouched restored candidates **separate** from the already-used `*_Audit_Merge` databases. Record SHA/backup identity, creation time, row counts and EF migration history.
3. Apply only missing EF migrations to clones, particularly `20261121120000_AddServiceReportAliases`; ensure the API is not deployed before this table exists.
4. Run `run-service-merge-dryrun.ps1` (which includes `diagnose-service-merge-blockers.sql` and the `Apply=0` merge preview) for **both existing audit clones**. Review all blocked groups, the chosen image/source ID, open bills, and the skill mapping table (employee ID, skill ID, old service ID, new service ID, active state, proficiency, custom duration, bookability). **No WOULD_GAIN/WOULD_LOSE rows may be accepted silently.** Verify target-skill collisions and date-specific price rules. Verify the selected image URL/path actually resolves on the intended website's server and remains available after source services retire.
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
