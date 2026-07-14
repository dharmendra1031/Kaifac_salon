import { useRef, useState, type FormEvent } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { saveSession } from '../../core/session';
import type { LoginResponse, PosSession } from '../../core/types';

export function LoginPage({ onAuthenticated }: { onAuthenticated: (session: PosSession) => void }) {
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || !login.trim() || !password) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    try {
      const response = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ login: login.trim(), password }),
      });
      const session: PosSession = {
        accessToken: response.accessToken,
        expiresAtUtc: response.expiresAtUtc,
        user: response.user,
      };
      saveSession(session);
      onAuthenticated(session);
      setPassword('');
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError.message
          : 'Unable to sign in to the POS.',
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <main className="login-page">
      <section className="login-card">
        <span className="brand-mark">K</span>
        <p className="eyebrow">Keifac Salon</p>
        <h1>Point of Sale</h1>
        <p>Sign in with an authorized branch user account.</p>

        {error && <div className="alert" role="alert">{error}</div>}

        <form onSubmit={handleSubmit}>
          <label>
            Email or phone
            <input
              autoComplete="username"
              disabled={isSubmitting}
              onChange={(event) => setLogin(event.target.value)}
              required
              value={login}
            />
          </label>
          <label>
            Password
            <input
              autoComplete="current-password"
              disabled={isSubmitting}
              onChange={(event) => setPassword(event.target.value)}
              required
              type="password"
              value={password}
            />
          </label>
          <button disabled={isSubmitting || !login.trim() || !password} type="submit">
            {isSubmitting ? 'Signing in…' : 'Open POS'}
          </button>
        </form>
      </section>
    </main>
  );
}
