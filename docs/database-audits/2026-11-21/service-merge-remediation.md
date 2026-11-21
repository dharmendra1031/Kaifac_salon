# Keifac / Shams — actionable service migration remediation

**Status: NOT production-ready.** This document follows the 21 November V2 isolated SQL dry runs. Work is on the `development` branch only; both live salon databases remain unchanged.

## Keifac — exact open checkout issue

The active Branch **6** checkout in the isolated audit copy belongs to POS **5**, user **3**.

| Temp line ID | Draft service | Proposed shared master | Selected employee | Reason |
| ---: | ---: | ---: | ---: | --- |
| 13338 | Haircut 25 | 20 | 3 | Not actively assigned to Branch 6 |
| 13337 | Razor Head Shave 45 | 40 | 2 | Not actively assigned to Branch 6 |

The employee IDs are invalid for this branch. It is **not** safe to invent/reassign a different employee or delete a customer's draft in SQL. Use the approved cashier session / POS service-line drawer to select a person actually working in Branch 6 and skilled for that service, or unassign staff if that business workflow permits it. The improved POS UI explicitly marks a restored selection as unavailable and offers an eligible dropdown, without destroying or replacing the draft automatically. Existing backend quote/post validation already rejects a selected employee who is not branch-assigned or lacks the service skill.

**Important:** fixes made in the *real POS UI* will not change already-restored `KeifacSalonDB_Audit_Merge` rows. For accurate rehearsal, take a fresh authorized backup **after** the actual draft has been corrected, restore it to an isolated new clone, and re-run the dry run. Alternatively a specifically approved simulated fix can be performed on a disposable, restored rehearsal clone, but must not be mistaken for a production correction.

The existing four redundant inactive employee skill rows (IDs 20, 39, 22, 41) are handled only by the guarded **soft-delete-in-merge** logic; no active skill is arbitrarily retired.

## Shams — numeric Arabic-name correction

Service IDs **66** (scrub) and **75** (Hair Highlighting) each use numeric placeholder `1.000` as their Arabic name. Existing same-English masters already contain a proper Arabic name: **98** for scrub and **7** for Hair Highlighting. The proposed correction is limited to copying those existing nonnumeric values, preserving all service IDs, durations, categories, base/branch prices and references.

The purpose-built script `scripts/migrations/repair-shams-numeric-arabic-service-names.sql` runs **only** on `saloonshams_Audit_Merge`. Preconditions require both target placeholders and both valid donor names, matching English identities, and no new unrelated branch-name collision. The script uses a SERIALIZABLE transaction with a rollback on `Apply=0`.

Run this preview in PowerShell from a checkout that has the script:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d 'saloonshams_Audit_Merge' -v Apply=0 -i '.\scripts\migrations\repair-shams-numeric-arabic-service-names.sql'
```

Review both proposed Arabic names. On a **disposable cloned, backed-up rehearsal database only**, a separately approved `Apply=1` can perform exactly those two replacements. The script deliberately rejects the live/original `saloonshams` database name.

### What remains blocked after the Arabic repair

All Shams service duration/category differences remain. Existing runtime uses one `services.duration_minutes` and one `services.service_category_id` for a shared master. Branch-4's 60-minute Regular Haircut is **not** interchangeable with its 30-minute master until the business explicitly approves aligning these service semantics or the application implements branch-specific attributes consistently across service Admin, POS, employee-skill booking, appointment slots, packages, reports and customer clients. **Do not force these merges by dropping the detail guard.**

## Verified isolated Shams repair (user SQL transcript, 21 Nov 2026)

The operator ran `scripts/migrations/repair-shams-numeric-arabic-service-names.sql` against **`saloonshams_Audit_Merge` only**, after a copy-only SQL Server backup and successful `RESTORE VERIFYONLY WITH CHECKSUM`.

- `Apply=0`: preview displayed numeric Arabic placeholders `1.000` for service 66 (Scrub) and 75 (Hair Highlighting).
- `Apply=1`: returned **`CLONE_REPAIR_APPLIED`, `repaired_service_names = 2`** after copying the already-existing same-service Arabic labels from IDs 98 (`سنفرة`) and 7 (`تحديد شعر`).
- The prior `QUOTED_IDENTIFIER` session setting error was corrected in the SQL script and the subsequent attempt succeeded.
- **No production write is evidenced.** This script is name-guarded to the isolated Shams clone, and the Keifac database was not targeted.
- Need a **read-only post-write verification query** for IDs 66 and 75, followed by a fresh `Apply=0` consolidation dry run for both clones. This determines whether Shams Hair Highlighting becomes a safe candidate and whether the Scrub name-conflict blocker clears. **Do not claim either is unblocked until the fresh report exists.**
- Shams category, duration, and other non-image attribute differences remain unapproved. Merge `Apply=1` remains prohibited pending separate review.

## Release gate

1. Re-run `run-service-merge-dryrun.ps1` to inspect `WOULD_GAIN/WOULD_LOSE` and exact blocked groups on the *appropriate refreshed clones*.
2. Preserve invoice and commission history and avoid hard deletes.
3. Require the matching CI/browser test suite to pass before deploy; current GitHub Actions infrastructure failures at job initialization are not proof of application test success.
4. Never publish schema/code against a live database with pending EF migrations or unreviewed target IDs.
