import { createHmac, randomBytes } from 'node:crypto';
import { readFile } from 'node:fs/promises';

const envText = await readFile(new URL('../.env', import.meta.url), 'utf8');
const env = Object.fromEntries(
  envText.split(/\r?\n/).filter((line) => line && !line.startsWith('#')).map((line) => {
    const separator = line.indexOf('=');
    const key = line.slice(0, separator);
    let value = line.slice(separator + 1).trim();
    if ((value.startsWith('"') && value.endsWith('"')) || (value.startsWith("'") && value.endsWith("'")))
      value = value.slice(1, -1);
    return [key, value];
  }),
);

const encode = (value) => Buffer.from(JSON.stringify(value)).toString('base64url');
const randomKey = () => randomBytes(16).toString('hex');
const now = Math.floor(Date.now() / 1000);
const permissions = [
  'appointments.assign_employee', 'appointments.cancel', 'appointments.complete',
  'appointments.manage', 'appointments.view', 'audit.view', 'branches.manage', 'branches.view',
  'customers.manage', 'customers.view', 'employees.manage', 'employees.view',
  'pos.apply_discount', 'pos.create_sale', 'pos.refund', 'pos.view', 'pos.void',
  'roles.manage', 'services.manage', 'services.view', 'settings.branch.manage',
  'settings.currency.manage', 'settings.languages.manage', 'settings.modules.manage',
  'settings.payments.manage', 'settings.tax.manage', 'users.manage', 'users.view',
];
const header = encode({ alg: 'HS256', typ: 'JWT' });
const payload = encode({
  sub: '1',
  jti: randomKey(),
  name: 'Test Owner',
  salon_id: '1',
  branch_id: '1',
  user_type: 'OWNER',
  auth_version: '1',
  role: ['OWNER'],
  permission: permissions,
  iss: env.Jwt__Issuer,
  aud: env.Jwt__Audience,
  nbf: now - 5,
  exp: now + 600,
});
const signature = createHmac('sha256', env.Jwt__Key).update(`${header}.${payload}`).digest('base64url');
const token = `${header}.${payload}.${signature}`;
const apiUrl = 'http://localhost:5001';
const headers = { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' };

async function api(path, options = {}) {
  const response = await fetch(`${apiUrl}${path}`, { ...options, headers });
  if (!response.ok) throw new Error(`${options.method ?? 'GET'} ${path} failed: ${response.status} ${await response.text()}`);
  if (response.status === 204) return null;
  return response.json();
}

const initial = await api('/api/administration/overview');
const authenticatedUser = await api('/api/auth/me');
if (!authenticatedUser.branches.every((item) => Number.isInteger(item.posNo) && item.posNo > 0))
  throw new Error(`Authenticated branch response did not include POS No: ${JSON.stringify(authenticatedUser.branches)}`);
const branch = initial.branches.find((item) => item.id === authenticatedUser.currentBranchId) ?? initial.branches[0];
if (!branch || !Number.isInteger(branch.posNo)) throw new Error('Overview did not return a numeric posNo.');
const testPosNo = branch.posNo === 77 ? 78 : 77;

const target = await fetch(`http://127.0.0.1:9222/json/new?${encodeURIComponent('http://localhost:5173/administration')}`, { method: 'PUT' }).then((r) => r.json());
const socket = new WebSocket(target.webSocketDebuggerUrl);
await new Promise((resolve, reject) => {
  socket.addEventListener('open', resolve, { once: true });
  socket.addEventListener('error', reject, { once: true });
});
let id = 0;
const pending = new Map();
socket.addEventListener('message', (event) => {
  const message = JSON.parse(event.data);
  if (!message.id || !pending.has(message.id)) return;
  const task = pending.get(message.id);
  pending.delete(message.id);
  message.error ? task.reject(new Error(message.error.message)) : task.resolve(message.result);
});
const send = (method, params = {}) => new Promise((resolve, reject) => {
  const messageId = ++id;
  pending.set(messageId, { resolve, reject });
  socket.send(JSON.stringify({ id: messageId, method, params }));
});
const evaluate = async (expression) => {
  const result = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (result.exceptionDetails) throw new Error(result.exceptionDetails.text);
  return result.result.value;
};
const waitFor = async (expression, label) => {
  for (let attempt = 0; attempt < 100; attempt += 1) {
    if (await evaluate(expression)) return;
    await new Promise((resolve) => setTimeout(resolve, 200));
  }
  throw new Error(`Timed out waiting for ${label}.`);
};

await send('Runtime.enable');
await waitFor(`location.origin === 'http://localhost:5173'`, 'admin origin');
const session = {
  accessToken: token,
  tokenType: 'Bearer',
  expiresAtUtc: new Date((now + 600) * 1000).toISOString(),
  user: {
    userId: 1, salonId: 1, defaultBranchId: 1, currentBranchId: 1,
    fullName: 'Test Owner', email: 'owner@example.com', phone: null, userType: 'OWNER',
    roles: ['OWNER'], permissions,
    branches: initial.branches.map((item) => ({
      branchId: item.id, code: item.code, name: item.name, timeZoneId: item.timeZoneId,
      posNo: item.posNo,
      isDefault: item.id === 1,
    })),
  },
};
await evaluate(`sessionStorage.setItem('SALON.admin.session', ${JSON.stringify(JSON.stringify(session))}); location.reload();`);
await waitFor(`Array.from(document.querySelectorAll('button')).some((button) => button.textContent?.trim() === 'Branches')`, 'Branches tab');
await evaluate(`Array.from(document.querySelectorAll('button')).find((button) => button.textContent?.trim() === 'Branches').click()`);
await waitFor(`Boolean(document.querySelector('.admin-resource-editor__index'))`, 'branch list');
await evaluate(`Array.from(document.querySelectorAll('.admin-resource-editor__index .admin-index__row.is-clickable')).find((row) => row.innerText.includes(${JSON.stringify(branch.code)}))?.click()`);
await waitFor(`document.querySelector('#branch-code')?.value === ${JSON.stringify(branch.code)}`, 'selected branch form');
await evaluate(`(() => { const input = document.querySelector('#branch-pos-no'); const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set; setter.call(input, '${testPosNo}'); input.dispatchEvent(new Event('input', { bubbles: true })); })()`);
await evaluate(`document.querySelector('form.admin-resource-editor__workspace').requestSubmit()`);
await waitFor(`document.body.innerText.includes('Branch details updated.')`, 'saved confirmation');

const changed = await api('/api/administration/overview');
const saved = changed.branches.find((item) => item.id === branch.id);
if (saved?.posNo !== testPosNo) throw new Error(`Expected saved posNo ${testPosNo}, received ${saved?.posNo}.`);

await api(`/api/administration/branches/${branch.id}`, {
  method: 'PUT',
  body: JSON.stringify({ ...saved, posNo: branch.posNo, versionNumber: saved.versionNumber }),
});

const workspace = await api(`/api/pos/workspace?branchId=${branch.id}`);
if (workspace.branch.posNo !== branch.posNo) throw new Error('POS workspace did not return the branch POS No.');
const catalog = await api(`/api/pos/catalog?branchId=${branch.id}&limit=100`);
const saleItem = catalog.find((item) => item.type === 'SERVICE') ?? catalog[0];
if (!saleItem) throw new Error('No POS catalog item is available for invoice verification.');
await api('/api/pos/temp-invoice-lines', {
  method: 'PUT',
  body: JSON.stringify({
    branchId: branch.id,
    posNo: branch.posNo,
    draftContextJson: JSON.stringify({ guestName: 'Restored Guest', guestMobile: '', notes: '', discount: { calculationMethod: 'AMOUNT', valueText: '', reason: '' }, checkout: null }),
    lines: [{ lineKey: `${saleItem.type}:${saleItem.id}`, lineJson: JSON.stringify({ ...saleItem, quantity: 1 }) }],
  }),
});
const persistedDraft = await api(`/api/pos/temp-invoice-lines?branchId=${branch.id}&posNo=${branch.posNo}`);
if (persistedDraft.lines.length !== 1) throw new Error('Temporary invoice line was not saved in the database.');
const sale = {
  branchId: branch.id,
  customerId: null,
  guestName: 'POS Number Verification',
  guestMobile: null,
  appointmentId: null,
  localBusinessDate: workspace.branch.todayLocalDate,
  notes: 'Automated branch/POS invoice sequence verification',
  lines: [{
    type: saleItem.type,
    itemId: saleItem.id,
    quantity: 1,
    chargedUnitPrice: null,
    priceOverrideReason: null,
    notes: null,
    employees: [],
  }],
  discounts: [],
};
const quote = await api('/api/pos/quote', { method: 'POST', body: JSON.stringify({ sale }) });
const paymentMethod = workspace.paymentMethods.find((item) => !item.isCash) ?? workspace.paymentMethods[0];
const completed = await api('/api/pos/sales', {
  method: 'POST',
  body: JSON.stringify({
    sale,
    payments: [{
      salonPaymentMethodId: paymentMethod.salonPaymentMethodId,
      amount: quote.totals.grandTotalAmount,
      cashTenderedAmount: paymentMethod.isCash ? quote.totals.grandTotalAmount : null,
      externalReference: paymentMethod.isCash ? null : `VERIFY-${randomKey()}`,
      maskedDisplayData: null,
    }],
    idempotencyKey: `pos-number-verification-${randomKey()}`,
    heldBillId: null,
    heldBillVersionNumber: null,
  }),
});
const expectedPrefix = `INV-${branch.code.slice(0, 8).toUpperCase()}-B${branch.id}-P${branch.posNo}-`;
if (!completed.invoice.invoiceNumber.startsWith(expectedPrefix))
  throw new Error(`Invoice number ${completed.invoice.invoiceNumber} does not use ${expectedPrefix}.`);

await evaluate(`location.href = 'http://localhost:5174'; true`);
await waitFor(`location.origin === 'http://localhost:5174'`, 'POS origin');
const posSession = {
  accessToken: token,
  expiresAtUtc: new Date((now + 600) * 1000).toISOString(),
  user: authenticatedUser,
};
await evaluate(`sessionStorage.setItem('SALON.pos.session', ${JSON.stringify(JSON.stringify(posSession))}); location.reload();`);
await waitFor(`Boolean(document.body?.innerText.includes(${JSON.stringify(`POS No. ${branch.posNo}`)}))`, 'POS number on main screen');
await waitFor(`document.querySelector('.enterprise-cart-lines')?.innerText.includes(${JSON.stringify(saleItem.nameEnglish)})`, 'database cart restore');
const browserDraftKeys = await evaluate(`Object.keys(localStorage).filter((key) => key.startsWith('SALON:pos:active-draft:'))`);
if (browserDraftKeys.length > 0) throw new Error(`Browser cart storage still exists: ${browserDraftKeys.join(', ')}`);
const cartLinesBefore = await evaluate(`document.querySelectorAll('.enterprise-cart-line').length`);
await evaluate(`(() => {
  const button = Array.from(document.querySelectorAll('.enterprise-catalog-card button')).find((item) =>
    item.getAttribute('aria-label')?.includes(${JSON.stringify(saleItem.nameEnglish)}));
  if (!button) throw new Error('Service Add button was not found.');
  button.click();
  return true;
})()`);
await waitFor(`document.body.innerText.includes('Please select an employee for this service')`, 'service employee picker');
const employeeGate = await evaluate(`({
  cartLines: document.querySelectorAll('.enterprise-cart-line').length,
  confirmDisabled: document.querySelector('.service-employee-picker__actions button:last-child')?.disabled === true,
})`);
if (employeeGate.cartLines !== cartLinesBefore || !employeeGate.confirmDisabled)
  throw new Error('Service was added before a valid employee was selected.');

await evaluate(`document.querySelector('.service-employee-picker__actions button:first-child').click(); true`);
await waitFor(`!document.body.innerText.includes('Please select an employee for this service')`, 'employee picker close');
await evaluate(`sessionStorage.removeItem('logout-confirm-called'); window.confirm = () => { sessionStorage.setItem('logout-confirm-called', 'yes'); return false; }; document.querySelector('.enterprise-profile__trigger').click(); true`);
await waitFor(`Boolean(document.querySelector('#enterprise-profile-menu'))`, 'profile menu');
await evaluate(`document.querySelector('#enterprise-profile-menu > button:last-child').click(); true`);
await waitFor(`Boolean(document.querySelector('input[type="password"]'))`, 'direct logout');
const logoutConfirmCalled = await evaluate(`sessionStorage.getItem('logout-confirm-called')`);
if (logoutConfirmCalled) throw new Error('Logout still displayed a discard-invoice confirmation.');
const draftAfterLogout = await api(`/api/pos/temp-invoice-lines?branchId=${branch.id}&posNo=${branch.posNo}`);
if (draftAfterLogout.lines.length !== 1) throw new Error('Logout removed the temporary invoice from the database.');

await evaluate(`sessionStorage.setItem('SALON.pos.session', ${JSON.stringify(JSON.stringify(posSession))}); location.reload();`);
await waitFor(`document.querySelector('.enterprise-cart-lines')?.innerText.includes(${JSON.stringify(saleItem.nameEnglish)})`, 'cart restore after login');
await evaluate(`document.querySelector('.enterprise-profile__trigger').click(); true`);
await waitFor(`Boolean(document.querySelector('#enterprise-profile-menu'))`, 'profile menu after restore');
await evaluate(`document.querySelector('#enterprise-profile-menu > button:last-child').click(); true`);
await waitFor(`Boolean(document.querySelector('input[type="password"]'))`, 'cleanup logout');
await api(`/api/pos/temp-invoice-lines?branchId=${branch.id}&posNo=${branch.posNo}`, { method: 'DELETE' });
socket.close();
console.log(`PASS: Logout showed no discard prompt, retained the branch/POS temp invoice, and restored it immediately after login.`);
