import { expect, test } from '@playwright/test';
import { posBase, mockApi, signedIn, catchPageErrors, screenshot } from './fixtures.mjs';

test('POS reports keep every row reachable in Summary and Details', async ({ page }, info) => {
  const grants = ['pos.view', 'pos.create_sale', 'reports.view', 'reports.export'];
  const missing = await mockApi(page, { grants });
  const errors = catchPageErrors(page);
  const rows = Array.from({ length: 40 }, (_, i) => ({
    employeeId: i + 1, employee: 'Employee ' + (i + 1), serviceId: 1, service: 'Hair Cut',
    numberOfServices: 1, quantity: 1, grossAmount: 5, discount: 0, netAmount: 5,
    date: '2026-10-09T09:00:00Z', invoiceId: i + 1, invoiceLineId: i + 1,
    invoiceNumber: 'INV-' + String(i + 1).padStart(3, '0'),
  }));
  const fulfill = (route, body) => route.fulfill({
    status: 200, contentType: 'application/json',
    headers: { 'Access-Control-Allow-Origin': '*',
      'Access-Control-Allow-Methods': 'GET, OPTIONS',
      'Access-Control-Allow-Headers': 'authorization, content-type' },
    body: JSON.stringify(body),
  });
  await page.route('**/api/reports/pos-employee-work?**', route => fulfill(route, {
    currencyCode: 'KWD', currencyDecimalDigits: 3, canViewBranch: true,
    canExportBranch: true, totalDetails: rows.length, employees: [], services: [],
    summary: rows, details: rows,
  }));
  await page.route('**/api/reports/day-closing?**', route => fulfill(route, {
    branchName: 'Cloud Test Branch', sessions: [], currencyCode: 'KWD',
    currencyDecimalDigits: 3, cashReconciliationComplete: true,
    salesSummary: [{ label: 'Gross Sales', amount: 100 }], paymentModes: [],
    cashReconciliation: [], employeeServiceSummary: rows.slice(0, 20).map(row => ({
      employee: row.employee, serviceName: row.service, quantity: 1, netAmount: 5,
    })), serviceCategorySummary: [], finalClosing: [{ label: 'Net Collection', amount: 100 }],
    invoiceSummary: { totalInvoices: 20, paidInvoices: 20, cancelledInvoices: 0, refundInvoices: 0 },
    invoiceDetails: rows.slice(0, 20).map(row => ({
      invoiceNumber: row.invoiceNumber, itemEnglish: row.service, itemArabic: row.service,
      employeeName: row.employee, quantity: 1, grossAmount: 5, discount: 0, netAmount: 5,
    })), paymentDetails: [],
  }));
  await signedIn(page, posBase, grants);
  await page.goto(posBase);
  await expect(page.locator('.enterprise-pos-workspace')).toBeVisible();
  if (info.project.name === 'mobile') {
    await page.locator('.figma-pos-rail nav button').nth(3).click();
  } else {
    await page.locator('[aria-controls="pos-tools-dialog"]').first().click();
  }
  const dialog = page.locator('#pos-tools-dialog');
  await dialog.getByRole('button', { name: 'Reports', exact: true }).click();
  const content = dialog.locator('.pos-tools-content');
  const header = dialog.locator('.pos-tools-header');
  const employee = dialog.locator('.employee-work-report');
  const dayClosing = dialog.locator('.pos-day-closing');

  async function checkScroll(lastRow) {
    await expect(lastRow).toBeAttached();
    await content.evaluate(el => { el.scrollTop = 0; });
    await expect.poll(() => content.evaluate(el => el.scrollHeight - el.clientHeight)).toBeGreaterThan(0);
    await content.evaluate(el => { el.scrollTop = el.scrollHeight; });
    await expect.poll(() => content.evaluate(el => el.scrollTop)).toBeGreaterThan(0);
    await expect(lastRow).toBeInViewport();
    await expect(header).toBeInViewport();
  }

  await checkScroll(employee.locator('tbody tr').last().locator('td').first());
  await content.evaluate(el => { el.scrollTop = 0; });
  await screenshot(page, info, 'pos-employee-summary-redesigned');
  await employee.getByRole('button', { name: 'Detail', exact: true }).click();
  await expect(employee.locator('tbody tr')).toHaveCount(40);
  await checkScroll(employee.locator('tbody tr').last().locator('td').first());

  await content.evaluate(el => { el.scrollTop = 0; });
  await dialog.getByRole('button', { name: 'Day Closing Report', exact: true }).click();
  await checkScroll(dayClosing.locator('.pos-day-closing__preview').getByText('Net Collection', { exact: true }));
  await content.evaluate(el => { el.scrollTop = 0; });
  await screenshot(page, info, 'pos-day-closing-summary-redesigned');
  await dayClosing.getByRole('button', { name: 'Details', exact: true }).click();
  await checkScroll(dayClosing.locator('.pos-day-closing__invoice').last().locator('h5'));
  await page.keyboard.press('Escape');
  await expect(dialog).toHaveCount(0);
  expect(errors).toEqual([]);
  expect(missing).toEqual([]);
});
