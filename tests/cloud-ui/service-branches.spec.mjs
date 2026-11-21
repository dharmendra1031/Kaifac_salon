import { test, expect } from '@playwright/test';
import { adminBase, mockApi, signedIn } from './fixtures.mjs';

test('reuses a salon-wide service master when assigning another branch', async ({ page }) => {
  const grants = ['services.view', 'services.manage'];
  const missing = await mockApi(page, { grants });
  await signedIn(page, adminBase, grants);

  const existing = {
    id: 11, categoryId: 3, categoryNameEnglish: 'Hair', categoryNameArabic: 'Hair',
    code: 'HAIR-1', nameEnglish: 'Haircut', nameArabic: 'Haircut', imageUrl: null,
    descriptionEnglish: null, descriptionArabic: null, durationMinutes: 30, price: 10,
    displayOrder: 0, branchIds: [1], branchPrices: [], scheduledPriceBranchIds: [],
    isActive: true, versionNumber: 1,
  };
  const branches = [
    { id: 1, code: 'ONE', name: 'Branch One', canManage: true },
    { id: 2, code: 'TWO', name: 'Branch Two', canManage: true },
  ];
  let created = false;
  let updated = null;

  await page.route('**/api/service-categories**', (route) => route.fulfill({
    json: [{ id: 3, code: 'HAIR', nameEnglish: 'Hair', nameArabic: 'Hair',
      displayOrder: 0, isActive: true, versionNumber: 1 }],
  }));
  await page.route('**/api/services?**', (route) => route.fulfill({
    json: {
      currencyCode: 'KWD', currencySymbol: 'KD', currencyDecimalDigits: 3,
      branches, canViewAllBranches: true, canManageServiceMaster: true,
      items: [updated ? { ...existing, ...updated, versionNumber: 2 } : existing],
      page: 1, pageSize: 20, totalCount: 1,
    },
  }));
  await page.route('**/api/services', (route) => {
    if (route.request().method() === 'POST') created = true;
    return route.fulfill({ status: 409, json: { message: 'Duplicate service' } });
  });
  await page.route('**/api/services/11', (route) => {
    updated = route.request().postDataJSON();
    return route.fulfill({ json: { ...existing, ...updated, versionNumber: 2 } });
  });

  await page.goto(adminBase + '/services');
  await page.getByRole('button', { name: 'Add service' }).click();
  const editor = page.getByRole('dialog');
  await editor.locator('#service-name-en').fill('Haircut');
  await expect(editor.getByText('Service already exists', { exact: true })).toBeVisible();
  await expect(editor.getByText('This service already exists in the salon.', { exact: false })).toBeVisible();

  await editor.getByRole('button', { name: 'Create service' }).click();
  expect(created).toBe(false);

  page.once('dialog', (dialog) => dialog.accept());
  await editor.getByRole('button', { name: /Edit existing service: Haircut/ }).click();
  const editDialog = page.getByRole('dialog');
  await expect(editDialog.locator('#service-name-en')).toHaveValue('Haircut');
  await editDialog.getByRole('switch', { name: /Branch Two/ }).check();
  await editDialog.getByRole('button', { name: 'Save service' }).click();
  await expect(editDialog).toHaveCount(0);
  expect(updated.branchIds).toEqual([1, 2]);
  expect(created).toBe(false);
  expect(missing).toEqual([]);
});
