# V3 service merge audit — after isolated Shams Arabic-name repair

**Source:** User uploaded `Salon-Migration-Audit-v3.zip`, containing 11 SQLCMD result files from the two explicitly named LocalDB rehearsal copies. The reports were generated at **2026-11-21 15:48:43 +05:30**. The scripts ran `Apply=0` and returned a rollback. No live/production data was changed by this step.

## Outcome

| Measure | `KeifacSalonDB_Audit_Merge` | `saloonshams_Audit_Merge` |
| --- | ---: | ---: |
| Active duplicate-name groups | 2 | 13 |
| Groups with blockers | 2 | 12 |
| **Safe candidate branch moves** | **0** | **1** |
| `WOULD_GAIN` / `WOULD_LOSE` skill rows | 0 / 0 | 0 / 0 |
| Proposed active/inactive skill moves | 0 | 2 |
| Proposed inactive skill soft-deletes | 0 (blocked groups) | 0 |
| `Apply=0` data preservation | Six storage counts unchanged | Six storage counts unchanged |

### Verified eligible group: Shams Hair Highlighting

- Canonical service: **ID 7**, branch 2, Arabic `تحديد شعر`.
- Duplicate branch-4 service: **ID 75**, Arabic corrected to the *same existing label* on the audit clone.
- Branch-4 assignment: `salon_id=1`, `source_service_id=75`, `target_id=7`, `branch_id=4`, source/target price **1.0000 KWD**, duration **30/30 minutes**, category **3/3**, display order **0/0**.
- Exactly **two active employee skills** would be rekeyed to service 7 while preserving their row IDs:
  - skill **491**, employee **13**, originally service 75, branch 4;
  - skill **528**, employee **14**, originally service 75, branch 4.
- `WOULD_GAIN=0`, `WOULD_LOSE=0`, no collision or open POS/held-bill blockers for that service. The V3 main preview returned exactly `saloonshams_Audit_Merge 13 12 1 0 0 2 0` and `1 Hair Highlighting 75 7 4 1.0000 1.0000`.
- **Not yet applied:** service 75 remains the active branch-4 service in V3, because the preview rolled back. The canonical service's chosen image remains its already-existing image; the retired source image is preserved.

### Shams remaining 12 blocked groups

Every remaining group has `Service details differ`, even after the Arabic correction. `Scrub` no longer has an unrelated-branch Arabic collision, but it still differs in category 6 vs 10 and duration 30 vs 50 minutes. Examples of other mismatches: Regular Haircut duration 60 vs 30, Hair Dye 30 vs 60, Face Mask 30 vs 90, Children Haircut display order 0 vs 3, and Threading Arabic text differs. Avoid replacing branch-4 catalog/booking behavior with canonical attributes or bypassing validation just to get the group count to zero.

### Keifac remains blocked

- Haircut group ID 20: POS temp line **13338**, source service **25**, branch **6**, POS **5**, user **3**, selected employee **3** lacks active branch-6 assignment.
- Razor Head Shave ID 40: POS temp line **13337**, source service **45**, same POS session, employee **2** lacks active branch-6 assignment.
- Four inactive non-bookable skill rows **20, 39, 22, 41** remain proposed soft-delete candidates; in V3 they were **not** retired.
- Keifac V3 count: `2 2 0 0 0 0 0` (duplicates, blocked, candidate moves, gain, lose, remap, soft-delete).

## Why a special scoped SQL preview is required

The general consolidation script intentionally rejects `Apply=1` whenever **any** candidate group has a blocker. Therefore even the safe Hair Highlighting pair cannot be merged using a naive unscoped `Apply=1` while Shams has 12 blocked groups.

A new scoped rehearsal feature accepts a **single-session** SQL Server `SESSION_CONTEXT(N'SalonMergeTargetServiceId') = 7` **only** when `DB_NAME() = saloonshams_Audit_Merge`. It includes **only the two service rows 7/75**, verifies exactly one branch-4 assignment move, requires zero blockers inside the group, and uses the original alias/price/skill/transactional validation pipeline. Any other targeted ID or database fails closed; an ordinary invocation still audits all groups and cannot silently skip blocked ones.

Run `scripts/migrations/preview-shams-hair-highlighting.ps1` for **Apply=0 only**. It generates a scoped SQL script in the user's Documents folder, checks that the exact V3 result (one move, two skills, no blocker) is reproduced, and rolls back. **There is no Apply=1 option in this helper.** A real merge rehearsal requires separately prepared before/after **isolated clone** databases and successful catalog, skill eligibility and historical comparisons; a production release requires approval and operational checkout verification.

## Before accepting any actual Shams merge

1. Scoped dry-run result must match the audited group (7, 75, branch 4, skills 491 and 528).
2. Create an independently restored *before* clone from the **repaired Shams state**, not from the older backup before the Arabic fix. Keep it unchanged during any experimental `Apply=1`.
3. Run a separately approved apply only on a disposable target clone, not on `saloonshams` or production. Run the `compare-service-branch-behavior.sql` and `compare-salon-history.sql` scripts from master against before/after clones.
4. Verify POS catalog, branch-4 employee selection, customer appointments/slot duration, historic invoices and service-filtered reports.
5. Do not touch the 12 other Shams groups or either Keifac group until their actual blockers are resolved.
