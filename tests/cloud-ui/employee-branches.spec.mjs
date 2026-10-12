import { test, expect } from '@playwright/test';
import { adminBase, mockApi, signedIn } from './fixtures.mjs';

test('employee directory filters by branch and skills follow assigned branches', async ({ page }) => {
  const grants = ['employees.view', 'employees.manage'];
  await mockApi(page, { grants });
  await signedIn(page, adminBase, grants);
  const requests = [];
  const branches = [
    { id: 1, code: 'ONE', name: 'Branch One', canManage: true, availabilityEnabled: false, shiftsEnabled: false },
    { id: 2, code: 'TWO', name: 'Branch Two', canManage: true, availabilityEnabled: false, shiftsEnabled: false },
  ];
  await page.route('**/api/employees**', async (route) => {
    const url = new URL(route.request().url());
    if (url.pathname.endsWith('/options')) {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({
        todayLocalDate: '2026-10-12', nextEmployeeCode: 'E-9', branches,
        services: [
          { id: 11, code: 'S-1', nameEnglish: 'Cut', nameArabic: 'Cut', durationMinutes: 30, branchIds: [1] },
          { id: 12, code: 'S-2', nameEnglish: 'Color', nameArabic: 'Color', durationMinutes: 45, branchIds: [2] },
        ],
        canManageMaster: true, phoneCountryCode: '+965', phoneMinLength: 8, phoneMaxLength: 8,
      }) });
      return;
    }
    requests.push({ branchId: url.searchParams.get('branchId'), includeInactive: url.searchParams.get('includeInactive') });
    const employees = Array.from({ length: 10 }, (_, index) => ({
      id: index + 1, code: `EMP-${index + 1}`, nameEnglish: `Employee ${index + 1}`,
      nameArabic: `Employee ${index + 1}`, jobTitleEnglish: 'Stylist',
      isActive: index < 7, target: 0, branches: [{ branchId: 1, branchName: 'Branch One', isActive: true }],
    }));
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(employees) });
  });

  await page.goto(`${adminBase}/employees`);
  await expect(page.locator('#employee-directory-branch')).toContainText('All accessible branches');
  await expect.poll(() => requests.at(-1)).toEqual({ branchId: null, includeInactive: 'true' });
  await expect(page.locator('.employee-directory-row')).toHaveCount(10);
  await page.locator('#employee-directory-branch').click();
  await page.getByRole('option', { name: /Branch One/ }).click();
  await expect.poll(() => requests.at(-1)?.branchId).toBe('1');
  await page.locator('#employee-directory-branch').click();
  await page.getByRole('option', { name: /Branch Two/ }).click();
  await expect.poll(() => requests.at(-1)?.branchId).toBe('2');

  await page.getByRole('tab', { name: 'Branches & Skills' }).click();
  await expect(page.getByText('Select an assigned branch with active services before adding skills.')).toBeVisible();
  await page.getByRole('checkbox', { name: 'Branch One' }).check();
  await expect(page.getByText('Cut', { exact: true })).toBeVisible();
  await expect(page.getByText('Color', { exact: true })).toHaveCount(0);
  await page.getByRole('checkbox', { name: 'Branch Two' }).check();
  await expect(page.getByText('Color', { exact: true })).toBeVisible();
  await page.getByRole('checkbox', { name: 'Branch One' }).uncheck();
  await expect(page.getByText('Cut', { exact: true })).toHaveCount(0);
  await expect(page.getByText('Color', { exact: true })).toBeVisible();
});
