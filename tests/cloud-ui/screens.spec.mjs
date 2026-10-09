import { expect, test } from '@playwright/test';

const adminBase = 'http://127.0.0.1:5173';
const posBase = 'http://127.0.0.1:5174';

const permissions = [
  'users.view', 'users.manage', 'roles.manage', 'branches.view', 'branches.manage',
  'services.view', 'services.manage',
];

function user(grants = permissions) {
  return {
    userId: 1,
    salonId: 1,
    defaultBranchId: 1,
    currentBranchId: 1,
    fullName: 'Cloud UI Owner',
    userType: 'OWNER',
    email: 'owner@cloud.example',
    phone: null,
    roles: ['OWNER'],
    permissions: grants,
    branches: [
      { branchId: 1, code: 'MAIN', name: 'Cloud Test Branch', posNo: 1, timeZoneId: 'Asia/Kuwait', isDefault: true },
    ],
  };
}

function session(grants = permissions) {
  return {
    accessToken: 'isolated-ui-test-token',
    tokenType: 'Bearer',
    expiresAtUtc: '2099-01-01T00:00:00Z',
    user: user(grants),
  };
}

const overview = {
  branches: [
    { id: 1, code: 'MAIN', name: 'Cloud Test Branch', posNo: 1, timeZoneId: 'Asia/Kuwait', isActive: true, versionNumber: 1 },
  ],
  roles: [
    { id: 11, code: 'CASHIER', name: 'Cashier', description: 'POS billing', permissionIds: [1, 2], isSystemOwnerRole: false, isActive: true, versionNumber: 1 },
  ],
  permissions: [],
  users: [],
  salonSettings: {
    countryCode: 'KW', currencyCode: 'KWD', currencySymbol: 'KWD', currencyDecimalDigits: 3,
    timeZoneId: 'Asia/Kuwait', defaultLanguageCode: 'en', dateFormat: 'dd/MM/yyyy', timeFormat: 'hh:mm tt',
    weekStartDay: 0, fiscalYearStartMonth: 1, fiscalYearStartDay: 1, invoiceRoundingMode: 'NONE',
    invoiceRoundingDecimalDigits: 3, isTaxEnabled: false, pricesIncludeTax: true, versionNumber: 1,
  },
  languages: [],
  paymentMethods: [],
  employees: [],
  phoneCountryCode: '+965',
  phoneMinLength: 8,
  phoneMaxLength: 8,
};

const workspace = {
  discountReasons: ['Promotion'],
  branch: {
    id: 1, code: 'MAIN', name: 'Cloud Test Branch', posNo: 1, salonName: 'Cloud UI Demo',
    countryCode: 'KW', currencyCode: 'KWD', currencyDecimalDigits: 3,
    timeZoneId: 'Asia/Kuwait', todayLocalDate: '2026-10-09',
    canCreateSale: true, canApplyDiscount: false, canRefund: false, canVoid: false,
    cashRegisterRequired: false, appointmentsEnabled: false,
  },
  paymentMethods: [
    { salonPaymentMethodId: 1, code: 'CASH', name: 'Cash', displayOrder: 1, isCash: true, providerCode: null },
  ],
};

const catalog = [
  {
    id: 21, type: 'PRODUCT', code: 'TEST-SHAMPOO', nameEnglish: 'Test Shampoo', nameArabic: 'شامبو',
    unitOfMeasure: 'PCS', unitPrice: 5, availableQuantity: 10, trackStock: false,
  },
  {
    id: 22, type: 'SERVICE', code: 'TEST-HAIRCUT', nameEnglish: 'Test Haircut', nameArabic: 'قص شعر',
    unitOfMeasure: 'SERVICE', unitPrice: 12, availableQuantity: 999, trackStock: false,
    durationMinutes: 20, categoryId: 1, categoryNameEnglish: 'Hair', categoryNameArabic: 'شعر',
    categoryDisplayOrder: 1,
  },
];

/**
 * UI-only deterministic backend fixture. No SQL Server, VPS, or real customer data.
 * Unexpected API requests fail with 501 rather than silently pretending success.
 */
async function mockApi(page, { setupCompleted = true, grants = permissions } = {}) {
  const missing = [];
  await page.route('http://127.0.0.1:4010/**', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;
    const method = request.method();
    const headers = {
      'Access-Control-Allow-Origin': '*',
      'Access-Control-Allow-Methods': 'GET, POST, PUT, PATCH, OPTIONS',
      'Access-Control-Allow-Headers': 'authorization, content-type',
    };

    if (method === 'OPTIONS') {
      await route.fulfill({ status: 204, headers });
      return;
    }

    let value;
    if (method === 'GET' && path === '/api/setup/status')
      value = { isSetupCompleted: setupCompleted };
    else if (method === 'GET' && path === '/api/public/branding')
      value = { salonName: 'Cloud UI Demo', logoUrl: null };
    else if (method === 'GET' && path === '/api/auth/me')
      value = user(grants);
    else if (method === 'POST' && path === '/api/auth/login')
      value = session(grants);
    else if (method === 'GET' && path === '/api/administration/overview')
      value = overview;
    else if (method === 'GET' && path === '/api/service-categories')
      value = [];
    else if (method === 'GET' && path === '/api/services')
      value = { items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 };
    else if (method === 'GET' && path === '/api/pos/workspace')
      value = workspace;
    else if (method === 'GET' && path === '/api/pos/catalog')
      value = catalog;
    else if (method === 'GET' && path === '/api/pos/employees')
      value = [];
    else if (method === 'GET' && path === '/api/pos/held-bills')
      value = [];
    else if (method === 'GET' && path === '/api/pos/temp-invoice-lines')
      value = { branchId: 1, posNo: 1, draftContextJson: '{}', lines: [] };
    else if (method === 'PUT' && path === '/api/pos/temp-invoice-lines') {
      await route.fulfill({ status: 204, headers });
      return;
    } else {
      missing.push(method + ' ' + path);
      await route.fulfill({
        status: 501,
        contentType: 'application/json',
        headers,
        body: JSON.stringify({ title: 'No isolated UI fixture', detail: method + ' ' + path }),
      });
      return;
    }

    await route.fulfill({ status: 200, contentType: 'application/json', headers, body: JSON.stringify(value) });
  });
  return missing;
}

async function signedIn(page, base, grants = permissions) {
  const key = base === adminBase ? 'SALON.admin.session' : 'SALON.pos.session';
  await page.addInitScript(({ storageKey, currentSession }) => {
    localStorage.setItem(storageKey, JSON.stringify(currentSession));
  }, { storageKey: key, currentSession: session(grants) });
}

function catchPageErrors(page) {
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.message));
  return errors;
}

async function screenshot(page, testInfo, label) {
  const image = await page.screenshot({ fullPage: true, animations: 'disabled' });
  await testInfo.attach(label + '.png', { body: image, contentType: 'image/png' });
}

async function checkResponsive(page) {
  const widths = await page.evaluate(() => ({
    viewport: document.documentElement.clientWidth,
    document: document.documentElement.scrollWidth,
  }));
  expect.soft(widths.document, 'UI should not scroll horizontally beyond viewport').toBeLessThanOrEqual(widths.viewport + 3);
}

test('Admin login form renders and logs in through the UI', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await page.goto(adminBase + '/login');
  await expect(page.locator('input[name="login"]')).toBeVisible();
  await expect(page.locator('input[name="password"]')).toBeVisible();
  await screenshot(page, testInfo, 'admin-login');
  await page.locator('input[name="login"]').fill('owner@cloud.example');
  await page.locator('input[name="password"]').fill('demo-password');
  await page.locator('form.login-form button[type="submit"]').click();
  await expect(page).toHaveURL(/\/dashboard/);
  await expect(page.getByRole('heading', { name: 'Dashboard' }).first()).toBeVisible();
  await screenshot(page, testInfo, 'admin-dashboard');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('First-time setup wizard renders safely without touching a database', async ({ page }, testInfo) => {
  const missing = await mockApi(page, { setupCompleted: false });
  const errors = catchPageErrors(page);
  await page.goto(adminBase + '/setup');
  await expect(page.getByRole('heading', { name: 'Create your salon workspace' })).toBeVisible();
  await expect(page.getByRole('button', { name: 'Continue' })).toBeVisible();
  await screenshot(page, testInfo, 'admin-initial-setup');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Admin Users screen retains role assignment, without Account Type field', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/administration');
  await expect(page.getByRole('button', { name: 'New User' })).toBeVisible();
  await page.getByRole('button', { name: 'New User' }).click();
  await expect(page.locator('#admin-user-name')).toBeVisible();
  await expect(page.locator('#admin-user-role-section')).toBeVisible();
  await expect(page.locator('#admin-user-type')).toHaveCount(0);
  await screenshot(page, testInfo, 'admin-users-new-user');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Services screen renders its empty catalog and controls', async ({ page }, testInfo) => {
  const missing = await mockApi(page);
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase);
  await page.goto(adminBase + '/services');
  await expect(page.locator('.admin-page')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Services' }).first()).toBeVisible();
  await screenshot(page, testInfo, 'admin-services');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('POS login and catalog render with isolated product/service fixtures', async ({ page }, testInfo) => {
  const missing = await mockApi(page, { grants: ['pos.view', 'pos.create_sale'] });
  const errors = catchPageErrors(page);
  await page.goto(posBase);
  await expect(page.locator('input[name="login"]')).toBeVisible();
  await screenshot(page, testInfo, 'pos-login');
  await page.locator('input[name="login"]').fill('owner@cloud.example');
  await page.locator('input[name="password"]').fill('demo-password');
  await page.locator('form button[type="submit"]').click();
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  await expect(page.getByText('Test Shampoo').first()).toBeVisible();
  await screenshot(page, testInfo, 'pos-workspace');
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});

test('Disabled service permission hides service navigation', async ({ page }, testInfo) => {
  const grants = ['users.view'];
  const missing = await mockApi(page, { grants });
  const errors = catchPageErrors(page);
  await signedIn(page, adminBase, grants);
  await page.goto(adminBase + '/dashboard');
  await expect(page.getByRole('heading', { name: 'Dashboard' }).first()).toBeVisible();
  await expect(page.locator('a[href="/services"]')).toHaveCount(0);
  await screenshot(page, testInfo, 'admin-permission-filter');
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});
