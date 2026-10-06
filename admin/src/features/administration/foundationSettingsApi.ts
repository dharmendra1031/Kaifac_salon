import { apiRequest } from '../../core/apiClient';
import type {
  BranchSettingsOverride,
  BranchFeatureSettings,
  BookingPolicySettings,
  CustomerSignupSettings,
  FoundationSettingsOverview,
  NotificationTemplateSetting,
  TaxComponentSetting,
  TaxRateSetting,
  TaxSchemeSetting,
} from './foundationSettingsTypes';

const basePath = '/api/administration/foundation-settings';

export function getFoundationSettingsOverview(token: string) {
  return apiRequest<FoundationSettingsOverview>(`${basePath}/`, { token });
}

export function updateBookingPolicy(token: string, policy: BookingPolicySettings) {
  return apiRequest<BookingPolicySettings>(
    `${basePath}/branches/${policy.branchId}/booking-policy`,
    {
      token,
      method: 'PUT',
      body: JSON.stringify(policy),
    },
  );
}

export function updateBranchFeatures(token: string, features: BranchFeatureSettings) {
  return apiRequest<BranchFeatureSettings>(
    `${basePath}/branches/${features.branchId}/features`,
    { token, method: 'PUT', body: JSON.stringify(features) },
  );
}

export function getCustomerSignupSettings(token: string) {
  return apiRequest<CustomerSignupSettings>(`${basePath}/customer-signup`, { token });
}

export function updateCustomerSignupSettings(token: string, settings: CustomerSignupSettings) {
  return apiRequest<CustomerSignupSettings>(`${basePath}/customer-signup`, {
    token,
    method: 'PUT',
    body: JSON.stringify(settings),
  });
}

export function updateBranchSettingsOverride(token: string, settings: BranchSettingsOverride) {
  return apiRequest<BranchSettingsOverride>(`${basePath}/branches/${settings.branchId}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      currencyCode: settings.currencyCode ?? null,
      currencySymbol: settings.currencySymbol ?? null,
      currencyDecimalDigits: settings.currencyDecimalDigits ?? null,
      timeZoneId: settings.timeZoneId ?? null,
      dateFormat: settings.dateFormat ?? null,
      timeFormat: settings.timeFormat ?? null,
      invoiceRoundingMode: settings.invoiceRoundingMode ?? null,
      invoiceRoundingDecimalDigits: settings.invoiceRoundingDecimalDigits ?? null,
      isTaxEnabled: settings.isTaxEnabled ?? null,
      pricesIncludeTax: settings.pricesIncludeTax ?? null,
      versionNumber: settings.versionNumber,
    }),
  });
}

export function createTaxScheme(
  token: string,
  payload: Pick<TaxSchemeSetting, 'code' | 'name' | 'pricesIncludeTax'>,
) {
  return apiRequest<TaxSchemeSetting>(`${basePath}/tax/schemes`, {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateTaxScheme(token: string, scheme: TaxSchemeSetting) {
  return apiRequest<TaxSchemeSetting>(`${basePath}/tax/schemes/${scheme.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      name: scheme.name,
      pricesIncludeTax: scheme.pricesIncludeTax,
      versionNumber: scheme.versionNumber,
    }),
  });
}

export function changeTaxSchemeStatus(token: string, scheme: TaxSchemeSetting) {
  return apiRequest<TaxSchemeSetting>(`${basePath}/tax/schemes/${scheme.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !scheme.isActive,
      versionNumber: scheme.versionNumber,
    }),
  });
}

export function createTaxComponent(
  token: string,
  payload: Pick<TaxComponentSetting, 'taxSchemeId' | 'code' | 'name' | 'calculationOrder'>,
) {
  return apiRequest<TaxComponentSetting>(`${basePath}/tax/components`, {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateTaxComponent(token: string, component: TaxComponentSetting) {
  return apiRequest<TaxComponentSetting>(`${basePath}/tax/components/${component.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      name: component.name,
      calculationOrder: component.calculationOrder,
      versionNumber: component.versionNumber,
    }),
  });
}

export function changeTaxComponentStatus(token: string, component: TaxComponentSetting) {
  return apiRequest<TaxComponentSetting>(`${basePath}/tax/components/${component.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !component.isActive,
      versionNumber: component.versionNumber,
    }),
  });
}

export function createTaxRate(
  token: string,
  payload: Omit<TaxRateSetting, 'id' | 'scopeId' | 'isEnabled' | 'versionNumber'>,
) {
  return apiRequest<TaxRateSetting>(`${basePath}/tax/rates`, {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateTaxRate(token: string, rate: TaxRateSetting) {
  return apiRequest<TaxRateSetting>(`${basePath}/tax/rates/${rate.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      scopeType: rate.scopeType,
      branchId: rate.branchId ?? null,
      percentage: rate.percentage,
      effectiveFrom: rate.effectiveFrom,
      effectiveTo: rate.effectiveTo ?? null,
      isEnabled: rate.isEnabled,
      versionNumber: rate.versionNumber,
    }),
  });
}

export function createNotificationTemplate(
  token: string,
  payload: Omit<
    NotificationTemplateSetting,
    'id' | 'scopeId' | 'languageCode' | 'languageName' | 'isActive' | 'versionNumber'
  >,
) {
  return apiRequest<NotificationTemplateSetting>(`${basePath}/notifications`, {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateNotificationTemplate(token: string, template: NotificationTemplateSetting) {
  return apiRequest<NotificationTemplateSetting>(`${basePath}/notifications/${template.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      scopeType: template.scopeType,
      branchId: template.branchId ?? null,
      languageId: template.languageId,
      code: template.code,
      channel: template.channel,
      subject: template.subject ?? null,
      bannerImageUrl: template.bannerImageUrl ?? null,
      body: template.body,
      versionNumber: template.versionNumber,
    }),
  });
}

export function changeNotificationTemplateStatus(
  token: string,
  template: NotificationTemplateSetting,
) {
  return apiRequest<NotificationTemplateSetting>(
    `${basePath}/notifications/${template.id}/status`,
    {
      token,
      method: 'PATCH',
      body: JSON.stringify({
        isActive: !template.isActive,
        versionNumber: template.versionNumber,
      }),
    },
  );
}
