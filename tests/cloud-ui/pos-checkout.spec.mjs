import { expect, test } from '@playwright/test';
import {
  posBase, mockApi, signedIn, catchPageErrors, screenshot, checkResponsive,
} from './fixtures.mjs';

async function openProductCart(page, info, grants) {
  const missing = await mockApi(page, { grants });
  const errors = catchPageErrors(page);
  await signedIn(page, posBase, grants);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();

  const product = page.locator('.modern-catalog-card-product').filter({ hasText: 'Test Shampoo' });
  await expect(product).toBeVisible();
  await product.locator('button[aria-label]').click();

  if (info.project.name === 'mobile')
    await page.locator('.pos-sidebar__mobile-cart').click();

  const cartLine = page.locator('.modern-cart-lines .modern-cart-line').first();
  await expect(cartLine).toContainText('Test Shampoo');
  await expect(cartLine).toBeInViewport({ ratio: 0.5 });
  if (info.project.name.startsWith('touch')) await screenshot(page, info, 'touch-cart-with-service');
  // The redundant wide Pay Now action was removed from normal bills.
  await expect(page.locator('.enterprise-cart-summary > button')).toHaveCount(0);
  const payButton = page.locator('.pos-payment-methods button[data-method-code="CASH"]');
  return { missing, errors, payButton };
}

test('POS product cart calculates quote and opens the payment dialog', async ({ page }, info) => {
  const state = await openProductCart(page, info, ['pos.view', 'pos.create_sale']);
  await expect(page.locator('.enterprise-cart-summary')).toContainText('5.000');
  await expect(state.payButton).toBeEnabled();
  await state.payButton.click();

  const dialog = page.locator('.modern-payment-overlay[role="dialog"]');
  await expect(dialog).toBeVisible();
  await screenshot(page, info, 'pos-product-payment-dialog');
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);

  await checkResponsive(page);
  expect(state.errors).toEqual([]);
  expect(state.missing).toEqual([]);
});

test('POS cashier without sale permission cannot launch payment', async ({ page }, info) => {
  const state = await openProductCart(page, info, ['pos.view']);
  await expect(state.payButton).toBeDisabled();
  await expect(page.locator('.modern-payment-overlay[role="dialog"]')).toHaveCount(0);
  await screenshot(page, info, 'pos-no-sale-permission');

  await checkResponsive(page);
  expect(state.errors).toEqual([]);
  expect(state.missing).toEqual([]);
});
