import { expect, test } from '@playwright/test';
import {
  adminBase,
  posBase,
  mockApi,
  signedIn,
  catchPageErrors,
  screenshot,
  checkResponsive,
} from './fixtures.mjs';

// Browser UI checks exercise actual React components; backend responses are isolated.
const adminGrants = [
  'users.view', 'users.manage', 'roles.manage', 'branches.view', 'branches.manage',
  'services.view', 'services.manage', 'settings.modules.manage', 'settings.languages.manage',
];

async function openAdmin(page) {
  const missing = await mockApi(page, { grants: adminGrants });
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase, adminGrants);
  await page.goto(adminBase + '/administration');
  await expect(page.locator('.administration-page')).toBeVisible();
  return { missing, errors };
}

function assertNoUnexpectedErrors({ missing, errors }) {
  expect(errors, 'Uncaught page exceptions').toEqual([]);
  expect(missing, 'Every API used by this UI scenario needs an explicit fixture').toEqual([]);
}

test('Admin Roles tab opens the new-role editor and validates its controls', async ({ page }, info) => {
  const state = await openAdmin(page);
  await page.getByRole('button', { name: 'Roles & permissions' }).click();
  await expect(page.getByRole('button', { name: 'New Role' })).toBeVisible();
  await page.getByRole('button', { name: 'New Role' }).click();
  await expect(page.locator('#role-code')).toBeVisible();
  await expect(page.locator('#role-name')).toBeVisible();
  await screenshot(page, info, 'admin-roles-new-role');
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Admin Branches tab opens editable branch form without posting a change', async ({ page }, info) => {
  const state = await openAdmin(page);
  await page.getByRole('button', { name: 'Branches' }).click();
  await page.getByRole('button', { name: 'New Branch' }).click();
  await expect(page.locator('#branch-code')).toBeVisible();
  await expect(page.locator('#branch-name')).toBeVisible();
  await screenshot(page, info, 'admin-branches-new-branch');
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Admin Modules can be toggled and reset without saving to a server', async ({ page }, info) => {
  const state = await openAdmin(page);
  await page.getByRole('button', { name: 'Modules', exact: true }).click();
  await expect(page.getByRole('button', { name: 'Save modules' })).toBeDisabled();
  const loyalty = page.locator('.administration-check').filter({ hasText: 'Loyalty' }).locator('input[type="checkbox"]');
  await expect(loyalty).not.toBeChecked();
  await loyalty.check();
  await expect(page.getByRole('button', { name: 'Save modules' })).toBeEnabled();
  await screenshot(page, info, 'admin-modules-unsaved-changes');
  await page.getByRole('button', { name: 'Reset' }).click();
  await expect(loyalty).not.toBeChecked();
  await expect(page.getByRole('button', { name: 'Save modules' })).toBeDisabled();
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Admin Salon Settings tab displays language configuration', async ({ page }, info) => {
  const state = await openAdmin(page);
  await page.getByRole('button', { name: 'Salon settings' }).click();
  await expect(page.getByText('Enabled salon languages')).toBeVisible();
  await screenshot(page, info, 'admin-settings-languages');
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Services category editor opens and closes with Escape', async ({ page }, info) => {
  const state = { missing: await mockApi(page), errors: catchPageErrors(page) };
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/services');
  await page.getByRole('button', { name: 'Manage categories' }).click();
  await page.getByRole('button', { name: 'Add category' }).click();
  await expect(page.getByRole('dialog')).toBeVisible();
  await expect(page.locator('#category-name-en')).toBeVisible();
  await screenshot(page, info, 'admin-category-modal');
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toHaveCount(0);
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('POS held-bills Tools modal opens and Escape closes it', async ({ page }, info) => {
  const state = { missing: await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] }), errors: catchPageErrors(page) };
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  // Header tools action is hidden on mobile; the mobile rail owns the Hold Bill launcher.
  if (info.project.name === 'mobile') {
    await page.locator('.figma-pos-rail nav button').nth(3).click();
  } else {
    await page.locator('[aria-controls="pos-tools-dialog"]').first().click();
  }
  await expect(page.locator('#pos-tools-dialog')).toBeVisible();
  await expect(page.locator('.held-bills-panel')).toBeVisible();
  await screenshot(page, info, 'pos-held-bills-tools-modal');
  await page.keyboard.press('Escape');
  await expect(page.locator('#pos-tools-dialog')).toHaveCount(0);
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('POS shows held customers and the latest completed invoice at checkout', async ({ page }, info) => {
  const state = { missing: await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] }), errors: catchPageErrors(page) };
  await page.route('**/api/pos/held-bills?**', (route) => route.fulfill({
    status: 200, contentType: 'application/json', body: JSON.stringify([{
      id: 45, branchId: 1, label: 'Chair 4 - Amina', itemCount: 2,
      guestName: 'Amina', guestMobile: '55512345', createdAtUtc: '2026-10-09T09:00:00Z', versionNumber: 1,
    }]),
  }));
  await page.route('**/api/pos/invoices?**', (route) => route.fulfill({
    status: 200, contentType: 'application/json', body: JSON.stringify({
      items: [{ invoiceNumber: 'INV-1042' }], page: 1, pageSize: 30, totalCount: 1, totalPages: 1,
    }),
  }));
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  await page.goto(posBase);
  const heldCard = page.locator('.held-customers-bar__card');
  await expect(heldCard).toContainText('Chair 4 - Amina');
  await expect(heldCard).toContainText('2 items');
  await expect(heldCard).toContainText('55512345');
  await expect(heldCard).toHaveAttribute('aria-label', /Resume bill: Chair 4 - Amina/);
  await expect(heldCard).toBeInViewport({ ratio: 0.5 });
  await expect(page.locator('.held-customers-bar')).toContainText('INV-1042');
  if (info.project.name.startsWith('touch')) await screenshot(page, info, 'touch-held-customer-strip');
  if (info.project.name === 'mobile') await page.locator('.figma-pos-rail nav button').nth(1).click();
  await expect(page.locator('.enterprise-cart-toolbar__hold')).toBeVisible();
  await expect(page.locator('.enterprise-cart-toolbar__hold')).toBeDisabled();
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('POS invoice history opens empty-state and closes safely', async ({ page }, info) => {
  const state = { missing: await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] }), errors: catchPageErrors(page) };
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  await page.locator('[aria-controls="pos-invoice-history-dialog"]').first().click();
  await expect(page.locator('#pos-invoice-history-dialog')).toBeVisible();
  const dateInputs = page.locator('#pos-invoice-history-dialog input.date-input');
  await expect(dateInputs.first()).toHaveValue(/^\d{2}-\d{2}-\d{4}$/);
  await expect(dateInputs.nth(1)).toHaveValue(/^\d{2}-\d{2}-\d{4}$/);
  const request = page.waitForRequest((r) => {
    const url = new URL(r.url());
    return url.pathname === '/api/pos/invoices' && url.searchParams.get('from') === '2026-10-01';
  });
  await dateInputs.first().fill('01-10-2026');
  await page.locator('.invoice-history-filters button[type=submit]').click();
  await request;
  await expect(dateInputs.first()).toHaveValue('01-10-2026');
  await dateInputs.first().fill('31-02-2026');
  await expect(dateInputs.first()).toHaveAttribute('aria-invalid', 'true');
  await expect(page.locator('#pos-invoice-history-dialog input.formatted-date-control__native').first()).toHaveValue('');
  const corrected = page.waitForRequest((r) => {
    const url = new URL(r.url());
    return url.pathname === '/api/pos/invoices' && url.searchParams.get('from') === '2026-10-02';
  });
  await dateInputs.first().fill('02-10-2026');
  await page.locator('.invoice-history-filters button[type=submit]').click();
  await corrected;
  await expect(dateInputs.first()).toHaveValue('02-10-2026');
  await screenshot(page, info, 'pos-invoice-history');
  await page.keyboard.press('Escape');
  await expect(page.locator('#pos-invoice-history-dialog')).toHaveCount(0);
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Admin Arabic RTL layout renders real translated page', async ({ page }, info) => {
  const state = { missing: await mockApi(page), errors: catchPageErrors(page) };
  await page.addInitScript(() => localStorage.setItem('SALON.admin.locale', 'ar'));
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/dashboard');
  await expect(page.locator('.dashboard-shell')).toBeVisible();
  await expect.poll(() => page.locator('html').getAttribute('dir')).toBe('rtl');
  await screenshot(page, info, 'admin-dashboard-arabic-rtl');
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('POS Arabic RTL catalog displays bilingual item labels', async ({ page }, info) => {
  const state = { missing: await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] }), errors: catchPageErrors(page) };
  await page.addInitScript(() => localStorage.setItem('SALON.pos.locale', 'ar'));
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  await expect.poll(() => page.locator('html').getAttribute('dir')).toBe('rtl');
  await expect(page.getByText('شامبو').first()).toBeVisible();
  await screenshot(page, info, 'pos-catalog-arabic-rtl');
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});

test('Admin mobile navigation opens, navigates and closes', async ({ page }, info) => {
  test.skip(info.project.name !== 'mobile', 'Mobile navigation test only applies to the 390px viewport');
  const state = { missing: await mockApi(page), errors: catchPageErrors(page) };
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/dashboard');
  await page.getByRole('button', { name: 'Open navigation' }).click();
  await expect(page.locator('#dashboard-navigation')).toHaveClass(/is-open/);
  await screenshot(page, info, 'admin-mobile-navigation');
  await page.locator('#dashboard-navigation a[href="/services"]').click();
  await expect(page).toHaveURL(/\/services/);
  await expect(page.locator('#dashboard-navigation')).not.toHaveClass(/is-open/);
  await checkResponsive(page);
  assertNoUnexpectedErrors(state);
});
