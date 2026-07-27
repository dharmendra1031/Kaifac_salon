import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { LanguageSelect, useLocale } from '../../app/LocaleProvider';
import { ApiError, apiRequest, getFieldError } from '../../core/apiClient';
import type { InitialSetupStatus, LoginResponse } from '../../core/types';
import {
  AuthLayout,
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
  ActionButton
} from '../../shared/ui';

export function LoginPage() {
  const navigate = useNavigate();
  const { session, signIn } = useAuth();
  const { t } = useLocale();
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [isChecking, setIsChecking] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const submitLock = useRef(false);

  useEffect(() => {
    if (session) {
      navigate('/dashboard', { replace: true });
      return;
    }

    let isMounted = true;
    apiRequest<InitialSetupStatus>('/api/setup/status')
      .then((status) => {
        if (!isMounted) return;
        if (!status.isSetupCompleted) {
          navigate('/setup', { replace: true });
          return;
        }
        setIsChecking(false);
      })
      .catch((requestError: unknown) => {
        if (!isMounted) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to check salon status')),
        );
        setIsChecking(false);
      });

    return () => {
      isMounted = false;
    };
  }, [navigate, session, t]);

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const normalizedLogin = login.trim();
    if (submitLock.current || normalizedLogin.length === 0 || password.length === 0) return;

    submitLock.current = true;
    setError(null);
    setIsSubmitting(true);

    try {
      const response = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ login: normalizedLogin, password }),
      });
      signIn(response);
      navigate('/dashboard', { replace: true });
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to sign in')),
      );
    } finally {
      setPassword('');
      setShowPassword(false);
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  if (isChecking) {
    return <PageLoader label={t('Preparing secure sign in')} />;
  }

  return (
    <AuthLayout
      eyebrow={t('Secure owner access')}
      title={t('A calm command centre for every salon decision.')}
      description={t('Sign in to manage your branch, team, services and operations from one protected workspace.')}
      points={[
        { icon: 'shield', title: t('Role-based protection'), description: t('Every screen and action follows live backend permissions.') },
        { icon: 'branch', title: t('Branch-aware context'), description: t('Your default branch is selected securely at login.') },
        { icon: 'reports', title: t('Decision-ready foundation'), description: t('Operational modules will grow inside one consistent dashboard.') },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="login-language-control"><LanguageSelect /></div>
        <div className="form-heading">
          <span className="eyebrow">{t('Welcome back')}</span>
          <h2>{t('Sign in to Keifac')}</h2>
          <p>{t('Use the owner email address or phone number created during initial setup.')}</p>
        </div>

        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

        <form className="login-form" onSubmit={handleSubmit}>
          <Field htmlFor="login" label={t('Email or phone')} error={fieldError('Login')}>
            <TextInput
              id="login"
              icon="user"
              autoComplete="username"
              disabled={isSubmitting}
              placeholder={t('owner@example.com or phone number')}
              value={login}
              onChange={(event) => {
                setError(null);
                setLogin(event.target.value);
              }}
              required
            />
          </Field>

          <Field htmlFor="password" label={t('Password')} error={fieldError('Password')}>
            <TextInput
              id="password"
              icon="lock"
              type={showPassword ? 'text' : 'password'}
              autoComplete="current-password"
              disabled={isSubmitting}
              placeholder={t('Enter your secure password')}
              value={password}
              onChange={(event) => {
                setError(null);
                setPassword(event.target.value);
              }}
              action={
                <ActionButton
                  className="icon-button"
                  type="button"
                  disabled={isSubmitting}
                  onClick={() => setShowPassword((value) => !value)}
                  aria-label={t(showPassword ? 'Hide password' : 'Show password')}
                >
                  <Icon name={showPassword ? 'eyeOff' : 'eye'} size={18} />
                </ActionButton>
              }
              required
            />
          </Field>

          <div className="login-form__meta">
            <span><Icon name="shield" size={16} /> {t('Protected by signed JWT access')}</span>
            <span>{t('Session ends when this browser tab session closes')}</span>
          </div>

          <ActionButton
            disabled={isSubmitting || login.trim().length === 0 || password.length === 0}
            type="submit"
            isLoading={isSubmitting}
            trailingIcon="arrow"
          >
            {t('Sign in securely')}
          </ActionButton>
        </form>

        <div className="support-note">
          <Icon name="alert" size={18} />
          <p><strong>{t('Cannot sign in?')}</strong> {t('Confirm that the API is running and use the owner account created during setup.')}</p>
        </div>
      </div>
    </AuthLayout>
  );
}
