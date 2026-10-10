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

test('Admin login form renders and logs in through the UI', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await page.goto(adminBase + '/login');
  await expect(page.locator('input[name="login"]')).toBeVisible();
  await expect(page.locator('input[name="password"]')).toBeVisible();
  await screenshot(page, testInfo, 'admin-login');
  await page.locator('input[name="login"]').fill('owner@cloud.example');
  await page.locator('input[name="password"]').fill('demo-password');
  await page.locator('form.login-form button[type="submit"]').click();
  await expect(page).toHaveURL(/\/dashboard/);
  await expect(page.getByRole('heading', { name: 'Dashboard' }).first()).toBeVisible();
  await screenshot(page, testInfo, 'admin-dashboard');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('First-time setup wizard renders safely without touching a database', async ({ page }, testInfo) => {
  const missing = await mockApi(page, { setupCompleted: false });
  const errors = catchPageErrors(page);
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: false }),
  }));
  await page.goto(adminBase + '/setup');
  await expect(page.getByRole('heading', { name: 'Create your salon workspace' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Continue' })).toBeVisible();
  await screenshot(page, testInfo, 'admin-initial-setup');
  await checkResponsive(page);
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByText('Salon code is required.')).toBeVisible();
  await page.locator('#salonCode').fill('TESTSALON');
  await page.locator('#salonName').fill('Test Salon');
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByRole('heading', { name: 'Main branch' }).last()).toBeVisible();
  await checkResponsive(page);
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByRole('heading', { name: 'Owner security' })).toBeVisible();
  await checkResponsive(page);
  await page.getByRole('button', { name: 'Create salon workspace' }).click();
  await expect(page.getByText('Owner name is required.')).toBeVisible();
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Setup already completed during submission returns to owner sign in', async ({ page }) => {
  const missing = await mockApi(page, { setupCompleted: false });
  const errors = catchPageErrors(page);
  let completed = false;
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: completed }),
  }));
  await page.route('**/api/setup/initialize', (route) => {
    completed = true;
    return route.fulfill({
      status: 409,
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Initial setup already completed' }),
    });
  });
  await page.goto(adminBase + '/setup');
  await page.locator('#salonCode').fill('TESTSALON');
  await page.locator('#salonName').fill('Test Salon');
  await page.getByRole('button', { name: 'Continue' }).click();
  await page.getByRole('button', { name: 'Continue' }).click();
  await page.locator('#ownerName').fill('Test Owner');
  await page.locator('#ownerEmail').fill('owner@example.com');
  await page.locator('#password').fill('TestPassword123!');
  await page.locator('#setupKey').fill('placeholder-secret-for-mocked-test');
  await page.getByRole('button', { name: 'Create salon workspace' }).click();
  await expect(page).toHaveURL(/\/login$/);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

for (const createStarterRoles of [true, false]) {
  test(`Initial setup submits once with starter roles ${createStarterRoles ? 'enabled' : 'disabled'}`, async ({ page }) => {
    const missing = await mockApi(page, { setupCompleted: false });
    const errors = catchPageErrors(page);
    let submitted = 0;
    await page.route('**/api/setup/status', (route) => route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify({ isSetupCompleted: false }),
    }));
    await page.route('**/api/setup/initialize', (route) => {
      submitted += 1;
      const request = route.request();
      const body = request.postDataJSON();
      expect(request.headers()['x-setup-key']).toBe('mock-setup-key');
      expect(body.setupKey).toBeUndefined();
      expect(body.salonCode).toBe('TESTSALON');
      expect(body.branchCode).toBe('MAIN');
      expect(body.createStarterRoles).toBe(createStarterRoles);
      return route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify({
          salonCode: 'TESTSALON',
          branchCode: 'MAIN',
          defaultLanguageCode: 'ar',
          countryCode: 'KW',
        }),
      });
    });
    await page.goto(adminBase + '/setup');
    await page.locator('#salonCode').fill('TESTSALON');
    await page.locator('#salonName').fill('Test Salon');
    await page.getByRole('button', { name: 'Continue' }).click();
    await page.getByRole('button', { name: 'Continue' }).click();
    await page.locator('#ownerName').fill('Test Owner');
    await page.locator('#ownerEmail').fill('owner@example.com');
    await page.locator('#password').fill('TestPassword123!');
    await page.locator('#setupKey').fill('mock-setup-key');
    await page.getByRole('radio', { name: createStarterRoles ? 'Yes, create roles' : 'No, I will add them later' }).check();
    await page.getByRole('button', { name: 'Create salon workspace' }).click();
    await expect(page.getByRole('heading', { name: 'TESTSALON is ready' })).toBeVisible();
    expect(submitted).toBe(1);
    expect(errors).toEqual([]);
    expect(missing).toEqual([]);
  });
}

test('Admin Users screen retains role assignment, without Account Type field', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/administration');
  await expect(page.getByRole('button', { name: 'New User' })).toBeVisible();
  await page.getByRole('button', { name: 'New User' }).click();
  await expect(page.locator('#admin-user-name')).toBeVisible();
  await expect(page.locator('#admin-user-role-section')).toBeVisible();
  await expect(page.locator('#admin-user-type')).toHaveCount(0);
  await screenshot(page, testInfo, 'admin-users-new-user');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Services screen renders its empty catalog and controls', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/services');
  await expect(page.locator('.admin-page')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Services' }).first()).toBeVisible();
  await screenshot(page, testInfo, 'admin-services');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('POS login and catalog render with isolated product/service fixtures', async ({ page }, testInfo) => {
  const missing = await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  const errors = catchPageErrors(page);
  await page.goto(posBase);
  await expect(page.locator('input[name="login"]')).toBeVisible();
  await screenshot(page, testInfo, 'pos-login');
  await page.locator('input[name="login"]').fill('owner@cloud.example');
  await page.locator('input[name="password"]').fill('demo-password');
  await page.locator('form button[type="submit"]').click();
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  await expect(page.getByText('Test Shampoo').first()).toBeVisible();
  await screenshot(page, testInfo, 'pos-workspace');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Disabled service permission hides service navigation', async ({ page }, testInfo) => {
  const grants = ['users.view'];
  const missing = await mockApi(page, { grants });
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase, grants);
  await page.goto(adminBase + '/dashboard');
  await expect(page.getByRole('heading', { name: 'Dashboard' }).first()).toBeVisible();
  await expect(page.locator('a[href="/services"]')).toHaveCount(0);
  await screenshot(page, testInfo, 'admin-permission-filter');
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});
