import {
  createContext,
  type PropsWithChildren,
  useContext,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { apiRequest, unauthorizedSessionEvent } from '../core/apiClient';
import { clearSession, loadSession, saveSession } from '../core/session';
import type { AuthenticatedUser, LoginResponse } from '../core/types';

interface AuthContextValue {
  session: LoginResponse | null;
  isBootstrapping: boolean;
  signIn: (session: LoginResponse) => void;
  signOut: () => void;
  switchBranch: (branchId: string) => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);
const maxTimerDelayMilliseconds = 2_147_000_000;

export function AuthProvider({ children }: PropsWithChildren) {
  const [session, setSession] = useState<LoginResponse | null>(() => loadSession());
  const [isBootstrapping, setIsBootstrapping] = useState(true);

  useEffect(() => {
    let isMounted = true;

    async function verifyStoredSession() {
      if (!session) {
        if (isMounted) setIsBootstrapping(false);
        return;
      }

      try {
        const user = await apiRequest<AuthenticatedUser>('/api/auth/me', {
          token: session.accessToken,
        });

        if (!isMounted) return;
        const refreshedSession = { ...session, user };
        saveSession(refreshedSession);
        setSession(refreshedSession);
      } catch {
        clearSession();
        if (isMounted) setSession(null);
      } finally {
        if (isMounted) setIsBootstrapping(false);
      }
    }

    void verifyStoredSession();

    return () => {
      isMounted = false;
    };
    // Stored session is intentionally verified only during provider startup.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    function handleUnauthorizedSession() {
      clearSession();
      setSession(null);
    }

    window.addEventListener(unauthorizedSessionEvent, handleUnauthorizedSession);
    return () =>
      window.removeEventListener(unauthorizedSessionEvent, handleUnauthorizedSession);
  }, []);

  useEffect(() => {
    if (!session) return;

    const expiresAt = Date.parse(session.expiresAtUtc);
    if (!Number.isFinite(expiresAt) || expiresAt <= Date.now()) {
      clearSession();
      setSession(null);
      return;
    }

    let timerId: number | undefined;
    const scheduleExpiryCheck = () => {
      const remainingMilliseconds = expiresAt - Date.now();
      if (remainingMilliseconds <= 0) {
        clearSession();
        setSession(null);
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
  }, [session]);

  const value = useMemo<AuthContextValue>(
    () => ({
      session,
      isBootstrapping,
      signIn: (nextSession) => {
        saveSession(nextSession);
        setSession(nextSession);
      },
      signOut: () => {
        clearSession();
        setSession(null);
      },
      switchBranch: async (branchId) => {
        if (!session || branchId === session.user.currentBranchId) return;

        const nextSession = await apiRequest<LoginResponse>('/api/auth/switch-branch', {
          method: 'POST',
          token: session.accessToken,
          body: JSON.stringify({ branchId }),
        });

        saveSession(nextSession);
        setSession(nextSession);
      },
    }),
    [isBootstrapping, session],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider.');
  }

  return context;
}
