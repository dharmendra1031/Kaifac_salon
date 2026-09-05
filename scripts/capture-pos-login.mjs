import { mkdir, writeFile } from 'node:fs/promises';

const outputDir = new URL('../docs/ui-audit/pos-login/', import.meta.url);
await mkdir(outputDir, { recursive: true });

const delay = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function capture(name, width, height, deviceScaleFactor = 1) {
  const target = await fetch(
    `http://127.0.0.1:9222/json/new?${encodeURIComponent('http://localhost:5174')}`,
    { method: 'PUT' },
  ).then((response) => response.json());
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
  const send = (method, params = {}) =>
    new Promise((resolve, reject) => {
      const messageId = ++id;
      pending.set(messageId, { resolve, reject });
      socket.send(JSON.stringify({ id: messageId, method, params }));
    });
  await send('Runtime.enable');
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', {
    width,
    height,
    deviceScaleFactor,
    mobile: width < 600,
  });
  await send('Runtime.evaluate', {
    expression: `sessionStorage.clear(); localStorage.removeItem('SALON.pos.session'); location.reload();`,
  });
  let formReady = false;
  for (let attempt = 0; attempt < 80; attempt += 1) {
    const state = await send('Runtime.evaluate', {
      expression: `Boolean(document.querySelector('input[name="login"]'))`,
      returnByValue: true,
    });
    if (state.result.value) {
      formReady = true;
      break;
    }
    await delay(250);
  }
  if (!formReady) throw new Error(`Login form did not render for ${name}.`);
  await delay(700);
  const screenshot = await send('Page.captureScreenshot', {
    format: 'png',
    captureBeyondViewport: false,
    fromSurface: true,
  });
  await writeFile(new URL(name, outputDir), Buffer.from(screenshot.data, 'base64'));
  socket.close();
  console.log(`CAPTURED ${name} ${width}x${height}`);
}

await capture('03-login-desktop-after.png', 1440, 1000);
await capture('04-login-mobile-after.png', 390, 844, 2);
