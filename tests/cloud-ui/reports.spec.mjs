import { expect, test } from '@playwright/test';
import { adminBase, catchPageErrors, checkResponsive, session, user } from './fixtures.mjs';

test('Report rows remain visible when the separate operational summary fails', async ({ page }) => {
  const errors = catchPageErrors(page);
  const unexpectedRequests = [];
  await page.addInitScript(
    (currentSession) => {
      localStorage.setItem('SALON.admin.session', JSON.stringify(currentSession));
    },
    session(['reports.view']),
  );

  await page.route('**/api/**', async (route) => {
    const url = new URL(route.request().url());
    let status = 200;
    let body;
    if (url.pathname === '/api/setup/status') body = { isSetupCompleted: true };
    else if (url.pathname === '/api/public/branding')
      body = { salonName: 'Cloud UI Demo', logoUrl: null };
    else if (url.pathname === '/api/auth/me') body = user(['reports.view']);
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
    } else if (url.pathname === '/api/reports/detail/sales-summary')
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
    else {
      status = 501;
      unexpectedRequests.push(url.pathname);
      body = { title: `Unexpected API request: ${url.pathname}` };
    }
    await route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) });
  });

  await page.goto(adminBase + '/reports');
  await expect(page.getByText('Verified sale')).toBeVisible();
  await expect(page.getByText('Operational summary unavailable').first()).toBeVisible();
  await checkResponsive(page);
  expect(errors).toEqual([]);
  expect(unexpectedRequests).toEqual([]);
});
