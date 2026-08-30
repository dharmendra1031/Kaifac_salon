import { expect, test, type Page, type Route } from '@playwright/test';
import { mkdir, writeFile } from 'node:fs/promises';
import path from 'node:path';

const auditRoot = path.resolve(process.cwd(), '../.artifacts/admin-playwright-audit');

const branch = { id: 'branch-1', code: 'GURUGRAM', name: 'Salon Gurugram', isActive: true, canManage: true };
const user = {
  userId: 'user-1', salonId: 'salon-1', defaultBranchId: 'branch-1', currentBranchId: 'branch-1',
  fullName: 'SALON Administrator', userType: 'OWNER', email: 'owner@SALON.test', phone: null,
  roles: ['OWNER'], permissions: [
    'appointments.view', 'appointments.manage', 'customers.view', 'customers.manage', 'services.view', 'services.manage',
    'membership.view', 'membership.manage', 'loyalty.view', 'loyalty.manage', 'employees.view', 'employees.manage',
    'attendance.view', 'attendance.manage', 'commission.view', 'commission.manage', 'payroll.view', 'payroll.manage',
    'products.view', 'products.manage', 'inventory.view', 'inventory.manage', 'purchase.view', 'purchase.manage',
    'reports.view', 'administration.view', 'branches.view', 'branches.manage', 'users.view', 'users.manage',
    'roles.view', 'roles.manage', 'settings.view', 'settings.manage', 'settings.currency.manage', 'settings.tax.manage',
    'settings.payments.manage', 'settings.languages.manage', 'settings.branch.manage', 'marketing.manage',
  ],
  branches: [{ branchId: 'branch-1', code: 'GURUGRAM', name: 'Salon Gurugram', timeZoneId: 'Asia/Kolkata', isDefault: true }],
};

const today = '2026-08-03';
const pageResult = (items: unknown[] = []) => ({ items, page: 1, pageSize: 50, totalCount: items.length, totalPages: items.length ? 1 : 0 });

async function mockApi(route: Route) {
  const request = route.request();
  const url = new URL(request.url());
  const p = url.pathname;
  const json = (body: unknown) => route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(body) });

  if (request.method() !== 'GET') return json({ id: 'saved-1', versionNumber: 1 });
  if (p === '/api/setup/status') return json({ isSetupCompleted: true });
  if (p === '/api/auth/me') return json(user);

  if (p === '/api/service-categories') return json([{ id: 'cat-1', code: 'HAIR', nameEnglish: 'Hair Services', nameArabic: 'Hair', displayOrder: 1, isActive: true, versionNumber: 1 }]);
  if (p === '/api/services') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, items: [{ id: 'svc-1', categoryId: 'cat-1', categoryNameEnglish: 'Hair Services', categoryNameArabic: '', code: 'HAIRCUT', nameEnglish: 'Classic Haircut', nameArabic: '', imageUrl: null, descriptionEnglish: null, descriptionArabic: null, durationMinutes: 45, price: 450, displayOrder: 1, isActive: true, versionNumber: 1 }] });

  if (p === '/api/service-packages/options') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, todayLocalDate: today, canManagePackageMaster: true, services: [{ id: 'svc-1', code: 'HAIRCUT', nameEnglish: 'Classic Haircut', nameArabic: '', defaultPrice: 450, isActive: true, isCategoryActive: true }], branches: [branch] });
  if (p === '/api/service-packages') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, items: [] });
  if (p === '/api/branch-service-prices') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, items: [] });

  if (p === '/api/customers/options') return json({ countryCode: 'IN', phoneCountryCode: '+91', phoneMinLength: 10, phoneMaxLength: 10, timeZoneId: 'Asia/Kolkata', todayLocalDate: today, languages: [{ code: 'en', name: 'English', nativeName: 'English', isRightToLeft: false }] });
  if (p === '/api/customers') return json(pageResult([{ id: 'cust-1', code: 'CUS-001', fullName: 'Meera Iyer', photoUrl: null, mobile: '9811110105', email: 'meera@example.com', dateOfBirth: '2000-02-05', lastVisitAtUtc: null, isActive: true, versionNumber: 1 }]));
  if (p === '/api/customers/cust-1') return json({ id: 'cust-1', code: 'CUS-001', fullName: 'Meera Iyer', photoUrl: null, mobile: '9811110105', email: 'meera@example.com', dateOfBirth: '2000-02-05', lastVisitAtUtc: null, isActive: true, versionNumber: 1, whatsApp: null, gender: null, preferredLanguageCode: 'en', addressLine1: null, addressLine2: null, locality: null, administrativeArea: null, postalCode: null, notes: null });

  if (p === '/api/membership-plans/options') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, canManagePlanMaster: true, branches: [branch] });
  if (p === '/api/membership-plans') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, items: [] });
  if (p === '/api/membership-subscriptions/options') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, todayLocalDate: today, branches: [branch], plans: [{ id: 'plan-1', code: 'GOLD', nameEnglish: 'Gold Membership', nameArabic: '', defaultPrice: 4999, validityDays: 365, discountPercentage: 15, branches: [{ branchId: 'branch-1', effectivePrice: 4999 }] }] });
  if (p === '/api/membership-subscriptions/customers') return json([{ id: 'cust-1', code: 'CUS-001', fullName: 'Meera Iyer', mobile: '9811110105' }]);
  if (p === '/api/membership-subscriptions') return json({ ...pageResult([]), currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, todayLocalDate: today });

  if (p === '/api/loyalty/options') return json({ branches: [{ ...branch, canAdjust: true }] });
  if (p === '/api/loyalty/customers') return json([{ id: 'cust-1', code: 'CUS-001', fullName: 'Meera Iyer', mobile: '9811110105', currentPoints: 650 }]);
  if (p === '/api/loyalty/accounts/cust-1') return json({ account: { accountId: 'loy-1', customerId: 'cust-1', customerCode: 'CUS-001', customerName: 'Meera Iyer', customerMobile: '9811110105', currentPoints: 650, lifetimeEarnedPoints: 800, lifetimeRedeemedPoints: 150, lifetimeExpiredPoints: 0, lifetimeAdjustmentPoints: 0, lifetimeReversalPoints: 0, lastTransactionAtUtc: null, versionNumber: 1 }, page: 1, pageSize: 50, totalCount: 0, totalPages: 0, transactions: [] });

  if (p === '/api/employees/options') return json({ todayLocalDate: today, branches: [branch], services: [{ id: 'svc-1', code: 'HAIRCUT', nameEnglish: 'Classic Haircut', nameArabic: '', durationMinutes: 45 }], canManageMaster: true, phoneCountryCode: '+91', phoneMinLength: 10, phoneMaxLength: 10 });
  if (p === '/api/employees') return json([{ id: 'emp-1', code: 'EMP-001', nameEnglish: 'Neha Verma', nameArabic: '', photoUrl: null, mobileNormalized: '9811110101', emailNormalized: 'neha@example.com', jobTitleEnglish: 'Senior Hair Stylist', jobTitleArabic: '', hireDate: '2025-01-01', isBookable: true, isActive: true, branches: [{ id: 'eba-1', branchId: 'branch-1', branchCode: 'GURUGRAM', branchName: 'Salon Gurugram', isPrimary: true, isActive: true, versionNumber: 1 }], skills: [], versionNumber: 1 }]);
  if (p === '/api/employees/emp-1') return json({ id: 'emp-1', code: 'EMP-001', nameEnglish: 'Neha Verma', nameArabic: '', photoUrl: null, mobileNormalized: '9811110101', emailNormalized: 'neha@example.com', jobTitleEnglish: 'Senior Hair Stylist', jobTitleArabic: '', hireDate: '2025-01-01', isBookable: true, isActive: true, branches: [{ id: 'eba-1', branchId: 'branch-1', branchCode: 'GURUGRAM', branchName: 'Salon Gurugram', isPrimary: true, isActive: true, versionNumber: 1 }], skills: [], notes: null, versionNumber: 1 });
  if (p.includes('/availability') || p.includes('/employee-shifts')) return json([]);

  if (p === '/api/attendance/options') return json({ todayLocalDate: today, branches: [branch], employees: [{ id: 'emp-1', code: 'EMP-001', name: 'Neha Verma', branchIds: ['branch-1'] }] });
  if (p === '/api/attendance' || p === '/api/attendance/time-off') return json([]);
  if (p === '/api/commissions/options') return json({ branches: [branch], employees: [{ id: 'emp-1', code: 'EMP-001', name: 'Neha Verma', branchIds: ['branch-1'] }], services: [{ id: 'svc-1', code: 'HAIRCUT', name: 'Classic Haircut' }], products: [] });
  if (p === '/api/commissions/rules') return json([]);
  if (p === '/api/commissions/earnings') {
    const earning = {
      branchId: 'branch-1', employeeId: 'emp-1', employeeCode: 'EMP-001', employeeName: 'Neha Verma',
      invoiceId: 'invoice-1', invoiceLineId: 'line-1', commissionRuleId: 'rule-1', businessDate: today,
      calculationMethod: 'PERCENTAGE', basis: 'NET_BEFORE_TAX', basisAmount: 450, ruleValue: 10,
      contributionPercentage: 100, commissionAmount: 45, currencyCode: 'INR', currencyDecimalDigits: 2,
      earnedAtUtc: `${today}T10:00:00Z`, reason: null,
    };
    return json([
      { ...earning, id: 'earning-reversed', reversesCommissionId: null, status: 'EARNED' },
      { ...earning, id: 'reversal-1', reversesCommissionId: 'earning-reversed', status: 'REVERSED', commissionAmount: -45, reason: 'Correction' },
      { ...earning, id: 'earning-open', invoiceId: 'invoice-2', invoiceLineId: 'line-2', reversesCommissionId: null, status: 'EARNED' },
    ]);
  }
  if (p === '/api/payroll/periods') return json([]);

  if (p === '/api/products/options') return json({ currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, branches: [branch], canManageMaster: true });
  if (p === '/api/products') return json([]);

  if (p === '/api/inventory/options' || p === '/api/purchase/options') return json({ todayLocalDate: today, canManageSupplierMaster: true, branches: [{ ...branch, currencyCode: 'INR', currencyDecimalDigits: 2, timeZoneId: 'Asia/Kolkata', canViewInventory: true, canAdjust: true, canTransfer: true, canManagePurchases: true, canApprovePurchases: true, canReceivePurchases: true, canViewProducts: true, canViewPurchases: true }], products: [{ id: 'prod-1', code: 'SH-01', nameEnglish: 'Repair Shampoo', nameArabic: '', unitOfMeasure: 'PCS', primaryBarcode: null, retailPrice: 850, branchPrice: null, reorderLevel: 5, quantityOnHand: 12, quantityReserved: 0, availableQuantity: 12, averageUnitCost: 520, isAvailableForSale: true, trackStock: true }], suppliers: [] });
  if (p === '/api/inventory/balances') return json(pageResult([]));
  if (p === '/api/inventory/movements') return json(pageResult([]));
  if (p.startsWith('/api/purchase/') || p === '/api/inventory/transfers') return json(pageResult([]));

  if (p === '/api/appointments/options' || p === '/api/appointments/editor-options') return json({ todayLocalDate: today, timeZoneId: 'Asia/Kolkata', slotIntervalMinutes: 15, allowWalkIn: true, maximumEmployeesPerService: 2, defaultContributionMethod: 'PERCENTAGE', branches: [branch], services: [{ id: 'svc-1', code: 'HAIRCUT', nameEnglish: 'Classic Haircut', nameArabic: '', durationMinutes: 45, effectivePrice: 450 }], employees: [{ id: 'emp-1', code: 'EMP-001', nameEnglish: 'Neha Verma', nameArabic: '', serviceIds: ['svc-1'] }] });
  if (p === '/api/appointments') return json(pageResult([]));
  if (p === '/api/appointments/available-slots') return json({ items: [], isTruncated: false });

  if (p === '/api/reports/catalog') return json([{ key: 'sales', title: 'Sales & Finance', reports: [{ key: 'sales-summary', title: 'Sales Summary', description: 'Posted invoices and reconciled sales.', isAvailable: true, setupMessage: null }] }]);
  if (p === '/api/reports/operational') return json({ branchId: 'branch-1', branchCode: 'GURUGRAM', branchName: 'Salon Gurugram', from: today, to: today, currencyCode: 'INR', currencyDecimalDigits: 2, grossSales: 0, discounts: 0, tax: 0, refunds: 0, netSales: 0, invoiceCount: 0, appointmentCount: 0, appointmentStatuses: [], paymentMethods: [], dailySales: [], topServices: [], topProducts: [], topEmployees: [], lowStockProductCount: 0 });
  if (p.startsWith('/api/reports/detail/')) return json({ reportKey: 'sales-summary', branchId: 'branch-1', from: today, to: today, currencyCode: 'INR', currencyDecimalDigits: 2, page: 1, pageSize: 25, totalCount: 0, rows: [] });

  if (p === '/api/administration/overview') return json({ branches: [{ ...branch, timeZoneId: 'Asia/Kolkata', versionNumber: 1 }], roles: [{ id: 'role-1', code: 'OWNER', name: 'Owner', description: null, permissionIds: [], isSystemOwnerRole: true, isActive: true, versionNumber: 1 }], permissions: [], users: [{ id: 'user-1', fullName: 'SALON Administrator', email: 'owner@SALON.test', phone: null, userType: 'OWNER', isCurrentUser: true, isActive: true, versionNumber: 1, branches: [], roles: [] }], salonSettings: { logoUrl: null, countryCode: 'IN', currencyCode: 'INR', currencySymbol: '₹', currencyDecimalDigits: 2, timeZoneId: 'Asia/Kolkata', defaultLanguageCode: 'en', dateFormat: 'dd/MM/yyyy', timeFormat: 'HH:mm', weekStartDay: 1, fiscalYearStartMonth: 4, fiscalYearStartDay: 1, invoiceRoundingMode: 'NONE', invoiceRoundingDecimalDigits: 2, isTaxEnabled: true, pricesIncludeTax: false, versionNumber: 1 }, languages: [{ id: 'lang-1', code: 'en', name: 'English', nativeName: 'English', isRightToLeft: false, isEnabled: true, isDefault: true, isRequired: true }], paymentMethods: [] });
  if (p.startsWith('/api/administration/foundation-settings')) return json({ branchSettings: [], taxSchemes: [], notificationTemplates: [] });

  return json([]);
}

async function settle(page: Page) {
  await page.waitForLoadState('domcontentloaded');
  await expect(page.locator('body')).not.toContainText('Verifying secure session', { timeout: 10_000 });
  const loadingCopy = page.getByText(/^(Loading|Loading\.\.\.|Loading .+)$/i);
  await expect(loadingCopy).toHaveCount(0, { timeout: 10_000 }).catch(() => undefined);
  await page.waitForFunction(() => document.fonts.status === 'loaded');
  await page.waitForTimeout(250);
}

test('captures every admin route and nested component state', async ({ page }, testInfo) => {
  test.setTimeout(360_000);
  await mkdir(auditRoot, { recursive: true });
  await page.addInitScript((sessionUser) => sessionStorage.setItem('SALON.admin.session', JSON.stringify({ accessToken: 'audit-token', tokenType: 'Bearer', expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(), user: sessionUser })), user);
  await page.route('**/api/**', mockApi);

  const issues: Array<Record<string, unknown>> = [];
  const controlDefects: Array<Record<string, unknown>> = [];
  const tableDefects: Array<Record<string, unknown>> = [];
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));

  async function capture(name: string) {
    await settle(page);
    const metrics = await page.evaluate(() => {
      const bodyOverflow = document.documentElement.scrollWidth - document.documentElement.clientWidth;
      const offenders = [...document.querySelectorAll<HTMLElement>('body *')]
        .filter((el) => {
          const style = getComputedStyle(el);
          const rect = el.getBoundingClientRect();
          const isRendered = style.display !== 'none' && style.visibility !== 'hidden' && rect.right > 0 && rect.left < innerWidth;
          const protectedByScroller = el.closest('.admin-index, .resource-table-wrap, .table-scroll, .inventory-table-wrap');
          const intentionalHeaderOverlap = el.matches('.admin-topbar__leading, .brand-mark__text');
          // Up to 24px can be the reserved vertical-scrollbar gutter on Windows,
          // not horizontally clipped content. Larger deltas remain actionable.
          return isRendered && !protectedByScroller && !intentionalHeaderOverlap && el.scrollWidth > el.clientWidth + 24 && style.overflowX !== 'auto';
        })
        .slice(0, 20)
        .map((el) => ({ tag: el.tagName, className: el.className, overflow: el.scrollWidth - el.clientWidth }));
      const controls = [...document.querySelectorAll<HTMLInputElement | HTMLSelectElement>('.dashboard-main input, .dashboard-main select')]
        .filter((control) => {
          const rect = control.getBoundingClientRect();
          return !['button', 'checkbox', 'color', 'file', 'hidden', 'radio', 'range', 'reset', 'submit'].includes(control.type)
            && rect.width > 0
            && rect.height > 0;
        });
      const controlSurfaceDefects = controls.flatMap((control) => {
        const surface = control.tagName === 'SELECT' ? control : control.closest<HTMLElement>('.input-shell') ?? control;
        const rect = surface.getBoundingClientRect();
        const style = getComputedStyle(surface);
        const hasExpectedHeight = Math.abs(rect.height - 44) <= 0.5;
        const hasExpectedBorder = style.borderTopStyle === 'solid' && Math.abs(parseFloat(style.borderTopWidth) - 1) <= 0.1;
        return hasExpectedHeight && hasExpectedBorder ? [] : [{
          id: control.id,
          tag: control.tagName,
          type: control.type,
          height: rect.height,
          border: style.border,
          surfaceClass: surface.className,
        }];
      });
      const tableAlignmentDefects = [...document.querySelectorAll<HTMLElement>('.admin-index')]
        .flatMap((table, tableIndex) => {
          const header = table.querySelector<HTMLElement>('.admin-index__header');
          const rows = [...table.querySelectorAll<HTMLElement>('.admin-index__body > .admin-index__row')];
          if (!rows.length) return [];

          const firstRowCells = [...rows[0].querySelectorAll<HTMLElement>(':scope > .admin-index__cell')];
          const rowCountDefects = rows.flatMap((row, rowIndex) => {
            const cells = [...row.querySelectorAll<HTMLElement>(':scope > .admin-index__cell')];
            return cells.length === firstRowCells.length
              ? []
              : [{ tableIndex, rowIndex, type: 'cell-count', expected: firstRowCells.length, actual: cells.length }];
          });

          const cellOverflowDefects = rows.flatMap((row, rowIndex) =>
            [...row.querySelectorAll<HTMLElement>(':scope > .admin-index__cell')]
              .flatMap((cell, cellIndex) => {
                const style = getComputedStyle(cell);
                return cell.scrollWidth > cell.clientWidth + 2 && style.overflowX !== 'auto'
                  ? [{ tableIndex, rowIndex, cellIndex, type: 'cell-overflow', overflow: cell.scrollWidth - cell.clientWidth }]
                  : [];
              }));

          if (innerWidth <= 600) {
            const missingLabels = firstRowCells.flatMap((cell, cellIndex) =>
              cell.hasAttribute('data-label') ? [] : [{ tableIndex, cellIndex, type: 'missing-mobile-label' }]);
            return [...rowCountDefects, ...cellOverflowDefects, ...missingLabels].slice(0, 10);
          }

          if (!header || getComputedStyle(header).display === 'none') return [...rowCountDefects, ...cellOverflowDefects].slice(0, 10);
          const headerCells = [...header.querySelectorAll<HTMLElement>('[role="columnheader"]')];
          const countDefect = headerCells.length === firstRowCells.length
            ? []
            : [{ tableIndex, type: 'header-cell-count', headers: headerCells.length, cells: firstRowCells.length }];
          const geometryDefects = headerCells.flatMap((headerCell, index) => {
            const cell = firstRowCells[index];
            if (!cell) return [];
            const headerBox = headerCell.getBoundingClientRect();
            const cellBox = cell.getBoundingClientRect();
            const leftDelta = Math.abs(headerBox.left - cellBox.left);
            const widthDelta = Math.abs(headerBox.width - cellBox.width);
            return leftDelta <= 2 && widthDelta <= 2
              ? []
              : [{ tableIndex, cellIndex: index, type: 'geometry', leftDelta, widthDelta }];
          });
          return [...countDefect, ...rowCountDefects, ...cellOverflowDefects, ...geometryDefects].slice(0, 10);
        });
      return { bodyOverflow, offenders, controlSurfaceDefects, tableAlignmentDefects };
    });
    if (metrics.bodyOverflow > 1 || metrics.offenders.length) issues.push({ name, ...metrics });
    if (metrics.controlSurfaceDefects.length) controlDefects.push({ name, defects: metrics.controlSurfaceDefects });
    if (metrics.tableAlignmentDefects.length) tableDefects.push({ name, defects: metrics.tableAlignmentDefects });
    await page.screenshot({ path: path.join(auditRoot, `${testInfo.project.name}-${name}.png`), fullPage: true });
  }

  const routes = [
    ['01-dashboard', '/dashboard'], ['02-services', '/services'], ['03-packages', '/service-packages'], ['04-customers', '/customers'],
    ['05-membership-plans', '/membership-plans'], ['06-subscriptions', '/membership-subscriptions'], ['07-loyalty', '/loyalty'],
    ['08-employees', '/employees'], ['09-attendance', '/attendance'], ['10-commissions', '/commissions'], ['11-payroll', '/payroll'],
    ['12-products', '/products'], ['13-inventory', '/inventory'], ['14-appointments', '/appointments'], ['15-reports', '/reports'], ['16-administration', '/administration'],
  ] as const;
  for (const [name, url] of routes) { await page.goto(url); await capture(name); }

  const states: Array<[string, string, string]> = [
    ['/service-packages', 'Branch Service Prices', '17-packages-branch-prices'],
    ['/membership-plans', 'Subscriptions', '18-plans-subscriptions-link'],
    ['/attendance', 'Time off', '19-attendance-time-off'],
    ['/commissions', 'Employee earnings', '20-commission-earnings'],
    ['/appointments', 'List', '21-appointments-list'],
    ['/inventory', 'Suppliers', '22-inventory-suppliers'],
    ['/inventory', 'Purchase orders', '23-inventory-purchase-orders'],
    ['/inventory', 'Goods receipts', '24-inventory-goods-receipts'],
    ['/inventory', 'Transfers', '25-inventory-transfers'],
    ['/inventory', 'Barcode labels', '26-inventory-barcode-labels'],
    ['/administration', 'Users', '27-administration-users'],
    ['/administration', 'Roles & permissions', '28-administration-roles'],
    ['/administration', 'Salon settings', '29-administration-settings'],
  ];
  for (const [url, label, name] of states) {
    await page.goto(url); await settle(page);
    const content = page.locator('.dashboard-main');
    let control = content.getByRole('button', { name: label, exact: true })
      .or(content.getByRole('tab', { name: label, exact: true }))
      .or(content.getByRole('link', { name: label, exact: true })).first();
    await control.waitFor({ state: 'visible', timeout: 5_000 }).catch(() => undefined);
    if (!(await control.isVisible().catch(() => false))) control = content.getByText(label, { exact: true }).last();
    if (await control.isVisible().catch(() => false)) {
      await control.click();
      await capture(name);
      if (name === '20-commission-earnings') {
        await expect(content.getByRole('button', { name: 'Reverse', exact: true })).toHaveCount(1);
      }
    }
    else issues.push({ name, missingControl: label });
  }

  const dialogs: Array<[string, RegExp, string]> = [
    ['/services', /Add service/i, '30-dialog-service'], ['/services', /Add category/i, '31-dialog-category'],
    ['/service-packages', /Add package/i, '32-dialog-package'], ['/customers', /Add customer/i, '33-dialog-customer'],
    ['/membership-plans', /Add membership plan/i, '34-dialog-membership-plan'], ['/membership-subscriptions', /New subscription/i, '35-dialog-subscription'],
    ['/employees', /Add employee/i, '36-editor-employee'], ['/products', /Add product/i, '37-editor-product'],
    ['/appointments', /New appointment/i, '38-dialog-appointment'],
  ];
  for (const [url, label, name] of dialogs) {
    await page.goto(url); await settle(page);
    let button = page.getByRole('button', { name: label }).first();
    await button.waitFor({ state: 'visible', timeout: 5_000 }).catch(() => undefined);
    if (!(await button.isVisible().catch(() => false))) button = page.getByText(label).last();
    if (await button.isVisible().catch(() => false)) { await button.click(); await page.waitForTimeout(250); await capture(name); await page.keyboard.press('Escape'); }
    else issues.push({ name, missingControl: String(label) });
  }

  await writeFile(path.join(auditRoot, `${testInfo.project.name}-issues.json`), JSON.stringify({ issues, pageErrors: errors }, null, 2));
  expect(errors, `Page errors: ${errors.join('\n')}`).toEqual([]);
  expect(controlDefects, `Inconsistent control surfaces: ${JSON.stringify(controlDefects, null, 2)}`).toEqual([]);
  expect(tableDefects, `Misaligned admin tables: ${JSON.stringify(tableDefects, null, 2)}`).toEqual([]);
});

test('shows commission options failures instead of a permanent loader', async ({ page }) => {
  await page.addInitScript((sessionUser) => sessionStorage.setItem('SALON.admin.session', JSON.stringify({
    accessToken: 'audit-token',
    tokenType: 'Bearer',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
    user: sessionUser,
  })), user);
  await page.route('**/api/**', async (route) => {
    if (new URL(route.request().url()).pathname === '/api/commissions/options') {
      await route.fulfill({
        status: 500,
        contentType: 'application/problem+json',
        body: JSON.stringify({ title: 'Commission workspace unavailable', detail: 'Commission options unavailable' }),
      });
      return;
    }
    await mockApi(route);
  });

  await page.goto('/commissions');
  await expect(page.getByText('Commission options unavailable', { exact: true })).toBeVisible();
  await expect(page.getByText('Loading commission workspace...', { exact: true })).toHaveCount(0);
});

test('shows attendance options failures instead of a permanent loader', async ({ page }) => {
  await page.addInitScript((sessionUser) => sessionStorage.setItem('SALON.admin.session', JSON.stringify({
    accessToken: 'audit-token',
    tokenType: 'Bearer',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
    user: sessionUser,
  })), user);
  await page.route('**/api/**', async (route) => {
    if (new URL(route.request().url()).pathname === '/api/attendance/options') {
      await route.fulfill({
        status: 500,
        contentType: 'application/problem+json',
        body: JSON.stringify({ title: 'Attendance workspace unavailable', detail: 'Attendance options unavailable' }),
      });
      return;
    }
    await mockApi(route);
  });

  await page.goto('/attendance');
  await expect(page.getByText('Attendance options unavailable', { exact: true })).toBeVisible();
  await expect(page.getByText('Loading attendance workspace...', { exact: true })).toHaveCount(0);
});
