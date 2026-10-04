import { useEffect, useState } from 'react';
import {
  ApiError,
  apiRequest,
  forbiddenSessionEvent,
  unauthorizedSessionEvent,
} from '../shared/api/apiClient';
import { usePosLocale, type PosLocale } from '../core/locale';
import { clearSession, loadSession, saveSession } from '../core/session';
import type { AuthenticatedUser, LoginResponse, PosSession } from '../core/types';
import { LoginPage } from '../features/auth/LoginPage';
import { clearPosPrivateData } from '../features/sale/posPrivacy';
import { PosApplicationShell } from '../features/shell/PosApplicationShell';

const maxTimerDelayMilliseconds = 2_147_000_000;

export function App() {
  const { locale, setLocale, t } = usePosLocale();
  const [initialSession] = useState<PosSession | null>(() => loadSession());
  const [session, setSession] = useState<PosSession | null>(initialSession);
  const [isRestoring, setIsRestoring] = useState(initialSession !== null);
  const [restoreError, setRestoreError] = useState<string | null>(null);
  const [permissionRefreshSequence, setPermissionRefreshSequence] = useState(0);

  useEffect(() => {
    function handleUnauthorizedSession() {
      discardSession(true);
      setSession(null);
      setRestoreError(t('sessionExpired'));
    }

    window.addEventListener(unauthorizedSessionEvent, handleUnauthorizedSession);
    return () => window.removeEventListener(unauthorizedSessionEvent, handleUnauthorizedSession);
  }, [t]);

  useEffect(() => {
    const refreshPermissions = () => setPermissionRefreshSequence((current) => current + 1);
    window.addEventListener(forbiddenSessionEvent, refreshPermissions);
    return () => window.removeEventListener(forbiddenSessionEvent, refreshPermissions);
  }, []);

  useEffect(() => {
    if (!session) {
      setIsRestoring(false);
      return;
    }

    const controller = new AbortController();
    setIsRestoring(true);
    setRestoreError(null);

    apiRequest<AuthenticatedUser>(
      '/api/auth/me',
      { signal: controller.signal },
      session.accessToken,
    )
      .then((user) => {
        if (!user.defaultBranchId || !user.permissions.includes('pos.view')) {
          discardSession(true);
          setSession(null);
          setRestoreError(t('permissionRequiredDetail'));
          return;
        }

        const refreshed = { ...session, user };
        saveSession(refreshed);
        setSession(refreshed);
      })
      .catch((error: unknown) => {
        if (controller.signal.aborted) return;
        discardSession(true);
        setSession(null);
        setRestoreError(
          error instanceof ApiError && error.status !== 0
            ? error.message
            : t('restoreSessionFailed'),
        );
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsRestoring(false);
      });

    return () => controller.abort();
  }, [session?.accessToken, permissionRefreshSequence, t]);

  useEffect(() => {
    if (!session) return;

    const expiresAt = Date.parse(session.expiresAtUtc);
    if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      discardSession(true);
      setSession(null);
      setRestoreError(t('sessionExpired'));
      return;
    }

    let timerId: number | undefined;
    const scheduleExpiryCheck = () => {
      const remainingMilliseconds = expiresAt - Date.now();
      if (remainingMilliseconds <= 0) {
        discardSession(true);
        setSession(null);
        setRestoreError(t('sessionExpired'));
        return;
      }

      timerId = window.setTimeout(
        scheduleExpiryCheck,
        Math.min(remainingMilliseconds, maxTimerDelayMilliseconds),
      );
    };

    scheduleExpiryCheck();
    return () => {
      if (timerId !== undefined) window.clearTimeout(timerId);
    };
  }, [session, t]);

  function logout() {
    discardSession();
    setSession(null);
    setRestoreError(null);
  }

  async function switchBranch(branchId: number): Promise<void> {
    if (!session || branchId <= 0 || branchId === session.user.currentBranchId) return;
    const response = await apiRequest<LoginResponse>(
      '/api/auth/switch-branch',
      {
        method: 'POST',
        body: JSON.stringify({ branchId }),
      },
      session.accessToken,
    );
    if (!response.user.permissions.includes('pos.view')) {
      throw new ApiError(403, t('permissionRequired'), t('permissionRequiredDetail'));
    }
    const nextSession: PosSession = {
      accessToken: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      user: response.user,
    };
    saveSession(nextSession);
    setSession(nextSession);
  }

  const languageControl = (
    <label className="locale-control">
      <span>{t('language')}</span>
      <select
        aria-label={t('language')}
        value={locale}
        onChange={(event) => setLocale(event.target.value as PosLocale)}
      >
        <option value="en">{t('english')}</option>
        <option value="ar">{t('arabic')}</option>
        <option value="hi">{t('hindi')}</option>
      </select>
    </label>
  );

  if (isRestoring) {
    return (
      <main className="loading-page">
        {languageControl}
        <p>{t('verifyingSession')}</p>
      </main>
    );
  }

  if (!session) {
    return (
      <>
        {restoreError && (
          <div className="global-alert" role="alert">
            {restoreError}
          </div>
        )}
        <LoginPage languageControl={languageControl} onAuthenticated={setSession} />
      </>
    );
  }

  if (!session.user.permissions.includes('pos.view')) {
    return (
      <main className="access-page">
        <section className="login-card">
          {languageControl}
          <p className="eyebrow" data-brand-name>
            Salon
          </p>
          <h1>{t('permissionRequired')}</h1>
          <p>{t('permissionRequiredDetail')}</p>
          <button onClick={logout} type="button">
            {t('logout')}
          </button>
        </section>
      </main>
    );
  }

  return (
    <PosApplicationShell
      languageControl={languageControl}
      session={session}
      onLogout={logout}
      onSwitchBranch={switchBranch}
    />
  );
}

function discardSession(preservePendingSale = false): void {
  clearPosPrivateData({ preservePendingSale });
  clearSession();
}
