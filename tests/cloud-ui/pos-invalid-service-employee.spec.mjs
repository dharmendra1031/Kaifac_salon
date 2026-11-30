import { expect, test } from '@playwright/test';
import { catalog, mockApi, posBase, signedIn } from './fixtures.mjs';

test('cashier sees and corrects an invalid staff selection without losing the bill', async ({ page }, info) => {
  const grants = ['pos.view', 'pos.create_sale'];
  const missing = await mockApi(page, { grants });
  await signedIn(page, posBase, grants);
  const employee = (id, name) => ({
    id, code: 'EMP-' + id, nameEnglish: name, nameArabic: name,
    jobTitleEnglish: null, jobTitleArabic: null,
    isBookable: true, isActive: true,
    skills: [{ serviceId: catalog[1].id, isActive: true, isBookable: true }],
  });
  let branchEmployees = [employee(2, 'Former staff')];
  await page.route('**/api/pos/employees?**', (route) =>
    route.fulfill({ json: branchEmployees }));

  await page.goto(posBase);
  await page.getByRole('button', { name: 'Add: Test Haircut' }).click();
  const picker = page.getByRole('dialog', { name: 'Assign employee' });
  await expect(picker).toBeVisible();
  await picker.getByLabel('Employee', { exact: true }).selectOption('2');
  await picker.getByRole('button', { name: 'Assign and add' }).click();
  await expect(picker).toHaveCount(0);
  if (info.project.name === 'mobile') {
    await page.getByRole('button', { name: 'Cart', exact: true }).click();
  }

  const line = page.locator('.enterprise-cart-line').filter({ hasText: 'Test Haircut' });
  await line.locator('.enterprise-line-more').click();
  const drawer = page.locator('.enterprise-drawer-panel');
  await drawer.locator('.line-employee-field select').selectOption('2');
  await drawer.getByRole('button', { name: 'Close' }).click();
  await expect(line).toContainText('Former staff');

  // A staff member was moved out of this branch between saving and reopening
  // a checkout. Refreshing the branch list must NOT silently reassign them.
  branchEmployees = [employee(3, 'Branch staff')];
  if (info.project.name === 'mobile') {
    await page.getByRole('button', { name: 'Checkout', exact: true }).click();
  }
  await page.getByRole('button', { name: 'Refresh', exact: true }).click();
  if (info.project.name === 'mobile') {
    await page.getByRole('button', { name: 'Cart', exact: true }).click();
  }
  await expect(line).toContainText('Selected employee is unavailable for this service');
  await line.locator('.enterprise-line-more').click();
  await expect(drawer.getByRole('alert')).toContainText('Choose an eligible employee or unassign.');
  await expect(drawer.locator('.line-employee-field select')).toHaveValue('2');

  await drawer.locator('.line-employee-field select').selectOption('3');
  await expect(drawer.getByRole('alert')).toHaveCount(0);
  await drawer.getByRole('button', { name: 'Close' }).click();
  await expect(line).toContainText('Branch staff');
  await expect(line).not.toContainText('Selected employee is unavailable');
  await expect(line).toContainText('Test Haircut');
  expect(missing).toEqual([]);
});
