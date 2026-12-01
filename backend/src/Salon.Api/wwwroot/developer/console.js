const byId = (id) => document.getElementById(id);
const form = byId('login-form');
const submit = byId('login-submit');
const loginError = byId('login-error');
const checkButton = byId('check-session');
const moduleButton = byId('load-modules');
let token = null;
let expiry = 0;
let timer;
let generation = 0;

function showError(message) {
  loginError.textContent = message;
  loginError.hidden = !message;
}

function clearSession(message = '') {
  generation += 1;
  token = null;
  expiry = 0;
  clearTimeout(timer);
  byId('identity').textContent = '';
  byId('expires').textContent = '';
  byId('session-status').textContent = '';
  byId('module-status').textContent = '';
  byId('module-list').replaceChildren();
  byId('branch-list').replaceChildren();
  byId('pending-list').replaceChildren();
  byId('snapshot-audit').textContent = '';
  moduleButton.disabled = false;
  byId('password').value = '';
  byId('console-panel').hidden = true;
  byId('login-panel').hidden = false;
  submit.disabled = false;
  submit.textContent = 'Sign in';
  checkButton.disabled = false;
  showError(message);
  byId('username').focus();
}

async function request(path, options = {}) {
  const response = await fetch('/api/developer/' + path, {
    ...options,
    credentials: 'omit',
    cache: 'no-store',
    redirect: 'error',
  });
  if (!response.ok) {
    const error = new Error('Developer request failed');
    error.status = response.status;
    throw error;
  }
  return response.status === 204 ? null : response.json();
}

async function currentIdentity(accessToken) {
  const profile = await request('auth/me', { headers: { Authorization: 'Bearer ' + accessToken } });
  if (typeof profile.username !== 'string' || !profile.username.trim()) {
    throw new Error('Invalid developer profile');
  }
  return profile.username;
}

function loginMessage(status) {
  if (status === 401 || status === 403) return 'Invalid developer credentials.';
  if (status === 404) return 'Developer access is not enabled for this installation.';
  if (status === 429) return 'Too many login attempts. Try again in a minute.';
  return 'Unable to sign in. Check the connection and try again.';
}

form.addEventListener('submit', async (event) => {
  event.preventDefault();
  if (submit.disabled) return;
  const attempt = ++generation;
  submit.disabled = true;
  submit.textContent = 'Signing in…';
  showError('');
  const password = byId('password');
  try {
    const login = await request('auth/login', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ username: byId('username').value.trim(), password: password.value }),
    });
    const expires = Date.parse(login.expiresAtUtc);
    if (typeof login.accessToken !== 'string' || !login.accessToken ||
        !Number.isFinite(expires) || expires <= Date.now() || expires - Date.now() > 30 * 60_000 + 5_000) {
      throw new Error('Invalid developer session');
    }
    const username = await currentIdentity(login.accessToken);
    if (attempt !== generation) return;
    if (expires <= Date.now()) throw new Error('Expired developer session');
    token = login.accessToken;
    expiry = expires;
    byId('identity').textContent = username;
    byId('expires').textContent = new Date(expiry).toLocaleString();
    byId('session-status').textContent = 'Session verified by the server.';
    byId('login-panel').hidden = true;
    byId('console-panel').hidden = false;
    byId('console-title').focus();
    timer = setTimeout(() => clearSession('Your session expired. Sign in again.'), expiry - Date.now());
  } catch (error) {
    if (attempt === generation) clearSession(loginMessage(error.status));
  } finally {
    if (attempt === generation) {
      password.value = '';
      submit.disabled = false;
      submit.textContent = 'Sign in';
    }
  }
});

byId('sign-out').addEventListener('click', async () => {
  const currentToken = token;
  clearSession();
  if (!currentToken) return;
  const attempt = generation;
  submit.disabled = true;
  try {
    await request('auth/logout', { method: 'POST', headers: { Authorization: 'Bearer ' + currentToken } });
  } catch (error) {
    if (attempt === generation && ![401, 403, 404].includes(error.status)) {
      showError('Signed out locally. Server logout could not be confirmed; the session will expire automatically.');
    }
  } finally {
    if (attempt === generation) submit.disabled = false;
  }
});
checkButton.addEventListener('click', async () => {
  if (!token || expiry <= Date.now()) {
    clearSession('Your session expired. Sign in again.');
    return;
  }
  const attempt = generation;
  checkButton.disabled = true;
  try {
    const username = await currentIdentity(token);
    if (attempt !== generation) return;
    byId('identity').textContent = username;
    byId('session-status').textContent = 'Session verified by the server.';
  } catch (error) {
    if (attempt !== generation) return;
    if ([401, 403, 404].includes(error.status)) clearSession('Your session is no longer active. Sign in again.');
    else byId('session-status').textContent = 'Session verification unavailable. Try again.';
  } finally {
    if (attempt === generation) checkButton.disabled = false;
  }
});
moduleButton.addEventListener('click', async () => {
  if (!token || expiry <= Date.now()) {
    clearSession('Your session expired. Sign in again.');
    return;
  }
  const attempt = generation;
  const status = byId('module-status');
  const list = byId('module-list');
  list.replaceChildren();
  byId('branch-list').replaceChildren();
  byId('pending-list').replaceChildren();
  byId('snapshot-audit').textContent = '';
  moduleButton.disabled = true;
  status.textContent = 'Loading module configuration…';
  try {
    const snapshot = await request('modules', { headers: { Authorization: 'Bearer ' + token } });
    if (attempt !== generation) return;
    if (!Array.isArray(snapshot.modules) || typeof snapshot.salonName !== 'string') {
      throw new Error('Invalid module snapshot');
    }
    for (const module of snapshot.modules) {
      const row = document.createElement('li');
      const label = document.createElement('strong');
      label.textContent = module.name + ' — ' + (module.isEnabled ? 'ON' : 'OFF');
      row.append(label, document.createTextNode(
        (module.isCore ? ' · Core' : '') + (module.isAllowed ? '' : ' · Not entitled') +
        (module.requiredModuleCodes?.length ? ' · Requires: ' + module.requiredModuleCodes.join(', ') : '')
      ));
      list.append(row);
    }
    const branches = byId('branch-list');
    branches.replaceChildren();
    if (!Array.isArray(snapshot.branchAccess)) throw new Error('Invalid branch access snapshot');
    for (const branch of snapshot.branchAccess) {
      const row = document.createElement('li');
      const name = document.createElement('strong');
      name.textContent = branch.branchName + ' (' + branch.branchCode + ')';
      const details = document.createElement('ul');
      const enabled = new Set(branch.enabledModuleCodes);
      for (const module of snapshot.modules) {
        const entry = document.createElement('li');
        const effective = enabled.has(module.code);
        entry.textContent = module.name + ' — ' + (effective ? 'ON' : 'OFF') +
          (effective !== module.isEnabled ? ' · Differs from salon setting' : '');
        details.append(entry);
      }
      row.append(name, details);
      branches.append(row);
    }
    const pending = [
      ['Active appointments', 'activeAppointments'],
      ['Active held bills', 'activeHeldBills'],
      ['Open cash registers', 'openCashRegisters'],
      ['Pending cash approvals', 'pendingCashApprovals'],
      ['Unclosed purchase orders', 'unclosedPurchaseOrders'],
      ['Draft goods receipts', 'draftGoodsReceipts'],
      ['Unfinished inventory transfers', 'unfinishedInventoryTransfers'],
    ];
    if (!snapshot.pendingOperations || !Number.isSafeInteger(snapshot.auditId) || snapshot.auditId <= 0 ||
        !Number.isFinite(Date.parse(snapshot.observedAtUtc))) {
      throw new Error('Invalid technical snapshot');
    }
    for (const [label, key] of pending) {
      const count = snapshot.pendingOperations[key];
      if (!Number.isSafeInteger(count) || count < 0) throw new Error('Invalid pending count');
      const row = document.createElement('li');
      row.textContent = label + ': ' + count;
      byId('pending-list').append(row);
    }
    byId('snapshot-audit').textContent = 'Audit reference: ' + snapshot.auditId +
      ' · Observed: ' + new Date(snapshot.observedAtUtc).toLocaleString();
    status.textContent = snapshot.salonName + ' — ' + snapshot.modules.length + ' modules · ' + snapshot.branchAccess.length + ' active branches';
  } catch (error) {
    if (attempt !== generation) return;
    list.replaceChildren();
    byId('branch-list').replaceChildren();
    byId('pending-list').replaceChildren();
    byId('snapshot-audit').textContent = '';
    if (error.status === 401) clearSession('Your session is no longer active. Sign in again.');
    else if (error.status === 403 || error.status === 404) status.textContent = 'Module access is not configured for this developer.';
    else if (error.status === 409) status.textContent = 'Module configuration is incomplete. Foundation repair is required.';
    else status.textContent = 'Unable to load module configuration. Try again.';
  } finally {
    if (attempt === generation) moduleButton.disabled = false;
  }
});
window.addEventListener('pagehide', () => clearSession());
submit.disabled = false;
