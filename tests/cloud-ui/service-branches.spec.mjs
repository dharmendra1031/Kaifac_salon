import { test, expect } from '@playwright/test';
import { adminBase, mockApi, signedIn } from './fixtures.mjs';

test('same service name can be created in another branch', async ({ page }) => {
  const grants = ['services.view', 'services.manage'];
  await mockApi(page, { grants });
  await signedIn(page, adminBase, grants);
  const existing = {
    id: 11, categoryId: 3, categoryNameEnglish: 'Hair', categoryNameArabic: 'Hair',
    code: 'HAIR-1', nameEnglish: 'Haircut', nameArabic: 'Haircut', imageUrl: null,
    descriptionEnglish: null, descriptionArabic: null, durationMinutes: 30, price: 10,
    displayOrder: 0, branchIds: [1], isActive: true, versionNumber: 1,
  };
  const branches = [
    { id: 1, code: 'ONE', name: 'Branch One' },
    { id: 2, code: 'TWO', name: 'Branch Two' },
  ];
  let submitted = null;
  await page.route('**/api/service-categories**', (route) => route.fulfill({
    status: 200, contentType: 'application/json', body: JSON.stringify([
      { id: 3, code: 'HAIR', nameEnglish: 'Hair', nameArabic: 'Hair', displayOrder: 0, isActive: true, versionNumber: 1 },
    ]),
  }));
  await page.route('**/api/services**', async (route) => {
    if (route.request().method() === 'POST') {
      submitted = JSON.parse(route.request().postData() || '{}');
      await route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify({
        ...existing, ...submitted, id: 12, code: 'HAIR-2', versionNumber: 1,
      }) });
      return;
    }
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({
      currencyCode: 'KWD', currencySymbol: 'KWD', currencyDecimalDigits: 3,
      branches, canViewAllBranches: true, items: [existing],
    }) });
  });

  await page.goto(`${adminBase}/services`);
  await page.getByRole('button', { name: 'Add service' }).click();
  await page.locator('#service-category').click();
  await page.locator('#service-category-menu').getByRole('option', { name: /Hair/ }).click();
  await page.locator('#service-name-en').fill('Haircut');
  await page.locator('#service-name-ar').fill('Haircut');
  await page.locator('#service-duration').fill('0');
  await page.locator('#service-price').fill('15.000');
  await page.locator('#service-branch-select-trigger').click();
  await page.getByRole('radio', { name: /Branch Two/ }).check();
  await expect(page.getByText('This service already exists in the selected branch.')).toHaveCount(0);
  await page.getByRole('button', { name: 'Create service' }).click();
  await expect(page.getByText('Duration must be between 5 and 720 minutes.')).toBeVisible();
  expect(submitted).toBeNull();
  await page.locator('#service-duration').fill('30');
  await page.getByRole('button', { name: 'Create service' }).click();
  await expect.poll(() => submitted?.branchIds).toEqual([2]);
  expect(submitted.nameEnglish).toBe('Haircut');
  expect(submitted.price).toBe(15);
});
