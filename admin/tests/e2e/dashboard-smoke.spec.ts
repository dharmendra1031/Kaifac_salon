import { expect, test } from '@playwright/test';

const user = {
  userId: 'user-1',
  salonId: 'salon-1',
  defaultBranchId: 'branch-1',
  currentBranchId: 'branch-1',
  fullName: 'Keifac Owner',
  userType: 'OWNER',
  email: 'owner@keifac.test',
  phone: null,
  roles: ['OWNER'],
  permissions: ['appointments.view', 'appointments.manage', 'customers.view', 'inventory.view', 'reports.view'],
  branches: [{ branchId: 'branch-1', code: 'MAIN', name: 'Main Branch', timeZoneId: 'Asia/Kolkata', isDefault: true }],
};

test.beforeEach(async ({ page }) => {
  await page.addInitScript((sessionUser) => {
    sessionStorage.setItem('kaifac.admin.session', JSON.stringify({
      accessToken: 'dashboard-test-token',
      tokenType: 'Bearer',
      expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
      user: sessionUser,
    }));
  }, user);
  await page.route('**/api/auth/me', (route) => route.fulfill({ json: user }));
  await page.route('**/api/reports/operational?**', (route) => {
    const today = new Date();
    const dailySales = Array.from({ length: 7 }, (_, index) => {
      const date = new Date(today);
      date.setDate(date.getDate() - (6 - index));
      const iso = `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
      return { date: iso, invoiceCount: index + 2, grossSales: 1800 + index * 250, discounts: 50, tax: 80, refunds: 0, netSales: 1750 + index * 250 };
    });
    return route.fulfill({ json: {
      branchId: 'branch-1', branchCode: 'MAIN', branchName: 'Main Branch', from: dailySales[0].date, to: dailySales[6].date,
      currencyCode: 'INR', currencyDecimalDigits: 2, grossSales: 17850, discounts: 350, tax: 560, refunds: 200,
      netSales: 17300, invoiceCount: 35, appointmentCount: 3, appointmentStatuses: [],
      paymentMethods: [{ code: 'CARD', value: 11000, count: 20 }, { code: 'CASH', value: 6300, count: 15 }],
      dailySales, topServices: [{ code: 'Hair styling', value: 6800, count: 9 }, { code: 'Facial', value: 4200, count: 5 }],
      topProducts: [], topEmployees: [], lowStockProductCount: 1,
    } });
  });
  await page.route('**/api/appointments?**', (route) => route.fulfill({ json: {
    items: [
      { id: 'a1', appointmentNumber: 'APT-1', branchId: 'branch-1', branchCode: 'MAIN', branchName: 'Main Branch', customerId: 'c1', customerDisplayName: 'Aarav Sharma', customerMobile: '9999999999', source: 'ADMIN', status: 'CONFIRMED', localAppointmentDate: '2026-07-25', localStartTime: '10:00:00', localEndTime: '11:00:00', startAtUtc: '', endAtUtc: '', versionNumber: 1, serviceCount: 2, employeeNames: ['Priya'] },
      { id: 'a2', appointmentNumber: 'APT-2', branchId: 'branch-1', branchCode: 'MAIN', branchName: 'Main Branch', customerId: null, customerDisplayName: 'Walk-in customer', customerMobile: null, source: 'WALK_IN', status: 'IN_SERVICE', localAppointmentDate: '2026-07-25', localStartTime: '11:30:00', localEndTime: '12:00:00', startAtUtc: '', endAtUtc: '', versionNumber: 1, serviceCount: 1, employeeNames: ['Neha'] },
    ], page: 1, pageSize: 100, totalCount: 2, totalPages: 1,
  } }));
  await page.route('**/api/inventory/balances?**', (route) => route.fulfill({ json: {
    items: [{ branchId: 'branch-1', productId: 'p1', productCode: 'SH-01', productNameEnglish: 'Repair Shampoo', productNameArabic: '', unitOfMeasure: 'pcs', primaryBarcode: null, quantityOnHand: 2, quantityReserved: 0, availableQuantity: 2, reorderLevel: 5, averageUnitCost: 300, stockValue: 600, isLowStock: true, lastMovementAtUtc: null, versionNumber: 1 }],
    page: 1, pageSize: 6, totalCount: 1, totalPages: 1,
  } }));
});

test('renders live operational dashboard without horizontal overflow', async ({ page }) => {
  const errors: string[] = [];
  page.on('pageerror', (error) => errors.push(error.message));
  await page.goto('/dashboard');

  await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible();
  await expect(page.getByText('Today net sales')).toBeVisible();
  await expect(page.getByText('Aarav Sharma')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Attention & appointments' })).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Sales trend' })).toBeVisible();
  await expect.poll(() => page.evaluate(() => document.documentElement.scrollWidth <= document.documentElement.clientWidth + 1)).toBe(true);
  expect(errors).toEqual([]);
});
