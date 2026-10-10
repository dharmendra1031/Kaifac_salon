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

  result = await request('/api/administration/overview', { token });
  verifyStatus(result, 200, 'Owner administration overview');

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

  console.log('CLOUD SQL API SMOKE PASSED: setup, SQL persistence, auth, branch, POS reads.');
}
await smoke();
