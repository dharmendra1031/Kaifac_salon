import type { AuthenticatedUser, LoginResponse } from './types';

const sessionStorageKey = 'SALON.admin.session';

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isEntityId(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value > 0;
}

function hasValidBranches(value: unknown): boolean {
  return (
    Array.isArray(value) &&
    value.length > 0 &&
    value.every((branch) => {
      if (!branch || typeof branch !== 'object') return false;
      const item = branch as Record<string, unknown>;
      return (
        isEntityId(item.branchId) &&
        typeof item.code === 'string' &&
        typeof item.name === 'string' &&
        typeof item.timeZoneId === 'string' &&
        typeof item.isDefault === 'boolean'
      );
    })
  );
}

function isAuthenticatedUser(value: unknown): value is AuthenticatedUser {
  if (!value || typeof value !== 'object') return false;
  const user = value as Partial<AuthenticatedUser>;
  const validBranches = hasValidBranches(user.branches);
  const branchIds = validBranches
    ? (user.branches as AuthenticatedUser['branches']).map((branch) => branch.branchId)
    : [];
  return (
    isEntityId(user.userId) &&
    isEntityId(user.salonId) &&
    isEntityId(user.defaultBranchId) &&
    isEntityId(user.currentBranchId) &&
    typeof user.fullName === 'string' &&
    user.fullName.length > 0 &&
    typeof user.userType === 'string' &&
    user.userType.length > 0 &&
    (user.email === null || typeof user.email === 'string') &&
    (user.phone === null || typeof user.phone === 'string') &&
    isStringArray(user.roles) &&
    isStringArray(user.permissions) &&
    validBranches &&
    branchIds.includes(user.defaultBranchId) &&
    branchIds.includes(user.currentBranchId)
  );
}

function isLoginResponse(value: unknown): value is LoginResponse {
  if (!value || typeof value !== 'object') return false;
  const session = value as Partial<LoginResponse>;
  if (typeof session.accessToken !== 'string' || session.accessToken.length === 0) return false;
  if (typeof session.tokenType !== 'string' || session.tokenType.length === 0) return false;
  if (typeof session.expiresAtUtc !== 'string' || session.expiresAtUtc.length === 0) return false;
  if (!isAuthenticatedUser(session.user)) return false;

  const expiresAt = Date.parse(session.expiresAtUtc);
  return Number.isFinite(expiresAt) && expiresAt > Date.now();
}

export function loadSession(): LoginResponse | null {
  try {
    const storedValue = window.localStorage.getItem(sessionStorageKey);
    if (!storedValue) return null;

    const parsed: unknown = JSON.parse(storedValue);
    if (!isLoginResponse(parsed)) {
      // String-ID legacy session ko ek baar discard karke fresh numeric session lo.
      clearSession();
      return null;
    }

    return parsed;
  } catch {
    clearSession();
    return null;
  }
}

export function saveSession(session: LoginResponse): void {
  if (!isLoginResponse(session)) {
    throw new Error('Cannot persist an invalid or expired admin session.');
  }

  try {
    window.localStorage.setItem(sessionStorageKey, JSON.stringify(session));
    window.sessionStorage.removeItem(sessionStorageKey);
  } catch {
    // The in-memory session remains usable when browser storage is unavailable.
  }
}

export function clearSession(): void {
  try {
    window.localStorage.removeItem(sessionStorageKey);
    window.sessionStorage.removeItem(sessionStorageKey);
  } catch {
    // Storage can be unavailable in restricted browser contexts.
  }
}
