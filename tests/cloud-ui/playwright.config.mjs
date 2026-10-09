import { defineConfig, devices } from '@playwright/test';

const host = '127.0.0.1';
const apiOrigin = 'http://127.0.0.1:4010';

export default defineConfig({
  testDir: '.',
  testMatch: '**/*.spec.mjs',
  timeout: 45_000,
  expect: { timeout: 12_000 },
  retries: process.env.CI ? 1 : 0,
  workers: process.env.CI ? 2 : undefined,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  outputDir: 'test-results',
  use: {
    browserName: 'chromium',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    video: 'retain-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 } } },
    { name: 'mobile', use: { ...devices['Desktop Chrome'], viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true } },
  ],
  webServer: [
    {
      command: 'npm --prefix ../../admin run dev -- --host ' + host + ' --port 5173 --strictPort',
      url: 'http://' + host + ':5173/login',
      env: { VITE_API_BASE_URL: apiOrigin },
      timeout: 120_000,
      reuseExistingServer: !process.env.CI,
    },
    {
      command: 'npm --prefix ../../pos run dev -- --host ' + host + ' --port 5174 --strictPort',
      url: 'http://' + host + ':5174',
      env: { VITE_API_BASE_URL: apiOrigin },
      timeout: 120_000,
      reuseExistingServer: !process.env.CI,
    },
  ],
});
