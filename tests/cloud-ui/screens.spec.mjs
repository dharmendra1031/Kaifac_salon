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
  await page.goto(adminBase + '/setup');
  await expect(page.getByRole('heading', { name: 'Create your salon workspace' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Continue' })).toBeVisible();
  await screenshot(page, testInfo, 'admin-initial-setup');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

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
