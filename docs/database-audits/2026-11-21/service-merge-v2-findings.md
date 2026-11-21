# Service merge — V2 dry-run findings (21 Nov 2026, 15:26 IST)

**Status: NO-GO for production.** Based on user-supplied `Salon-Migration-Audit-v2.zip`, containing dry-run reports from independent local SQL Server copies `KeifacSalonDB_Audit_Merge` and `saloonshams_Audit_Merge`. These are rehearsal results, **not** evidence that production schemas/data were modified or that `Apply=1` was executed.

**Both reports:** `PREFLIGHT_OK`, `Apply=0` returned successfully, zero `WOULD_GAIN` and zero `WOULD_LOSE` skill rows, six aggregate storage counts unchanged. **Zero safe candidate moves** currently, because all duplicate groups have blockers.

## Keifac — 2/2 groups blocked (18 source service IDs to move eventually)

| Group | Canonical | Source IDs | Blocker | Pending safe treatment |
| --- | ---: | --- | --- | --- |
| Haircut | 20 | 21–29 | Open POS line, cross-row checkout employee assignment | Resolve actual cashier's selected employee on line 13338; report shows 25 → 20 |
| Razor Head Shave | 40 | 41–49 | Open POS line, cross-row checkout employee assignment | Resolve actual cashier's selected employee on line 13337; report shows 45 → 40 |

### Exact POS facts from V2 report

These two draft service lines belong to **salon ID 1, branch ID 6, POS number 5, user ID 3**:

- `invoice_lines_temp.id = 13338`: service `25` (Haircut) → `20`, selected employee `3`. Not assigned to branch 6.
- `invoice_lines_temp.id = 13337`: service `45` (Razor Head Shave) → `40`, selected employee `2`. Not assigned to branch 6.
- `wrong_service_branch = 0`, `wrong_line_key = 0`, `linked_to_appointment = 0` for both; `employee_not_assigned_to_branch = 1`. No active held-bill service lines reported.
- **Do not guess replacement employee IDs** or delete customer drafts. The salon operator must open this POS session and select appropriately assigned, actually qualified employees, or resolve/cancel those drafts through supported business workflows.

### Employee skill alignment

The soft-delete plan is correct for the four *inactive, non-bookable* redundant skill rows below. It preserves the active sibling skill rows. It was **previewed only**; no soft-delete was executed:

| Employee ID | Inactive skill ID | Old service ID | Active sibling skill ID | Active sibling service ID | Canonical service ID |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 2 | 20 | 25 | 476 | 21 | 20 |
| 3 | 39 | 25 | 495 | 23 | 20 |
| 2 | 22 | 45 | 478 | 41 | 40 |
| 3 | 41 | 45 | 497 | 43 | 40 |

The four inactive skills are candidates for *soft deletion within the transactional approved merge*. They are never hard-deleted. Remaining skill IDs, active states, proficiency and custom duration must remain intact, subject to full pre/post comparison.

If the real POS operator resolves both drafts, the next dry run should be able to reconsider 18 branch-assignment moves (9 Haircut + 9 Razor); the precise eligible move and skill counts **must be recalculated**, not assumed.

## Shams — 13/13 groups blocked

All 13 groups have `Service details differ`. Unlike images, differences in master duration, category, Arabic name, and display order remain blockers. Branch-specific price can be supported via existing price overrides, but booking currently uses **master duration**.

| Master ID → source ID | Service | Mismatch (source compared to master) |
| --- | --- | --- |
| 1 ← 69 | Regular Haircut | Duration 60 vs 30 min, price 2 vs 1.5 KWD, order 0 vs 1 |
| 3 ← 71 | Children Haircut | Order 0 vs 3 |
| 5 ← 73 | Hair Wash & Blow Dry | Duration 30 vs 40 min; price 1 vs 1.5 |
| 6 ← 74 | Hair Dye | Duration 30 vs 60 min; price 3 vs 5 |
| 7 ← 75 | Hair Highlighting | Arabic name differs (source is literal `1.000`) |
| 8 ← 76 | Hair Gel Styling | Duration 30 vs 20 min; price 1 vs 0.75 |
| 10 ← 77 | Hair Henna | Duration 30 vs 50 min; price 2.5 vs 5 |
| 15 ← 86 | Hair Conditioning | Category 9 vs 1; duration 30 vs 50 min; price 2 vs 1.5 |
| 19 ← 89 | Beard Shave | Duration 30 vs 15 min |
| 22 ← 94 | Face Mask | Duration 30 vs 90 min; price 2 vs 1 |
| 23 ← 101 | Hair Mask | Category 6 vs 10; duration 30 vs 40 min |
| 30 ← 97 | Threading | Arabic name differs |
| 66 ← 98 | Scrub/scrub | Category 6 vs 10; duration 30 vs 50 min; Arabic name differs and conflicts with service 75 |

**Data quality anomaly:** Shams service `66` (scrub, canonical candidate) and service `75` (Hair Highlighting in branch 4) both have a literal `1.000` in `name_arabic`. This creates a same-Arabic-name clash for the proposed Scrub branch-4 assignment, even though their English names describe different services. The real Arabic names must be verified from salon staff/business records; do **not** fabricate translations or disable name-conflict validation.

Shams V2 reports contain **no proposed employee-skill gains/losses, inactive-skill soft-delete plan, open POS draft service lines, or active held-bill service lines** in these candidate groups. This does **not** authorize changing branch duration/category.

### Safe implementation decision

1. Keep unlike Shams masters separate until either each service variant is business-verified as distinct (and named distinctly) **or** branch-specific duration/category/display identity is fully implemented and tested across Admin, POS, customer booking, appointments, employee skills and reports.
2. Existing branch price overrides can retain different prices only after non-price mismatches are addressed.
3. Preserve original service IDs in historic invoice/commission rows; preserve report aliases for actual approved merges.

## Deployment sequence / next checkpoints

1. Keifac POS operator corrects the two branch-6 open drafts **through the supported UI**, not arbitrary SQL updates to production POS data. Validate worker is assigned **and** has the requisite service skill.
2. Re-run updated `run-service-merge-dryrun.ps1` on the two named isolated clones; verify all reasons cleared for any intended group, and check exact soft-delete/skill move counts.
3. Only on disposable clones with verified backups, rehearse an explicitly approved `Apply=1` and run `compare-service-branch-behavior.sql` plus `compare-salon-history.sql`.
4. Test active checkout, held bills, staff/skill selection, appointment durations, branch prices, Arabic UI, and historical service-filtered reports. Reconcile pre/post employee skill IDs and flags.
5. Production remains **NO-GO** until clone rehearsal and CI tests pass and the release matches each site's actual EF schema. Never execute these rehearsal scripts on the original production databases.
