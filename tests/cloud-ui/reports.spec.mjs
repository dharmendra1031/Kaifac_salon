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
        branchId: 1,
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
  const [download] = await Promise.all([
    page.waitForEvent('download'),
    page.getByRole('button', { name: 'Export CSV' }).click(),
  ]);
  expect(download.suggestedFilename()).toMatch(/^sales-summary-summary-.*\.csv$/);
  for (const field of ['from', 'to', 'asOfUtc', 'view', 'branchId']) {
    const expected =
      field === 'view' ? 'summary' : field === 'branchId' ? '1' : detailUrl.searchParams.get(field);
    expect(exportUrl.searchParams.get(field)).toBe(expected);
  }
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(unexpectedRequests).toEqual([]);
});
