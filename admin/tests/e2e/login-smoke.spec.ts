import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: true }),
  }));
});

test('renders usable login fields without icon overlap', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (error) => pageErrors.push(error.message));

  await page.goto('/login');
  const logo = page.locator('.auth-layout__brand-panel .brand-mark__symbol');
  await expect(logo).toBeVisible();
  await expect(logo).toHaveAttribute('alt', 'Keifac');
  await expect(logo).toHaveJSProperty('complete', true);
  const login = page.getByLabel('Email or phone');
  const password = page.locator('#password');
  await expect(login).toBeVisible();
  await expect(password).toBeVisible();
  await login.fill('owner@example.com');
  await password.fill('secure-password');

  const loginBox = await login.boundingBox();
  const passwordBox = await password.boundingBox();
  const loginIconBox = await login.locator('xpath=..').locator('.input-shell__icon').boundingBox();
  const passwordIconBox = await password.locator('xpath=..').locator('.input-shell__icon').boundingBox();
  expect(loginBox?.width).toBeGreaterThan(180);
  expect(passwordBox?.width).toBeGreaterThan(180);
  expect((loginIconBox?.x ?? 0) + (loginIconBox?.width ?? 0)).toBeLessThanOrEqual(loginBox?.x ?? 0);
  expect((passwordIconBox?.x ?? 0) + (passwordIconBox?.width ?? 0)).toBeLessThanOrEqual(passwordBox?.x ?? 0);
  expect(pageErrors).toEqual([]);
});
