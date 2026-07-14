import type { PosSession } from './types';

const storageKey = 'kaifac.pos.session';

export function loadSession(): PosSession | null {
  const raw = sessionStorage.getItem(storageKey);
  if (!raw) return null;

  try {
    const session = JSON.parse(raw) as PosSession;
    if (!session.accessToken || !session.user || !session.expiresAtUtc) {
      clearSession();
      return null;
    }

    if (new Date(session.expiresAtUtc).getTime() <= Date.now()) {
      clearSession();
      return null;
    }

    return session;
  } catch {
    clearSession();
    return null;
  }
}

export function saveSession(session: PosSession): void {
  sessionStorage.setItem(storageKey, JSON.stringify(session));
}

export function clearSession(): void {
  sessionStorage.removeItem(storageKey);
}
