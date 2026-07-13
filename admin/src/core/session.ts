import type { LoginResponse } from './types';

const sessionStorageKey = 'kaifac.admin.session';

export function loadSession(): LoginResponse | null {
  const storedValue = window.sessionStorage.getItem(sessionStorageKey);
  if (!storedValue) {
    return null;
  }

  try {
    const session = JSON.parse(storedValue) as LoginResponse;
    const expiresAt = Date.parse(session.expiresAtUtc);

    if (!session.accessToken || !Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      clearSession();
      return null;
    }

    return session;
  } catch {
    clearSession();
    return null;
  }
}

export function saveSession(session: LoginResponse): void {
  window.sessionStorage.setItem(sessionStorageKey, JSON.stringify(session));
}

export function clearSession(): void {
  window.sessionStorage.removeItem(sessionStorageKey);
}
