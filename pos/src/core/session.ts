import type { AuthenticatedUser, PosSession } from './types';

const storageKey = 'SALON.pos.session';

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
        isEntityId(item.posNo) &&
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

function isPosSession(value: unknown): value is PosSession {
  if (!value || typeof value !== 'object') return false;
  const session = value as Partial<PosSession>;
  if (typeof session.accessToken !== 'string' || session.accessToken.length === 0) return false;
  if (typeof session.expiresAtUtc !== 'string' || session.expiresAtUtc.length === 0) return false;
  if (!isAuthenticatedUser(session.user)) return false;

  const expiresAt = Date.parse(session.expiresAtUtc);
  return Number.isFinite(expiresAt) && expiresAt > Date.now();
}

export function loadSession(): PosSession | null {
  try {
    const raw = window.localStorage.getItem(storageKey);
    if (!raw) return null;

    const parsed: unknown = JSON.parse(raw);
    if (!isPosSession(parsed)) {
      // Legacy string-ID sessions are intentionally discarded once. A fresh
      // login stores the numeric-ID contract and avoids mixed string/number state.
      clearSession();
      return null;
    }

    return parsed;
  } catch {
    clearSession();
    return null;
  }
}

export function saveSession(session: PosSession): void {
  if (!isPosSession(session)) {
    throw new Error('Cannot persist an invalid or expired POS session.');
  }

  try {
    window.localStorage.setItem(storageKey, JSON.stringify(session));
    window.sessionStorage.removeItem(storageKey);
  } catch {
    // The in-memory POS session remains usable when browser storage is unavailable.
  }
}

export function clearSession(): void {
  try {
    window.localStorage.removeItem(storageKey);
    window.sessionStorage.removeItem(storageKey);
  } catch {
    // Storage can be unavailable in restricted browser contexts.
  }
}
