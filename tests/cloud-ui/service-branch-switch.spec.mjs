import { expect, test } from '@playwright/test';
import { adminBase, checkResponsive, mockApi, screenshot, session, user } from './fixtures.mjs';

const grants = ['services.view', 'services.manage'];
const branches = [
  { branchId: 1, code: 'ONE', name: 'Branch One', posNo: 1, timeZoneId: 'Asia/Kuwait', isDefault: true },
  { branchId: 2, code: 'TWO', name: 'Branch Two', posNo: 1, timeZoneId: 'Asia/Kuwait', isDefault: false },
];

function managerSession(branchId) {
  return {
    ...session(grants),
    user: {
      ...user(grants),
      userType: 'ADMIN',
      roles: ['BRANCH_MANAGER'],
      branches,
      currentBranchId: branchId,
    },
  };
}

function service(branchId) {
  return {
    id: branchId === 1 ? 11 : 22,
    categoryId: 3,
    categoryNameEnglish: 'Hair',
    categoryNameArabic: 'شعر',
    code: 'HAIR-' + branchId,
    nameEnglish: branchId === 1 ? 'Branch One Haircut' : 'Branch Two Haircut',
    nameArabic: 'قص شعر',
    descriptionEnglish: null,
    descriptionArabic: null,
    imageUrl: null,
    durationMinutes: 30,
    price: 12,
    displayOrder: 0,
    branchIds: [branchId],
    branchPrices: branchId === 2 ? [{ branchId: 2, price: 22 }] : [],
    scheduledPriceBranchIds: [],
    versionNumber: 1,
    isActive: true,
  };
}

for (const locale of ['en', 'ar']) {
  test(`branch switch refreshes prices and limits manager to current branch (${locale})`, async ({ page }, info) => {
    let currentBranchId = 1;
    const requestedBranches = [];
    const missing = await mockApi(page, { grants });

    await page.route('**/api/auth/me', (route) =>
      route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(managerSession(currentBranchId).user) }),
    );
    await page.route('**/api/auth/switch-branch', async (route) => {
      const body = route.request().postDataJSON();
      expect(typeof body.branchId).toBe('number');
      expect(body.branchId).toBe(2);
      currentBranchId = body.branchId;
      await route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify(managerSession(currentBranchId)),
      });
    });
    await page.route('**/api/service-categories**', (route) =>
      route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify([{ id: 3, code: 'HAIR', nameEnglish: 'Hair', nameArabic: 'شعر', displayOrder: 0, isActive: true, versionNumber: 1 }]),
      }),
    );
    await page.route('**/api/services?**', (route) => {
      const url = new URL(route.request().url());
      requestedBranches.push({ token: route.request().headers().authorization, viewing: url.searchParams.get('branchId'), currentBranchId });
      const branch = branches.find((item) => item.branchId === currentBranchId);
      return route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify({
          currencyCode: 'KWD', currencySymbol: 'KD', currencyDecimalDigits: 3,
          branches: [{ id: branch.branchId, code: branch.code, name: branch.name, canManage: true }],
          canViewAllBranches: false, canManageServiceMaster: false,
          page: 1, pageSize: 20, totalCount: 1, items: [service(currentBranchId)],
        }),
      });
    });

    await page.addInitScript(({ state, language }) => {
      localStorage.setItem('SALON.admin.session', JSON.stringify(state));
      localStorage.setItem('SALON.admin.locale', language);
    }, { state: managerSession(1), language: locale });

    await page.goto(adminBase + '/services');
    await expect(page.getByText('Branch One Haircut')).toBeVisible();
    await expect(page.getByRole('button', { name: /Edit price|سعر/ }).first()).toBeVisible();
    await expect(page.getByRole('button', { name: 'Add service' })).toHaveCount(0);
    await checkResponsive(page);

    if (info.project.name === 'mobile') {
      await page.getByRole('button', { name: locale === 'ar' ? /navigation|القائمة|التنقل/ : 'Open navigation' }).click();
    }

    page.once('dialog', (dialog) => dialog.accept());
    await page.locator('.sidebar__branch-selector select').selectOption('2');
    await expect(page.getByText('Branch Two Haircut')).toBeVisible();
    await expect(page.getByText('Branch One Haircut')).toHaveCount(0);
    await expect(page.locator('.sidebar__branch-selector select')).toHaveValue('2');
    await expect(page.getByRole('button', { name: 'Add service' })).toHaveCount(0);
    await expect.poll(() => requestedBranches.at(-1)?.currentBranchId).toBe(2);
    expect(requestedBranches.every((request) => request.viewing == null)).toBe(true);

    if (locale === 'ar') await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
    await screenshot(page, info, `services-branch-switch-${locale}`);
    await checkResponsive(page);
    expect(missing).toEqual([]);
  });
}

test('service editor shows branch price impact and preserves custom price when a branch is reselected', async ({ page }) => {
  const missing = await mockApi(page, { grants });
  const shared = { ...service(1), branchIds: [1, 2], branchPrices: [{ branchId: 2, price: 22 }] };
  let saved;
  await page.route('**/api/service-categories**', (route) => route.fulfill({
    json: [{ id: 3, code: 'HAIR', nameEnglish: 'Hair', nameArabic: 'Hair', displayOrder: 0, isActive: true, versionNumber: 1 }],
  }));
  await page.route('**/api/services?**', (route) => route.fulfill({
    json: {
      currencyCode: 'KWD', currencySymbol: 'KD', currencyDecimalDigits: 3,
      branches: branches.map((branch) => ({ id: branch.branchId, code: branch.code, name: branch.name, canManage: true })),
      canViewAllBranches: true, canManageServiceMaster: true,
      page: 1, pageSize: 20, totalCount: 1, items: [saved ?? shared],
    },
  }));
  await page.route('**/api/services/11', (route) => {
    saved = { ...shared, ...route.request().postDataJSON(), versionNumber: 2 };
    return route.fulfill({ json: saved });
  });
  await page.addInitScript((state) => {
    localStorage.setItem('SALON.admin.session', JSON.stringify(state));
    localStorage.setItem('SALON.admin.locale', 'en');
  }, { ...session(grants), user: { ...user(grants), branches } });

  await page.goto(adminBase + '/services');
  await page.getByRole('button', { name: 'Edit', exact: true }).click();
  const editor = page.getByRole('dialog');
  await editor.locator('#service-price').fill('13');
  const impact = editor.locator('.service-branches__impact');
  await expect(impact).toContainText('Branch One');
  await expect(impact).toContainText('13.000 KWD');
  await expect(impact).not.toContainText('Branch Two');

  const branchTwo = editor.getByRole('switch', { name: /Branch Two/ });
  await branchTwo.uncheck();
  await expect(impact).toContainText('Service will no longer be available in this branch.');
  await branchTwo.check();
  await expect(editor.getByRole('spinbutton', { name: 'Branch Two Price (KWD)' })).toHaveValue('22');
  await expect(impact).not.toContainText('Branch Two');
  await checkResponsive(page);

  await editor.getByRole('button', { name: 'Save service' }).click();
  await expect(editor).toHaveCount(0);
  expect(saved.price).toBe(13);
  expect(saved.branchPrices).toEqual([{ branchId: 2, price: 22 }]);
  expect(missing).toEqual([]);
});
