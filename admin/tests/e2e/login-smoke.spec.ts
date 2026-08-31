import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: true }),
  }));
  await page.route('**/api/public/branding**', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({
      salonId: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
      salonCode: 'DEMO',
      salonName: 'Demo Salon',
      logoUrl: null,
      businessPhone: null,
      businessEmail: null,
    }),
  }));
});

test('renders database branding and usable login fields without icon overlap', async ({ page }) => {
  const pageErrors: string[] = [];
  page.on('pageerror', (error) => pageErrors.push(error.message));

  await page.goto('/login');
  const logo = page.locator('.auth-layout__brand-panel .auth-brand-token');
  await expect(logo).toBeVisible();
  await expect(logo).toHaveText('D');
  await expect(page.locator('.auth-layout__brand-panel h1')).toHaveText('DEMO SALON');
  await expect(page).toHaveTitle('Demo Salon Admin');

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

test('submits browser-autofilled credentials without requiring an input event', async ({ page }) => {
  let submitted: { login: string; password: string } | null = null;
  await page.route('**/api/auth/login', async (route) => {
    submitted = route.request().postDataJSON() as { login: string; password: string };
    await route.fulfill({
      status: 401,
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Invalid credentials', detail: 'Use a valid account.' }),
    });
  });

  await page.goto('/login');
  await page.evaluate(() => {
    const setAutofillValue = (selector: string, value: string) => {
      const input = document.querySelector<HTMLInputElement>(selector);
      const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set;
      if (!input || !setter) throw new Error(`Unable to autofill ${selector}.`);
      setter.call(input, value);
    };
    setAutofillValue('input[name="login"]', 'autofill@example.com');
    setAutofillValue('input[name="password"]', 'autofill-password');
  });

  const submit = page.getByRole('button', { name: 'Sign in securely' });
  await expect(submit).toBeEnabled();
  await submit.click();
  await expect.poll(() => submitted).toEqual({
    login: 'autofill@example.com',
    password: 'autofill-password',
  });
});
