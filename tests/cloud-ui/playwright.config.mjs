import { defineConfig, devices } from '@playwright/test';

const host = '127.0.0.1';
const adminPort = process.env.CLOUD_UI_ADMIN_PORT || '5173';
const posPort = process.env.CLOUD_UI_POS_PORT || '5174';
const apiOrigin = 'http://127.0.0.1:4010';

export default defineConfig({
  testDir: '.',
  testMatch: '**/*.spec.mjs',
  timeout: 25_000,
  expect: { timeout: 12_000 },
  retries: 0,
  workers: process.env.CI ? 4 : undefined,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  outputDir: 'test-results',
  use: {
    browserName: 'chromium',
    ...(process.env.CLOUD_UI_CHROME_CHANNEL ? { channel: process.env.CLOUD_UI_CHROME_CHANNEL } : {}),
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } } },
    { name: 'touch', use: { ...devices['Desktop Chrome'], viewport: { width: 1920, height: 1280 }, hasTouch: true } },
    // 1920x1280 hardware at 150% Windows display scaling has ~1280x853 CSS pixels.
    { name: 'touch-scaled', use: { ...devices['Desktop Chrome'], viewport: { width: 1280, height: 853 }, hasTouch: true } },
    { name: 'mobile', use: { ...devices['Desktop Chrome'], viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true } },
  ],
  webServer: [
    {
      command: 'npm --prefix ../../admin run dev -- --host ' + host + ' --port ' + adminPort + ' --strictPort',
      url: 'http://' + host + ':' + adminPort + '/login',
      env: { VITE_API_BASE_URL: apiOrigin },
      timeout: 120_000,
      reuseExistingServer: !process.env.CI,
    },
    {
      command: 'npm --prefix ../../pos run dev -- --host ' + host + ' --port ' + posPort + ' --strictPort',
      url: 'http://' + host + ':' + posPort,
      env: { VITE_API_BASE_URL: apiOrigin },
      timeout: 120_000,
      reuseExistingServer: !process.env.CI,
    },
  ],
});
