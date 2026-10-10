// Real SQL financial regression against the disposable GitHub Cloud test DB.
// Run AFTER tests/cloud-api/smoke.mjs on its already-initialized API/database.
import assert from 'node:assert/strict';
import { randomUUID } from 'node:crypto';

if (process.env.CI_ISOLATED_DATABASE !== 'SalonCloudTest' ||
    !process.env.CI_OWNER_PASSWORD || !process.env.CI_API_ORIGIN) {
  throw new Error('Financial tests are restricted to the ephemeral SalonCloudTest database.');
}

const origin = process.env.CI_API_ORIGIN;
async function api(path, { method = 'GET', payload, token } = {}) {
  const response = await fetch(new URL(path, origin), {
    method,
    headers: {
      ...(payload === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(token ? { Authorization: 'Bearer ' + token } : {}),
    },
    body: payload === undefined ? undefined : JSON.stringify(payload),
    signal: AbortSignal.timeout(45000),
  });
  const raw = await response.text();
  let data;
  try { data = JSON.parse(raw); } catch { data = null; }
  return { status: response.status, data };
}

function status(result, expected, name) {
  assert.equal(result.status, expected,
    name + ': expected HTTP ' + expected + ', got ' + result.status +
    ' ' + JSON.stringify(result.data).slice(0, 700));
  console.log('PASS: ' + name + ' (HTTP ' + expected + ')');
}

function money(value, decimals = 3) {
  return Math.round((value + Number.EPSILON) * 10 ** decimals) / 10 ** decimals;
}

function expectMoney(actual, expected, name) {
  assert.equal(money(actual), money(expected), name);
}

async function invoiceReport(invoiceId, date, branchId, token) {
  const query = new URLSearchParams({
    from: date, to: date, branchId: String(branchId), invoiceId: String(invoiceId),
    view: 'details',
  });
  const result = await api('/api/reports/detail/invoice-wise-sales?' + query, { token });
  status(result, 200, 'Invoice-wise report reads persisted SQL invoice');
  return result.data;
}

async function dayClosing(date, branchId, token, registerSessionId = null) {
  const query = new URLSearchParams({ date, branchId: String(branchId) });
  if (registerSessionId !== null) query.set('registerSessionId', String(registerSessionId));
  const result = await api('/api/reports/day-closing?' + query, { token });
  status(result, 200, 'Day closing reads branch financial data');
  return result.data;
}

function amount(rows, label) {
  const row = rows.find((item) => item.label === label);
  assert.ok(row, 'Missing day closing row: ' + label);
  return row.amount;
}

const login = await api('/api/auth/login', {
  method: 'POST',
  payload: { login: 'owner@example.invalid', password: process.env.CI_OWNER_PASSWORD },
});
status(login, 200, 'Owner signs in for financial smoke');
const token = login.data.accessToken;
const branchId = login.data.user.currentBranchId;

const ws = await api('/api/pos/workspace?branchId=' + branchId, { token });
status(ws, 200, 'Financial workspace loads from real SQL');
const workspace = ws.data;
assert.equal(workspace.branch.canCreateSale, true, 'Owner cannot make a sale');
assert.equal(workspace.branch.canApplyDiscount, true, 'Owner must be authorized for discounts');
assert.equal(workspace.branch.canRefund, true, 'Owner must be authorized for refunds');
assert.equal(workspace.branch.canVoid, true, 'Owner must be authorized for voids');
assert.ok(workspace.enabledModuleCodes.includes('SERVICES'), 'SERVICES module must be enabled');
const cash = workspace.paymentMethods.find((payment) => payment.code === 'CASH');
const noncash = workspace.paymentMethods.find((payment) =>
  payment.code === 'KNET' || payment.code === 'CARD');
assert.ok(cash && noncash, 'Cash and KNET/CARD must be available for split-tender regression');

if (workspace.branch.cashRegisterRequired) {
  const register = await api('/api/pos/register/open', {
    method: 'POST', token, payload: { branchId, openingFloatAmount: 20 },
  });
  status(register, 200, 'Open mandatory cash drawer for financial testing');
}

const category = await api('/api/service-categories/', {
  method: 'POST', token,
  payload: {
    code: 'CLDTEST', nameEnglish: 'Cloud Financial Test',
    nameArabic: 'اختبار', displayOrder: 20,
  },
});
status(category, 201, 'Persist service category in SQL');
assert.ok(category.data.id > 0);

const service = await api('/api/services/', {
  method: 'POST', token,
  payload: {
    categoryId: category.data.id, code: 'CLDCUT',
    nameEnglish: 'Cloud Salon Service', nameArabic: 'خدمة',
    imageUrl: null, descriptionEnglish: null, descriptionArabic: null,
    durationMinutes: 20, price: 20, displayOrder: 20, branchIds: [branchId],
  },
});
status(service, 201, 'Persist branch-available test service in SQL');
assert.ok(service.data.id > 0);

// The backend generates the service code from the category, ignoring caller-supplied code.
const catalog = await api('/api/pos/catalog?branchId=' + branchId + '&search=' + encodeURIComponent(service.data.code), { token });
status(catalog, 200, 'POS catalog includes branch-available SQL service');
assert.ok(catalog.data.some((line) => line.id === service.data.id && line.type === 'SERVICE'),
  'Persisted service must appear in POS catalog; returned item codes: ' +
  JSON.stringify(catalog.data.map((line) => ({ id: line.id, type: line.type, code: line.code }))));

function buildSale(discounts = []) {
  return {
    branchId,
    customerId: null,
    guestName: 'Cloud Test Guest',
    guestMobile: null,
    appointmentId: null,
    localBusinessDate: workspace.branch.todayLocalDate,
    notes: 'Disposable SQL financial regression',
    lines: [{
      type: 'SERVICE', itemId: service.data.id, quantity: 1,
      chargedUnitPrice: null, priceOverrideReason: null,
      notes: null, employees: [],
    }],
    discounts,
  };
}

const discountReason = workspace.discountReasons?.[0] || 'PROMOTION';
const discountedSale = buildSale([{
  lineIndex: null, calculationMethod: 'PERCENTAGE', value: 10, reason: discountReason,
}]);

const quote = await api('/api/pos/quote', {
  method: 'POST', token, payload: { sale: discountedSale },
});
status(quote, 200, 'Authorized percentage discount quote');
expectMoney(quote.data.totals.grossAmount, 20, 'Gross must match service price');
expectMoney(quote.data.totals.discountAmount, 2, '10% discount must equal 2 KWD');
expectMoney(quote.data.totals.grandTotalAmount, 18, 'Discounted payable total must equal 18 KWD');

const deniedDiscount = await api('/api/pos/quote', {
  method: 'POST', token,
  payload: { sale: buildSale([{ lineIndex: null, calculationMethod: 'PERCENTAGE', value: 101, reason: discountReason }]) },
});
status(deniedDiscount, 400, 'Over-100% discount rejected');

const noncashAmount = money(quote.data.totals.grandTotalAmount / 2);
const cashAmount = money(quote.data.totals.grandTotalAmount - noncashAmount);
const payments = [
  {
    salonPaymentMethodId: cash.salonPaymentMethodId,
    amount: cashAmount,
    cashTenderedAmount: cashAmount + 2,
    externalReference: null, maskedDisplayData: null,
  },
  {
    salonPaymentMethodId: noncash.salonPaymentMethodId,
    amount: noncashAmount,
    cashTenderedAmount: null,
    externalReference: 'CLOUD-TEST-PAYMENT', maskedDisplayData: '**** 0000',
  },
];
const key = randomUUID();
const command = { sale: discountedSale, payments, idempotencyKey: key };

const invalidSplit = await api('/api/pos/sales', {
  method: 'POST', token,
  payload: {
    ...command, idempotencyKey: randomUUID(),
    payments: payments.map((p, i) => i === 1 ? { ...p, amount: p.amount - 1 } : p),
  },
});
status(invalidSplit, 409, 'Split payments must exactly match quoted total');

const created = await api('/api/pos/sales', { method: 'POST', token, payload: command });
status(created, 200, 'Post authorized discounted split-tender invoice to real SQL');
assert.ok(created.data.invoice.id > 0, 'Invoice missing persisted BIGINT identity');
assert.equal(created.data.payments.length, 2, 'Two split payments must persist');
expectMoney(created.data.totals.grandTotalAmount, 18, 'Persisted total must match quote');
const saleReport = await invoiceReport(created.data.invoice.id, workspace.branch.todayLocalDate, branchId, token);
assert.equal(saleReport.totalCount, 1, 'Posted sale must appear exactly once in invoice report');
assert.equal(saleReport.rows[0].key, String(created.data.invoice.id));
expectMoney(saleReport.rows[0].value, 18, 'Posted invoice report net amount');
expectMoney(saleReport.rows[0].secondaryValue, 0, 'Posted invoice report refunded amount');
const postedClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token);
expectMoney(amount(postedClosing.salesSummary, 'Gross Sales'), 20, 'Closing gross sales');
expectMoney(amount(postedClosing.salesSummary, 'Discount'), -2, 'Closing discounts');
expectMoney(amount(postedClosing.paymentModes, 'Total Collection'), 18, 'Closing payments');
assert.equal(postedClosing.employeeServiceSummary.length, 1, 'Closing has one employee-service row');
const employeeService = postedClosing.employeeServiceSummary[0];
assert.equal(employeeService.employee, 'Not assigned');
assert.equal(employeeService.serviceName, 'Cloud Salon Service');
assert.equal(employeeService.numberOfServices, 1);
expectMoney(employeeService.quantity, 1, 'Closing service quantity');
expectMoney(employeeService.grossAmount, 20, 'Closing employee-service gross');
expectMoney(employeeService.discount, 2, 'Closing employee-service discount');
expectMoney(employeeService.netAmount, 18, 'Closing employee-service net');
assert.equal(postedClosing.serviceCategorySummary.length, 1, 'Closing has one service category');
assert.equal(postedClosing.serviceCategorySummary[0].category, 'Cloud Financial Test');
expectMoney(postedClosing.serviceCategorySummary[0].amount, 18, 'Closing category net');
assert.equal(postedClosing.invoiceSummary.totalInvoices, 1, 'Closing invoice count');
assert.equal(postedClosing.invoiceSummary.paidInvoices, 1, 'Closing paid invoice count');
expectMoney(amount(postedClosing.finalClosing, 'Net Sales'), 18, 'Final closing net sale');
if (process.platform === 'win32') {
  const printQuery = new URLSearchParams({
    from: workspace.branch.todayLocalDate, to: workspace.branch.todayLocalDate,
    branchId: String(branchId), view: 'summary', language: 'en',
  });
  const dailyPdf = await fetch(new URL('/api/reports/print/daily-sales?' + printQuery, origin), {
    headers: { Authorization: 'Bearer ' + token },
    signal: AbortSignal.timeout(45000),
  });
  assert.equal(dailyPdf.status, 200, 'Daily sales PDF renders for owner');
  assert.match(dailyPdf.headers.get('content-type') ?? '', /application\/pdf/);
  assert.equal(Buffer.from(await dailyPdf.arrayBuffer()).subarray(0, 4).toString(), '%PDF');
  for (const reportKey of [
    'daily-sales-summary', 'monthly-sales-summary',
    'service-sales-report', 'top-selling-services',
  ]) {
    const aliasQuery = new URLSearchParams({
      from: workspace.branch.todayLocalDate, to: workspace.branch.todayLocalDate,
      branchId: String(branchId), view: 'summary', language: 'en',
    });
    const aliasPdf = await fetch(new URL('/api/reports/print/' + reportKey + '?' + aliasQuery, origin), {
      headers: { Authorization: 'Bearer ' + token },
      signal: AbortSignal.timeout(45000),
    });
    assert.equal(aliasPdf.status, 200, reportKey + ' PDF renders for owner');
    assert.equal(Buffer.from(await aliasPdf.arrayBuffer()).subarray(0, 4).toString(), '%PDF');
  }
  const closingPdfQuery = new URLSearchParams({
    date: workspace.branch.todayLocalDate, branchId: String(branchId),
  });
  const closingPdf = await fetch(new URL('/api/reports/day-closing/pdf?' + closingPdfQuery, origin), {
    headers: { Authorization: 'Bearer ' + token },
    signal: AbortSignal.timeout(45000),
  });
  assert.equal(closingPdf.status, 200, 'Day closing RDLC PDF renders for owner');
  assert.match(closingPdf.headers.get('content-type') ?? '', /application\/pdf/);
  assert.equal(Buffer.from(await closingPdf.arrayBuffer()).subarray(0, 4).toString(), '%PDF');
} else {
  console.log('SKIP: RDLC PDF rendering requires Windows; Windows RDLC workflow verifies it.');
}

const replay = await api('/api/pos/sales', { method: 'POST', token, payload: command });
status(replay, 200, 'Retrying same idempotency key succeeds safely');
assert.equal(replay.data.invoice.id, created.data.invoice.id, 'Idempotent retry must not create another invoice');

const conflict = await api('/api/pos/sales', {
  method: 'POST', token,
  payload: { ...command, sale: { ...discountedSale, guestName: 'Different Customer' } },
});
status(conflict, 409, 'Idempotency key cannot be reused for different invoice');

const invoice = await api('/api/pos/invoices/' + created.data.invoice.id, { token });
status(invoice, 200, 'Read persisted discounted invoice by ID');
assert.equal(invoice.data.payments.length, 2);
expectMoney(invoice.data.totals.discountAmount, 2, 'Discount survives SQL reload');

const line = invoice.data.lines[0];
assert.ok(line.id > 0 && line.returnableQuantity >= 1, 'Returnable persisted service line not found');
const refunds = invoice.data.payments.map((p) => ({
  parentPaymentId: p.id, salonPaymentMethodId: p.salonPaymentMethodId,
  amount: p.amount,
  externalReference: p.methodCode === 'CASH' ? null : 'CLOUD-REFUND-TEST',
  maskedDisplayData: null,
}));

const retCmd = {
  invoiceId: invoice.data.invoice.id,
  reason: 'Cloud test complete service return',
  lines: [{
    invoiceLineId: line.id, quantity: 1, restockQuantity: 0,
    disposition: 'NO_STOCK_EFFECT', reason: 'Cloud test only',
  }],
  refunds,
  idempotencyKey: randomUUID(),
};

const returned = await api('/api/pos/returns', { method: 'POST', token, payload: retCmd });
status(returned, 200, 'Post full service return and split refund to SQL');
expectMoney(returned.data.invoice.refundedAmount, 18, 'Full refund total');
const refundReport = await invoiceReport(created.data.invoice.id, workspace.branch.todayLocalDate, branchId, token);
assert.equal(refundReport.totalCount, 1, 'Returned invoice must remain visible in invoice report');
expectMoney(refundReport.rows[0].value, 0, 'Full return clears invoice report net amount');
expectMoney(refundReport.rows[0].secondaryValue, 18, 'Invoice report shows full refunded amount');
const returnedClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token);
expectMoney(amount(returnedClosing.salesSummary, 'Refund / Return'), -18, 'Closing return');
expectMoney(amount(returnedClosing.paymentModes, 'Total Collection'), 0, 'Closing collection after refund');
assert.equal(returnedClosing.invoiceSummary.refundInvoices, 1, 'Closing refunded invoice count');
expectMoney(amount(returnedClosing.finalClosing, 'Net Sales'), 0, 'Final closing net after refund');
expectMoney(amount(returnedClosing.finalClosing, 'Total Collection'), 0, 'Final closing collection after refund');
const retriedReturn = await api('/api/pos/returns', { method: 'POST', token, payload: retCmd });
status(retriedReturn, 200, 'Return idempotency retry');
assert.equal(retriedReturn.data.invoice.id, returned.data.invoice.id);

const cleanSale = buildSale();
const cleanQuote = await api('/api/pos/quote', {
  method: 'POST', token, payload: { sale: cleanSale },
});
status(cleanQuote, 200, 'Undiscounted quote before void');
const cleanCommand = {
  sale: cleanSale,
  payments: [{
    salonPaymentMethodId: cash.salonPaymentMethodId,
    amount: cleanQuote.data.totals.grandTotalAmount,
    cashTenderedAmount: cleanQuote.data.totals.grandTotalAmount,
    externalReference: null, maskedDisplayData: null,
  }],
  idempotencyKey: randomUUID(),
};
const cleanPosted = await api('/api/pos/sales', {
  method: 'POST', token, payload: cleanCommand,
});
status(cleanPosted, 200, 'Post separate full-cash invoice for void test');
const prior = cleanPosted.data;
const voidCommand = {
  versionNumber: prior.invoice.versionNumber,
  reason: 'Disposable financial regression void',
  refunds: [{
    parentPaymentId: prior.payments[0].id,
    salonPaymentMethodId: prior.payments[0].salonPaymentMethodId,
    amount: prior.payments[0].amount,
    externalReference: null, maskedDisplayData: null,
  }],
  idempotencyKey: randomUUID(),
};
const voidPath = '/api/pos/invoices/' + prior.invoice.id + '/void';
const voided = await api(voidPath, { method: 'POST', token, payload: voidCommand });
status(voided, 200, 'Void second invoice and reverse its cash payment');
assert.equal(voided.data.invoice.status, 'VOIDED');
expectMoney(voided.data.invoice.refundedAmount, prior.invoice.grandTotalAmount, 'Void refund amount');
const voidReport = await invoiceReport(prior.invoice.id, workspace.branch.todayLocalDate, branchId, token);
assert.equal(voidReport.totalCount, 0, 'Voided invoice must not appear in posted invoice report');
const voidReplay = await api(voidPath, { method: 'POST', token, payload: voidCommand });
status(voidReplay, 200, 'Void idempotency retry');
assert.equal(voidReplay.data.invoice.id, prior.invoice.id);
if (workspace.branch.cashRegisterRequired) {
  const firstRegister = await api('/api/pos/register/current?branchId=' + branchId, { token });
  status(firstRegister, 200, 'Read first register session');
  assert.ok(firstRegister.data.id > 0);
  const firstClose = await api('/api/pos/register/close', {
    method: 'POST', token, payload: { branchId, declaredCashAmount: 20 },
  });
  status(firstClose, 200, 'Close first register after sale, refund and void');
  expectMoney(firstClose.data.expectedCashAmount, 20, 'First register cash reconciles');

  const secondRegister = await api('/api/pos/register/open', {
    method: 'POST', token, payload: { branchId, openingFloatAmount: 5 },
  });
  status(secondRegister, 200, 'Open second register session for same cashier');
  const secondSale = await api('/api/pos/sales', {
    method: 'POST', token,
    payload: { ...cleanCommand, idempotencyKey: randomUUID() },
  });
  status(secondSale, 200, 'Post cash sale in second register');
  const openClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token, secondRegister.data.id);
  assert.equal(openClosing.cashReconciliationComplete, false, 'Open register has pending cash count');
  expectMoney(amount(openClosing.salesSummary, 'Net Sales'), 20, 'Second session sale before close');

  const secondClose = await api('/api/pos/register/close', {
    method: 'POST', token, payload: { branchId, declaredCashAmount: 25 },
  });
  status(secondClose, 200, 'Close second register session');
  expectMoney(secondClose.data.expectedCashAmount, 25, 'Second register cash reconciles');
  const firstClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token, firstRegister.data.id);
  const secondClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token, secondRegister.data.id);
  const branchClosing = await dayClosing(workspace.branch.todayLocalDate, branchId, token);
  assert.equal(branchClosing.sessions.length, 2, 'Branch report lists both register sessions');
  assert.equal(firstClosing.cashReconciliationComplete, true);
  assert.equal(secondClosing.cashReconciliationComplete, true);
  expectMoney(amount(firstClosing.paymentModes, 'Total Collection'), 0, 'First session refunded collection');
  expectMoney(amount(secondClosing.paymentModes, 'Total Collection'), 20, 'Second session collection');
  expectMoney(amount(branchClosing.paymentModes, 'Total Collection'), 20, 'Branch sum of sessions');
  expectMoney(amount(firstClosing.cashReconciliation, 'Opening Cash'), 20, 'First opening float');
  expectMoney(amount(secondClosing.cashReconciliation, 'Opening Cash'), 5, 'Second opening float');
  expectMoney(amount(branchClosing.cashReconciliation, 'Expected Cash'), 45, 'Branch combined expected cash');
}
console.log('FINANCIAL SQL REGRESSION PASSED: discounts, split payments, posted invoice, idempotency, returns/refunds, void, invoice report reconciliation.');
