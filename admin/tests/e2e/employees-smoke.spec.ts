import { expect, test } from '@playwright/test';

const user = {
  userId: 'user-1', salonId: 'salon-1', defaultBranchId: 'branch-1', currentBranchId: 'branch-1',
  fullName: 'Kaifac Owner', userType: 'OWNER', email: 'owner@kaifac.test', phone: null,
  roles: ['OWNER'], permissions: ['employees.view', 'employees.manage'],
  branches: [{ branchId: 'branch-1', code: 'MAIN', name: 'Main Branch', timeZoneId: 'Asia/Kolkata', isDefault: true }],
};

test.beforeEach(async ({ page }) => {
  await page.addInitScript((sessionUser) => sessionStorage.setItem('kaifac.admin.session', JSON.stringify({
    accessToken: 'employee-test-token', tokenType: 'Bearer',
    expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(), user: sessionUser,
  })), user);
  await page.route('**/api/auth/me', (route) => route.fulfill({ json: user }));
  await page.route('**/api/employees/options', (route) => route.fulfill({ json: {
    todayLocalDate: '2026-07-27', canManageMaster: true, phoneCountryCode: '+91', phoneMinLength: 10, phoneMaxLength: 10,
    branches: [{ id: 'branch-1', code: 'MAIN', name: 'Main Branch', canManage: true }],
    services: [{ id: 'service-1', code: 'CUT', nameEnglish: 'Hair cut', nameArabic: 'قص الشعر', durationMinutes: 30 }],
  } }));
  await page.route(/\/api\/employees\?.*/, (route) => route.fulfill({ json: [] }));
});

test('employee form is responsive and supports keyboard and phone validation', async ({ page }) => {
  await page.goto('/employees');
  await expect(page.getByRole('heading', { name: 'Employees' })).toBeVisible();
  const tableHeader = page.locator('.admin-resource-editor__index .admin-index__header');
  if ((page.viewportSize()?.width ?? 1280) > 600) await expect(tableHeader).toBeVisible();
  else await expect(tableHeader).toBeHidden();
  await page.getByRole('button', { name: 'Add employee' }).click();

  const code = page.getByLabel('Employee code');
  const hireDate = page.getByLabel('Hire date');
  await code.fill('EMP-1');
  await code.press('Enter');
  await expect(hireDate).toBeFocused();
  await code.focus();
  await code.press('ArrowDown');
  await expect(hireDate).toBeFocused();
  await hireDate.press('Enter');
  const englishName = page.getByLabel('English name');
  await expect(englishName).toBeFocused();
  await englishName.fill('Aisha');
  await englishName.press('ArrowRight');
  await expect(page.getByLabel('Arabic name')).toBeFocused();

  const mobile = page.getByLabel('Mobile');
  await mobile.fill('12AB');
  await mobile.blur();
  await expect(page.getByText('Mobile number must contain digits only.')).toBeVisible();
  await mobile.fill('9876543210');
  await expect(page.getByText('+91 · 10 local digits')).toBeVisible();

  await page.getByRole('tab', { name: 'Branches & Skills' }).click();
  await page.getByText('Hair cut', { exact: true }).click();
  const bookable = page.getByRole('checkbox', { name: 'Bookable' });
  await expect(bookable).toBeVisible();
  await bookable.uncheck();

  page.once('dialog', async (dialog) => {
    expect(dialog.message()).toContain('Discard unsaved employee changes?');
    await dialog.dismiss();
  });
  const dashboardLink = page.locator('a[href="/dashboard"]');
  if ((page.viewportSize()?.width ?? 1280) <= 900) await page.getByRole('button', { name: 'Open navigation' }).click();
  await dashboardLink.click();
  await expect(page).toHaveURL(/\/employees$/);

  await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1)).toBe(true);
  const editorColumns = await page.locator('.admin-resource-editor').evaluate((element) => getComputedStyle(element).gridTemplateColumns);
  expect(editorColumns.trim().split(/\s+/)).toHaveLength((page.viewportSize()?.width ?? 1280) > 1440 ? 2 : 1);
});
