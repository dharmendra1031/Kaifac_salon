# Reassessment — How usable will Keifac Salon become?

**Reviewed:** 2026-11-01  
**Baseline:** current `development` source and the four existing UX audit documents on `audit/enterprise-ux-deep-20261101`.  
**Verdict:** Proposed enterprise scope + task-first navigation can substantially reduce confusion. **No implementation has happened in this audit branch**; scoring below is an informed hypothesis, NOT actual usability test output.

## Estimated user experience (subjective only)

| Dimension | Today (code-based impression /10) | Proposed achievable /10 | Critical prerequisite |
|---|---:|---:|---|
| Operating branch clarity | 3.5 | 9.0 | Single explicit transaction scope; view filters visibly separate |
| Navigation & findability | 5.0 | 8.5 | Role-aware landing, direct links, no duplicate routes |
| Services, prices, staff | 4.0 | 8.5 | Effective-price parity, multi-branch assignment, manageable edit permissions |
| Reception and appointments | 5.5 | 8.5 | Branch-service and employee eligibility everywhere |
| POS cashier speed | 6.0 | 9.0 | Remove nonessential modal friction, preserve idempotency and staff attribution |
| Inventory & daily ops | 5.0 | 8.0 | Task-first home, preserve full audit and posting states |
| Reports/finance | 5.0 | 8.5 | Popular reports + correct scope, finance details on demand |
| Error recovery & accessibility | 5.0 | 8.5 | Dirty form guard, consistent errors, keyboard/RTL/touch tests |

**Overall conversational estimate: roughly 5–6/10 currently → 8–8.5/10 if P1/P2 changes are executed and verified.** These are NOT measurement-based ratings, do not present them to stakeholders as validated product scores. A 9+/10 target requires tested workflows with actual staff and iteration.

## Second-pass corrections to the redesign proposal

### R-01 — Avoid a mandatory five-page wizard for every small record

The current blueprint describes up to five steps for service creation. For a small salon that can **add** friction. Use a progressive single editor:

- **Simple create:** Name, Category, Duration, Default Price, Branch(es), Save. Place pricing exceptions and advanced bilingual description/images behind optional sections when not required by business validation.
- **Complex create:** If multiple branch overrides or permission conflicts exist, show an inline `Review branch prices` panel before commit rather than always forcing five separate pages.
- Preserve backend validations, duplicate resolution and all essential required fields.
- Target: experienced staff complete normal service creation without stepping through needless pages.

### R-02 — Do not make a global Simple / Detailed mode toggle obligatory

The proposal's progressive disclosure is good; a new global mode adds a second mental model. Prefer **simple by default, `More filters`, `View details`, `Export` on demand**. Remember opt-in table/filter preferences per route only if business and privacy rules allow it. A detailed table remains important for payroll, stock movement, invoices and financial reconciliation.

### R-03 — Do not force a Head Office/Branch decision on every login or task

Use default workspace by effective permissions and last **authorized** branch; keep persistent scope badge and a one-click switcher. Cashier can land directly in POS, manager in Today, owner in Business Overview. Provide a clear `Back to Head Office` link when authorized, without hiding deep links or introducing duplicate settings.

### R-04 — Cards are not automatically easier than tables

For 5 services, short cards work. For 500 services, cards can become another endless list. Require server-backed search, a result count, pagination or virtualization, filters and fast keyboard navigation. Default concise rows should have 3–4 scannable values; details open inline/drawer. Only render 8–12 initial rows as a heuristic, not a hard-coded product limitation.

### R-05 — Permissions should shape controls, but not hide why

Never make a permitted user think a feature is absent because they are in the wrong workspace. Read-only locations should show a helpful `View only — contact owner to change pricing` explanation. A branch manager editing a shared master affecting multiple branches should be directed to local override rather than confronted with ambiguous global edit controls.

### R-06 — Preserve context after successful work

After save: show `Haircut added to 3 branches` with a link to the created record. Keep a clear `Add another` and `Back to list`. Failed submission must keep all entered values. After switching route, report, or branch, visible context and breadcrumb must always match the fetched data.

### R-07 — Make task naming and defaults consistent

Pick one label per action across Admin, POS and mobile: `Close Register` vs `Day Closing` must explain register-session vs business-day report. Separate `Base Price` from `Effective Price`. Distinguish `Assigned Branch`, `Viewing Branch`, `All Authorized Branches`. Do not use internal IDs as unlabeled list counts.

### R-08 — Payments: fewer clicks, not weaker controls

A single full Cash/KNET/WAMD payment may use a shorter path, but the user must still see amount and method before final commit; change/tendered cash and external reference rules remain. Never auto-select staff when eligibility/commission attribution is ambiguous. Never unlock scope switch while financial completion is uncertain.

### R-09 — Test comprehensibility, not only success responses

After implementation, test with users who **did not build the software**. Do not count an automated PASS as evidence that they understand the wording, scope or next action.

## Measurable UAT targets (proposed, not current measurements)

| Metric | Proposed acceptance threshold | Measurement |
|---|---|---|
| Untrained routine task completion | >= 90% on the first attempt, with no verbal guidance | 3–5 people per role across core scenarios |
| Wrong-branch financial/configuration actions | 0 | Record attempted and completed wrong-context actions |
| Financial amount mismatch after UX change | 0 | Exact Admin effective price vs POS quote/post, invoices, returns, reports |
| Duplicate invoice due to repeat-confirm / timeout | 0 | T25–T26 integration tests |
| Routine navigation confusion | <= 1 clarification per task in observed session | Direct observation and task notes |
| Normal POS sale median clicks/time | Improve relative to measured baseline, without lost controls | Record before vs after for same tasks and permissions |
| Customer/service search | Correct result and scope without opening irrelevant menus | Timed scenario tests |
| Accessibility | Keyboard/touch/RTL core workflows usable, no blocker | Screen reader, 1280×853 scaling, 390 mobile, Arabic |
| Crash/hidden actions | 0 high-impact blockers | Cross-feature regression T01–T42 and smoke tests |

Record time-to-complete, errors, clicks, abandoned tasks, branch mistakes and confidence rating. Only after baseline and post-change evidence should anyone publish a numerical usability score.

## Minimum rollout order (risk-aware)

1. **Correctness first:** Operating vs Viewing branch, appointment branch eligibility, price override assignment validation, effective-price parity, and unsaved edits.
2. **Structure:** Role-based task landing and sidebar/deep links while preserving all existing routes/bookmarks.
3. **Daily tasks:** Services/Prices, Employees, appointment booking, POS checkout and register closing.
4. **Secondary modules:** Inventory, Reports, Finance, Membership, Customer/Owner apps, shared table/RTL/accessibility.
5. **Go/no-go:** Compare UAT metrics; execute all affected post-change matrix checks; release in small controlled PRs only.

## Special interaction checks introduced by second review

- A service with one branch should be created without stepping through five modal pages.
- A cashier with one authorized branch should not be required to choose a workspace to get to POS.
- Service list with 500+ rows stays fast and searchable, not 500 large cards.
- `All Branches` remains read-only for report summaries and **cannot** be used as a hidden financial transaction branch.
- Branch switching during dirty edit returns to the exact open field without losing changes if the user chooses Stay.
- A read-only branch manager can find the relevant function and see why editing is disabled.
- After a service update, the next POS sale and Appointment service selector reflect the new effective price/availability without stale state.
- Printable finance details remain available when compact summary cards replace the default list.

## Change-impact gate

Every code PR must select relevant rows from [the existing impact matrix](./implementation-plan.md#3-post-change-impact-matrix-do-not-skip), list actual pass/fail evidence and maintain a rollback path. This reassessment **does not change** P1 severity or mark any tests PASS.
