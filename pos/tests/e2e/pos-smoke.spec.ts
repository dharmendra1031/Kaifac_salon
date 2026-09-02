import { expect, test, type Locator, type Page } from '@playwright/test';

const branchId = '11111111-1111-1111-1111-111111111111';
const serviceId = '22222222-2222-2222-2222-222222222222';
const secondServiceId = '22222222-2222-2222-3333-222222222222';
const productId = '33333333-3333-3333-3333-333333333333';
const membershipId = '44444444-4444-4444-4444-444444444444';
const packageId = '55555555-5555-5555-5555-555555555555';
const appointmentId = 'aaaaaaaa-1111-2222-3333-bbbbbbbbbbbb';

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
    'customers.view',
    'customers.manage',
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

const branding = {
  salonId: user.salonId,
  salonCode: 'DEMO',
  salonName: 'Demo Salon',
  logoUrl: null,
  businessPhone: '+91 98765 43210',
  businessEmail: 'hello@demo.test',
};

test('submits browser-autofilled credentials without requiring an input event', async ({ page }) => {
  let submitted: { login: string; password: string } | null = null;
  await page.route('**/api/public/branding**', (route) => route.fulfill({
    status: 200,
    contentType: 'application/json',
    body: JSON.stringify(branding),
  }));
  await page.route('**/api/auth/login', async (route) => {
    submitted = route.request().postDataJSON() as { login: string; password: string };
    await route.fulfill({
      status: 401,
      contentType: 'application/problem+json',
      body: JSON.stringify({ title: 'Invalid credentials', detail: 'Use a valid account.' }),
    });
  });

  await page.goto('/');
  await page.evaluate(() => {
    const setAutofillValue = (selector: string, value: string) => {
      const input = document.querySelector<HTMLInputElement>(selector);
      const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set;
      if (!input || !setter) throw new Error(`Unable to autofill ${selector}.`);
      setter.call(input, value);
    };
    setAutofillValue('input[name="login"]', 'autofill@example.com');
    setAutofillValue('input[name="password"]', 'autofill-password');
  });

  const submit = page.getByRole('button', { name: 'Open POS' });
  await expect(submit).toBeEnabled();
  await submit.click();
  await expect.poll(() => submitted).toEqual({
    login: 'autofill@example.com',
    password: 'autofill-password',
  });
});

const workspace = {
  branch: {
    id: branchId,
    code: 'MAIN',
    name: 'Main Branch',
    salonName: branding.salonName,
    phone: '+91 98765 43210',
    email: 'main@demo.test',
    addressLine1: '12 Salon Street',
    addressLine2: null,
    locality: 'Hyderabad',
    administrativeArea: 'Telangana',
    postalCode: '500001',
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
    durationMinutes: 30,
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
    id: secondServiceId,
    type: 'SERVICE',
    code: 'SRV002',
    nameEnglish: 'Beard Styling',
    nameArabic: 'Beard Styling',
    unitOfMeasure: 'SERVICE',
    unitPrice: 300,
    availableQuantity: 0,
    trackStock: false,
    durationMinutes: 20,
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
    validityDays: 365,
    discountPercentage: 10,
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
    validityDays: 90,
    includedServiceCount: 3,
  },
];

async function openMockedPos(
  page: Page,
  branchPatch: Partial<typeof workspace.branch> = {},
): Promise<string[]> {
  const pageErrors: string[] = [];
  page.on('pageerror', (error) => pageErrors.push(error.message));

  await page.addInitScript((storedSession) => {
    window.sessionStorage.setItem('SALON.pos.session', JSON.stringify(storedSession));
  }, session);

  await page.route('**/api/**', async (route) => {
    const url = new URL(route.request().url());
    const path = url.pathname;
    let response: unknown;

    if (path === '/api/public/branding') {
      response = branding;
    } else if (path === '/api/auth/me') {
      response = user;
    } else if (path === '/api/pos/workspace') {
      response = { ...workspace, branch: { ...workspace.branch, ...branchPatch } };
    } else if (path === '/api/pos/catalog') {
      const search = (url.searchParams.get('search') ?? '').trim().toLowerCase();
      response = search
        ? catalog.filter((item) => [item.code, item.nameEnglish, item.nameArabic]
            .some((value) => value.toLowerCase().includes(search)))
        : catalog;
    } else if (path === '/api/pos/appointments') {
      response = { items: [{ id: appointmentId, appointmentNumber: 'APT-001', branchId, branchCode: 'MAIN', branchName: 'Main Branch', customerId: '99999999-9999-9999-9999-999999999999', customerDisplayName: 'Meera Iyer', customerMobile: '9876543210', source: 'WALK_IN', status: 'CHECKED_IN', localAppointmentDate: '2026-07-25', localStartTime: '10:00:00', localEndTime: '10:30:00', startAtUtc: '2026-07-25T04:30:00Z', endAtUtc: '2026-07-25T05:00:00Z', serviceCount: 1, employeeNames: ['Asha'], versionNumber: 1 }], page: 1, pageSize: 100, totalCount: 1, totalPages: 1 };
    } else if (path === `/api/pos/appointments/${appointmentId}`) {
      response = { id: appointmentId, appointmentNumber: 'APT-001', branchId, customerId: '99999999-9999-9999-9999-999999999999', customerCode: 'CUS001', customerDisplayName: 'Meera Iyer', customerMobile: '9876543210', guestName: null, guestMobileNormalized: null, status: 'CHECKED_IN', localAppointmentDate: '2026-07-25', localStartTime: '10:00:00', localEndTime: '10:30:00', services: [{ serviceId, serviceCode: 'SRV001', serviceNameEnglish: 'Haircut', serviceNameArabic: 'Haircut', quantity: 1, employees: [{ employeeId: '88888888-8888-8888-8888-888888888888', employeeCode: 'EMP001', employeeNameEnglish: 'Asha', employeeNameArabic: 'Asha', isPrimary: true }] }] };
    } else if (path === '/api/pos/employees') {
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
    } else if (path === '/api/customers' && route.request().method() === 'POST') {
      const payload = route.request().postDataJSON() as { fullName: string; mobile: string };
      response = {
        id: '99999999-9999-9999-9999-999999999999',
        code: 'CUS001',
        fullName: payload.fullName,
        mobile: payload.mobile,
      };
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
      const request = route.request().postDataJSON() as { sale: { lines: Array<{ itemId: string; type: string; quantity: number }> } };
      const lines = request.sale.lines.map((line, index) => {
        const item = catalog.find((candidate) => candidate.id === line.itemId)!;
        const total = item.unitPrice * line.quantity;
        return { id: null, displayOrder: index + 1, type: item.type, itemId: item.id, code: item.code, nameEnglish: item.nameEnglish, nameArabic: item.nameArabic, quantity: line.quantity, unitPrice: item.unitPrice, grossAmount: total, discountAmount: 0, taxAmount: 0, totalAmount: total };
      });
      const grossAmount = lines.reduce((total, line) => total + line.totalAmount, 0);
      response = {
        localBusinessDate: '2026-07-25',
        lines,
        totals: {
          grossAmount,
          discountAmount: 0,
          taxableAmount: grossAmount,
          taxAmount: 0,
          roundingAmount: 0,
          grandTotalAmount: grossAmount,
          currencyCode: 'INR',
          currencyDecimalDigits: 2,
        },
      };
    } else if (path === '/api/pos/sales') {
      const request = route.request().postDataJSON() as { sale: { guestName: string; lines: Array<{ itemId: string; type: string; quantity: number }> }; payments: Array<{ amount: number; cashTenderedAmount: number | null }> };
      const lines = request.sale.lines.map((line, index) => {
        const item = catalog.find((candidate) => candidate.id === line.itemId)!;
        const total = item.unitPrice * line.quantity;
        return { id: `line-${index}`, displayOrder: index + 1, type: item.type, itemId: item.id, code: item.code, nameEnglish: item.nameEnglish, nameArabic: item.nameArabic, quantity: line.quantity, unitPrice: item.unitPrice, grossAmount: total, discountAmount: 0, taxAmount: 0, totalAmount: total };
      });
      const grossAmount = lines.reduce((total, line) => total + line.totalAmount, 0);
      response = {
        invoice: { id: 'invoice-1', invoiceNumber: 'INV-0001', branchId, customerDisplayName: request.sale.guestName, localBusinessDate: '2026-07-25', status: 'COMPLETED', settlementStatus: 'PAID', grandTotalAmount: grossAmount, refundedAmount: 0, currencyCode: 'INR', versionNumber: 1 },
        lines,
        payments: request.payments.map((payment, index) => ({ id: `payment-${index}`, paymentNumber: `PAY-${index + 1}`, methodCode: 'CASH', methodName: 'Cash', amount: payment.amount, cashTenderedAmount: payment.cashTenderedAmount, cashChangeReturnedAmount: Math.max((payment.cashTenderedAmount ?? payment.amount) - payment.amount, 0), status: 'COMPLETED' })),
        totals: { grossAmount, discountAmount: 0, taxableAmount: grossAmount, taxAmount: 0, roundingAmount: 0, grandTotalAmount: grossAmount, currencyCode: 'INR', currencyDecimalDigits: 2 },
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
  await expect(page.locator('.figma-pos-rail__brand')).toContainText('Demo Salon POS');
  await expect(page.getByRole('button', { name: /^All/ })).toBeVisible();
  return pageErrors;
}

test('loads the POS workspace and adds a catalog item', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await expect(page.getByText('Haircut').first()).toBeVisible();
  const firstCardBox = await page.locator('.enterprise-catalog-card').first().boundingBox();
  expect(firstCardBox?.y).toBeLessThan(430);
  await page.getByRole('button', { name: 'Add' }).first().click();
  const billHeading = page.getByRole('heading', { name: 'Current bill' });
  if (!(await billHeading.isVisible())) {
    await page.getByRole('button', { name: /^Cart/ }).click();
  }
  await expect(billHeading).toBeVisible();
  await expect(page.locator('.enterprise-cart-line .line-main > div:first-child > strong', { hasText: 'Haircut' })).toBeVisible();
  const selectedCatalogCard = page.locator('.enterprise-catalog-card', { hasText: 'Haircut' });
  await expect(selectedCatalogCard).toHaveClass(/is-in-cart/);
  await expect(selectedCatalogCard.locator('.enterprise-card-quantity')).toHaveText('1');
  await expect(page.getByLabel('POS navigation').getByRole('button', { name: 'Barcode', exact: true })).toBeVisible();

  expect(pageErrors).toEqual([]);
});

test('loads qualified employees on the initial checkout request', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByRole('button', { name: 'Add' }).first().click();
  await page.getByRole('button', { name: 'More: Haircut' }).click();

  const employee = page.getByRole('combobox', { name: 'Employee' });
  await expect(employee).toBeEnabled();
  await expect(employee.getByRole('option', { name: 'EMP001 · Asha' })).toHaveCount(1);
  expect(pageErrors).toEqual([]);
});

test('opens POS tools and adds an item through barcode search', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByLabel('POS navigation').getByRole('button', { name: 'Barcode', exact: true }).click();
  const toolsDialog = page.getByRole('dialog', { name: 'POS tools' });
  await expect(toolsDialog.getByRole('heading', { name: 'POS tools' })).toBeVisible();

  const barcodeInput = page.getByPlaceholder('Scan barcode or enter product code');
  await barcodeInput.fill('PRD001');
  await page.getByRole('button', { name: 'Add item' }).click();

  await expect(page.getByText(/Added to the bill/)).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('creates a customer in the large modal and selects it on the bill', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByLabel('POS quick actions').getByRole('button', { name: 'New customer' }).click();
  const customerDialog = page.getByRole('dialog', { name: 'Create new customer' });
  await expect(customerDialog).toBeVisible();
  const dialogBox = await customerDialog.boundingBox();
  expect(dialogBox?.width).toBeGreaterThan(page.viewportSize()!.width > 720 ? 700 : 300);
  await customerDialog.getByLabel('Full name').fill('Meera Iyer');
  await customerDialog.getByLabel('Mobile number').fill('9876543210');
  await customerDialog.getByRole('button', { name: 'Create and select customer' }).click();

  await expect(customerDialog).toBeHidden();
  await expect(page.getByText('Meera Iyer')).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('completes a cash sale and shows the invoice confirmation', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByRole('button', { name: 'Add' }).first().click();
  const billHeading = page.getByRole('heading', { name: 'Current bill' });
  if (!(await billHeading.isVisible())) await page.getByRole('button', { name: /^Cart/ }).click();
  const payButton = page.getByRole('button', { name: /Pay now/ });
  await expect(payButton).toBeEnabled();
  await payButton.click();
  await page.locator('.modern-confirm-payment').click();
  await page.locator('.modern-payment-confirm button').last().click();

  await expect(page.getByRole('heading', { name: 'INV-0001', exact: true })).toBeVisible();
  const receipt = page.locator('.printable-receipt');
  await expect(receipt).toContainText(branding.salonName);
  await expect(receipt).toContainText('Main Branch · MAIN');
  await expect(receipt).toContainText('POS Test User');
  await expect(receipt).toContainText('12 Salon Street, Hyderabad, Telangana, 500001');
  await page.emulateMedia({ media: 'print' });
  await expect(receipt).toBeVisible();
  await expect(page.locator('.completed-actions')).toBeHidden();
  expect(pageErrors).toEqual([]);
});

test('keeps payment blocked when the branch cannot create sales', async ({ page }) => {
  const pageErrors = await openMockedPos(page, { canCreateSale: false });

  await page.getByRole('button', { name: 'Add' }).first().click();
  const billHeading = page.getByRole('heading', { name: 'Current bill' });
  if (!(await billHeading.isVisible())) await page.getByRole('button', { name: /^Cart/ }).click();

  await expect(page.getByRole('button', { name: /Pay now/ })).toBeDisabled();
  await expect(page.getByText('This register cannot create sales.')).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('attaches a checked-in appointment and adds its service', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByLabel('POS quick actions').getByRole('button', { name: 'Attach appointment' }).click();
  const appointmentSelect = page.getByLabel('Appointment');
  await expect(appointmentSelect).toBeFocused();
  await appointmentSelect.selectOption(appointmentId);

  const billHeading = page.getByRole('heading', { name: 'Current bill' });
  if (!(await billHeading.isVisible())) await page.getByRole('button', { name: /^Cart/ }).click();
  await expect(page.getByText('Meera Iyer')).toBeVisible();
  await expect(page.locator('.enterprise-cart-line .line-main > div:first-child > strong', { hasText: 'Haircut' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('holds and restores a bill without losing its cart lines', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.getByRole('button', { name: 'Add' }).first().click();
  const quickActions = page.getByLabel('POS quick actions');
  if (!(await quickActions.isVisible())) await page.getByRole('button', { name: /^Catalog/ }).click();
  await page.getByLabel('POS quick actions').getByRole('button', { name: 'Hold bill' }).click();
  const toolsDialog = page.getByRole('dialog', { name: 'POS tools' });
  await toolsDialog.getByPlaceholder('Example: Chair 2 or customer name').fill('Chair 2');
  await toolsDialog.getByRole('button', { name: 'Hold current bill' }).click();

  await expect(page.getByRole('button', { name: /^POS tools/ })).toBeVisible();
  await page.getByRole('button', { name: /^POS tools/ }).click();
  const reopenedTools = page.getByRole('dialog', { name: 'POS tools' });
  await expect(reopenedTools.getByText('Chair 2')).toBeVisible();
  await Promise.all([
    page.waitForEvent('load'),
    reopenedTools.getByRole('button', { name: 'Restore' }).click(),
  ]);

  const billHeading = page.locator('.enterprise-pos-cart').getByRole('heading', { name: 'Current bill' });
  if (page.viewportSize()!.width <= 940) await page.getByRole('button', { name: /^Cart/ }).click();
  await expect(billHeading).toBeVisible();
  await expect(page.locator('.enterprise-cart-line .line-main > div:first-child > strong', { hasText: 'Haircut' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('opens the cashier profile and logs out on every viewport', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  const profileButton = page.getByRole('button', { name: /Cashier profile: POS Test User/ });
  await expect(profileButton).toBeVisible();
  await profileButton.click();
  const logoutButton = page.getByRole('button', { name: 'Log out' });
  await expect(logoutButton).toBeVisible();
  if (page.viewportSize()!.width <= 1280) {
    const profileMenu = page.locator('.enterprise-profile__menu');
    await expect(profileMenu.getByRole('combobox', { name: 'Branch' })).toBeVisible();
    await expect(profileMenu.getByRole('combobox', { name: 'Language' })).toBeVisible();
    await expect(profileMenu.getByText('Network available')).toBeVisible();
    await expect(profileMenu.getByText('2026-07-25')).toBeVisible();
  }
  await logoutButton.click();

  await expect(page.getByRole('heading', { name: 'Point of Sale' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('keeps the catalog available for rapid item entry on compact viewports', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.locator('.enterprise-catalog-card', { hasText: 'Haircut' }).getByRole('button', { name: 'Add' }).click();
  if (page.viewportSize()!.width <= 940) {
    await expect(page.getByLabel('POS quick actions')).toBeVisible();
    await expect(page.locator('.enterprise-catalog-card', { hasText: 'Haircut' })).toBeVisible();
    await expect(page.getByRole('heading', { name: 'Current bill' })).toBeHidden();
  }
  await expect(page.locator('.enterprise-card-quantity', { hasText: '1' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('offers customer creation immediately when a benefit item requires a customer', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.locator('.enterprise-catalog-card', { hasText: 'Silver Membership' }).getByRole('button', { name: 'Add' }).click();
  await expect(page.getByRole('dialog', { name: 'Create new customer' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('attaching an appointment preserves manually added service lines', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.locator('.enterprise-catalog-card', { hasText: 'Beard Styling' }).getByRole('button', { name: 'Add' }).click();
  await page.getByLabel('POS quick actions').getByRole('button', { name: 'Attach appointment' }).click();
  await page.getByLabel('Appointment').selectOption(appointmentId);
  if (page.viewportSize()!.width <= 940) await page.getByRole('button', { name: /^Cart/ }).click();

  await expect(page.locator('.enterprise-cart-line', { hasText: 'Haircut' })).toBeVisible();
  await expect(page.locator('.enterprise-cart-line', { hasText: 'Beard Styling' })).toBeVisible();
  expect(pageErrors).toEqual([]);
});

test('keeps checkout summary reachable while the customer panel is open', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.locator('.enterprise-catalog-card', { hasText: 'Haircut' }).getByRole('button', { name: 'Add' }).click();
  if (page.viewportSize()!.width <= 940) await page.getByRole('button', { name: /^Cart/ }).click();
  await page.getByRole('button', { name: 'Change' }).click();

  await expect(page.getByLabel('Appointment')).toBeVisible();
  const payButton = page.getByRole('button', { name: /Pay now/ });
  await expect(payButton).toBeVisible();
  const payBox = await payButton.boundingBox();
  expect(payBox).not.toBeNull();
  expect(payBox!.y + payBox!.height).toBeLessThanOrEqual(page.viewportSize()!.height);
  expect(pageErrors).toEqual([]);
});

test('keeps customer modal actions visible on a short screen', async ({ page }) => {
  await page.setViewportSize({ width: 390, height: 600 });
  const pageErrors = await openMockedPos(page);

  await page.getByLabel('POS quick actions').getByRole('button', { name: 'New customer' }).click();
  const customerDialog = page.getByRole('dialog', { name: 'Create new customer' });
  const saveButton = customerDialog.getByRole('button', { name: 'Create and select customer' });
  await expect(saveButton).toBeVisible();
  const saveBox = await saveButton.boundingBox();
  expect(saveBox).not.toBeNull();
  expect(saveBox!.y + saveBox!.height).toBeLessThanOrEqual(600);
  expect(pageErrors).toEqual([]);
});

test('renders meaningful compact header controls without page overflow', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  for (const control of [
    page.locator('.phase-four-launcher'),
    page.getByRole('button', { name: /^POS tools/ }),
  ]) {
    await expect(control).toBeVisible();
    await expect(control.locator('svg')).toHaveCount(1);
  }
  const dimensions = await page.evaluate(() => ({ client: document.documentElement.clientWidth, scroll: document.documentElement.scrollWidth }));
  expect(dimensions.scroll).toBeLessThanOrEqual(dimensions.client);
  expect(pageErrors).toEqual([]);
});

test('keeps desktop header controls separated at real workstation widths', async ({ page }, testInfo) => {
  test.skip(testInfo.project.name !== 'desktop-chromium', 'Desktop header geometry is covered once.');
  await page.setViewportSize({ width: 1920, height: 900 });
  const pageErrors = await openMockedPos(page);

  const expectSeparated = async (controls: Locator[]) => {
    const boxes = await Promise.all(controls.map((control) => control.boundingBox()));
    expect(boxes.every(Boolean)).toBe(true);
    for (let index = 1; index < boxes.length; index += 1) {
      expect(boxes[index - 1]!.x + boxes[index - 1]!.width).toBeLessThanOrEqual(boxes[index]!.x);
    }
  };

  const invoices = page.locator('.phase-four-launcher');
  const tools = page.getByRole('button', { name: /^POS tools/ });
  const branch = page.locator('.enterprise-pos-header > .modern-pos-session > .enterprise-branch-control select');
  const language = page.locator('.enterprise-pos-header > .modern-pos-session > .locale-control select');
  const profile = page.getByRole('button', { name: /Cashier profile: POS Test User/ });

  await expectSeparated([invoices, tools, branch, language, profile]);
  await expect(page.locator('.enterprise-brand > div small')).toHaveText('Salon POS · MAIN');
  const wideTextFits = await page.evaluate(() => {
    const brand = document.querySelector<HTMLElement>('.enterprise-brand > div small');
    const cashier = document.querySelector<HTMLElement>('.enterprise-profile__trigger strong');
    return Boolean(brand && cashier && brand.scrollWidth <= brand.clientWidth && cashier.scrollWidth <= cashier.clientWidth);
  });
  expect(wideTextFits).toBe(true);

  await page.setViewportSize({ width: 1366, height: 768 });
  await expectSeparated([invoices, tools, branch, language, profile]);

  await page.setViewportSize({ width: 1280, height: 768 });
  await expectSeparated([invoices, tools, profile]);
  await expect(branch).toBeHidden();
  await expect(language).toBeHidden();
  await profile.click();
  const profileMenu = page.locator('.enterprise-profile__menu');
  await expect(profileMenu.getByRole('combobox', { name: 'Branch' })).toBeVisible();
  await expect(profileMenu.getByRole('combobox', { name: 'Language' })).toBeVisible();

  const dimensions = await page.evaluate(() => ({ client: document.documentElement.clientWidth, scroll: document.documentElement.scrollWidth }));
  expect(dimensions.scroll).toBeLessThanOrEqual(dimensions.client);
  expect(pageErrors).toEqual([]);
});

test('uses readable supporting text sizes for catalog and checkout hints', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  const metaSize = await page.locator('.enterprise-card-meta span').first().evaluate((element) => Number.parseFloat(getComputedStyle(element).fontSize));
  expect(metaSize).toBeGreaterThanOrEqual(10);
  if (page.viewportSize()!.width <= 940) await page.getByRole('button', { name: /^Cart/ }).click();
  const paymentHintSize = await page.locator('.enterprise-payment-hint').evaluate((element) => Number.parseFloat(getComputedStyle(element).fontSize));
  expect(paymentHintSize).toBeGreaterThanOrEqual(10);
  expect(pageErrors).toEqual([]);
});

test('applies or discards bill options explicitly without leaking draft edits', async ({ page }) => {
  const pageErrors = await openMockedPos(page);

  await page.locator('.enterprise-catalog-card', { hasText: 'Haircut' }).getByRole('button', { name: /Add/ }).click();
  if (page.viewportSize()!.width <= 1024) await page.getByRole('button', { name: /^Cart/ }).click();
  await page.getByRole('button', { name: 'Bill options' }).click();

  let dialog = page.getByRole('dialog', { name: 'Bill options' });
  await expect(dialog).toBeVisible();
  await expect(dialog.getByText('Nothing changes until you apply.', { exact: false })).toBeVisible();
  const backdropOpacity = await page.locator('.bill-options-shell > .enterprise-drawer-backdrop').evaluate((element) => Number.parseFloat(getComputedStyle(element).opacity));
  expect(backdropOpacity).toBeLessThanOrEqual(0.3);

  await dialog.getByLabel('Discount value').fill('50');
  await dialog.getByLabel('Discount reason').fill('First attempt');
  await dialog.getByLabel(/Sale notes/).fill('Discard this note');
  await dialog.getByRole('button', { name: 'Cancel' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('button', { name: 'Bill options' }).click();
  dialog = page.getByRole('dialog', { name: 'Bill options' });
  await expect(dialog.getByLabel('Discount value')).toHaveValue('');
  await expect(dialog.getByLabel('Discount reason')).toHaveValue('');
  await expect(dialog.getByLabel(/Sale notes/)).toHaveValue('');

  await dialog.getByLabel('Discount value').fill('10');
  await dialog.getByRole('button', { name: 'Apply changes' }).click();
  await expect(dialog.getByRole('alert')).toHaveText('Reason is required.');
  await dialog.getByLabel('Discount reason').fill('Loyalty adjustment');
  await dialog.getByLabel(/Sale notes/).fill('Approved by floor manager');
  await dialog.getByRole('button', { name: 'Apply changes' }).click();
  await expect(dialog).toBeHidden();

  await page.getByRole('button', { name: 'Bill options' }).click();
  dialog = page.getByRole('dialog', { name: 'Bill options' });
  await expect(dialog.getByLabel('Discount value')).toHaveValue('10');
  await expect(dialog.getByLabel('Discount reason')).toHaveValue('Loyalty adjustment');
  await expect(dialog.getByLabel(/Sale notes/)).toHaveValue('Approved by floor manager');
  await page.keyboard.press('Escape');
  await expect(dialog).toBeHidden();
  expect(pageErrors).toEqual([]);
});
