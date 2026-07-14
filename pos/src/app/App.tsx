import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../core/apiClient';
import { clearSession, loadSession, saveSession } from '../core/session';
import type { AuthenticatedUser, PosSession } from '../core/types';
import { LoginPage } from '../features/auth/LoginPage';
import { PosShell } from '../features/shell/PosShell';

export function App() {
  const [session, setSession] = useState<PosSession | null>(() => loadSession());
  const [isRestoring, setIsRestoring] = useState(() => loadSession() !== null);
  const [restoreError, setRestoreError] = useState<string | null>(null);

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
        const refreshed = { ...session, user };
        saveSession(refreshed);
        setSession(refreshed);
      })
      .catch((error: unknown) => {
        if (controller.signal.aborted) return;
        clearSession();
        setSession(null);
        setRestoreError(
          error instanceof ApiError ? error.message : 'Unable to restore the POS session.',
        );
      })
      .finally(() => {
        if (!controller.signal.aborted) setIsRestoring(false);
      });

    return () => controller.abort();
    // Session verification runs only when the stored access token changes.
  }, [session?.accessToken]);

  function logout() {
    clearSession();
    setSession(null);
  }

  if (isRestoring) {
    return <main className="loading-page">Verifying secure POS session…</main>;
  }

  if (!session) {
    return (
      <>
        {restoreError && <div className="global-alert">{restoreError}</div>}
        <LoginPage onAuthenticated={setSession} />
      </>
    );
  }

  if (!session.user.permissions.includes('pos.view')) {
    return (
      <main className="access-page">
        <section className="login-card">
          <p className="eyebrow">Access denied</p>
          <h1>POS permission required</h1>
          <p>This account does not have the pos.view permission for the current session.</p>
          <button onClick={logout} type="button">Log out</button>
        </section>
      </main>
    );
  }

  return <PosShell session={session} onLogout={logout} />;
}
