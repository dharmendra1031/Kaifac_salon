// Real cashier authorization regression on the disposable cloud SQL database.
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';

if (process.env.CI_ISOLATED_DATABASE !== 'SalonCloudTest' ||
    process.env.CI_API_ORIGIN !== 'http://127.0.0.1:5089' ||
    !process.env.CI_OWNER_PASSWORD) {
  throw new Error('Cashier tests require the isolated cloud SQL API.');
}

const origin = process.env.CI_API_ORIGIN;
const key = () => randomBytes(20).toString('hex');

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
    name + ': got ' + result.status + ' ' + JSON.stringify(result.data).slice(0, 500));
  console.log('PASS: ' + name);
}

async function login(email, password) {
  const response = await request('/api/auth/login', {
    method: 'POST', body: { login: email, password },
  });
  expectStatus(response, 200, 'Sign in ' + email);
  return response.data;
}

const owner = await login('owner@example.invalid', process.env.CI_OWNER_PASSWORD);
const branchId = owner.user.currentBranchId;
const admin = await request('/api/administration/overview', { token: owner.accessToken });
expectStatus(admin, 200, 'Read cashiers and permission catalog');

const role = admin.data.roles.find((item) => item.code === 'CASHIER');
const discountPermission = admin.data.permissions.find((item) => item.code === 'pos.apply_discount');
assert.ok(role && discountPermission);
assert.ok(!role.permissionIds.includes(discountPermission.id), 'Starter CASHIER role must deny discount');

const email = 'cashier@example.invalid';
const password = process.env.CI_OWNER_PASSWORD + 'C';
const created = await request('/api/administration/users', {
  method: 'POST', token: owner.accessToken,
  body: {
    fullName: 'Cloud Test Cashier', email, password, phone: null,
    avatarUrl: null, userType: 'RECEPTIONIST', employeeId: null,
    branches: [{ branchId, isDefault: true }],
    roles: [{ roleId: role.id, scopeType: 'BRANCH', branchId }],
  },
});
expectStatus(created, 201, 'Create branch-scoped cashier in SQL');
assert.ok(created.data.id > 0);

let cashier = await login(email, password);
const workspace = await request('/api/pos/workspace?branchId=' + branchId, { token: cashier.accessToken });
expectStatus(workspace, 200, 'Cashier workspace');
assert.equal(workspace.data.branch.canCreateSale, true);
assert.equal(workspace.data.branch.canApplyDiscount, false);
assert.equal(workspace.data.branch.canRefund, false);
assert.equal(workspace.data.branch.canVoid, false);

const catalog = await request('/api/pos/catalog?branchId=' + branchId + '&search=Cloud%20Salon%20Service', { token: cashier.accessToken });
expectStatus(catalog, 200, 'Read SQL-backed service');
const service = catalog.data.find((item) => item.type === 'SERVICE' && item.nameEnglish === 'Cloud Salon Service');
assert.ok(service, 'Financial smoke service is required before cashier checks');

const sale = {
  branchId, customerId: null, guestName: 'Cashier Test Guest', guestMobile: null,
  appointmentId: null, localBusinessDate: workspace.data.branch.todayLocalDate,
  notes: 'Isolated cashier permission regression',
  lines: [{
    type: 'SERVICE', itemId: service.id, quantity: 1, chargedUnitPrice: null,
    priceOverrideReason: null, notes: null, employees: [],
  }],
  discounts: [],
};
const discounted = {
  ...sale, discounts: [{
    lineIndex: null, calculationMethod: 'PERCENTAGE', value: 10,
    reason: workspace.data.discountReasons[0] || 'PROMOTION',
  }],
};

expectStatus(await request('/api/pos/quote', {
  method: 'POST', token: cashier.accessToken, body: { sale: discounted },
}), 403, 'Cashier discount denied without permission');

const quote = await request('/api/pos/quote', {
  method: 'POST', token: cashier.accessToken, body: { sale },
});
expectStatus(quote, 200, 'Cashier can quote ordinary sale');

const cash = workspace.data.paymentMethods.find((item) => item.code === 'CASH');
assert.ok(cash);
if (workspace.data.branch.cashRegisterRequired) {
  expectStatus(await request('/api/pos/register/open', {
    method: 'POST', token: cashier.accessToken,
    body: { branchId, openingFloatAmount: 20 },
  }), 200, 'Cashier opens register');
}
const payment = {
  salonPaymentMethodId: cash.salonPaymentMethodId, amount: quote.data.totals.grandTotalAmount,
  cashTenderedAmount: quote.data.totals.grandTotalAmount,
  externalReference: null, maskedDisplayData: null,
};
const posted = await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken,
  body: { sale, payments: [payment], idempotencyKey: key() },
});
expectStatus(posted, 200, 'Cashier posts ordinary sale');
assert.ok(posted.data.invoice.id > 0);

expectStatus(await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken,
  body: { sale: discounted, payments: [payment], idempotencyKey: key() },
}), 403, 'Direct discounted posting denied');

expectStatus(await request('/api/pos/returns', {
  method: 'POST', token: cashier.accessToken,
  body: {
    invoiceId: posted.data.invoice.id, reason: 'Permission check',
    lines: [{ invoiceLineId: posted.data.lines[0].id, quantity: 1,
      restockQuantity: 0, disposition: 'NO_STOCK_EFFECT', reason: 'Permission check' }],
    refunds: [{ parentPaymentId: posted.data.payments[0].id,
      salonPaymentMethodId: cash.salonPaymentMethodId, amount: payment.amount,
      externalReference: null, maskedDisplayData: null }],
    idempotencyKey: key(),
  },
}), 403, 'Cashier refund denied');

expectStatus(await request('/api/pos/invoices/' + posted.data.invoice.id + '/void', {
  method: 'POST', token: cashier.accessToken,
  body: {
    versionNumber: posted.data.invoice.versionNumber, reason: 'Permission check',
    refunds: [{ parentPaymentId: posted.data.payments[0].id,
      salonPaymentMethodId: cash.salonPaymentMethodId, amount: payment.amount,
      externalReference: null, maskedDisplayData: null }],
    idempotencyKey: key(),
  },
}), 403, 'Cashier void denied');

const updated = await request('/api/administration/roles/' + role.id, {
  method: 'PUT', token: owner.accessToken,
  body: {
    name: role.name, description: role.description,
    permissionIds: [...role.permissionIds, discountPermission.id],
    versionNumber: role.versionNumber,
  },
});
expectStatus(updated, 200, 'Grant discount permission');

cashier = await login(email, password);
const allowed = await request('/api/pos/quote', {
  method: 'POST', token: cashier.accessToken, body: { sale: discounted },
});
expectStatus(allowed, 200, 'Cashier discount granted');
assert.equal(allowed.data.totals.discountAmount, 2);
assert.equal(allowed.data.totals.grandTotalAmount, 18);
console.log('CASHIER ROLE SQL REGRESSION PASSED');
