import { expect, test } from '@playwright/test';

const permissions = [
  'users.view',
  'users.manage',
  'roles.manage',
  'branches.view',
  'branches.manage',
  'settings.currency.manage',
  'settings.tax.manage',
  'settings.payments.manage',
  'settings.languages.manage',
  'settings.branch.manage',
  'marketing.manage',
];

const user = {
  userId: 'user-1',
  salonId: 'salon-1',
  defaultBranchId: 'branch-1',
  currentBranchId: 'branch-1',
  fullName: 'Salon Owner',
  userType: 'OWNER',
  email: 'owner@salon.test',
  phone: null,
  roles: ['OWNER'],
  permissions,
  branches: [{
    branchId: 'branch-1',
    code: 'MAIN',
    name: 'Main Branch',
    timeZoneId: 'Asia/Kuwait',
    isDefault: true,
  }],
};

const branch = {
  id: 'branch-1',
  code: 'MAIN',
  name: 'Main Branch',
  phone: null,
  email: null,
  addressLine1: null,
  addressLine2: null,
  locality: null,
  administrativeArea: null,
  postalCode: null,
  countryCode: 'KW',
  timeZoneId: 'Asia/Kuwait',
  isActive: true,
  versionNumber: 1,
};

const initialSettings = {
  logoUrl: null,
  countryCode: 'KW',
  currencyCode: 'KWD',
  currencySymbol: 'KD',
  currencyDecimalDigits: 3,
  timeZoneId: 'Asia/Kuwait',
  defaultLanguageCode: 'en',
  dateFormat: 'dd/MM/yyyy',
  timeFormat: 'HH:mm',
  weekStartDay: 0,
  fiscalYearStartMonth: 1,
  fiscalYearStartDay: 1,
  invoiceRoundingMode: 'HALF_UP',
  invoiceRoundingDecimalDigits: 3,
  isTaxEnabled: false,
  pricesIncludeTax: false,
  versionNumber: 1,
};

const initialLanguages = [
  { id: 'lang-en', code: 'en', name: 'English', nativeName: 'English', isRightToLeft: false, isEnabled: true, isDefault: true, isRequired: true },
  { id: 'lang-ar', code: 'ar', name: 'Arabic', nativeName: 'العربية', isRightToLeft: true, isEnabled: true, isDefault: false, isRequired: false },
];

let serverSettings = { ...initialSettings };
let serverLanguages = initialLanguages.map((language) => ({ ...language }));
let latestOverviewServed = false;

function overview() {
  return {
    branches: [branch],
    roles: [],
    permissions: [],
    users: [],
    salonSettings: serverSettings,
    languages: serverLanguages,
    paymentMethods: [],
  };
}

test.beforeEach(async ({ page }) => {
  serverSettings = { ...initialSettings };
  serverLanguages = initialLanguages.map((language) => ({ ...language }));
  latestOverviewServed = false;

  await page.addInitScript((sessionUser) => {
    sessionStorage.setItem('SALON.admin.session', JSON.stringify({
      accessToken: 'settings-regression-token',
      tokenType: 'Bearer',
      expiresAtUtc: new Date(Date.now() + 3_600_000).toISOString(),
      user: sessionUser,
    }));
  }, user);

  await page.route('**/api/auth/me', (route) => route.fulfill({ json: user }));
  await page.route('**/api/administration/overview', (route) => {
    if (serverSettings.versionNumber === 2) latestOverviewServed = true;
    return route.fulfill({ json: overview() });
  });
  await page.route('**/api/administration/foundation-settings/', (route) => route.fulfill({
    json: {
      branchSettings: [],
      bookingPolicies: [],
      taxSchemes: [],
      notificationTemplates: [],
    },
  }));
});

test('preserves salon edits and rebases version after saving languages', async ({ page }) => {
  let salonSaveBody: Record<string, unknown> | null = null;

  await page.route('**/api/administration/settings/languages', async (route) => {
    if (route.request().method() !== 'PUT') return route.continue();

    // Language save bhi SalonSettings row ko touch karta hai, isi se version advance hota hai.
    serverSettings = { ...serverSettings, defaultLanguageCode: 'ar', versionNumber: 2 };
    serverLanguages = serverLanguages.map((language) => ({
      ...language,
      isDefault: language.code === 'ar',
    }));
    await route.fulfill({ json: serverLanguages });
  });

  await page.route('**/api/administration/settings/salon', async (route) => {
    if (route.request().method() !== 'PUT') return route.continue();

    salonSaveBody = route.request().postDataJSON() as Record<string, unknown>;
    if (salonSaveBody.versionNumber !== 2) {
      return route.fulfill({
        status: 409,
        contentType: 'application/problem+json',
        json: { title: 'Administration record changed', detail: 'Stale salon settings version.' },
      });
    }

    serverSettings = { ...serverSettings, ...salonSaveBody, versionNumber: 3 } as typeof serverSettings;
    await route.fulfill({ json: serverSettings });
  });

  await page.goto('/administration');
  await page.getByRole('button', { name: 'Salon settings' }).click();

  const currencySymbol = page.getByLabel('Currency symbol');
  await expect(currencySymbol).toHaveValue('KD');
  await currencySymbol.fill('K.D.');

  await page.getByLabel('Make Arabic default').check();
  await page.getByRole('button', { name: 'Save languages' }).click();
  await expect(page.getByText('Salon languages updated.')).toBeVisible();
  await expect.poll(() => latestOverviewServed).toBe(true);

  // Sibling save ke refresh ke baad local edit lose nahi hona chahiye.
  await expect(currencySymbol).toHaveValue('K.D.');

  await page.getByRole('button', { name: 'Save salon settings' }).click();
  await expect(page.getByText('Currency, timezone, invoice and tax settings updated.')).toBeVisible();

  expect(salonSaveBody).toMatchObject({
    currencySymbol: 'K.D.',
    defaultLanguageCode: 'ar',
    versionNumber: 2,
  });
});
