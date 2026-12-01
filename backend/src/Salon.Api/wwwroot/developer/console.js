const byId = (id) => document.getElementById(id);
const form = byId('login-form');
const submit = byId('login-submit');
const loginError = byId('login-error');
const checkButton = byId('check-session');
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
  const response = await fetch('/api/developer/auth/' + path, {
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
  return response.json();
}

async function currentIdentity(accessToken) {
  const profile = await request('me', { headers: { Authorization: 'Bearer ' + accessToken } });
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
    const login = await request('login', {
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

byId('sign-out').addEventListener('click', () => clearSession());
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
window.addEventListener('pagehide', () => clearSession());
submit.disabled = false;
