import { useRef, useState, type FormEvent, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../shared/api/apiClient';
import { usePosLocale } from '../../core/locale';
import { saveSession } from '../../core/session';
import type { LoginResponse, PosSession } from '../../core/types';

const fallbackLogoUrl = '/salon-logo.png';

export function LoginPage({
  languageControl,
  onAuthenticated,
}: {
  languageControl: ReactNode;
  onAuthenticated: (session: PosSession) => void;
}) {
  const { t } = usePosLocale();
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  async function resolvePosSession(initialResponse: LoginResponse): Promise<LoginResponse> {
    if (initialResponse.user.permissions.includes('pos.view')) return initialResponse;

    // Authentication ka default branch Admin use-case ke liye valid ho sakta hai,
    // lekin cashier ki POS permission kisi doosri assigned branch par ho sakti hai.
    // Backend se signed branch session lekar hi permission decide karte hain.
    for (const branch of initialResponse.user.branches) {
      if (branch.branchId === initialResponse.user.currentBranchId) continue;

      try {
        const switchedResponse = await apiRequest<LoginResponse>(
          '/api/auth/switch-branch',
          {
            method: 'POST',
            body: JSON.stringify({ branchId: branch.branchId }),
          },
          initialResponse.accessToken,
        );
        if (switchedResponse.user.permissions.includes('pos.view')) return switchedResponse;
      } catch (switchError) {
        // Branch assignment can change between login and branch resolution. A branch
        // specific 403 is safe to skip; auth/network/server failures must surface.
        if (switchError instanceof ApiError && switchError.status === 403) continue;
        throw switchError;
      }
    }

    throw new ApiError(403, t('permissionRequired'), t('permissionRequiredDetail'));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const normalizedLogin = String(formData.get('login') ?? login).trim();
    const submittedPassword = String(formData.get('password') ?? password);
    if (submitLock.current || !normalizedLogin || !submittedPassword) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    try {
      const response = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ login: normalizedLogin, password: submittedPassword }),
      });
      if (!response.user.defaultBranchId) {
        throw new ApiError(403, t('permissionRequired'), t('permissionRequiredDetail'));
      }

      const posResponse = await resolvePosSession(response);
      const session: PosSession = {
        accessToken: posResponse.accessToken,
        expiresAtUtc: posResponse.expiresAtUtc,
        user: posResponse.user,
      };
      saveSession(session);
      onAuthenticated(session);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError && requestError.status !== 0
          ? requestError.message
          : t('unableToSignIn'),
      );
    } finally {
      setPassword('');
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <main className="login-page">
      <section className="login-card">
        <div className="login-card__toolbar">{languageControl}</div>
        <img
          className="brand-mark brand-mark--official"
          data-brand-logo
          src={fallbackLogoUrl}
          alt="Salon"
        />
        <p className="eyebrow" data-brand-name>
          Salon
        </p>
        <h1>{t('pointOfSale')}</h1>
        <p>{t('authorizedAccount')}</p>

        {error && (
          <div className="alert" role="alert">
            {error}
          </div>
        )}

        <form onSubmit={handleSubmit}>
          <label>
            {t('emailOrPhone')}
            <input
              autoComplete="username"
              disabled={isSubmitting}
              name="login"
              onChange={(event) => {
                setError(null);
                setLogin(event.target.value);
              }}
              required
              value={login}
            />
          </label>
          <label>
            {t('password')}
            <input
              autoComplete="current-password"
              disabled={isSubmitting}
              name="password"
              onChange={(event) => {
                setError(null);
                setPassword(event.target.value);
              }}
              required
              type="password"
              value={password}
            />
          </label>
          <button disabled={isSubmitting} type="submit">
            {isSubmitting ? t('signingIn') : t('openPos')}
          </button>
        </form>

        <div className="pos-login-powered-by" aria-label="Powered by Keifac">
          <span>POWERED BY</span>
          <img src="/keifac-logo.png" alt="Keifac" />
        </div>
      </section>
    </main>
  );
}
