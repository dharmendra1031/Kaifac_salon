import { expect, test } from '@playwright/test';

const setupResult = {
  salonId: '11111111-1111-1111-1111-111111111111',
  branchId: '22222222-2222-2222-2222-222222222222',
  ownerUserId: '33333333-3333-3333-3333-333333333333',
  salonCode: 'KEIFAC',
  branchCode: 'MAIN',
  countryCode: 'KW',
  defaultLanguageCode: 'ar',
};

test.beforeEach(async ({ page }) => {
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: false }),
  }));
});

test('validates the first-run setup wizard and submits normalized data once', async ({ page }) => {
  let submittedBody: Record<string, unknown> | null = null;
  let submittedSetupKey = '';

  await page.route('**/api/setup/initialize', async (route) => {
    submittedBody = route.request().postDataJSON() as Record<string, unknown>;
    submittedSetupKey = route.request().headers()['x-setup-key'] ?? '';
    await route.fulfill({
      status: 201,
      contentType: 'application/json',
      body: JSON.stringify(setupResult),
    });
  });

  await page.goto('/setup');
  await expect(page.getByRole('heading', { name: 'Create your salon workspace' })).toBeVisible();

  const languageChoices = page.locator('#languages input[type="checkbox"]');
  await expect(languageChoices).toHaveCount(2);
  await expect(languageChoices.first()).toBeChecked();
  await expect(languageChoices.first()).toBeDisabled();

  await page.locator('#salonCode').fill('keifac');
  await page.locator('#salonName').fill('Keifac Salon');
  await page.locator('#businessEmail').fill('   ');
  await page.locator('#businessPhone').fill('123');
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByText('Enter 8 local digits for the selected country.')).toBeVisible();

  await page.locator('#businessPhone').fill('+965 1234 5678');
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByText('Step 2 of 3')).toBeVisible();

  await page.locator('#branchPhone').fill('2234 5678');
  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByText('Step 3 of 3')).toBeVisible();

  await page.locator('#ownerName').fill('Salon Owner');
  await page.locator('#ownerEmail').fill('OWNER@EXAMPLE.COM');
  await page.locator('#password').fill('StrongPass!1');
  await page.locator('#setupKey').fill('  deployment-secret-key  ');
  await page.getByRole('button', { name: 'Create salon workspace' }).click();

  await expect(page.getByText('Initial setup complete')).toBeVisible();
  expect(submittedSetupKey).toBe('deployment-secret-key');
  expect(submittedBody).toMatchObject({
    countryCode: 'KW',
    salonCode: 'KEIFAC',
    salonName: 'Keifac Salon',
    businessPhone: '+965 1234 5678',
    businessEmail: null,
    branchCode: 'MAIN',
    branchName: 'Main Branch',
    branchPhone: '2234 5678',
    ownerName: 'Salon Owner',
    ownerEmail: 'OWNER@EXAMPLE.COM',
    ownerPhone: null,
    enabledLanguageCodes: ['ar', 'en'],
  });
});

test('keeps setup locked when setup status cannot be verified', async ({ page }) => {
  await page.unroute('**/api/setup/status');
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 503,
    contentType: 'application/problem+json',
    body: JSON.stringify({ title: 'Database unavailable', detail: 'Try again later.' }),
  }));

  await page.goto('/setup');
  await expect(page.getByRole('heading', { name: 'The salon setup status could not be verified.' })).toBeVisible();
  await expect(page.locator('#salonCode')).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Retry setup status' })).toBeVisible();
});

test('redirects to login and never exposes setup fields after setup is completed', async ({ page }) => {
  await page.unroute('**/api/setup/status');
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: true }),
  }));
  await page.route('**/api/public/branding**', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({
      salonId: '11111111-1111-1111-1111-111111111111',
      salonCode: 'KEIFAC',
      salonName: 'Keifac Salon',
      logoUrl: null,
      businessPhone: null,
      businessEmail: null,
    }),
  }));

  await page.goto('/setup');
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.locator('#salonCode')).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Sign in securely' })).toBeVisible();
});

test('keeps setup labels and validation localized in Arabic', async ({ page }) => {
  await page.goto('/setup');
  await page.getByLabel('Language').selectOption('ar');

  await expect(page.locator('html')).toHaveAttribute('dir', 'rtl');
  await expect(page.locator('#languages')).toHaveAttribute('role', 'group');
  await expect(page.locator('#languages')).toHaveAttribute('aria-label', /.+/);
  await expect(page.locator('#languages .choice-chip').first()).toContainText('افتراضي');
  await expect(page.locator('.field__label').filter({ hasText: 'اختياري' }).first()).toBeVisible();
  await expect(page.locator('.setup-wizard')).not.toContainText('Optional');
  await expect(page.locator('#languages')).not.toContainText('Default');

  await page.locator('#salonCode').fill('KEIFAC');
  await page.locator('#salonName').fill('Keifac Salon');
  await page.locator('#businessPhone').fill('123');
  await page.locator('.setup-wizard__actions button[type="submit"]').click();
  await expect(page.getByText('أدخل 8 أرقام محلية للدولة المحددة.')).toBeVisible();
});
