import { expect, test, type Page } from '@playwright/test';

const branchId = '11111111-1111-1111-1111-111111111111';
const serviceId = '22222222-2222-2222-2222-222222222222';
const productId = '33333333-3333-3333-3333-333333333333';
const membershipId = '44444444-4444-4444-4444-444444444444';
const packageId = '55555555-5555-5555-5555-555555555555';

const user = {
  userId: 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa',
  salonId: 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb',
  defaultBranchId: branchId,
  currentBranchId: branchId,
  fullName: 'POS Test User',
  userType: 'SALON_STAFF',
  email: 'pos@example.test',
  phone: null,
  roles: ['Cashier'],
  permissions: [
    'pos.view',
    'pos.create_sale',
    'pos.apply_discount',
    'pos.refund',
    'pos.void',
  ],
  branches: [
    {
      branchId,
      code: 'MAIN',
      name: 'Main Branch',
      timeZoneId: 'Asia/Kolkata',
      isDefault: true,
    },
  ],
};

const session = {
  accessToken: 'browser-smoke-token',
  expiresAtUtc: '2099-12-31T23:59:59Z',
  user,
};

const workspace = {
  branch: {
    id: branchId,
    code: 'MAIN',
    name: 'Main Branch',
    countryCode: 'IN',
    currencyCode: 'INR',
    currencyDecimalDigits: 2,
    timeZoneId: 'Asia/Kolkata',
    todayLocalDate: '2026-07-25',
    canCreateSale: true,
    canApplyDiscount: true,
    canRefund: true,
    canVoid: true,
  },
  paymentMethods: [
    {
      salonPaymentMethodId: '66666666-6666-6666-6666-666666666666',
      code: 'CASH',
      name: 'Cash',
      displayOrder: 1,
      isCash: true,
      providerCode: null,
    },
    {
      salonPaymentMethodId: '77777777-7777-7777-7777-777777777777',
      code: 'UPI',
      name: 'UPI',
      displayOrder: 2,
      isCash: false,
      providerCode: null,
    },
  ],
};

const catalog = [
  {
    id: serviceId,
    type: 'SERVICE',
    code: 'SRV001',
    nameEnglish: 'Haircut',
    nameArabic: 'قص الشعر',
    unitOfMeasure: 'SERVICE',
    unitPrice: 500,
    availableQuantity: 0,
    trackStock: false,
  },
  {
    id: productId,
    type: 'PRODUCT',
    code: 'PRD001',
    nameEnglish: 'Salon Shampoo',
    nameArabic: 'شامبو الصالون',
    unitOfMeasure: 'PCS',
    unitPrice: 250,
    availableQuantity: 12,
    trackStock: true,
  },
  {
    id: membershipId,
    type: 'MEMBERSHIP',
    code: 'MEM001',
    nameEnglish: 'Silver Membership',
    nameArabic: 'العضوية الفضية',
    unitOfMeasure: 'MEMBERSHIP',
    unitPrice: 1500,
    availableQuantity: 0,
    trackStock: false,
  },
  {
    id: packageId,
    type: 'PACKAGE',
    code: 'PKG001',
    nameEnglish: 'Grooming Package',
    nameArabic: 'باقة العناية',
    unitOfMeasure: 'PACKAGE',
    unitPrice: 2000,
    availableQuantity: 0,
    trackStock: false,
  },
];

async function openMockedPos(page: Page): Promise<string[]> {
  const pageErrors: string[] = [];
  page.on('pageerror', (error) => pageErrors.push(error.message));

  await page.addInitScript((storedSession) => {
    window.sessionStorage.setItem('kaifac.pos.session', JSON.stringify(storedSession));
  }, session);

  await page.route('**/api/**', async (route) => {
    const url = new URL(route.request().url());
    const path = url.pathname;
    let response: unknown;

    if (path === '/api/auth/me') {
      response = user;
    } else if (path === '/api/pos/workspace') {
      response = workspace;
    } else if (path === '/api/pos/catalog') {
      const search = (url.searchParams.get('search') ?? '').trim().toLowerCase();
      response = search
        ? catalog.filter((item) => [item.code, item.nameEnglish, item.nameArabic]
            .some((value) => value.toLowerCase().includes(search)))
        : catalog;
    } else if (path === '/api/appointments/') {
      response = { items: [], page: 1, pageSize: 100, totalCount: 0, totalPages: 0 };
    } else if (path === '/api/employees/') {
      response = [
        {
          id: '88888888-8888-8888-8888-888888888888',
          code: 'EMP001',
          nameEnglish: 'Asha',
          nameArabic: 'آشا',
          jobTitleEnglish: 'Stylist',
          jobTitleArabic: 'مصففة شعر',
          isBookable: true,
          isActive: true,
          skills: [{ serviceId, isBookable: true, isActive: true }],
        },
      ];
    } else if (path === '/api/customers/') {
      response = { items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 0 };
    } else if (path === '/api/pos/customers') {
      response = [];
    } else if (path === '/api/pos/customer-benefits') {
      response = {
        customer: {
          id: '99999999-9999-9999-9999-999999999999',
          code: 'CUS001',
          fullName: 'Test Customer',
          mobile: '9999999999',
        },
        loyalty: { currentPoints: 120, lastTransactionAtUtc: null },
        memberships: [],
        packages: [],
      };
    } else if (path === '/api/pos/invoices') {
      response = { items: [], page: 1, pageSize: 30, totalCount: 0, totalPages: 0 };
    } else if (path === '/api/pos/quote') {
      response = {
        localBusinessDate: '2026-07-25',
        lines: [],
        totals: {
          grossAmount: 0,
          discountAmount: 0,
          taxableAmount: 0,
          taxAmount: 0,
          roundingAmount: 0,
          grandTotalAmount: 0,
          currencyCode: 'INR',
          currencyDecimalDigits: 2,
        },
      };
    } else {
      await route.fulfill({
        status: 404,
        contentType: 'application/json',
        body: JSON.stringify({ title: 'Mock route missing', detail: path }),
      });
      return;
    }

    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify(response),
    });
  });

  await page.goto('/');
  await expect(page.locator('img[alt="Keifac"]:visible')).toHaveCount(1);
  await expect(page.getByRole('heading', { name: 'New sale' })).toBeVisible();
  return pageErrors;
}

test('loads the POS workspace and adds a catalog item', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await expect(page.getByText('Haircut').first()).toBeVisible();
  await page.getByRole('button', { name: 'Add' }).first().click();
  const billHeading = page.getByRole('heading', { name: 'Current bill' });
  if (!(await billHeading.isVisible())) {
    await page.getByRole('button', { name: /^Cart/ }).click();
  }
  await expect(billHeading).toBeVisible();
  await expect(page.getByText('Haircut').last()).toBeVisible();
  await expect(page.getByRole('button', { name: 'Tools', exact: true })).toBeVisible();

  expect(pageErrors).toEqual([]);
});

test('opens Phase 5 tools and adds an item through barcode search', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByRole('button', { name: 'Tools', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'POS tools' })).toBeVisible();
  await page.getByRole('button', { name: /Barcode/ }).click();

  const barcodeInput = page.getByPlaceholder('Scan barcode or enter product code');
  await barcodeInput.fill('PRD001');
  await page.getByRole('button', { name: 'Add item' }).click();

  await expect(page.getByText(/Added to the bill/)).toBeVisible();
  expect(pageErrors).toEqual([]);
});
