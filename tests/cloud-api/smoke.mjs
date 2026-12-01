// Exercises real ASP.NET Core and disposable SQL Server; never uses mocked API responses.
import assert from 'node:assert/strict';

const base = process.env.CI_API_ORIGIN || 'http://127.0.0.1:5089';
const setupKey = process.env.CI_SETUP_KEY;
const password = process.env.CI_OWNER_PASSWORD;

if (!setupKey || !password || process.env.CI_ISOLATED_DATABASE !== 'SalonCloudTest') {
  throw new Error('Real smoke tests require the explicitly isolated SalonCloudTest CI database.');
}

async function request(path, { method = 'GET', payload, token, setup = false } = {}) {
  const response = await fetch(new URL(path, base), {
    method,
    headers: {
      ...(payload === undefined ? {} : { 'Content-Type': 'application/json' }),
      ...(token ? { Authorization: 'Bearer ' + token } : {}),
      ...(setup ? { 'X-Setup-Key': setupKey } : {}),
    },
    body: payload === undefined ? undefined : JSON.stringify(payload),
    signal: AbortSignal.timeout(30000),
  });
  const raw = await response.text();
  let data;
  try { data = JSON.parse(raw); } catch { data = null; }
  return { status: response.status, data };
}

function verifyStatus(result, expected, context) {
  assert.equal(result.status, expected, context + ': expected HTTP ' + expected + ', received ' + result.status);
  console.log('PASS: ' + context + ' (HTTP ' + result.status + ')');
}

async function smoke() {
  let result = await request('/health/ready');
  verifyStatus(result, 200, 'SQL readiness');
  assert.equal(result.data?.database, 'sqlserver-connected');

  result = await request('/api/setup/status');
  verifyStatus(result, 200, 'Initial setup status');
  assert.equal(result.data?.isSetupCompleted, false, 'Test DB must be empty');

  const salon = {
    countryCode: 'KW', salonCode: 'CLOUDQA', salonName: 'Cloud Only Verification Salon',
    businessPhone: '22224444', businessEmail: 'test@example.invalid',
    branchCode: 'TEST01', branchName: 'Isolated Test Branch',
    branchPhone: '22224445', branchEmail: 'branch@example.invalid',
    addressLine1: 'Cloud Test Street', addressLine2: null, locality: 'Kuwait City',
    administrativeArea: 'Capital', postalCode: null, ownerName: 'Cloud Test Owner',
    ownerEmail: 'owner@example.invalid', ownerPhone: '55550001', password,
    enabledLanguageCodes: ['en', 'ar'],
    createStarterRoles: true,
  };

  verifyStatus(await request('/api/setup/initialize', { method: 'POST', payload: salon }),
    401, 'Setup rejects missing key');
  result = await request('/api/setup/initialize', { method: 'POST', payload: salon, setup: true });
  verifyStatus(result, 201, 'Create salon, owner and primary branch in SQL');
  assert.ok(result.data?.salonId > 0 && result.data?.branchId > 0);
  const defaultBranchId = result.data.branchId;

  result = await request('/api/setup/status');
  verifyStatus(result, 200, 'Setup persisted');
  assert.equal(result.data?.isSetupCompleted, true);
  verifyStatus(await request('/api/setup/initialize', { method: 'POST', payload: salon, setup: true }),
    409, 'Duplicate salon setup denied');

  const credentials = { login: salon.ownerEmail, password };
  verifyStatus(await request('/api/auth/login', {
    method: 'POST', payload: { ...credentials, password: 'definitely-wrong' },
  }), 401, 'Invalid owner password denied');

  const login = await request('/api/auth/login', { method: 'POST', payload: credentials });
  verifyStatus(login, 200, 'Valid owner login with SQL credentials');
  assert.ok(login.data?.accessToken, 'JWT missing');
  assert.equal(login.data.user?.currentBranchId, defaultBranchId);
  const token = login.data.accessToken;

  verifyStatus(await request('/api/auth/me'), 401, 'Unauthenticated session rejected');
  const me = await request('/api/auth/me', { token });
  verifyStatus(me, 200, 'Authenticated owner can restore session');
  assert.equal(me.data?.userId, login.data.user?.userId);

  if (process.env.DeveloperAuth__Enabled === 'true') {
    const developerPassword = process.env.CI_DEVELOPER_PASSWORD;
    assert.ok(developerPassword, 'Disposable developer credential required');
    verifyStatus(await request('/api/developer/auth/login', {
      method: 'POST', payload: { username: 'cloud-developer', password: 'incorrect-password-long' },
    }), 401, 'Developer rejects invalid password');
    verifyStatus(await request('/api/developer/auth/me', { token }), 401, 'Business JWT cannot authenticate developer');
    verifyStatus(await request('/api/developer/modules', { token }), 401, 'Business JWT cannot read developer module snapshot');
    verifyStatus(await request('/api/developer/modules'), 401, 'Anonymous module snapshot denied');
    const developer = await request('/api/developer/auth/login', {
      method: 'POST', payload: { username: 'cloud-developer', password: developerPassword },
    });
    verifyStatus(developer, 200, 'Isolated password-only developer login');
    const developerToken = developer.data?.accessToken;
    assert.ok(developerToken, 'Developer JWT missing');
    const identity = await request('/api/developer/auth/me', { token: developerToken });
    verifyStatus(identity, 200, 'Developer token identity');
    assert.equal(identity.data?.username, 'cloud-developer');
    verifyStatus(await request('/api/auth/me', { token: developerToken }), 401, 'Developer JWT cannot restore business identity');
    verifyStatus(await request('/api/administration/modules', { token: developerToken }), 401, 'Developer JWT cannot use Admin module API');
    const snapshot = await request('/api/developer/modules', { token: developerToken });
    verifyStatus(snapshot, 200, 'Developer reads configured salon module snapshot');
    assert.equal(snapshot.data?.salonCode, salon.salonCode);
    assert.ok(snapshot.data.modules.length > 0);
    assert.equal(snapshot.data.branchAccess.length, 1);
    assert.equal(snapshot.data.branchAccess[0].branchCode, salon.branchCode);
    assert.ok(Array.isArray(snapshot.data.branchAccess[0].enabledModuleCodes));
    assert.ok(Number.isSafeInteger(snapshot.data.auditId) && snapshot.data.auditId > 0);
    for (const key of ['activeAppointments', 'activeHeldBills', 'openCashRegisters',
      'pendingCashApprovals', 'unclosedPurchaseOrders', 'draftGoodsReceipts', 'unfinishedInventoryTransfers']) {
      assert.ok(Number.isSafeInteger(snapshot.data.pendingOperations[key]));
      assert.ok(snapshot.data.pendingOperations[key] >= 0);
    }
    assert.ok(Number.isFinite(Date.parse(snapshot.data.observedAtUtc)));
    console.log('PASS: Scoped pending-operation counts and persisted snapshot audit reference');
    const ownerModules = await request('/api/administration/modules', { token });
    verifyStatus(ownerModules, 200, 'Existing owner module API remains available');
    assert.deepEqual(snapshot.data.modules, ownerModules.data);
    const attemptedOverride = await request('/api/developer/modules?salonId=99999999', { token: developerToken });
    verifyStatus(attemptedOverride, 200, 'Client salon selector cannot change provisioned scope');
    assert.equal(attemptedOverride.data?.salonCode, salon.salonCode);
    assert.ok(attemptedOverride.data.auditId > snapshot.data.auditId);
    const write = await request('/api/developer/modules', { method: 'PUT', token: developerToken, payload: { modules: [] } });
    assert.ok([404, 405].includes(write.status), 'Developer module writes must remain unavailable');
    console.log('PASS: Developer module mutation is unavailable');
    verifyStatus(await request('/api/developer/auth/logout', { method: 'POST', token }), 401, 'Business JWT cannot use developer logout');
    verifyStatus(await request('/api/developer/auth/logout', { method: 'POST', token: developerToken }), 204, 'Developer server-side logout');
    verifyStatus(await request('/api/developer/auth/me', { token: developerToken }), 401, 'Logged-out developer JWT rejected');
    verifyStatus(await request('/api/developer/modules', { token: developerToken }), 401, 'Logged-out developer cannot read modules');
    verifyStatus(await request('/api/auth/me', { token }), 200, 'Developer logout does not invalidate owner session');
  }

  result = await request('/api/administration/overview', { token });
  verifyStatus(result, 200, 'Owner administration overview');
  const roles = new Map(result.data.roles.map((role) => [role.code, role]));
  for (const code of ['OWNER', 'CASHIER', 'BRANCH_MANAGER', 'RECEPTIONIST',
    'SERVICE_STAFF', 'INVENTORY_MANAGER', 'ACCOUNTANT', 'HR_PAYROLL_MANAGER']) {
    assert.ok(roles.has(code), 'Setup must create ' + code + ' role');
  }
  assert.equal(roles.get('SERVICE_STAFF').permissionIds.length, 0,
    'Service staff must not inherit branch-wide appointment access');

  result = await request('/api/auth/switch-branch', {
    method: 'POST', token, payload: { branchId: 99999999 },
  });
  assert.ok([400, 403, 404].includes(result.status), 'Unassigned branch switch unexpectedly succeeded');
  console.log('PASS: Unassigned branch switch denied (HTTP ' + result.status + ')');

  result = await request('/api/pos/workspace?branchId=' + defaultBranchId, { token });
  verifyStatus(result, 200, 'POS workspace reads assigned branch from SQL');

  result = await request('/api/pos/catalog?branchId=' + defaultBranchId + '&limit=10', { token });
  verifyStatus(result, 200, 'POS catalog reads real SQL');

  result = await request('/api/pos/workspace?branchId=99999999', { token });
  assert.ok([400, 403, 404].includes(result.status), 'Unassigned POS branch unexpectedly allowed');
  console.log('PASS: Unassigned POS branch denied (HTTP ' + result.status + ')');

  // Verify actual API report authorization with SQL settings, not a mocked permission result.
  const moduleRead = await request('/api/administration/modules', { token });
  verifyStatus(moduleRead, 200, 'Owner can read SQL-backed module settings');
  assert.ok(Array.isArray(moduleRead.data), 'Expected module settings array');
  const reportsModule = moduleRead.data.find((module) => module.code === 'REPORTS');
  const productsModule = moduleRead.data.find((module) => module.code === 'PRODUCTS');
  assert.ok(reportsModule && productsModule, 'REPORTS / PRODUCTS settings missing');
  assert.equal(productsModule.isEnabled, false, 'Fresh product module must be OFF for negative test');
  assert.equal(reportsModule.isAllowed, true, 'Isolated salon must be entitled to REPORTS');
  const update = await request('/api/administration/modules', {
    method: 'PUT',
    token,
    payload: {
      modules: moduleRead.data.map((module) => ({
        moduleId: module.id,
        isEnabled: module.code === 'REPORTS' ? true : module.isEnabled,
        versionNumber: module.versionNumber,
      })),
    },
  });
  verifyStatus(update, 200, 'Enable REPORTS but keep PRODUCTS disabled');

  // Re-login because effective token permissions depend on currently enabled modules.
  const updatedLogin = await request('/api/auth/login', { method: 'POST', payload: credentials });
  verifyStatus(updatedLogin, 200, 'Permissions refresh after module enable');
  const reportsToken = updatedLogin.data.accessToken;
  assert.ok(updatedLogin.data.user.permissions.includes('reports.view'));

  const businessDate = new Date().toISOString().slice(0, 10);
  const range = '?from=' + businessDate + '&to=' + businessDate;
  const reportCatalog = await request('/api/reports/catalog', { token: reportsToken });
  verifyStatus(reportCatalog, 200, 'Real SQL branch-aware report catalog');
  assert.ok(reportCatalog.data.some((category) =>
    category.reports.some((report) => report.key === 'daily-sales')));
  assert.ok(!reportCatalog.data.some((category) =>
    category.reports.some((report) => report.key === 'product-wise-sales')),
    'Disabled product reports must not be advertised');

  for (const endpoint of ['detail', 'export', 'print']) {
    const denied = await request('/api/reports/' + endpoint + '/product-wise-sales' + range, {
      token: reportsToken,
    });
    verifyStatus(denied, 404, 'Disabled PRODUCTS blocks direct report ' + endpoint + ' route');
  }

  const deniedFilterOptions = await request(
    '/api/reports/filter-options?reportKey=product-wise-sales&from=' + businessDate + '&to=' + businessDate,
    { token: reportsToken },
  );
  verifyStatus(deniedFilterOptions, 404, 'Disabled PRODUCTS blocks report filter options');

  const salesFilterOptions = await request(
    '/api/reports/filter-options?reportKey=daily-sales&from=' + businessDate + '&to=' + businessDate,
    { token: reportsToken },
  );
  verifyStatus(salesFilterOptions, 200, 'Enabled sales report filter options remain available');

  console.log('CLOUD SQL API SMOKE PASSED: setup, SQL persistence, auth, branch, POS reads and negative report module rules.');
}
await smoke();
