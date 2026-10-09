# Keifac Salon — Admin / POS / Module Bug Hunt

**Date:** 2026-10-09  
**Repository:** `dharmendra1031/Kaifac_salon`  
**Branch checked:** `development` (read-only source inspection)  
**Runtime evidence:** GitHub Cloud UI run [37874982852](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/37874982852): **31 passed, 1 intentionally skipped** using mocked API fixtures. Project CI run [37874983009](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/37874983009): **failed** due to POS formatting.

> Findings below distinguish observable source-code omissions from live reproduced defects. No real SQL invoice, disabled-module deployment, or branch override was exercised in this audit. Do not call those end-to-end scenarios PASS.

## Findings

### KSF-001 — P0: POS service pricing does not check target branch availability

- **Evidence:** `backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs` GetCatalogAsync limits services using `item.BranchAvailability.Any(... BranchId == runtime.BranchId ... IsActive ...)`. In contrast, `backend/src/Salon.Infrastructure/Features/Pos/PosSalePricingService.Lines.cs` ResolveLinesAsync loads selected services based on SalonId, service status, category status and IDs, but does **not** check `BranchAvailability` for `runtime.BranchId` before pricing.
- **Execution paths:** `PosManagementService.Reads.cs` QuoteAsync and `PosManagementService.Completion.cs` CompleteAsync both invoke PriceAsync → ResolveLinesAsync.
- **Impact:** Client could submit an otherwise active service that is unavailable in the billed branch using a crafted/stale request; whether an invoice can actually be posted must still be verified with SQL integration testing.
- **Expected:** Both `/api/pos/quote` and `/api/pos/sales` reject unassigned/inactive-branch services, or intentionally defined appointment exceptions.
- **Fix proposal:** Apply exactly the catalog's branch-availability predicate during pricing. Add integration tests for missing branch availability, inactive availability and allowed service.

### KSF-002 — P1: PACKAGES module is not governing package administration

- **Evidence:** `admin/src/app/AdminShell.tsx` Packages navigation, `admin/src/app/App.tsx` `/service-packages` route and `admin/src/features/servicePackages/ServicePackagesPage.tsx` canView/canManage use `services.view` / `services.manage`. `backend/src/Salon.Api/Endpoints/ServicePackages/ServicePackageEndpoints.cs` uses `ServicePermissionCodes.View`, while `FoundationDataSeeder.cs` separately seeds `packages.view` and `packages.manage` linked to module `PACKAGES`.
- **Impact:** Service-enabled user can see package administration even if PACKAGES is off; backend endpoints are not guarded by package permissions as intended.
- **Expected:** UI navigation/route/actions and API policies use effective `PACKAGES` access, with service prerequisites only when necessary.
- **Fix proposal:** Align with `packages.view` / `packages.manage`, preserve explicit branch/salon scope authorization, add negative-permission tests.

### KSF-003 — P1: POS optional module tabs and catalog lack module checks

- **Evidence:** `pos/src/features/catalog/CatalogPanel.tsx` always renders ALL/SERVICE/PRODUCT/MEMBERSHIP/PACKAGE tabs. `pos/src/features/tools/PosTools.tsx` always renders Benefits. `pos/src/features/customer-benefits/CustomerBenefitsPanel.tsx` shows loyalty/membership/package sections unconditionally. `backend/src/Salon.Infrastructure/Features/Pos/PosWorkspaceReader.cs` GetCatalogAsync queries products, memberships and packages without reading effective enabled modules. `PosSalePricingService.Lines.cs` resolves these types without a module-based rejection in the inspected path.
- **Impact:** Disabled modules could continue to appear in POS and be offered via API; financial posting risk requires integration verification.
- **Expected:** Effective branch-enabled modules govern tab visibility, catalog results and quote/sale validation; direct API calls must be rejected when disabled.
- **Fix proposal:** Expose effective module flags with trusted POS workspace and enforce them server-side using ModuleAccessResolver; cover all four item types.

### KSF-004 — P2: Reports catalog is not scoped to enabled feature modules

- **Evidence:** `backend/src/Salon.Api/Endpoints/Reports/ReportEndpoints.cs` returns `ReportCatalog.All` for `/api/reports/catalog` with only `reports.view` permission. `backend/src/Salon.Application/Features/Reports/ReportCatalog.cs` includes product, inventory, purchase, membership, package and other optional feature categories.
- **Impact:** Report categories for disabled modules can still appear (even when report data does not apply).
- **Expected:** Only licensed/enabled category entries appear where required by product rules; calls for unavailable categories must be appropriately denied or marked unavailable.
- **Fix proposal:** Filter by effective module codes and per-report dependencies before responding; test both branch overrides and salon settings.

### KSF-005 — P2: Role editor lists permissions from disabled modules

- **Evidence:** `backend/src/Salon.Infrastructure/Features/Administration/AdministrationOverviewReader.cs` GetAsync loads all active permissions into the role editor without effective-module filtering.
- **Impact:** Administrator can assign permissions for disabled features, causing confusion with login's effective filtered permission set.
- **Expected:** Explain disabled-module permissions as unavailable or filter them in role selection without losing persisted role assignments.
- **Fix proposal:** Return module availability metadata for role editor and distinguish disabled vs entitled permissions.

### KSF-006 — P1 (Build blocker): Project CI is red on POS formatting

- **Evidence:** GitHub Project CI run [37874983009](https://github.com/dharmendra1031/Kaifac_salon/actions/runs/37874983009): POS `npm run check` stops at Prettier formatting warning for `pos/src/features/auth/LoginPage.tsx`, while backend and Admin jobs passed in that run.
- **Impact:** A code push can have green mocked UI tests but red production quality gate.
- **Expected:** Format-check PASS alongside lint/build before deploy.
- **Fix proposal:** Apply Prettier's formatting only to the affected source; rerun POS check and full CI. Separately review npm audit findings rather than using `npm audit fix --force` blindly.

## Additional inspection request (not counted as confirmed bug)

- **Cross-branch module enforcement:** `PosAccessService.GetAccessAsync` derives POS role rights from raw permission grants, whereas JWT validation filters effective permissions for its token branch. An integration test must confirm API access cannot target another user-authorized branch whose module is disabled. No live bypass has been proven here.

## Recommended negative regression cases (currently NOT TESTED)

1. PACKAGES=OFF, SERVICES=ON: packages menu hidden, page denied, GET/POST API forbidden.
2. PRODUCTS/MEMBERSHIP/PACKAGES=OFF in selected branch: POS tabs, catalog, quote and sale appropriately blocked.
3. Service active for branch A but unavailable for branch B: quote and post rejected in B.
4. Report category belongs to a disabled module: category omitted or unavailable per explicit product rules.
5. Role editor loads while module disabled: clearly displays unavailable permission status.
6. CI runs format, lint and build as separate auditable checks.

**Change status:** Audit only; these production-code bugs were **not fixed** as part of this finding pass.
