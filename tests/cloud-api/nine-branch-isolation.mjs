// Nine-branch POS isolation against disposable SQL only. Never uses live salon data.
// Runs after financial, cashier and product-stock regressions.
import assert from 'node:assert/strict';
import { randomBytes } from 'node:crypto';

if (process.env.CI_ISOLATED_DATABASE !== 'SalonCloudTest' ||
    process.env.CI_API_ORIGIN !== 'http://127.0.0.1:5089' ||
    !process.env.CI_OWNER_PASSWORD) {
  throw new Error('Branch isolation requires the disposable cloud SQL API.');
}

const origin = process.env.CI_API_ORIGIN;
const key = () => randomBytes(20).toString('hex');

async function api(path, { token, method = 'GET', body } = {}) {
  const response = await fetch(new URL(path, origin), {
    method,
    headers: {
      ...(token ? { Authorization: 'Bearer ' + token } : {}),
      ...(body === undefined ? {} : { 'Content-Type': 'application/json' }),
    },
    body: body === undefined ? undefined : JSON.stringify(body),
    signal: AbortSignal.timeout(45000),
  });
  const raw = await response.text();
  let data;
  try { data = JSON.parse(raw); } catch { data = null; }
  return { status: response.status, data };
}

function expectStatus(result, status, message) {
  assert.equal(result.status, status,
    message + ': HTTP ' + result.status + ' ' + JSON.stringify(result.data).slice(0, 550));
  return result.data;
}

async function login(email, password) {
  for (let attempt = 0; attempt < 3; attempt++) {
    const response = await api('/api/auth/login', {
      method: 'POST', body: { login: email, password },
    });
    if (response.status !== 429)
      return expectStatus(response, 200, 'Sign in ' + email);
    if (attempt < 2) await new Promise((resolve) => setTimeout(resolve, 65000));
  }
  throw new Error('Authentication rate limit did not clear.');
}

let owner = await login('owner@example.invalid', process.env.CI_OWNER_PASSWORD);
const modules = expectStatus(await api('/api/administration/modules', {
  token: owner.accessToken,
}), 200, 'Read isolated module configuration');
const multiBranch = modules.find((item) => item.code === 'MULTI_BRANCH');
assert.ok(multiBranch?.isAllowed, 'MULTI_BRANCH must be entitled for the nine-branch test');
if (!multiBranch.isEnabled) {
  expectStatus(await api('/api/administration/modules', {
    method: 'PUT', token: owner.accessToken,
    body: {
      modules: modules.map((item) => ({
        moduleId: item.id,
        isEnabled: item.code === 'MULTI_BRANCH' ? true : item.isEnabled,
        versionNumber: item.versionNumber,
      })),
    },
  }), 200, 'Enable entitled MULTI_BRANCH module in disposable SQL');
  owner = await login('owner@example.invalid', process.env.CI_OWNER_PASSWORD);
}
assert.ok(owner.user.permissions.includes('branches.manage'),
  'Multi-branch management permission must be active');
const ownerToken = owner.accessToken;
const ownerBranchId = owner.user.currentBranchId;
const branchIds = [ownerBranchId];

for (let index = 2; index <= 9; index++) {
  const result = expectStatus(await api('/api/administration/branches', {
    method: 'POST', token: ownerToken,
    body: {
      code: 'CLOUD' + String(index).padStart(2, '0'),
      name: 'Isolated Branch ' + index, posNo: index,
      coverImageUrl: null, galleryImageUrlsJson: null, phone: null,
      email: null, addressLine1: 'Cloud Test', addressLine2: null,
      locality: 'Kuwait City', administrativeArea: 'Capital',
      postalCode: null, timeZoneId: 'Asia/Kuwait',
    },
  }), 201, 'Create branch ' + index);
  assert.ok(result.id > 0);
  branchIds.push(result.id);
}
assert.equal(new Set(branchIds).size, 9);

const admin = expectStatus(await api('/api/administration/overview', {
  token: ownerToken,
}), 200, 'Nine-branch admin overview');
assert.equal(admin.branches.filter((row) => branchIds.includes(row.id)).length, 9);

const cashierRole = admin.roles.find((row) => row.code === 'CASHIER');
const refund = admin.permissions.find((row) => row.code === 'pos.refund');
const voidPermission = admin.permissions.find((row) => row.code === 'pos.void');
assert.ok(cashierRole && refund && voidPermission);
const grant = expectStatus(await api('/api/administration/roles/' + cashierRole.id, {
  method: 'PUT', token: ownerToken,
  body: {
    name: cashierRole.name, description: cashierRole.description,
    permissionIds: [...new Set([...cashierRole.permissionIds, refund.id, voidPermission.id])],
    versionNumber: cashierRole.versionNumber,
  },
}), 200, 'Grant cashier financial permissions for branch isolation');

const category = expectStatus(await api('/api/service-categories/', {
  method: 'POST', token: ownerToken,
  body: {
    code: 'NINEQA', nameEnglish: 'Nine Branch SQL', nameArabic: 'فروع',
    displayOrder: 30,
  },
}), 201, 'Create branch test category');

const service = expectStatus(await api('/api/services/', {
  method: 'POST', token: ownerToken,
  body: {
    categoryId: category.id, code: 'NINESERVICE',
    nameEnglish: 'Nine Branch Service', nameArabic: 'خدمة تسعة فروع',
    imageUrl: null, descriptionEnglish: null, descriptionArabic: null,
    durationMinutes: 15, price: 5, displayOrder: 30, branchIds,
    branchPrices: [{ branchId: branchIds[1], price: 7 }],
  },
}), 201, 'Create nine-branch test service');

const branchOnlyService = expectStatus(await api('/api/services/', {
  method: 'POST', token: ownerToken,
  body: {
    categoryId: category.id, code: 'EXCLUSIVE',
    nameEnglish: 'Exclusive Branch Service', nameArabic: 'خدمة فرع واحد',
    imageUrl: null, descriptionEnglish: null, descriptionArabic: null,
    durationMinutes: 15, price: 9, displayOrder: 31,
    branchIds: [ownerBranchId], branchPrices: [],
  },
}), 201, 'Create service assigned only to the first branch');

function sale(branchId, date) {
  return {
    branchId, customerId: null, guestName: 'Isolated Branch Guest',
    guestMobile: null, appointmentId: null, localBusinessDate: date,
    notes: 'Nine-branch permission test',
    lines: [{
      type: 'SERVICE', itemId: service.id, quantity: 1,
      chargedUnitPrice: null, priceOverrideReason: null, notes: null, employees: [],
    }],
    discounts: [],
  };
}

const invoices = [];
for (const branchId of branchIds) {
  const switched = expectStatus(await api('/api/auth/switch-branch', {
    method: 'POST', token: ownerToken, body: { branchId },
  }), 200, 'Owner switches into branch ' + branchId);
  assert.equal(switched.user.currentBranchId, branchId);
  const token = switched.accessToken;
  const ws = expectStatus(await api('/api/pos/workspace?branchId=' + branchId, {
    token,
  }), 200, 'Owner workspace ' + branchId);
  const cash = ws.paymentMethods.find((method) => method.code === 'CASH');
  assert.ok(cash, 'CASH method missing in branch ' + branchId);
  if (ws.branch.cashRegisterRequired) {
    const current = expectStatus(await api('/api/pos/register/current?branchId=' + branchId, {
      token,
    }), 200, 'Owner reads current cash drawer');
    if (!current)
      expectStatus(await api('/api/pos/register/open', {
        method: 'POST', token, body: { branchId, openingFloatAmount: 20 },
      }), 200, 'Owner opens cash drawer for branch ' + branchId);
  }

  const expectedPrice = branchId === branchIds[1] ? 7 : 5;
  const list = expectStatus(await api('/api/services?branchId=' + branchId, {
    token,
  }), 200, 'Service Master in branch ' + branchId);
  const master = list.items.find((item) => item.id === service.id);
  assert.ok(master, 'Shared service missing in Service Master');
  assert.equal(master.branchPrices.find((item) => item.branchId === branchId)?.price ?? master.price,
    expectedPrice, 'Service Master effective branch price');
  assert.equal(list.items.some((item) => item.id === branchOnlyService.id), branchId === ownerBranchId,
    'Service Master exposed service outside assigned branch');

  const catalog = expectStatus(await api('/api/pos/catalog?branchId=' + branchId, {
    token,
  }), 200, 'POS catalog in branch ' + branchId);
  const posService = catalog.find((item) => item.type === 'SERVICE' && item.id === service.id);
  assert.ok(posService, 'Shared service missing from POS catalog');
  assert.equal(posService.unitPrice, expectedPrice, 'POS catalog effective branch price');

  const editor = expectStatus(await api('/api/appointments/editor-options?branchId=' + branchId +
    '&date=' + ws.branch.todayLocalDate, { token }), 200, 'Appointment service options');
  const appointmentService = editor.services.find((item) => item.id === service.id);
  assert.ok(appointmentService, 'Shared service missing from Appointment Editor');
  assert.equal(appointmentService.effectivePrice, expectedPrice, 'Appointment effective branch price');
  assert.equal(editor.services.some((item) => item.id === branchOnlyService.id),
    branchId === ownerBranchId, 'Appointment Editor exposed another branch service');

  const draft = sale(branchId, ws.branch.todayLocalDate);
  const quote = expectStatus(await api('/api/pos/quote', {
    method: 'POST', token, body: { sale: draft },
  }), 200, 'Quote in branch ' + branchId);
  assert.equal(quote.totals.grandTotalAmount, expectedPrice);
  assert.equal(quote.lines[0].unitPrice, expectedPrice);
  const invoice = expectStatus(await api('/api/pos/sales', {
    method: 'POST', token,
    body: {
      sale: draft,
      payments: [{
        salonPaymentMethodId: cash.salonPaymentMethodId,
        amount: expectedPrice, cashTenderedAmount: expectedPrice,
        externalReference: null, maskedDisplayData: null,
      }],
      idempotencyKey: key(),
    },
  }), 200, 'Post invoice in branch ' + branchId);
  assert.ok(invoice.invoice.id > 0);
  assert.equal(invoice.invoice.branchId, branchId);
  invoices.push({ branchId, invoice, sale: draft, methodId: cash.salonPaymentMethodId });
}
console.log('PASS: Nine isolated branches, nine persisted SQL invoices');

function returnBody(target) {
  return {
    invoiceId: target.invoice.invoice.id, reason: 'Cross-branch access check',
    lines: [{
      invoiceLineId: target.invoice.lines[0].id, quantity: 1,
      restockQuantity: 0, disposition: 'NO_STOCK_EFFECT',
      reason: 'Unauthorized branch',
    }],
    refunds: [{
      parentPaymentId: target.invoice.payments[0].id,
      salonPaymentMethodId: target.methodId,
      amount: target.invoice.payments[0].amount,
      externalReference: null, maskedDisplayData: null,
    }],
    idempotencyKey: key(),
  };
}

function voidBody(target) {
  return {
    versionNumber: target.invoice.invoice.versionNumber,
    reason: 'Cross-branch access check',
    refunds: [{
      parentPaymentId: target.invoice.payments[0].id,
      salonPaymentMethodId: target.methodId,
      amount: target.invoice.payments[0].amount,
      externalReference: null, maskedDisplayData: null,
    }],
    idempotencyKey: key(),
  };
}

let denied = 0;
function expectDenied(result, label) {
  assert.ok(result.status === 403 || result.status === 404,
    label + ': cross-branch access returned HTTP ' + result.status +
    ' ' + JSON.stringify(result.data).slice(0, 350));
  denied += 1;
}

for (let i = 0; i < invoices.length; i++) {
  const home = invoices[i];
  const email = 'branchcashier' + (i + 1) + '@example.invalid';
  const password = process.env.CI_OWNER_PASSWORD + 'B' + (i + 1);
  expectStatus(await api('/api/administration/users', {
    method: 'POST', token: ownerToken,
    body: {
      fullName: 'Branch Cashier ' + (i + 1), avatarUrl: null,
      email, phone: null, userType: 'RECEPTIONIST', password, employeeId: null,
      branches: [{ branchId: home.branchId, isDefault: true }],
      roles: [{ roleId: cashierRole.id, scopeType: 'BRANCH', branchId: home.branchId }],
    },
  }), 201, 'Create scoped cashier ' + (i + 1));

  const staff = await login(email, password);
  assert.equal(staff.user.currentBranchId, home.branchId);
  assert.ok(staff.user.permissions.includes('pos.refund'));
  assert.ok(staff.user.permissions.includes('pos.void'));

  expectStatus(await api('/api/pos/workspace?branchId=' + home.branchId, {
    token: staff.accessToken,
  }), 200, 'Own-branch workspace');
  expectStatus(await api('/api/pos/invoices/' + home.invoice.invoice.id, {
    token: staff.accessToken,
  }), 200, 'Own-branch invoice readable');

  const dates = '?from=' + home.sale.localBusinessDate +
    '&to=' + home.sale.localBusinessDate;
  const scopedList = expectStatus(await api('/api/pos/invoices' + dates, {
    token: staff.accessToken,
  }), 200, 'Unfiltered scoped invoice list');
  assert.ok(scopedList.items.some((item) => item.id === home.invoice.invoice.id));
  assert.ok(scopedList.items.every((item) => item.branchId === home.branchId),
    'Unfiltered invoice list leaked another branch');

  // Every cashier must be unable to read or financially modify the other eight branches.
  for (let j = 0; j < invoices.length; j++) {
    if (j === i) continue;
    const foreign = invoices[j];
    const token = staff.accessToken;
    expectDenied(await api('/api/pos/workspace?branchId=' + foreign.branchId, { token }),
      'Foreign workspace');
    expectDenied(await api('/api/pos/catalog?branchId=' + foreign.branchId, { token }),
      'Foreign catalog');
    expectDenied(await api('/api/pos/held-bills?branchId=' + foreign.branchId, { token }),
      'Foreign held bills');
    expectDenied(await api('/api/pos/invoices' + dates + '&branchId=' + foreign.branchId, { token }),
      'Foreign invoice list');
    expectDenied(await api('/api/pos/invoices/' + foreign.invoice.invoice.id, { token }),
      'Foreign invoice detail');
    expectDenied(await api('/api/pos/invoices/' + foreign.invoice.invoice.id + '/report', { token }),
      'Foreign invoice print');
    expectDenied(await api('/api/pos/quote', {
      method: 'POST', token, body: { sale: foreign.sale },
    }), 'Foreign quote');
    expectDenied(await api('/api/pos/sales', {
      method: 'POST', token,
      body: {
        sale: foreign.sale,
        payments: [{
          salonPaymentMethodId: foreign.methodId,
          amount: 5, cashTenderedAmount: 5,
          externalReference: null, maskedDisplayData: null,
        }],
        idempotencyKey: key(),
      },
    }), 'Foreign sale');
    expectDenied(await api('/api/pos/returns', {
      method: 'POST', token, body: returnBody(foreign),
    }), 'Foreign refund');
    expectDenied(await api('/api/pos/invoices/' + foreign.invoice.invoice.id + '/void', {
      method: 'POST', token, body: voidBody(foreign),
    }), 'Foreign void');
    expectDenied(await api('/api/auth/switch-branch', {
      method: 'POST', token, body: { branchId: foreign.branchId },
    }), 'Foreign branch switch');
  }
  console.log('PASS: Branch cashier ' + (i + 1) + ' denied all eight foreign branches');
}

for (const entry of invoices) {
  const invoice = expectStatus(await api('/api/pos/invoices/' + entry.invoice.invoice.id, {
    token: ownerToken,
  }), 200, 'Owner verifies invoice unchanged');
  assert.equal(invoice.invoice.status, 'POSTED');
  assert.equal(invoice.invoice.refundedAmount, 0);
}

console.log('NINE-BRANCH SQL POS ISOLATION PASSED: ' + denied +
  ' foreign-branch denials and nine unchanged invoices. Extended endpoint/UAT coverage pending.');
