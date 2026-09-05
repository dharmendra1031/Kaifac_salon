const password = process.env.KAIFAC_E2E_PASSWORD;
if (!password) throw new Error('KAIFAC_E2E_PASSWORD is required.');

const delay = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function createPage(url) {
  const target = await fetch(`http://127.0.0.1:9222/json/new?${encodeURIComponent(url)}`, {
    method: 'PUT',
  }).then((response) => response.json());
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
    const { resolve, reject } = pending.get(message.id);
    pending.delete(message.id);
    message.error ? reject(new Error(message.error.message)) : resolve(message.result);
  });
  const send = (method, params = {}) =>
    new Promise((resolve, reject) => {
      const messageId = ++id;
      pending.set(messageId, { resolve, reject });
      socket.send(JSON.stringify({ id: messageId, method, params }));
    });
  await send('Runtime.enable');
  return {
    async evaluate(expression) {
      const result = await send('Runtime.evaluate', {
        expression,
        awaitPromise: true,
        returnByValue: true,
      });
      if (result.exceptionDetails) throw new Error(result.exceptionDetails.text);
      return result.result.value;
    },
    close: () => socket.close(),
  };
}

async function waitFor(page, expression, label, timeoutMs = 20000) {
  const deadline = Date.now() + timeoutMs;
  while (Date.now() < deadline) {
    const value = await page.evaluate(expression);
    if (value) return value;
    await delay(250);
  }
  const diagnostic = await page.evaluate(
    `({ url: location.href, text: document.body?.innerText?.slice(0, 1200) ?? '' })`,
  );
  throw new Error(`Timed out waiting for ${label}. URL=${diagnostic.url} BODY=${diagnostic.text}`);
}

function valueScript(selector, value) {
  return `(() => {
    const input = document.querySelector(${JSON.stringify(selector)});
    if (!input) return false;
    const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set;
    setter.call(input, ${JSON.stringify(value)});
    input.dispatchEvent(new Event('input', { bubbles: true }));
    return true;
  })()`;
}

async function login(page, url) {
  await waitFor(page, `document.querySelector('input[name="login"]') !== null`, `${url} login form`);
  await page.evaluate(valueScript('input[name="login"]', 'owner@example.com'));
  await page.evaluate(valueScript('input[name="password"]', password));
  await page.evaluate(`document.querySelector('form').requestSubmit(); true`);
}

const admin = await createPage('http://localhost:5173/login');
await login(admin, 'Admin');
const adminEvidence = await waitFor(
  admin,
  `location.pathname.includes('dashboard') && document.body.innerText.includes('CURRENT BRANCH') && ({ path: location.pathname, title: document.title, text: document.body.innerText.slice(0, 500) })`,
  'Admin dashboard',
);
console.log(`CHROME_ADMIN_LOGIN_OK path=${adminEvidence.path} title=${adminEvidence.title}`);

const pos = await createPage('http://localhost:5174');
await login(pos, 'POS');
await waitFor(pos, `document.body.innerText.includes('Test Haircut')`, 'POS catalog');
await pos.evaluate(`(() => {
  const button = [...document.querySelectorAll('button')].find((item) => item.getAttribute('aria-label')?.includes('Test Haircut'));
  if (!button) return false;
  button.click();
  return true;
})()`);
await waitFor(pos, `document.querySelector('.enterprise-cart-lines')?.innerText.includes('Test Haircut')`, 'cart item');
await waitFor(pos, `[...document.querySelectorAll('.enterprise-cart-summary button')].some((b) => !b.disabled && b.innerText.includes('Pay now'))`, 'Pay now button');
await pos.evaluate(`[...document.querySelectorAll('.enterprise-cart-summary button')].find((b) => b.innerText.includes('Pay now')).click(); true`);
await delay(500);
if (!(await pos.evaluate(`document.querySelector('.modern-payment-modal') !== null`))) {
  await pos.evaluate(`(() => {
    const details = [...document.querySelectorAll('details')].find((item) => item.innerText.includes('Walk-in'));
    if (details) details.open = true;
    return true;
  })()`);
  await waitFor(pos, `document.querySelector('.modern-guest-grid input') !== null`, 'guest form');
  await pos.evaluate(valueScript('.modern-guest-grid input', 'Chrome E2E Guest'));
  await pos.evaluate(`[...document.querySelectorAll('.enterprise-cart-summary button')].find((b) => b.innerText.includes('Pay now')).click(); true`);
}
await waitFor(pos, `document.querySelector('.modern-payment-modal') !== null`, 'payment dialog');
await pos.evaluate(`(() => {
  const button = [...document.querySelectorAll('.modern-payment-modal button')].find((b) => b.innerText.includes('Confirm payment'));
  if (!button || button.disabled) return false;
  button.click();
  return true;
})()`);
await waitFor(pos, `document.querySelector('.modern-payment-confirm') !== null`, 'payment review');
await pos.evaluate(`(() => {
  const buttons = [...document.querySelectorAll('.modern-payment-confirm button')];
  const button = buttons.find((b) => b.innerText.includes('Confirm payment'));
  if (!button || button.disabled) return false;
  button.click();
  return true;
})()`);
const saleEvidence = await waitFor(
  pos,
  `document.body.innerText.includes('Sale completed') && ({ title: document.title, text: document.body.innerText })`,
  'completed sale',
  30000,
);
const invoice = /INV-[A-Z0-9_-]+-P\d+-\d{8}/.exec(saleEvidence.text)?.[0] ?? 'unknown';
console.log(`CHROME_POS_BILLING_OK invoice=${invoice} title=${saleEvidence.title}`);

admin.close();
pos.close();
