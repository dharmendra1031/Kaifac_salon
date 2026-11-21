import { expect } from '@playwright/test';

export const adminBase = 'http://127.0.0.1:' + (process.env.CLOUD_UI_ADMIN_PORT || '5173');
export const posBase = 'http://127.0.0.1:' + (process.env.CLOUD_UI_POS_PORT || '5174');

export const permissions = [
  'users.view', 'users.manage', 'roles.manage', 'branches.view', 'branches.manage',
  'services.view', 'services.manage',
];

export function user(grants = permissions) {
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

export function session(grants = permissions) {
  return {
    accessToken: 'isolated-ui-test-token',
    tokenType: 'Bearer',
    expiresAtUtc: '2099-01-01T00:00:00Z',
    user: user(grants),
  };
}

export const overview = {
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

export const modules = [
  { id: 1, code: 'SERVICES', name: 'Services', description: 'Service catalog', isCore: true, isAllowed: true, isEnabled: true, requiredModuleCodes: [], versionNumber: 1 },
  { id: 2, code: 'PRODUCTS', name: 'Products', description: 'Retail stock', isCore: false, isAllowed: true, isEnabled: true, requiredModuleCodes: [], versionNumber: 1 },
  { id: 3, code: 'LOYALTY', name: 'Loyalty', description: 'Reward points', isCore: false, isAllowed: true, isEnabled: false, requiredModuleCodes: [], versionNumber: 1 },
];

export const workspace = {
  enabledModuleCodes: ['CUSTOMERS', 'SERVICES', 'APPOINTMENTS', 'POS', 'EMPLOYEES', 'PRODUCTS', 'MEMBERSHIP', 'PACKAGES', 'LOYALTY'],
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

export const catalog = [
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
export async function mockApi(page, {
  setupCompleted = true,
  grants = permissions,
  enabledModuleCodes = workspace.enabledModuleCodes,
} = {}) {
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
    else if (method === 'GET' && path === '/api/administration/modules')
      value = modules;
    else if (method === 'PUT' && path === '/api/administration/modules') {
      const requested = JSON.parse(request.postData() || '{}');
      value = modules.map((module) => ({
        ...module,
        isEnabled: requested.modules?.find((entry) => entry.moduleId === module.id)?.isEnabled ?? module.isEnabled,
        versionNumber: module.versionNumber + 1,
      }));
    }
    else if (method === 'GET' && path === '/api/service-categories')
      value = [];
    else if (method === 'GET' && path === '/api/services')
      value = {
        items: [], page: 1, pageSize: 20, totalCount: 0,
        currencyCode: 'KWD', currencySymbol: 'KD', currencyDecimalDigits: 3,
        branches: [{ id: 1, code: 'MAIN', name: 'Cloud Test Branch', canManage: true }],
        canViewAllBranches: true, canManageServiceMaster: true,
      };
    else if (method === 'GET' && path === '/api/service-packages/options')
      value = {
        currencyCode: 'KWD', currencySymbol: 'KWD', currencyDecimalDigits: 3,
        todayLocalDate: '2026-10-09', services: [], branches: [], canManagePackageMaster: false,
      };
    else if (method === 'GET' && path === '/api/branch-service-prices')
      value = { currencyCode: 'KWD', currencySymbol: 'KWD', currencyDecimalDigits: 3, items: [] };
    else if (method === 'GET' && path === '/api/pos/workspace')
      value = {
        ...workspace,
        enabledModuleCodes,
        branch: {
          ...workspace.branch,
          canCreateSale: grants.includes('pos.create_sale'),
          canApplyDiscount: grants.includes('pos.apply_discount'),
          canRefund: grants.includes('pos.refund'),
          canVoid: grants.includes('pos.void'),
        },
      };
    else if (method === 'GET' && path === '/api/pos/catalog')
      value = catalog;
    else if (method === 'POST' && path === '/api/pos/quote') {
      const sale = JSON.parse(request.postData() || '{}').sale;
      const lines = sale.lines.map((entry, index) => {
        const item = catalog.find((row) => row.type === entry.type && row.id === entry.itemId);
        if (!item) throw new Error('Unexpected POS quote item in UI fixture');
        const gross = entry.quantity * item.unitPrice;
        return {
          id: null, displayOrder: index + 1, type: item.type, itemId: item.id,
          code: item.code, nameEnglish: item.nameEnglish, nameArabic: item.nameArabic,
          quantity: entry.quantity, unitPrice: item.unitPrice, grossAmount: gross,
          discountAmount: 0, taxAmount: 0, totalAmount: gross,
        };
      });
      const grossAmount = lines.reduce((total, line) => total + line.grossAmount, 0);
      value = {
        localBusinessDate: sale.localBusinessDate,
        lines,
        totals: {
          grossAmount, discountAmount: 0, taxableAmount: grossAmount,
          taxAmount: 0, roundingAmount: 0, grandTotalAmount: grossAmount,
          currencyCode: 'KWD', currencyDecimalDigits: 3,
        },
      };
    }
    else if (method === 'GET' && path === '/api/pos/employees')
      value = [];
    else if (method === 'GET' && path === '/api/pos/held-bills')
      value = [];
    else if (method === 'GET' && path === '/api/pos/invoices')
      value = { items: [], page: 1, pageSize: 30, totalCount: 0, totalPages: 0 };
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

export async function signedIn(page, base, grants = permissions) {
  const key = base === adminBase ? 'SALON.admin.session' : 'SALON.pos.session';
  await page.addInitScript(({ storageKey, currentSession }) => {
    localStorage.setItem(storageKey, JSON.stringify(currentSession));
  }, { storageKey: key, currentSession: session(grants) });
}

export function catchPageErrors(page) {
  const errors = [];
  page.on('pageerror', (error) => errors.push(error.message));
  return errors;
}

export async function screenshot(page, testInfo, label) {
  const image = await page.screenshot({ fullPage: true, animations: 'disabled' });
  await testInfo.attach(label + '.png', { body: image, contentType: 'image/png' });
}

export async function checkResponsive(page) {
  const widths = await page.evaluate(() => ({
    viewport: document.documentElement.clientWidth,
    document: document.documentElement.scrollWidth,
  }));
  expect.soft(widths.document, 'UI should not scroll horizontally beyond viewport').toBeLessThanOrEqual(widths.viewport + 3);
}

