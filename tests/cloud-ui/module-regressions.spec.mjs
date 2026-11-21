import { expect, test } from '@playwright/test';
import { adminBase, posBase, mockApi, signedIn, catchPageErrors, screenshot, checkResponsive } from './fixtures.mjs';

test('PACKAGES permission disabled hides packages while service catalog remains read-only', async ({ page }, info) => {
  const missing = await mockApi(page, { grants: ['services.view'] });
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase, ['services.view']);
  await page.goto(adminBase + '/services');
  await expect(page.getByText('View available salon services.')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Add service' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Edit price' })).toHaveCount(0);
  await expect(page.locator('a.sidebar-link').filter({ hasText: /^Packages$/ })).toHaveCount(0);
  await screenshot(page, info, 'admin-packages-disabled-services-readonly');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('POS PRODUCTS module disabled hides product catalog items, tabs and shortcut', async ({ page }, info) => {
  const grants = ['pos.view', 'pos.create_sale'];
  const missing = await mockApi(page, {
    grants,
    enabledModuleCodes: ['CUSTOMERS', 'SERVICES', 'POS', 'EMPLOYEES'],
  });
  const errors = catchPageErrors(page);
  await signedIn(page, posBase, grants);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  await expect(page.getByText('Test Haircut').first()).toBeVisible();
  await expect(page.locator('.modern-pos-catalog').getByText('Test Shampoo')).toHaveCount(0);
  await expect(page.locator('.modern-pos-tabs').getByText('Product', { exact: false })).toHaveCount(0);
  await page.keyboard.press('Control+b');
  await expect(page.locator('#pos-tools-dialog')).toHaveCount(0);
  await screenshot(page, info, 'pos-products-disabled');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});
