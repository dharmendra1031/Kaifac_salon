import {
  createContext,
  type PropsWithChildren,
  useContext,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { ApiError, apiRequest, unauthorizedSessionEvent } from '../core/apiClient';
import { clearSession, loadSession, saveSession } from '../core/session';
import type { AuthenticatedUser, LoginResponse } from '../core/types';

export type SessionEndReason = 'expired' | 'unauthorized' | 'invalid';

interface AuthContextValue {
  session: LoginResponse | null;
  isBootstrapping: boolean;
  sessionEndReason: SessionEndReason | null;
  clearSessionEndReason: () => void;
  signIn: (session: LoginResponse) => void;
  signOut: () => void;
  switchBranch: (branchId: number) => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);
const maxTimerDelayMilliseconds = 2_147_000_000;

export function AuthProvider({ children }: PropsWithChildren) {
  const [session, setSession] = useState<LoginResponse | null>(() => loadSession());
  const [isBootstrapping, setIsBootstrapping] = useState(true);
  const [sessionEndReason, setSessionEndReason] = useState<SessionEndReason | null>(null);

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
      } catch (requestError) {
        if (!isMounted) return;

        // Temporary API/network failure par valid local session ko wipe nahi karna; sirf auth rejection session ko invalidate karega.
        if (requestError instanceof ApiError && requestError.status !== 401 && requestError.status !== 403) {
          return;
        }

        clearSession();
        setSession(null);
        setSessionEndReason('invalid');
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
      setSessionEndReason('unauthorized');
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
      setSessionEndReason('expired');
      return;
    }

    let timerId: number | undefined;
    const scheduleExpiryCheck = () => {
      const remainingMilliseconds = expiresAt - Date.now();
      if (remainingMilliseconds <= 0) {
        clearSession();
        setSession(null);
        setSessionEndReason('expired');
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
      sessionEndReason,
      clearSessionEndReason: () => setSessionEndReason(null),
      signIn: (nextSession) => {
        saveSession(nextSession);
        setSessionEndReason(null);
        setSession(nextSession);
      },
      signOut: () => {
        clearSession();
        setSessionEndReason(null);
        setSession(null);
      },
      switchBranch: async (branchId) => {
        if (!session || branchId <= 0 || branchId === session.user.currentBranchId) return;

        const nextSession = await apiRequest<LoginResponse>('/api/auth/switch-branch', {
          method: 'POST',
          token: session.accessToken,
          body: JSON.stringify({ branchId }),
        });

        saveSession(nextSession);
        setSession(nextSession);
      },
    }),
    [isBootstrapping, session, sessionEndReason],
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
