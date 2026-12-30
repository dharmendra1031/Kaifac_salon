import { expect, test } from '@playwright/test';
import { adminBase, catchPageErrors, checkResponsive, session, user } from './fixtures.mjs';

test('Report rows remain visible when the separate operational summary fails', async ({ page }) => {
  const errors = catchPageErrors(page);
  const unexpectedRequests = [];
  let detailUrl;
  let exportUrl;
  await page.addInitScript(
    (currentSession) => {
      localStorage.setItem('SALON.admin.session', JSON.stringify(currentSession));
    },
    session(['reports.view', 'reports.export']),
  );

  await page.route('**/api/**', async (route) => {
    const url = new URL(route.request().url());
    let status = 200;
    let body;
    if (url.pathname === '/api/setup/status') body = { isSetupCompleted: true };
    else if (url.pathname === '/api/public/branding')
      body = { salonName: 'Cloud UI Demo', logoUrl: null };
    else if (url.pathname === '/api/auth/me') body = user(['reports.view', 'reports.export']);
    else if (url.pathname === '/api/reports/catalog')
      body = [
        {
          key: 'sales-reports',
          title: 'Sales reports',
          reports: [
            {
              key: 'sales-summary',
              title: 'Sales Summary',
              description: 'Sales by date',
              isAvailable: true,
              setupMessage: null,
            },
          ],
        },
      ];
    else if (url.pathname === '/api/reports/filter-options')
      body = {
        invoices: [],
        services: [],
        employees: [],
        customers: [],
        products: [],
        paymentMethods: [],
      };
    else if (url.pathname === '/api/reports/operational') {
      status = 500;
      body = { title: 'Operational summary unavailable' };
    } else if (url.pathname === '/api/reports/detail/sales-summary') {
      detailUrl = url;
      body = {
        reportKey: 'sales-summary',
        viewMode: 'summary',
        branchId: Number(url.searchParams.get('branchId') ?? 0),
        from: url.searchParams.get('from'),
        to: url.searchParams.get('to'),
        asOfUtc: url.searchParams.get('asOfUtc'),
        currencyCode: 'KWD',
        currencyDecimalDigits: 3,
        page: 1,
        pageSize: 25,
        totalCount: 1,
        rows: [
          {
            key: 'sale-1',
            label: 'Verified sale',
            detail: 'Main branch',
            count: 1,
            value: 12,
            secondaryValue: 0,
          },
        ],
      };
    } else if (url.pathname === '/api/reports/export/sales-summary') {
      exportUrl = url;
      await route.fulfill({
        status: 200,
        contentType: 'text/csv',
        body: 'Key,Label\nsale-1,Verified sale\n',
      });
      return;
    } else {
      status = 501;
      unexpectedRequests.push(url.pathname);
      body = { title: `Unexpected API request: ${url.pathname}` };
    }
    await route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) });
  });

  await page.goto(adminBase + '/reports');
  await expect(page.getByText('Verified sale')).toBeVisible();
  await expect(page.getByText('Operational summary unavailable').first()).toBeVisible();
  await expect(page.locator('input.date-input').first()).toHaveValue(/^\d{2}-\d{2}-\d{4}$/);
  await expect(page.locator('input.date-input').nth(1)).toHaveValue(/^\d{2}-\d{2}-\d{4}$/);
  expect(detailUrl.searchParams.get('from')).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  expect(detailUrl.searchParams.get('to')).toMatch(/^\d{4}-\d{2}-\d{2}$/);
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: 'Export CSV' }).click(),
  ]);
  expect(download.suggestedFilename()).toMatch(/^sales-summary-summary-.*\.csv$/);
  for (const field of ['from', 'to', 'asOfUtc', 'view', 'branchId']) {
    const expected =
      field === 'view' ? 'summary' : detailUrl.searchParams.get(field);
    expect(exportUrl.searchParams.get(field)).toBe(expected);
  }
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(unexpectedRequests).toEqual([]);
});

test('Day Closing keeps the supplied sections and switches between branch and cashier scope', async ({ page }) => {
  const errors = catchPageErrors(page);
  const requests = [];
  await page.addInitScript((currentSession) => {
    localStorage.setItem('SALON.admin.session', JSON.stringify(currentSession));
  }, session(['reports.view', 'reports.export']));

  await page.route('**/api/**', async (route) => {
    const url = new URL(route.request().url());
    let body;
    if (url.pathname === '/api/setup/status') body = { isSetupCompleted: true };
    else if (url.pathname === '/api/public/branding') body = { salonName: 'Cloud UI Demo', logoUrl: null };
    else if (url.pathname === '/api/auth/me') body = user(['reports.view', 'reports.export']);
    else if (url.pathname === '/api/reports/catalog') body = [{
      key: 'sales-reports', title: 'Sales reports', reports: [
        { key: 'sales-summary', title: 'Sales Summary', description: '', isAvailable: true, setupMessage: null },
        { key: 'daily-closing-report', title: 'Day Closing Report', description: '', isAvailable: true, setupMessage: null },
      ],
    }];
    else if (url.pathname === '/api/reports/filter-options') body = {
      invoices: [], services: [], employees: [], customers: [], products: [], paymentMethods: [],
    };
    else if (url.pathname === '/api/reports/operational') body = {};
    else if (['/api/reports/detail/sales-summary', '/api/reports/detail/daily-closing-report'].includes(url.pathname)) body = {
      reportKey: url.pathname.split('/').at(-1), viewMode: 'summary', branchId: 0, currencyCode: 'KWD',
      from: url.searchParams.get('from'), to: url.searchParams.get('to'),
      currencyDecimalDigits: 3, page: 1, pageSize: 25, totalCount: 0, rows: [],
    };
    else if (url.pathname === '/api/reports/day-closing') {
      requests.push(url);
      const sessionId = url.searchParams.get('registerSessionId');
      body = {
        date: url.searchParams.get('date'), branchId: 1, branchName: 'Cloud Test Branch',
        registerSessionId: sessionId ? Number(sessionId) : null,
        cashier: sessionId ? 'Ahmed' : 'All cashiers', currencyCode: 'KWD', currencyDecimalDigits: 3,
        cashReconciliationComplete: Boolean(sessionId),
        sessions: [{ id: 42, cashier: 'Ahmed', openedAtUtc: '2026-10-09T08:00:00Z', closedAtUtc: '2026-10-09T18:00:00Z' }],
        salesSummary: [{ label: 'Services', quantity: 1, amount: 10 }],
        paymentModes: [{ label: 'Cash', amount: 10 }],
        cashReconciliation: [
          { label: 'Opening Cash', amount: 5 }, { label: 'Expected Cash', amount: 15 },
          { label: 'Actual Cash Counted', amount: 15 }, { label: 'Difference', amount: 0 },
        ],
        employeeServiceSummary: [{ employee: 'Ahmed', serviceName: 'Hair Cut', numberOfServices: 1,
          quantity: 1, grossAmount: 10, discount: 0, netAmount: 10 }],
        serviceCategorySummary: [{ category: 'Hair', quantity: 1, amount: 10 }],
        invoiceSummary: { totalInvoices: 1, paidInvoices: 1, creditDueInvoices: 0,
          cancelledInvoices: 0, refundInvoices: 0 },
        finalClosing: [{ label: 'Net Collection', amount: 10 }],
      };
    } else throw new Error(`Unexpected API request: ${url.pathname}`);
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(body) });
  });

  await page.goto(adminBase + '/reports');
  await page.locator('.reports-filter-control--report select').selectOption('daily-closing-report');
  await expect(page.getByRole('button', { name: 'Apply filters' })).toBeEnabled();
  await expect(page.getByText('Apply valid date filters')).toHaveCount(0);
  await page.getByRole('combobox', { name: 'Viewing branch' }).selectOption('1');
  await expect(page.getByRole('heading', { name: 'SALON DAY CLOSING REPORT' })).toBeVisible();
  await expect(page.getByRole('heading', { name: '4. Employee-wise Service Summary' })).toBeVisible();
  for (const column of ['Employee / Service By', 'Service Name', 'No. of Services', 'Qty',
    'Gross Amount', 'Discount', 'Net Amount']) {
    await expect(page.locator('.day-closing-scroll th', { hasText: column })).toBeVisible();
  }
  await expect(page.getByText('Pending register close').first()).toBeVisible();
  await page.locator('#day-closing-session').selectOption('42');
  await expect(page.getByText('Register session #42')).toBeVisible();
  await expect(page.getByText('Pending register close')).toHaveCount(0);
  expect(requests[0].searchParams.has('registerSessionId')).toBe(false);
  expect(requests.at(-1).searchParams.get('registerSessionId')).toBe('42');
  await checkResponsive(page);
  expect(errors).toEqual([]);
});
