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
  for (let attempt = 0; attempt < 2; attempt++) {
    const response = await request('/api/auth/login', {
      method: 'POST', body: { login: email, password },
    });
    if (response.status !== 429) {
      expectStatus(response, 200, 'Sign in ' + email);
      return response.data;
    }
    if (attempt === 0) await new Promise((resolve) => setTimeout(resolve, 65000));
  }
  throw new Error('Authentication is still rate-limited after the reset window.');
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
let cashierRegisterId = null;
if (workspace.data.branch.cashRegisterRequired) {
  const register = await request('/api/pos/register/open', {
    method: 'POST', token: cashier.accessToken,
    body: { branchId, openingFloatAmount: 20 },
  });
  expectStatus(register, 200, 'Cashier opens register');
  cashierRegisterId = register.data.id;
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

// Previous regression only verified the discounted quote. The actual cashier sale
// must commit its discount and payment to SQL, otherwise the original billing bug
// can return even when an Owner-only financial regression is green.
const discountedCashPayment = {
  salonPaymentMethodId: cash.salonPaymentMethodId,
  amount: allowed.data.totals.grandTotalAmount,
  cashTenderedAmount: allowed.data.totals.grandTotalAmount,
  externalReference: null, maskedDisplayData: null,
};
const discountedCommand = {
  sale: discounted,
  payments: [discountedCashPayment],
  idempotencyKey: key(),
};
const discountedPosted = await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken, body: discountedCommand,
});
expectStatus(discountedPosted, 200, 'Discount-authorized CASHIER posts invoice to SQL');
assert.ok(discountedPosted.data.invoice.id > 0);
assert.equal(discountedPosted.data.totals.discountAmount, 2);
assert.equal(discountedPosted.data.totals.grandTotalAmount, 18);
assert.equal(discountedPosted.data.payments.length, 1);
assert.equal(discountedPosted.data.payments[0].amount, 18);

const discountedReplay = await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken, body: discountedCommand,
});
expectStatus(discountedReplay, 200, 'Cashier discounted sale idempotent retry');
assert.equal(discountedReplay.data.invoice.id, discountedPosted.data.invoice.id,
  'Retry must not create a duplicate cashier invoice');

const discountedReload = await request(
  '/api/pos/invoices/' + discountedPosted.data.invoice.id,
  { token: cashier.accessToken },
);
expectStatus(discountedReload, 200, 'Read cashier discounted invoice back from SQL');
assert.equal(discountedReload.data.invoice.status, 'POSTED');
assert.equal(discountedReload.data.totals.discountAmount, 2);
assert.equal(discountedReload.data.totals.grandTotalAmount, 18);
assert.equal(discountedReload.data.payments[0].amount, 18);

// Split tender must persist both payments for a real discount-authorized cashier.
const noncash = workspace.data.paymentMethods.find((item) =>
  item.code === 'KNET' || item.code === 'CARD');
assert.ok(noncash, 'KNET/CARD method required for cashier split payment');

const splitSale = {
  ...discounted,
  guestName: 'Cashier Split ' + key().slice(0, 12),
};
const splitAmount = allowed.data.totals.grandTotalAmount / 2;
const splitPayments = [
  {
    salonPaymentMethodId: cash.salonPaymentMethodId,
    amount: splitAmount, cashTenderedAmount: splitAmount + 1,
    externalReference: null, maskedDisplayData: null,
  },
  {
    salonPaymentMethodId: noncash.salonPaymentMethodId,
    amount: splitAmount, cashTenderedAmount: null,
    externalReference: 'CASHIER-SPLIT-TEST', maskedDisplayData: '**** 0000',
  },
];
const splitListPath = '/api/pos/invoices?' + new URLSearchParams({
  branchId: String(branchId),
  from: splitSale.localBusinessDate,
  to: splitSale.localBusinessDate,
  search: splitSale.guestName,
  page: '1',
  pageSize: '10',
});
const splitKey = key();
const splitCommand = { sale: splitSale, payments: splitPayments, idempotencyKey: splitKey };

const initialList = await request(splitListPath, { token: cashier.accessToken });
expectStatus(initialList, 200, 'Read cashier split invoice baseline');
assert.equal(initialList.data.totalCount, 0);

expectStatus(await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken,
  body: {
    ...splitCommand,
    payments: [splitPayments[0], { ...splitPayments[1], amount: splitAmount - 1 }],
  },
}), 409, 'Cashier invalid split total rejected');

const rejectedList = await request(splitListPath, { token: cashier.accessToken });
expectStatus(rejectedList, 200, 'Read SQL invoices after rejected split');
assert.equal(rejectedList.data.totalCount, 0,
  'Rejected cashier payment must not create a partial invoice');

const splitPosted = await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken, body: splitCommand,
});
expectStatus(splitPosted, 200, 'Cashier discounted Cash + KNET/Card invoice posted');
assert.equal(splitPosted.data.totals.discountAmount, 2);
assert.equal(splitPosted.data.totals.grandTotalAmount, 18);
assert.equal(splitPosted.data.payments.length, 2);
assert.equal(splitPosted.data.payments.reduce((sum, item) => sum + item.amount, 0), 18);
assert.equal(new Set(splitPosted.data.payments.map((item) => item.paymentNumber)).size, 2);

const splitReload = await request('/api/pos/invoices/' + splitPosted.data.invoice.id, {
  token: cashier.accessToken,
});
expectStatus(splitReload, 200, 'Reload cashier split payments from SQL');
assert.equal(splitReload.data.payments.length, 2);
assert.equal(splitReload.data.totals.discountAmount, 2);
assert.equal(splitReload.data.totals.grandTotalAmount, 18);
assert.deepEqual(
  splitReload.data.payments.map((item) => item.methodCode).sort(),
  splitPayments.map((item, index) => index === 0 ? 'CASH' : noncash.code).sort(),
);
assert.equal(splitReload.data.payments.reduce((sum, item) => sum + item.amount, 0), 18);

const splitReplay = await request('/api/pos/sales', {
  method: 'POST', token: cashier.accessToken, body: splitCommand,
});
expectStatus(splitReplay, 200, 'Cashier split invoice replay');
assert.equal(splitReplay.data.invoice.id, splitPosted.data.invoice.id);
const postedList = await request(splitListPath, { token: cashier.accessToken });
expectStatus(postedList, 200, 'Read cashier split invoice count from SQL');
assert.equal(postedList.data.totalCount, 1, 'Split payment retry must not create a second invoice');

const refundPermission = admin.data.permissions.find((item) => item.code === 'pos.refund');
const voidPermission = admin.data.permissions.find((item) => item.code === 'pos.void');
assert.ok(refundPermission && voidPermission);

const authorized = await request('/api/administration/roles/' + role.id, {
  method: 'PUT', token: owner.accessToken,
  body: {
    name: role.name, description: role.description,
    permissionIds: [...updated.data.permissionIds, refundPermission.id, voidPermission.id],
    versionNumber: updated.data.versionNumber,
  },
});
expectStatus(authorized, 200, 'Grant cashier refund and void permissions');
cashier = await login(email, password);
const authorizedWorkspace = await request('/api/pos/workspace?branchId=' + branchId, {
  token: cashier.accessToken,
});
expectStatus(authorizedWorkspace, 200, 'Refresh cashier permissions');
assert.equal(authorizedWorkspace.data.branch.canRefund, true);
assert.equal(authorizedWorkspace.data.branch.canVoid, true);

function refundFor(invoice) {
  return {
    invoiceId: invoice.invoice.id, reason: 'Authorized cashier return',
    lines: [{
      invoiceLineId: invoice.lines[0].id, quantity: 1,
      restockQuantity: 0, disposition: 'NO_STOCK_EFFECT', reason: 'Cashier regression',
    }],
    refunds: [{
      parentPaymentId: invoice.payments[0].id,
      salonPaymentMethodId: cash.salonPaymentMethodId,
      amount: invoice.payments[0].amount,
      externalReference: null, maskedDisplayData: null,
    }],
    idempotencyKey: key(),
  };
}

function voidFor(invoice) {
  return {
    versionNumber: invoice.invoice.versionNumber,
    reason: 'Authorized cashier void',
    refunds: [{
      parentPaymentId: invoice.payments[0].id,
      salonPaymentMethodId: cash.salonPaymentMethodId,
      amount: invoice.payments[0].amount,
      externalReference: null, maskedDisplayData: null,
    }],
    idempotencyKey: key(),
  };
}

const refundCommand = refundFor(posted.data);
const refunded = await request('/api/pos/returns', {
  method: 'POST', token: cashier.accessToken, body: refundCommand,
});
expectStatus(refunded, 200, 'Cashier refund succeeds after permission grant');
assert.equal(refunded.data.invoice.refundedAmount, payment.amount);
expectStatus(await request('/api/pos/returns', {
  method: 'POST', token: cashier.accessToken, body: refundCommand,
}), 200, 'Authorized cashier refund retry');

async function sellAsCashier() {
  const result = await request('/api/pos/sales', {
    method: 'POST', token: cashier.accessToken,
    body: { sale, payments: [payment], idempotencyKey: key() },
  });
  expectStatus(result, 200, 'Cashier posts new sale for void test');
  return result.data;
}

const voidInvoice = await sellAsCashier();
const voidCommand = voidFor(voidInvoice);
const voidPath = '/api/pos/invoices/' + voidInvoice.invoice.id + '/void';
const voided = await request(voidPath, {
  method: 'POST', token: cashier.accessToken, body: voidCommand,
});
expectStatus(voided, 200, 'Cashier void succeeds after permission grant');
assert.equal(voided.data.invoice.status, 'VOIDED');
assert.equal(voided.data.invoice.refundedAmount, payment.amount);
expectStatus(await request(voidPath, {
  method: 'POST', token: cashier.accessToken, body: voidCommand,
}), 200, 'Authorized cashier void retry');

const protectedInvoice = await sellAsCashier();
const revoked = await request('/api/administration/roles/' + role.id, {
  method: 'PUT', token: owner.accessToken,
  body: {
    name: role.name, description: role.description,
    permissionIds: role.permissionIds,
    versionNumber: authorized.data.versionNumber,
  },
});
expectStatus(revoked, 200, 'Revoke cashier extra permissions');
cashier = await login(email, password);

const revokedWorkspace = await request('/api/pos/workspace?branchId=' + branchId, {
  token: cashier.accessToken,
});
expectStatus(revokedWorkspace, 200, 'Refresh revoked cashier permissions');
assert.equal(revokedWorkspace.data.branch.canApplyDiscount, false);
assert.equal(revokedWorkspace.data.branch.canRefund, false);
assert.equal(revokedWorkspace.data.branch.canVoid, false);
expectStatus(await request('/api/pos/returns', {
  method: 'POST', token: cashier.accessToken, body: refundFor(protectedInvoice),
}), 403, 'Revoked cashier refund rejected');
expectStatus(await request('/api/pos/invoices/' + protectedInvoice.invoice.id + '/void', {
  method: 'POST', token: cashier.accessToken, body: voidFor(protectedInvoice),
}), 403, 'Revoked cashier void rejected');
const unchanged = await request('/api/pos/invoices/' + protectedInvoice.invoice.id, {
  token: owner.accessToken,
});
expectStatus(unchanged, 200, 'Denied operations leave invoice unchanged');
assert.equal(unchanged.data.invoice.status, 'POSTED');
assert.equal(unchanged.data.invoice.refundedAmount, 0);

if (cashierRegisterId !== null) {
  const query = new URLSearchParams({
    date: workspace.data.branch.todayLocalDate, branchId: String(branchId),
  });
  const branchClosing = await request('/api/reports/day-closing?' + query, {
    token: owner.accessToken,
  });
  expectStatus(branchClosing, 200, 'Owner reads combined day closing');
  query.set('registerSessionId', String(cashierRegisterId));
  const cashierClosing = await request('/api/reports/day-closing?' + query, {
    token: owner.accessToken,
  });
  expectStatus(cashierClosing, 200, 'Owner reads cashier register closing');
  assert.equal(cashierClosing.data.cashier, 'Cloud Test Cashier');
  assert.equal(cashierClosing.data.cashReconciliationComplete, false);
  assert.equal(branchClosing.data.sessions.length, 3, 'Branch report includes both owner sessions and cashier session');
  assert.equal(branchClosing.data.cashReconciliationComplete, false, 'Open cashier register keeps branch cash pending');
  const collection = (report) => report.paymentModes.find((row) => row.label === 'Total Collection')?.amount;
  assert.equal(collection(cashierClosing.data), 56, 'Cashier scope excludes owner sales');
  assert.equal(collection(branchClosing.data), 76, 'Branch scope combines owner and cashier sales');
}

console.log('CASHIER ROLE SQL REGRESSION PASSED: denied, granted, refunded, voided, retried and revoked.');

