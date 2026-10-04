# Salon Burhan tasks from Quality Tasks

Source: [Quality Tasks Google Doc](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit). Captured from all six tabs on 04-10-2026. Only Salon Burhan points are included; restaurant, laundry, jewellery, and separate Android-project work are excluded.

Current code assessment and implementation paths: [salon-code-audit-2026-10-04.md](salon-code-audit-2026-10-04.md).

**Status convention:** `Done in source` means the Google Doc says "done"; no code or runtime verification was performed for this tracker. `Reported` means a requested change or observed problem that has not been verified against the current code. Screenshots show the state when they were captured, not necessarily the current product state. The source tab and image number preserve the link to screenshots that are not copied here.

## 27-09-2026 · Ankita

Source: [27-09-2026 tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.0). Neither salon point has an adjacent screenshot; the two images later in this tab belong to a separate laundry section.

| ID | Task recorded in source | Source status | Evidence |
|---|---|---|---|
| SAL-001 | Update the task spreadsheet with the salon reports already completed. | Done in source | Tab text; no salon screenshot. |
| SAL-002 | Check and update the Salon Burhan Admin and POS sites, which were reported as unavailable. | Done in source | Tab text; no salon screenshot. |

## 03-10-2026 · Dharmendra

Source: [03-10-2026 Dharmendra tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.sbf8vogbojo5). The first two images and the first three points concern jewellery or a separate Android project, so they are not salon tasks.

| ID | Task recorded in source | Source status | Evidence |
|---|---|---|---|
| SAL-003 | Provide a separate Brand Master for Salon Burhan. The source says a brand is currently typed into the product form as free text. | Reported | [Product form screenshot](screenshots/03-03.png), source image 3. |
| SAL-004 | Add a supplier name field to product creation. | Reported | [Product form screenshot](screenshots/03-03.png), source image 3. |
| SAL-005 | Add a product expiry field. | Reported | [Product form screenshot](screenshots/03-03.png), source image 3. |
| SAL-006 | Add a barcode field to product creation. | Reported | [Product form screenshot](screenshots/03-03.png), source image 3. |
| SAL-007 | Use the product code as the SKU. Confirm the field label and the intended stored value when implementing. | Reported | [Product form screenshot](screenshots/03-03.png), source image 3. |
| SAL-008 | Make all language options readable in the selector; the source says the options below English are hard to see. | Reported | [Source tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.sbf8vogbojo5), image 7. Local copy omitted because the screenshot displays a named owner. |

The tab also contains three salon inventory screenshots after a blank item 6. They do not have a written task, so they are **unmapped evidence**, not confirmed backlog requirements: [purchase orders](screenshots/03-04.png), [goods receipts](screenshots/03-05.png), and [transfers](screenshots/03-06.png). Each visibly shows a "Date range cannot exceed 366 days" error. Investigate the intended action and reproduction steps before assigning a fix.

## 04-10-2026 · Dharmendra

Source: [04-10-2026 Dharmendra tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.ta7pnwei7qn7).

| ID | Task recorded in source | Source status | Evidence |
|---|---|---|---|
| SAL-009 | Show service categories in serial/display-order sequence. | Reported | [Categories screenshot](screenshots/04-01.png), source image 1. |
| SAL-010 | Show an uploaded service image after upload. | Reported | [Broken image screenshot](screenshots/04-02.png), source image 2. |
| SAL-011 | Show subtotal/total on the POS sales screen. | Reported | [Source tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.ta7pnwei7qn7), image 3. Local copy omitted because a named cashier is visible. |
| SAL-012 | Update the displayed line amount and sale price totals when quantity increases. | Reported | Source image 3; the static screenshot cannot prove the quantity-change behavior by itself. |
| SAL-013 | Display the invoice number in the intended sales flow. Establish at which step a number exists before implementation. | Reported | Source image 3. |
| SAL-014 | Browse services by category and show their service images. The `All` view should contain all eligible services; the source reports only nine items in both `All` and `Services`. | Reported | [Source tab](https://docs.google.com/document/d/1qHHIaiLxhZMh3wysf1QyeX_v1fEFferyZ3jTpbSOo7I/edit?tab=t.ta7pnwei7qn7), images 4 and 7. Local copies omitted because a named cashier is visible. |
| SAL-015 | Keep the standard salon functions available, and protect the module page with a password. The password and exact access policy are to be supplied by the requester; do not invent or hardcode one. | Reported | Tab text; no directly associated screenshot. |
| SAL-016 | Make the sales and payment flow easy to use, using the supplied reference screen as design direction. The source does not define exact payment behavior. | Reported | Source image 5 (reference screen); local copy omitted because a named user is visible. |
| SAL-017 | Do not show item images in the **sales grid/bill lines**. This is distinct from showing service images in the browsing catalog. | Reported | Source image 5 and adjacent tab text. |
| SAL-018 | Investigate automatic logout during active work. | Reported | [Session-expired screenshot](screenshots/04-06.png), source image 6. |
| SAL-019 | Review the bottom-left POS area shown in the source screenshot. The written note does not specify the exact defect; the current-shift text appears crowded in the image. | Reported; clarification needed before fix | Source image 7; local copy omitted because a named cashier is visible. |

The final note allows test invoices on the referenced website and says test data may be deleted. It is **testing context, not authorization to delete data**; obtain the exact test environment and deletion scope before doing either.

## Evidence handling and next use

- The seven local screenshots above contain no visible credentials or customer records. Other source images remain in the Google Doc because they show named salon users or belong to other projects.
- The tracker records source claims only. Before marking a task fixed, follow the repository's Admin/POS → API → backend → database audit workflow and run the relevant checks.
- Source screenshots may show older software behavior. Reproduce each issue on the current `development` version and record the result beside its task ID.
