import type { AuthenticatedUser, PosSession } from './types';

const storageKey = 'kaifac.pos.session';

function isStringArray(value: unknown): value is string[] {
  return Array.isArray(value) && value.every((item) => typeof item === 'string');
}

function isAuthenticatedUser(value: unknown): value is AuthenticatedUser {
  if (!value || typeof value !== 'object') return false;
  const user = value as Partial<AuthenticatedUser>;
  return typeof user.userId === 'string' && user.userId.length > 0 &&
    typeof user.salonId === 'string' && user.salonId.length > 0 &&
    typeof user.defaultBranchId === 'string' && user.defaultBranchId.length > 0 &&
    typeof user.fullName === 'string' && user.fullName.length > 0 &&
    typeof user.userType === 'string' && user.userType.length > 0 &&
    (user.email === null || typeof user.email === 'string') &&
    (user.phone === null || typeof user.phone === 'string') &&
    isStringArray(user.roles) &&
    isStringArray(user.permissions);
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
  const raw = sessionStorage.getItem(storageKey);
  if (!raw) return null;

  try {
    const parsed: unknown = JSON.parse(raw);
    if (!isPosSession(parsed)) {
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
  sessionStorage.setItem(storageKey, JSON.stringify(session));
}

export function clearSession(): void {
  sessionStorage.removeItem(storageKey);
}
