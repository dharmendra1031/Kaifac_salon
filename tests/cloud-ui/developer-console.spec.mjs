import { test, expect } from '@playwright/test';
import { readFile } from 'node:fs/promises';

const origin = 'http://developer.test';
const root = new URL('../../backend/src/Salon.Api/wwwroot/developer/', import.meta.url);

async function serve(page, { loginStatus = 200, profileStatus = 200 } = {}) {
  const requests = [];
  let currentProfileStatus = profileStatus;
  await page.route(origin + '/**', async (route) => {
    const path = new URL(route.request().url()).pathname;
    const assets = {
      '/developer/': ['index.html', 'text/html'],
      '/developer/console.css': ['console.css', 'text/css'],
      '/developer/console.js': ['console.js', 'text/javascript'],
    };
    if (assets[path]) {
      const [name, contentType] = assets[path];
      return route.fulfill({ contentType, body: await readFile(new URL(name, root), 'utf8') });
    }
    if (path === '/api/developer/auth/login') {
      requests.push(route.request().postDataJSON());
      return route.fulfill({ status: loginStatus, json: {
        accessToken: 'mock-developer-token', expiresAtUtc: new Date(Date.now() + 900_000).toISOString(),
      } });
    }
    if (path === '/api/developer/auth/me') {
      expect(route.request().headers().authorization).toBe('Bearer mock-developer-token');
      return route.fulfill({ status: currentProfileStatus, json: { username: 'test-developer' } });
    }
    if (path === '/api/developer/auth/logout') {
      expect(route.request().headers().authorization).toBe('Bearer mock-developer-token');
      expect(route.request().method()).toBe('POST');
      currentProfileStatus = 401;
      return route.fulfill({ status: 204, body: '' });
    }
    if (path === '/api/developer/modules') {
      expect(route.request().headers().authorization).toBe('Bearer mock-developer-token');
      return route.fulfill({ json: { salonName: 'Test Salon', modules: [
        { code: 'POS', name: 'POS', isEnabled: true, isCore: true, isAllowed: true, requiredModuleCodes: [] },
        { code: 'APPOINTMENTS', name: 'Appointments', isEnabled: false, isCore: false, isAllowed: true, requiredModuleCodes: [] },
      ], branchAccess: [{ branchName: 'Test Branch', branchCode: 'TEST', enabledModuleCodes: ['POS', 'APPOINTMENTS'] }], pendingOperations: { activeAppointments: 2, activeHeldBills: 1, openCashRegisters: 0, pendingCashApprovals: 0, unclosedPurchaseOrders: 0, draftGoodsReceipts: 0, unfinishedInventoryTransfers: 0 }, auditId: 42, observedAtUtc: new Date().toISOString() } });
    }
    return route.fulfill({ status: 404, body: '' });
  });
  await page.goto(origin + '/developer/');
  return { requests, revoke: () => { currentProfileStatus = 401; } };
}

async function signIn(page) {
  await page.getByLabel('Username', { exact: true }).fill('test-developer');
  await page.getByLabel('Password', { exact: true }).fill('test-only-password-long');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
}

test('developer login verifies identity, keeps tokens out of storage, and clears local session', async ({ page }) => {
  const { requests } = await serve(page);
  await signIn(page);
  await expect(page.getByRole('heading', { name: 'Developer Console' })).toBeVisible();
  await expect(page.locator('#identity')).toHaveText('test-developer');
  expect(requests).toHaveLength(1);
  expect(requests[0].username).toBe('test-developer');
  expect(await page.evaluate(() => localStorage.length + sessionStorage.length)).toBe(0);
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page.getByRole('heading', { name: 'Developer sign in' })).toBeVisible();
  await expect(page.getByLabel('Password', { exact: true })).toHaveValue('');
  await expect(page.locator('#identity')).toHaveText('');
});

test('developer console rejects a revoked session', async ({ page }) => {
  const { revoke } = await serve(page);
  await signIn(page);
  await expect(page.locator('#console-panel')).toBeVisible();
  revoke();
  await page.getByRole('button', { name: 'Check session' }).click();
  await expect(page.getByRole('alert')).toContainText('no longer active');
  await expect(page.locator('#console-panel')).toBeHidden();
});

for (const [status, message] of [
  [401, 'Invalid developer credentials'],
  [404, 'Developer access is not enabled'],
  [429, 'Too many login attempts'],
]) {
  test('developer login handles HTTP ' + status, async ({ page }) => {
    await serve(page, { loginStatus: status });
    await signIn(page);
    await expect(page.getByRole('alert')).toContainText(message);
    await expect(page.locator('#console-panel')).toBeHidden();
    await expect(page.getByLabel('Password', { exact: true })).toHaveValue('');
  });
}

test('developer reads module settings without write controls and clears them on sign out', async ({ page }) => {
  await serve(page);
  await signIn(page);
  await page.getByRole('button', { name: 'Load modules' }).click();
  await expect(page.locator('#module-status')).toContainText('Test Salon');
  await expect(page.locator('#module-list')).toContainText('POS — ON');
  await expect(page.locator('#module-list')).toContainText('Appointments — OFF');
  await expect(page.locator('#branch-list')).toContainText('Test Branch (TEST)');
  await expect(page.locator('#branch-list')).toContainText('Appointments — ON · Differs from salon setting');
  await expect(page.locator('#pending-list')).toContainText('Active appointments: 2');
  await expect(page.locator('#pending-list')).toContainText('Active held bills: 1');
  await expect(page.locator('#snapshot-audit')).toContainText('Audit reference: 42');
  await expect(page.getByRole('checkbox')).toHaveCount(0);
  await page.getByRole('button', { name: 'Sign out' }).click();
  await expect(page.locator('#module-list li')).toHaveCount(0);
  await expect(page.locator('#branch-list li')).toHaveCount(0);
  await expect(page.locator('#pending-list li')).toHaveCount(0);
  await expect(page.locator('#snapshot-audit')).toHaveText('');
});
