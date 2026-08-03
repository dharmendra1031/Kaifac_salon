# Keifac Admin — premium redesign audit

Date: 2026-08-03  
Current-run evidence: 38 accepted laptop screenshots in `.artifacts/admin-playwright-audit/`  
Reference: supplied `Admin.pdf` and Keifac Figma file  
User goal: retain business functionality while making the complete Admin panel premium, consistent, responsive and maintainable.

## Overall verdict

The current panel is usable and technically stable, but it looks like several design layers were added over time instead of one deliberate system. Visual quality is approximately **7/10**; maintainability is approximately **4/10**. A premium result requires one shared token/component layer and consistent page composition, not more route-specific overrides.

## What is not right — shared system

1. **Too many competing style layers:** `main.tsx` loads 39 CSS files. The CSS audit reports 857 repeated selectors and 4 final-layer selector collisions.
2. **Typography is too small:** 115 declarations use 8–11px text. Labels, secondary data and sidebar copy lose authority and accessibility.
3. **Visual density is inconsistent:** some pages are extremely empty while Employees, Administration and purchase workflows become very long and dense.
4. **Editor pattern is inconsistent:** the reference uses list + persistent right editor; the app mixes full-width forms, below-list forms and narrow drawers.
5. **Color hierarchy is flat:** dark shell plus bright blue works, but current neutrals are pale/washed out and nearly every action competes with the same blue.
6. **Borders are overused:** most inputs, cards, panels and nested sections receive equal-weight outlines, making hierarchy feel mechanical.
7. **Empty states are oversized:** Dashboard, Reports, Loyalty and several inventory tabs devote large blank regions to zero data.
8. **Action language is inconsistent:** Add/New/Create/Save patterns and secondary actions do not always share one placement or weight.
9. **Row actions are noisy:** multiple small inline buttons reduce table scanability and target size.
10. **Responsive behavior is patched:** it works, but breakpoint rules are spread across global, feature, responsive, legacy and Figma layers.

## Screen-by-screen audit list

| Step | Screen/state | Health | What is not right |
|---:|---|---|---|
| 1 | Dashboard | Needs redesign | Huge empty panels, weak chart state, KPI cards lack premium data visualization and prioritization. |
| 2 | Services | Needs redesign | Categories and services are split into two cramped tables; actions are dense; reference uses a calmer list/editor relationship. |
| 3 | Service Packages | Needs polish | Large empty table and toolbar; editor interaction differs from the common CRUD pattern. |
| 4 | Customers | Needs polish | Repeated inline actions make the row noisy; details/edit relationship is not visually persistent. |
| 5 | Membership Plans | Needs polish | Empty table dominates; bilingual hierarchy and pricing emphasis are weak. |
| 6 | Membership Subscriptions | Needs polish | Seven-column structure is heavy; tablet scrolling is necessary; action hierarchy is weak. |
| 7 | Loyalty | Needs redesign | Opening experience is almost entirely empty and provides no useful recent/recommended path. |
| 8 | Employees | Needs redesign | Editor begins below the list and creates a very long page; primary completion requires excessive scrolling. |
| 9 | Attendance | Needs redesign | Form-first layout consumes the first viewport; records are secondary despite being the main operational view. |
| 10 | Commissions | Needs redesign | Create-rule form precedes the data; excessive fields and a dark save bar dominate the page. |
| 11 | Payroll | Needs redesign | Sparse list plus detached workspace; poor use of horizontal space and weak period context. |
| 12 | Products | Needs polish | Closest to reference structure, but editor is long and nested cards use too many borders. |
| 13 | Inventory Stock | Needs polish | KPI/filter/table hierarchy is compact but visually generic. |
| 14 | Appointments Calendar | Needs redesign | Calendar is empty and flat; toolbar density is high; scheduling context needs stronger hierarchy. |
| 15 | Reports | Needs redesign | Zero-value cards and empty result area look unfinished rather than intentionally empty. |
| 16 | Administration Branches | Needs polish | Good master/detail basis, but form is too long and upload panels are visually heavy. |
| 17 | Package Branch Prices | Needs polish | Sparse state lacks helpful empty guidance and active configuration context. |
| 18 | Plan → Subscriptions | Needs polish | Same table-density and empty-state issues as subscriptions. |
| 19 | Attendance Time Off | Needs redesign | Form-first structure repeats the Attendance problem. |
| 20 | Commission Earnings | Needs polish | Filters and empty state are usable but visually generic and low-information. |
| 21 | Appointment List | Needs polish | Empty list lacks helpful next action/context; toolbar remains dense. |
| 22 | Inventory Suppliers | Needs redesign | Form and list balance is uneven; editor fields feel like a generic generated form. |
| 23 | Purchase Orders | Needs redesign | Good split structure, but nested lines/totals/save bar use too many boxes and competing borders. |
| 24 | Goods Receipts | Needs polish | Excessive unused space; action/state guidance is weak. |
| 25 | Transfers | Needs polish | Same sparse-state and hierarchy problems as receipts. |
| 26 | Barcode Labels | Needs polish | Two-panel workflow is understandable but small and visually disconnected from the main workspace. |
| 27 | Administration Users | Needs redesign | Dense master/detail form, inconsistent grouping and long vertical scan. |
| 28 | Roles & Permissions | Needs redesign | Permissions require stronger grouping, summary and selection feedback. |
| 29 | Salon Settings | Needs redesign | Multiple long sections stack vertically with repeated dark save bars; navigation within settings is weak. |
| 30 | Add Service drawer | Needs polish | Drawer is narrow and field-heavy; footer works but content grouping needs refinement. |
| 31 | Add Category drawer | Pass with polish | Simple flow is clear; spacing and helper-text hierarchy can be more premium. |
| 32 | Add Package drawer | Needs redesign | Complex package composition is compressed into a narrow drawer. |
| 33 | Add Customer drawer | Needs polish | Logical form but too many equal-weight fields and borders. |
| 34 | Add Membership Plan drawer | Needs polish | Pricing/validity/value proposition lack clear visual grouping. |
| 35 | New Subscription drawer | Needs redesign | Customer, plan and pricing preview are compressed; selection and summary need stronger separation. |
| 36 | New Employee editor | Needs redesign | Extremely long full-width form; weak progressive disclosure and poor first-viewport efficiency. |
| 37 | Add Product editor | Needs redesign | Better split than Employees, but media, pricing, stock and status need a clearer information architecture. |
| 38 | New Appointment drawer | Needs redesign | Scheduling is too complex for the drawer width; customer, service, staff and slot should be staged or wider. |

## Accessibility risks visible in screenshots

- Supporting text and several labels are likely too small for comfortable reading.
- Compact row actions and icon controls may not meet a comfortable touch-target size.
- Low-contrast blue-gray supporting copy may become difficult on lower-quality displays.
- Focus order, focus trap, keyboard navigation, screen-reader names and live state announcements cannot be confirmed from screenshots alone.
- Color must not be the only status indicator; status badges should retain explicit text/icons.

## Redesign rules

- Use one premium token system: deep navy shell, salon blue primary, cool white surfaces, ink typography and restrained semantic colors.
- Standard desktop CRUD layout: master list + 400–460px editor; use a wide modal/drawer only for genuinely focused tasks.
- Minimum practical type scale: 12px metadata, 13–14px body/table, 15–16px section headings, 28–32px page titles.
- 44px default controls and minimum 36px compact table actions.
- Reduce borders; use surface contrast, spacing and subtle shadows to establish hierarchy.
- One consistent page header, tab bar, filter bar, table, form section, drawer and sticky action bar.
- Empty states should be compact, informative and action-oriented.
- Consolidate responsive rules into the shared system; feature CSS should only contain truly feature-specific layout.

## Evidence limits

This is a combined visual/UX audit based on current-run screenshots and source-level CSS metrics. It does not claim WCAG compliance or validate real production data, screen-reader behavior, complete keyboard flow or backend correctness.

## After redesign — verified result

- Applied one premium palette and component language across the complete Admin surface: deep navy shell, salon blue primary actions, cool-white surfaces, ink typography and restrained semantic colors.
- Replaced the competing final theme stack with `admin-structure.css` plus the final `admin-premium-system.css` layer.
- Removed 11 obsolete/overlapping CSS files and reduced imported CSS from 39 files to 31.
- Final-layer selector overlaps: 0.
- Preserved all existing routes, forms, data calls and business behavior; changes are limited to presentation, responsive layout and audit instrumentation.
- Verified 38 route/component states on each of laptop, tablet and mobile: 114 final screenshots, 0 actionable overflow states and 0 page errors.
- `npm run check` passes, including lint, CSS audit, TypeScript and the Vite production build.
- Final design QA: `admin-design-qa.md` (`final result: passed`).
