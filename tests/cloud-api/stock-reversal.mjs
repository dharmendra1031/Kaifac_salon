// Product stock movements, partial return and invoice void on isolated SQL.
// Runs after the financial and cashier regressions.
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';

if (process.env.CI_ISOLATED_DATABASE !== 'SalonCloudTest' ||
    process.env.CI_API_ORIGIN !== 'http://127.0.0.1:5089' ||
    !process.env.CI_OWNER_PASSWORD) {
  throw new Error('Stock tests require the isolated cloud SQL API.');
}

const origin = process.env.CI_API_ORIGIN;
const makeKey = () => randomBytes(20).toString('hex');

async function request(path, { method = 'GET', token, body } = {}) {
  const response = await fetch(new URL(path, origin), {
    method,
    headers: {
      ...(token ? { Authorization: 'Bearer ' + token } : {}),
      ...(body ? { 'Content-Type': 'application/json' } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
    signal: AbortSignal.timeout(45000),
  });
  const raw = await response.text();
  let data;
  try { data = JSON.parse(raw); } catch { data = null; }
  return { status: response.status, data };
}

function expectStatus(result, expected, name) {
  assert.equal(result.status, expected,
    name + ': HTTP ' + result.status + ' ' + JSON.stringify(result.data).slice(0, 500));
  console.log('PASS: ' + name);
  return result.data;
}

async function loginOwner() {
  for (let attempt = 0; attempt < 2; attempt++) {
    const response = await request('/api/auth/login', {
      method: 'POST',
      body: { login: 'owner@example.invalid', password: process.env.CI_OWNER_PASSWORD },
    });
    if (response.status !== 429)
      return expectStatus(response, 200, 'Owner sign in');

    // Prior isolated tests share the backend's 10-request, one-minute auth window.
    if (attempt === 0) await new Promise((resolve) => setTimeout(resolve, 65000));
  }
  throw new Error('Authentication is still rate-limited after the reset window.');
}

let owner = await loginOwner();
const branchId = owner.user.currentBranchId;
const modules = expectStatus(await request('/api/administration/modules', {
  token: owner.accessToken,
}), 200, 'Read module entitlements');

const stockModules = ['PRODUCTS', 'INVENTORY'];
for (const code of stockModules) {
  const module = modules.find((item) => item.code === code);
  assert.ok(module && module.isAllowed, code + ' must be entitled in isolated SQL');
}
expectStatus(await request('/api/administration/modules', {
  method: 'PUT', token: owner.accessToken,
  body: {
    modules: modules.map((item) => ({
      moduleId: item.id,
      isEnabled: stockModules.includes(item.code) ? true : item.isEnabled,
      versionNumber: item.versionNumber,
    })),
  },
}), 200, 'Enable product and inventory modules');

owner = await loginOwner();
const token = owner.accessToken;
const ws = expectStatus(await request('/api/pos/workspace?branchId=' + branchId, {
  token,
}), 200, 'Product-enabled workspace');
assert.ok(ws.enabledModuleCodes.includes('PRODUCTS'));
const date = ws.branch.todayLocalDate;
const cash = ws.paymentMethods.find((item) => item.code === 'CASH');
assert.ok(cash);
if (ws.branch.cashRegisterRequired) {
  const currentRegister = await request('/api/pos/register/current?branchId=' + branchId, { token });
  expectStatus(currentRegister, 200, 'Check owner register for stock sale');
  if (!currentRegister.data) {
    expectStatus(await request('/api/pos/register/open', {
      method: 'POST', token, body: { branchId, openingFloatAmount: 0 },
    }), 200, 'Open owner register for stock sale');
  }
}

const product = expectStatus(await request('/api/products/', {
  method: 'POST', token,
  body: {
    code: 'CLOUDSTOCK', nameEnglish: 'Cloud Stock Shampoo', nameArabic: 'شامبو',
    primaryImageUrl: null, galleryImageUrlsJson: null,
    descriptionEnglish: null, descriptionArabic: null, brand: null,
    unitOfMeasure: 'PCS', costPrice: 1, retailPrice: 5,
    displayOrder: 1, trackStock: true,
  },
}), 201, 'Create tracked product');
assert.ok(product.id > 0);

expectStatus(await request('/api/products/' + product.id + '/branches/' + branchId, {
  method: 'PUT', token,
  body: {
    overridePrice: null, reorderLevel: 2, isAvailableForSale: true,
    isActive: true, versionNumber: null,
  },
}), 200, 'Enable tracked product at branch');

const balancePath = '/api/inventory/balances?branchId=' + branchId +
  '&search=CLOUDSTOCK&page=1&pageSize=10';

async function expectStock(quantity, name) {
  const result = expectStatus(await request(balancePath, { token }), 200, name);
  const balance = result.items.find((item) => item.productId === product.id);
  assert.ok(balance, 'Tracked product missing from branch balances');
  assert.equal(balance.quantityOnHand, quantity, name + ': on-hand stock');
  assert.equal(balance.availableQuantity, quantity, name + ': available stock');
}

await expectStock(0, 'Initial product stock');

expectStatus(await request('/api/inventory/adjustments', {
  method: 'POST', token,
  body: {
    branchId, localBusinessDate: date, transactionType: 'MANUAL_ADJUSTMENT',
    reason: 'Isolated cloud stock seed',
    lines: [{ productId: product.id, quantityDelta: 10, unitCost: 1, notes: null }],
    idempotencyKey: makeKey(),
  },
}), 201, 'Seed 10 stock units in SQL');
await expectStock(10, 'Initial stock adjustment persisted');

const sale = (quantity) => ({
  branchId, customerId: null, guestName: 'Cloud Stock Guest', guestMobile: null,
  appointmentId: null, localBusinessDate: date, notes: 'Stock regression',
  lines: [{
    type: 'PRODUCT', itemId: product.id, quantity, chargedUnitPrice: null,
    priceOverrideReason: null, notes: null, employees: [],
  }],
  discounts: [],
});

async function postSale(quantity) {
  const prepared = sale(quantity);
  const quote = expectStatus(await request('/api/pos/quote', {
    method: 'POST', token, body: { sale: prepared },
  }), 200, 'Quote stock product');
  const amount = quote.totals.grandTotalAmount;
  const result = expectStatus(await request('/api/pos/sales', {
    method: 'POST', token,
    body: {
      sale: prepared,
      payments: [{
        salonPaymentMethodId: cash.salonPaymentMethodId,
        amount, cashTenderedAmount: amount,
        externalReference: null, maskedDisplayData: null,
      }],
      idempotencyKey: makeKey(),
    },
  }), 200, 'Persist product sale');
  return result;
}

const original = await postSale(2);
await expectStock(8, 'Product sale deducts two units');

const returnRequest = {
  invoiceId: original.invoice.id, reason: 'Cloud product restock test',
  lines: [{
    invoiceLineId: original.lines[0].id, quantity: 1,
    restockQuantity: 1, disposition: 'RESTOCK', reason: 'Sale return',
  }],
  refunds: [{
    parentPaymentId: original.payments[0].id,
    salonPaymentMethodId: cash.salonPaymentMethodId,
    amount: original.totals.grandTotalAmount / 2,
    externalReference: null, maskedDisplayData: null,
  }],
  idempotencyKey: makeKey(),
};
expectStatus(await request('/api/pos/returns', {
  method: 'POST', token, body: returnRequest,
}), 200, 'Partial product return with restock');
await expectStock(9, 'Return restores exactly one unit');
expectStatus(await request('/api/pos/returns', {
  method: 'POST', token, body: returnRequest,
}), 200, 'Idempotent product return retry');
await expectStock(9, 'Return retry does not duplicate stock');

const voidSale = await postSale(1);
await expectStock(8, 'Second sale deducts one unit');
const voidRequest = {
  versionNumber: voidSale.invoice.versionNumber,
  reason: 'Cloud tracked-product void test',
  refunds: [{
    parentPaymentId: voidSale.payments[0].id,
    salonPaymentMethodId: cash.salonPaymentMethodId,
    amount: voidSale.payments[0].amount,
    externalReference: null, maskedDisplayData: null,
  }],
  idempotencyKey: makeKey(),
};
const voidPath = '/api/pos/invoices/' + voidSale.invoice.id + '/void';
const voided = expectStatus(await request(voidPath, {
  method: 'POST', token, body: voidRequest,
}), 200, 'Void product invoice');
assert.equal(voided.invoice.status, 'VOIDED');
await expectStock(9, 'Void reverses original sale stock');
expectStatus(await request(voidPath, {
  method: 'POST', token, body: voidRequest,
}), 200, 'Idempotent product void retry');
await expectStock(9, 'Void retry does not duplicate reversal');
console.log('STOCK REGRESSION PASSED: adjustment, sale, partial restock, void and replay.');
