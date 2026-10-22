import { apiRequest } from '../../core/apiClient';
import type {
  AdministrationBranch,
  AdministrationLanguage,
  AdministrationModule,
  AdministrationOverview,
  AdministrationPaymentMethod,
  AdministrationRole,
  AdministrationSalonSettings,
  AdministrationUser,
  AdministrationUserPayload,
} from './administrationTypes';

type CreateBranchPayload = Omit<
  AdministrationBranch,
  'id' | 'countryCode' | 'isActive' | 'versionNumber'
>;

export function getAdministrationOverview(token: string) {
  return apiRequest<AdministrationOverview>('/api/administration/overview', { token });
}

export function getAdministrationModules(token: string) {
  return apiRequest<AdministrationModule[]>('/api/administration/modules', { token });
}

export function updateAdministrationModules(token: string, modules: AdministrationModule[]) {
  return apiRequest<AdministrationModule[]>('/api/administration/modules', {
    token,
    method: 'PUT',
    body: JSON.stringify({
      modules: modules.map((module) => ({
        moduleId: module.id,
        isEnabled: module.isEnabled,
        versionNumber: module.versionNumber,
      })),
    }),
  });
}

export function createAdministrationBranch(token: string, payload: CreateBranchPayload) {
  return apiRequest<AdministrationBranch>('/api/administration/branches', {
    token,
    method: 'POST',
    body: JSON.stringify({
      code: payload.code,
      name: payload.name,
      posNo: payload.posNo,
      monthlySalesTarget: payload.monthlySalesTarget ?? null,
      coverImageUrl: payload.coverImageUrl ?? null,
      galleryImageUrlsJson: payload.galleryImageUrlsJson ?? null,
      phone: payload.phone ?? null,
      email: payload.email ?? null,
      addressLine1: payload.addressLine1 ?? null,
      addressLine2: payload.addressLine2 ?? null,
      locality: payload.locality ?? null,
      administrativeArea: payload.administrativeArea ?? null,
      postalCode: payload.postalCode ?? null,
      timeZoneId: payload.timeZoneId,
    }),
  });
}

export function updateAdministrationBranch(token: string, branch: AdministrationBranch) {
  return apiRequest<AdministrationBranch>(`/api/administration/branches/${branch.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      code: branch.code,
      name: branch.name,
      posNo: branch.posNo,
      monthlySalesTarget: branch.monthlySalesTarget ?? null,
      coverImageUrl: branch.coverImageUrl ?? null,
      galleryImageUrlsJson: branch.galleryImageUrlsJson ?? null,
      phone: branch.phone ?? null,
      email: branch.email ?? null,
      addressLine1: branch.addressLine1 ?? null,
      addressLine2: branch.addressLine2 ?? null,
      locality: branch.locality ?? null,
      administrativeArea: branch.administrativeArea ?? null,
      postalCode: branch.postalCode ?? null,
      timeZoneId: branch.timeZoneId,
      versionNumber: branch.versionNumber,
    }),
  });
}

export function changeAdministrationBranchStatus(token: string, branch: AdministrationBranch) {
  return apiRequest<AdministrationBranch>(`/api/administration/branches/${branch.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !branch.isActive,
      versionNumber: branch.versionNumber,
    }),
  });
}

export function createAdministrationRole(
  token: string,
  payload: Pick<AdministrationRole, 'code' | 'name' | 'description' | 'permissionIds'>,
) {
  return apiRequest<AdministrationRole>('/api/administration/roles', {
    token,
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export function updateAdministrationRole(token: string, role: AdministrationRole) {
  return apiRequest<AdministrationRole>(`/api/administration/roles/${role.id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      name: role.name,
      description: role.description ?? null,
      permissionIds: role.permissionIds,
      versionNumber: role.versionNumber,
    }),
  });
}

export function changeAdministrationRoleStatus(token: string, role: AdministrationRole) {
  return apiRequest<AdministrationRole>(`/api/administration/roles/${role.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !role.isActive,
      versionNumber: role.versionNumber,
    }),
  });
}

export function createAdministrationUser(token: string, payload: AdministrationUserPayload) {
  return apiRequest<AdministrationUser>('/api/administration/users', {
    token,
    method: 'POST',
    body: JSON.stringify({
      fullName: payload.fullName,
      avatarUrl: payload.avatarUrl,
      email: payload.email,
      phone: payload.phone,
      userType: payload.userType,
      password: payload.password,
      employeeId: payload.employeeId ?? null,
      branches: payload.branches,
      roles: payload.roles,
    }),
  });
}

export function updateAdministrationUser(
  token: string,
  id: number,
  payload: AdministrationUserPayload,
) {
  return apiRequest<AdministrationUser>(`/api/administration/users/${id}`, {
    token,
    method: 'PUT',
    body: JSON.stringify({
      fullName: payload.fullName,
      avatarUrl: payload.avatarUrl,
      email: payload.email,
      phone: payload.phone,
      userType: payload.userType,
      newPassword: payload.newPassword ?? null,
      employeeId: payload.employeeId ?? null,
      branches: payload.branches,
      roles: payload.roles,
      versionNumber: payload.versionNumber,
    }),
  });
}

export function changeAdministrationUserStatus(token: string, user: AdministrationUser) {
  return apiRequest<AdministrationUser>(`/api/administration/users/${user.id}/status`, {
    token,
    method: 'PATCH',
    body: JSON.stringify({
      isActive: !user.isActive,
      versionNumber: user.versionNumber,
    }),
  });
}

export function updateAdministrationSalonSettings(
  token: string,
  settings: AdministrationSalonSettings,
) {
  return apiRequest<AdministrationSalonSettings>('/api/administration/settings/salon', {
    token,
    method: 'PUT',
    body: JSON.stringify(settings),
  });
}

export function updateAdministrationLanguages(
  token: string,
  defaultLanguageCode: string,
  enabledLanguageCodes: string[],
) {
  return apiRequest<AdministrationLanguage[]>('/api/administration/settings/languages', {
    token,
    method: 'PUT',
    body: JSON.stringify({ defaultLanguageCode, enabledLanguageCodes }),
  });
}

export function updateAdministrationPaymentMethods(
  token: string,
  paymentMethods: AdministrationPaymentMethod[],
) {
  return apiRequest<AdministrationPaymentMethod[]>('/api/administration/settings/payment-methods', {
    token,
    method: 'PUT',
    body: JSON.stringify({
      paymentMethods: paymentMethods.map((item) => ({
        paymentMethodId: item.id,
        displayName: item.displayName,
        displayOrder: item.displayOrder,
        isEnabled: item.isEnabled,
        providerCode: item.providerCode ?? null,
        secretReference: item.secretReference ?? null,
        versionNumber: item.versionNumber,
      })),
    }),
  });
}
