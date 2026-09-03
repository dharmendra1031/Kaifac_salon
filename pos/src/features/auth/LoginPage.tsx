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
      if (!response.user.defaultBranchId || !response.user.permissions.includes('pos.view')) {
        throw new ApiError(403, t('permissionRequired'), t('permissionRequiredDetail'));
      }

      const session: PosSession = {
        accessToken: response.accessToken,
        expiresAtUtc: response.expiresAtUtc,
        user: response.user,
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
