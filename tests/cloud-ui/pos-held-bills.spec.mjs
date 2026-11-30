import { test, expect } from '@playwright/test';
import { posBase, mockApi, signedIn, catalog } from './fixtures.mjs';

async function openHoldPanel(page, projectName) {
  if (projectName === 'mobile') {
    // On narrow screens the cart toolbar is hidden; use the mobile Tools rail.
    await page.locator('.figma-pos-rail nav button').nth(3).click();
  } else {
    await page.locator('.enterprise-cart-toolbar__hold').click();
  }
}


test('five customers can be held, resumed after reload, and billed once', async ({ page }, info) => {
  test.setTimeout(45_000);
  await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);

  const held = [];
  let temp = { branchId: 1, posNo: 1, draftContextJson: '{}', lines: [] };
  let completedHeldBillId = null;
  let completedHeldBillVersion = null;
  let salePosts = 0;
  let failNextPayment = true;
  const saleKeys = [];
  let failNextSave = false;
  const headers = { 'Access-Control-Allow-Origin': '*' };

  await page.route('**/api/pos/temp-invoice-lines**', async (route) => {
    if (route.request().method() === 'PUT') {
      temp = JSON.parse(route.request().postData() || '{}');
      await route.fulfill({ status: 204, headers });
    } else {
      await route.fulfill({ status: 200, headers, contentType: 'application/json', body: JSON.stringify(temp) });
    }
  });

  await page.route('**/api/pos/held-bills**', async (route) => {
    const url = new URL(route.request().url());
    const method = route.request().method();
    const id = Number(url.pathname.match(/held-bills\/(\d+)/)?.[1]);
    const bill = held.find((item) => item.summary.id === id);
    if (failNextSave && method === 'POST' && !id) {
      failNextSave = false;
      await route.fulfill({ status: 500, headers, contentType: 'application/json', body: JSON.stringify({ message: 'Save failed' }) });
      return;
    }
    if (method === 'DELETE' && bill) {
      held.splice(held.indexOf(bill), 1);
      await route.fulfill({ status: 204, headers });
      return;
    }
    let result;
    if (method === 'GET') result = held.map((item) => item.summary);
    else if (method === 'POST' && url.pathname.endsWith('/restore')) result = bill;
    else if (method === 'PUT' && bill) {
      const payload = JSON.parse(route.request().postData() || '{}');
      result = {
        summary: { ...bill.summary, label: payload.label, versionNumber: bill.summary.versionNumber + 1 },
        schemaVersion: payload.schemaVersion, draft: payload.draft, context: payload.context,
      };
      held[held.indexOf(bill)] = result;
    }
    else if (method === 'POST') {
      const payload = JSON.parse(route.request().postData() || '{}');
      const summary = {
        id: held.length + 1, branchId: 1, label: payload.label,
        itemCount: payload.draft.lines.length, guestName: payload.draft.guestName,
        guestMobile: payload.draft.guestMobile, createdAtUtc: new Date().toISOString(),
        createdByUserId: 1, versionNumber: 1,
      };
      result = { summary, schemaVersion: payload.schemaVersion, draft: payload.draft, context: payload.context };
      held.unshift(result);
    } else {
      throw new Error(`Unexpected held bill request: ${method} ${url.pathname}`);
    }
    await route.fulfill({ status: method === 'POST' && !id ? 201 : 200, headers, contentType: 'application/json', body: JSON.stringify(result) });
  });

  await page.route('**/api/pos/sales', async (route) => {
    salePosts++;
    const body = JSON.parse(route.request().postData() || '{}');
    saleKeys.push(body.idempotencyKey);
    if (failNextPayment) {
      failNextPayment = false;
      await route.fulfill({ status: 500, headers, contentType: 'application/json', body: JSON.stringify({ detail: 'Temporary payment failure' }) });
      return;
    }
    completedHeldBillId = body.heldBillId;
    completedHeldBillVersion = body.heldBillVersionNumber;
    held.splice(held.findIndex((item) => item.summary.id === body.heldBillId), 1);
    await new Promise((resolve) => setTimeout(resolve, 300));
    await route.fulfill({ status: 200, headers, contentType: 'application/json', body: JSON.stringify({
      invoice: { id: 101, invoiceNumber: 'INV-TEST-101' }, lines: [], payments: [], totals: {},
    }) });
  });

  await page.route('**/api/pos/invoices/101/report', (route) => route.fulfill({
    status: 200, headers, contentType: 'application/json', body: JSON.stringify({ contentType: 'application/pdf', base64: 'JVBERi0xLjQKJSVFT0Y=' }),
  }));

  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  for (let customer = 1; customer <= 5; customer++) {
    await page.getByRole('button', { name: `Add: ${catalog[0].nameEnglish}` }).click();
    await openHoldPanel(page, info.project.name);
    const panel = page.locator('.held-bills-panel');
    await expect(panel).toBeVisible();
    await panel.getByPlaceholder('Example: Chair 2 or customer name').fill(`Customer ${customer}`);
    await panel.getByRole('button', { name: 'Hold current bill' }).click();
    await expect(page.locator('.held-customers-bar__card')).toHaveCount(customer);
  }

  expect(await page.evaluate(() => Object.keys(localStorage).some((key) => key.includes('held-bills')))).toBe(false);
  await page.locator('.enterprise-profile__trigger').click();
  await page.getByRole('region', { name: 'Cashier profile' }).getByRole('button', { name: 'Log out' }).click();
  await expect(page.locator('input[name="login"]')).toBeVisible();
  await page.locator('input[name="login"]').fill('owner@cloud.example');
  await page.locator('input[name="password"]').fill('demo-password');
  await page.locator('form button[type="submit"]').click();
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(5);
  await page.locator('.held-customers-bar__card').filter({ hasText: 'Customer 3' }).click();
  await expect(page.locator('.modern-cart-lines')).toContainText(catalog[0].nameEnglish);
  await page.getByRole('button', { name: `Add: ${catalog[0].nameEnglish}` }).click();
  await openHoldPanel(page, info.project.name);
  await page.locator('.held-bills-panel').getByRole('button', { name: 'Hold current bill' }).click();
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(5);
  await page.locator('.held-customers-bar__card').filter({ hasText: 'Customer 3' }).click();
  await expect.poll(() => JSON.parse(temp.draftContextJson).heldBillOrigin?.id).toBe(3);
  await expect.poll(() => JSON.parse(temp.draftContextJson).heldBillOrigin?.versionNumber).toBe(2);

  await page.reload();
  await expect(page.locator('.modern-cart-lines')).toContainText(catalog[0].nameEnglish);
  await expect(page.locator('.held-customers-bar__card').filter({ hasText: 'Customer 3' })).toBeDisabled();
  if (info.project.name === 'mobile') {
    await page.getByRole('button', { name: 'Cart', exact: true }).click();
  }
  await page.getByRole('button', { name: 'Cash', exact: true }).click();
  await expect(page.locator('.modern-payment-overlay')).toBeVisible();
  await page.locator('.modern-payment-overlay').getByRole('button', { name: 'Add payment' }).click();
  await page.locator('.modern-confirm-payment').dblclick();
  await expect(page.getByRole('alert').filter({ hasText: 'Temporary payment failure' })).toBeVisible();
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(5);
  await expect(page.locator('.modern-cart-lines')).toContainText(catalog[0].nameEnglish);
  await page.getByRole('dialog', { name: 'Collect payment' }).getByRole('button', { name: 'Try again' }).click();
  await expect(page.getByText('INV-TEST-101').first()).toBeVisible();
  expect(completedHeldBillId).toBe(3);
  expect(completedHeldBillVersion).toBe(2);
  expect(salePosts).toBe(2);
  expect(new Set(saleKeys).size).toBe(1);
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(4);

  await page.locator('.held-customers-bar__heading button').click();
  const firstHeldCard = page.locator('.held-bill-card').filter({ hasText: 'Customer 1' });
  page.once('dialog', (dialog) => dialog.accept());
  await firstHeldCard.getByRole('button', { name: 'Delete' }).click();
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(3);
  await page.getByRole('dialog', { name: 'POS tools' }).getByRole('button', { name: 'Close' }).click();

  failNextSave = true;
  if (info.project.name === 'mobile') {
    await page.getByRole('button', { name: 'Checkout', exact: true }).click();
  }
  await page.getByRole('button', { name: `Add: ${catalog[0].nameEnglish}` }).click();
  await openHoldPanel(page, info.project.name);
  await page.locator('.held-bills-panel').getByPlaceholder('Example: Chair 2 or customer name').fill('Failed save');
  await page.locator('.held-bills-panel').getByRole('button', { name: 'Hold current bill' }).click();
  await expect(page.locator('.modern-cart-lines')).toContainText(catalog[0].nameEnglish);
  await expect(page.locator('.held-customers-bar__card')).toHaveCount(3);
});

test('held bills identify service staff, including missing assignments and duplicate labels', async ({ page }) => {
  await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  const servicePreviews = [
    { nameEnglish: 'Haircut', nameArabic: 'Haircut', hasAssignedEmployee: true, employeeNameEnglish: 'Aisha', employeeNameArabic: 'Aisha' },
    { nameEnglish: 'Color', nameArabic: 'Color', hasAssignedEmployee: true, employeeNameEnglish: 'Sara', employeeNameArabic: 'Sara' },
    { nameEnglish: 'Wash', nameArabic: 'Wash', hasAssignedEmployee: false, employeeNameEnglish: null, employeeNameArabic: null },
    { nameEnglish: 'Massage', nameArabic: 'Massage', hasAssignedEmployee: true, employeeNameEnglish: null, employeeNameArabic: null },
  ];
  await page.route('**/api/pos/temp-invoice-lines**', (route) => route.fulfill({
    status: 200, contentType: 'application/json', body: JSON.stringify({ branchId: 1, posNo: 1, draftContextJson: '{}', lines: [] }),
  }));
  await page.route('**/api/pos/held-bills**', (route) => {
    const summaries = [1, 2].map((id) => ({
      id, branchId: 1, label: 'Walk-in', itemCount: 4, guestName: null, guestMobile: null,
      createdAtUtc: '2026-10-12T09:00:00Z', createdByUserId: 1, versionNumber: 1,
      servicePreviews: id === 1 ? servicePreviews : servicePreviews.slice(0, 1),
    }));
    const wrongBranch = route.request().url().endsWith('/restore');
    return route.fulfill({
      status: 200, contentType: 'application/json', body: JSON.stringify(wrongBranch
        ? { summary: { ...summaries[0], branchId: 2 }, schemaVersion: 4,
            draft: { branchId: 2, lines: [], guestName: '', guestMobile: '', notes: '' }, context: null }
        : summaries),
    });
  });

  await page.goto(posBase);
  const cards = page.locator('.held-customers-bar__card');
  await expect(cards).toHaveCount(2);
  await expect(cards.filter({ hasText: '#1' })).toContainText('Haircut: Aisha +3');
  await expect(cards.filter({ hasText: '#2' })).toContainText('Haircut: Aisha');
  await page.locator('.held-customers-bar__heading button').click();
  const detail = page.locator('.held-bill-card').filter({ hasText: '#1' });
  await expect(detail).toContainText('Haircut: Aisha');
  await expect(detail).toContainText('Color: Sara');
  await expect(detail).toContainText('Wash: Staff not selected');
  await expect(detail).toContainText('Massage: Staff unavailable');
  await detail.getByRole('button', { name: 'Restore' }).click();
  await expect(page.getByRole('dialog', { name: 'POS tools' }).getByRole('alert')).toHaveText('The held bill is not compatible with this POS checkout.');
  await expect(page.locator('.modern-cart-lines')).not.toContainText('Haircut');
});

test('invalid older held bill can be discarded only from its own branch storage', async ({ page }) => {
  await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  await page.addInitScript(() => {
    localStorage.setItem('SALON:pos:held-bills:1:1', JSON.stringify([
      { id: 'invalid-old', branchId: 1, label: 'Old customer', draft: { branchId: 1, lines: [] } },
      { id: 'other-branch', branchId: 2, label: 'Other branch', draft: { branchId: 2, lines: [] } },
    ]));
  });
  await page.goto(posBase);
  await page.locator('.held-customers-bar__heading button').click();
  const recovery = page.locator('[aria-label="Older bills needing attention"]');
  await expect(recovery).toContainText('Old customer');
  page.once('dialog', (dialog) => dialog.accept());
  await recovery.getByRole('button', { name: 'Discard from this browser' }).click();
  await expect(recovery).not.toBeVisible();
  const remaining = await page.evaluate(() => JSON.parse(localStorage.getItem('SALON:pos:held-bills:1:1')));
  expect(remaining.map((item) => item.id)).toEqual(['other-branch']);
});

test('an old schema hold can be discarded after a stale version is refreshed', async ({ page }) => {
  await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  let version = 1;
  let active = true;
  let discardAttempts = 0;
  await page.route('**/api/pos/held-bills**', async (route) => {
    const url = new URL(route.request().url());
    const summary = { id: 7, branchId: 1, label: 'Old hold', itemCount: 1,
      guestName: null, guestMobile: null, createdAtUtc: '2026-10-12T09:00:00Z', versionNumber: version };
    if (route.request().method() === 'GET') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(active ? [summary] : []) });
    } else if (url.pathname.endsWith('/restore')) {
      await route.fulfill({ status: 409, contentType: 'application/json', body: JSON.stringify({ detail: 'This held bill uses an unsupported checkout schema.' }) });
    } else if (route.request().method() === 'DELETE') {
      discardAttempts++;
      if (Number(url.searchParams.get('versionNumber')) !== version) {
        await route.fulfill({ status: 409, contentType: 'application/json', body: JSON.stringify({ detail: 'The held bill changed.' }) });
      } else {
        active = false;
        await route.fulfill({ status: 204 });
      }
    }
  });
  await page.goto(posBase);
  await page.locator('.held-customers-bar__heading button').click();
  const panel = page.locator('.held-bills-panel');
  await expect(panel).toContainText('Old hold');
  await panel.getByRole('button', { name: 'Restore' }).click();
  await expect(page.getByRole('dialog', { name: 'POS tools' }).getByRole('alert')).toContainText('unsupported checkout schema');
  version = 2;
  page.once('dialog', (dialog) => dialog.accept());
  await panel.getByRole('button', { name: 'Delete' }).click();
  await expect(page.getByRole('dialog', { name: 'POS tools' }).getByRole('alert')).toContainText('held bill changed');
  page.once('dialog', (dialog) => dialog.accept());
  await panel.getByRole('button', { name: 'Delete' }).click();
  await expect(panel).not.toContainText('Old hold');
  expect(discardAttempts).toBe(2);
});

test('an older Chrome hold migrates once and survives a browser refresh on the server', async ({ page }) => {
  await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  await signedIn(page, posBase, ['pos.view', 'pos.create_sale']);
  let serverHold = null;
  let creates = 0;
  const createKeys = [];
  await page.goto(posBase);
  await page.evaluate(() => {
    localStorage.setItem('SALON:pos:held-bills:1:1', JSON.stringify([{
      schemaVersion: 2, id: 'held-from-old-chrome', branchId: 1, label: 'Older Chrome hold',
      draft: { branchId: 1, guestName: 'Older customer', guestMobile: '', notes: '',
        discount: { calculationMethod: 'AMOUNT', valueText: '', reason: '' },
        lines: [{ id: 21, type: 'PRODUCT', quantity: 1 }] },
    }]));
  });
  await page.route('**/api/pos/held-bills**', async (route) => {
    if (route.request().method() === 'POST') {
      creates++;
      const payload = JSON.parse(route.request().postData() || '{}');
      expect(payload.schemaVersion).toBe(4);
      expect(payload.idempotencyKey).toContain('held-from-old-chrome');
      createKeys.push(payload.idempotencyKey);
      serverHold = { id: 41, branchId: 1, label: payload.label, itemCount: 1,
        guestName: 'Older customer', guestMobile: '', createdAtUtc: '2026-10-12T09:00:00Z', versionNumber: 1 };
      await route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify({
        summary: serverHold, schemaVersion: 4, draft: payload.draft, context: payload.context,
      }) });
    } else {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(serverHold ? [serverHold] : []) });
    }
  });
  await page.reload();
  await expect(page.locator('.held-customers-bar__card')).toContainText(['Older Chrome hold']);
  expect(await page.evaluate(() => localStorage.getItem('SALON:pos:held-bills:1:1'))).toBeNull();
  const createsBeforeRefresh = creates;
  await page.reload();
  await expect(page.locator('.held-customers-bar__card')).toContainText(['Older Chrome hold']);
  expect(new Set(createKeys).size).toBe(1);
  expect(creates).toBe(createsBeforeRefresh);
});
