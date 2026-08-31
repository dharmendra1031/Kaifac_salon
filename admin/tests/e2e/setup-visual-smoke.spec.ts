import { expect, test } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.route('**/api/setup/status', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify({ isSetupCompleted: false }),
  }));

  // Fresh deployment me salon branding abhi DB me nahi hoti; fallback logo hi expected hai.
  await page.route('**/api/public/branding**', (route) => route.fulfill({
    status: 404,
    contentType: 'application/problem+json',
    body: JSON.stringify({ title: 'Branding not configured yet' }),
  }));
});

test('first-time setup shows real visual cues instead of a blank brand placeholder', async ({ page }) => {
  await page.goto('/setup');

  await expect(page.getByRole('heading', { name: 'Create your salon workspace' })).toBeVisible();

  const brandToken = page.locator('.auth-brand-token');
  await expect(brandToken).toBeVisible();
  await expect.poll(async () => brandToken.evaluate((element) => getComputedStyle(element).backgroundImage))
    .toContain('salon-logo.svg');

  const visualGuides = page.locator('.brand-panel__points .brand-point');
  await expect(visualGuides).toHaveCount(3);
  await expect(visualGuides.nth(0).locator('svg')).toBeVisible();
  await expect(visualGuides.nth(1).locator('svg')).toBeVisible();
  await expect(visualGuides.nth(2).locator('svg')).toBeVisible();

  await expect(page.locator('#salonName').locator('xpath=..').locator('.input-shell__icon')).toBeVisible();
  await expect(page.locator('#businessPhone').locator('xpath=..').locator('.input-shell__icon')).toBeVisible();

  const arabic = page.locator('#language-ar');
  await expect(arabic).toBeChecked();
  await expect(arabic).toBeDisabled();
});

test('optional blank contact fields do not block setup step navigation', async ({ page }) => {
  await page.goto('/setup');

  await page.locator('#salonCode').fill('KFAC');
  await page.locator('#salonName').fill('Kaifac Salon');
  await page.locator('#businessPhone').fill('   ');
  await page.locator('#businessEmail').fill('   ');

  await page.getByRole('button', { name: 'Continue' }).click();
  await expect(page.getByRole('heading', { name: 'Main branch' })).toBeVisible();
});
