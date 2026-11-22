import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { LanguageSelect, useLocale } from '../../app/LocaleProvider';
import { ApiError, apiRequest, getFieldError } from '../../core/apiClient';
import type { InitialSetupStatus, LoginResponse } from '../../core/types';
import { focusField } from '../../shared/formFocus';
import {
  AuthLayout,
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
  ActionButton,
} from '../../shared/ui';

const loginFieldIds = {
  Login: 'login',
  login: 'login',
  Password: 'password',
  password: 'password',
} satisfies Record<string, string>;

interface ClientFieldError {
  fieldName: 'Login' | 'Password';
  message: string;
}

export function LoginPage() {
  const navigate = useNavigate();

  const {
    session,
    sessionEndReason,
    clearSessionEndReason,
    signIn,
  } = useAuth();

  const { t } = useLocale();

  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);

  const [isChecking, setIsChecking] = useState(true);
  const [setupError, setSetupError] = useState<ApiError | null>(null);
  const [setupRetryKey, setSetupRetryKey] = useState(0);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const [error, setError] = useState<ApiError | null>(null);

  const [clientFieldError, setClientFieldError] =
    useState<ClientFieldError | null>(null);

  const submitLock = useRef(false);

  /*
   * First verify that initial salon setup is complete.
   * Existing authentication/setup flow remains unchanged.
   */
  useEffect(() => {
    if (session) {
      navigate('/dashboard', { replace: true });
      return;
    }

    let isMounted = true;
    setIsChecking(true);
    setSetupError(null);

    apiRequest<InitialSetupStatus>('/api/setup/status')
      .then((status) => {
        if (!isMounted) return;

        if (!isInitialSetupStatus(status)) {
          throw new ApiError(
            502,
            t('Invalid server response'),
            t('The server returned an invalid salon setup status.'),
          );
        }

        if (!status.isSetupCompleted) {
          navigate('/setup', { replace: true });
          return;
        }

        setIsChecking(false);
      })
      .catch((requestError: unknown) => {
        if (!isMounted) return;

        setSetupError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to check salon status')),
        );

        setIsChecking(false);
      });

    return () => {
      isMounted = false;
    };
  }, [navigate, session, setupRetryKey, t]);

  /*
   * Once the login screen is actually visible,
   * automatically place the cursor in Email / Phone.
   */
  useEffect(() => {
    if (isChecking || session) return;

    const frame = window.requestAnimationFrame(() => {
      focusField('login');
    });

    return () => {
      window.cancelAnimationFrame(frame);
    };
  }, [isChecking, session]);

  function fieldError(
    fieldName: 'Login' | 'Password',
  ): string | undefined {
    if (clientFieldError?.fieldName === fieldName) {
      return clientFieldError.message;
    }

    const message = getFieldError(
      error?.fieldErrors ?? {},
      fieldName,
    );

    return message ? t(message) : undefined;
  }

  function clearFieldError(fieldName: 'Login' | 'Password') {
    setClientFieldError((current) =>
      current?.fieldName === fieldName ? null : current,
    );

    setError(null);
  }

  const sessionNotice =
    sessionEndReason === 'expired'
      ? {
        title: t('Session expired'),
        message: t(
          'Your session expired. Sign in again to continue.',
        ),
      }
      : sessionEndReason === 'unauthorized'
        ? {
          title: t('Access changed'),
          message: t(
            'Your access or permissions changed. Sign in again to continue securely.',
          ),
        }
        : sessionEndReason === 'invalid'
          ? {
            title: t('Session ended'),
            message: t(
              'Your saved session is no longer valid. Sign in again to continue.',
            ),
          }
          : null;

  async function handleSubmit(
    event: React.FormEvent<HTMLFormElement>,
  ) {
    event.preventDefault();

    if (submitLock.current || isSubmitting || setupError) {
      return;
    }

    const formData = new FormData(event.currentTarget);

    const normalizedLogin = String(
      formData.get('login') ?? login,
    ).trim();

    const submittedPassword = String(
      formData.get('password') ?? password,
    );

    /*
     * Do not silently return when a required field is empty.
     * Show the exact message and focus the field instead.
     */
    if (!normalizedLogin) {
      setError(null);

      setClientFieldError({
        fieldName: 'Login',
        message: t(
          'Enter your email address or phone number.',
        ),
      });

      focusField('login');
      return;
    }

    if (!submittedPassword) {
      setError(null);

      setClientFieldError({
        fieldName: 'Password',
        message: t('Enter your password.'),
      });

      focusField('password');
      return;
    }

    setClientFieldError(null);

    submitLock.current = true;

    clearSessionEndReason();
    setError(null);
    setIsSubmitting(true);

    try {
      /*
       * Existing login API payload and authentication
       * behavior are intentionally unchanged.
       */
      const response = await apiRequest<LoginResponse>(
        '/api/auth/login',
        {
          method: 'POST',
          body: JSON.stringify({
            login: normalizedLogin,
            password: submittedPassword,
          }),
        },
      );

      signIn(response);

      navigate('/dashboard', {
        replace: true,
      });
    } catch (requestError) {
      const apiError =
        requestError instanceof ApiError
          ? requestError
          : new ApiError(
            0,
            t('Unable to sign in'),
          );

      setError(apiError);

      // Focus the field that failed validation; do not override it with Password.
      const loginFieldHasError = Boolean(getFieldError(apiError.fieldErrors, 'Login'));
      window.requestAnimationFrame(() => {
        focusField(loginFieldHasError ? loginFieldIds.Login : loginFieldIds.Password);
      });

    } finally {
      /*
       * Password is intentionally cleared after every
       * authentication attempt.
       */
      setPassword('');
      setShowPassword(false);

      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  if (isChecking) {
    return (
      <PageLoader
        label={t('Preparing secure sign in')}
      />
    );
  }

  return (
    <AuthLayout
      eyebrow={t('Secure administration workspace')}
      title={t('Salon')}
      description={t('Secure administration workspace')}
      points={[
        {
          icon: 'branch',
          title: t('Branch-aware context'),
          description: t(
            'Your default branch is selected securely at login.',
          ),
        },
        {
          icon: 'shield',
          title: t('Role-based permissions'),
          description: t(
            'Every action follows live backend permissions.',
          ),
        },
        {
          icon: 'reports',
          title: t('English, Arabic and Hindi'),
          description: t(
            'Use the workspace in your preferred language.',
          ),
        },
        {
          icon: 'check',
          title: t('Verified API session'),
          description: t(
            'Protected access for salon operations.',
          ),
        },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="login-language-control">
          <LanguageSelect />
        </div>

        <div className="form-heading">
          <h2>{t('Welcome back')}</h2>

          <p>
            {t(
              'Sign in with an authorized Admin account.',
            )}
          </p>
        </div>

        {sessionNotice && (
          <InlineAlert
            title={sessionNotice.title}
            message={sessionNotice.message}
            tone="info"
          />
        )}

        {setupError && (
          <div className="login-setup-retry" role="group" aria-label={t('Connection required')}>
            <InlineAlert title={t(setupError.title)} message={t(setupError.message)} />
            <ActionButton
              type="button"
              variant="secondary"
              onClick={() => setSetupRetryKey((key) => key + 1)}
            >
              {t('Try again')}
            </ActionButton>
          </div>
        )}

        {error && (
          <InlineAlert
            title={t(error.title)}
            message={t(error.message)}
          />
        )}

        <form
          className="login-form"
          noValidate
          aria-busy={isSubmitting}
          onSubmit={handleSubmit}
        >
          <Field
            htmlFor="login"
            label={t('Email or phone')}
            error={fieldError('Login')}
          >
            <TextInput
              id="login"
              name="login"
              icon="user"
              autoComplete="username"
              disabled={isSubmitting || Boolean(setupError)}
              aria-invalid={Boolean(fieldError('Login'))}
              placeholder={t(
                'Email address or phone number',
              )}
              value={login}
              onChange={(event) => {
                clearSessionEndReason();
                clearFieldError('Login');

                setLogin(event.target.value);
              }}
            />
          </Field>

          <Field
            htmlFor="password"
            label={t('Password')}
            error={fieldError('Password')}
          >
            <TextInput
              id="password"
              name="password"
              icon="lock"
              type={
                showPassword
                  ? 'text'
                  : 'password'
              }
              autoComplete="current-password"
              disabled={isSubmitting || Boolean(setupError)}
              aria-invalid={Boolean(fieldError('Password'))}
              placeholder={t(
                'Enter your secure password',
              )}
              value={password}
              onChange={(event) => {
                clearSessionEndReason();
                clearFieldError('Password');

                setPassword(event.target.value);
              }}
              action={
                <ActionButton
                  className="icon-button"
                  type="button"
                  disabled={isSubmitting}
                  onClick={() =>
                    setShowPassword(
                      (value) => !value,
                    )
                  }
                  aria-label={t(
                    showPassword
                      ? 'Hide password'
                      : 'Show password',
                  )}
                >
                  <Icon
                    name={
                      showPassword
                        ? 'eyeOff'
                        : 'eye'
                    }
                    size={18}
                  />
                </ActionButton>
              }
            />
          </Field>

          <div className="login-form__meta">
            <span>
              <Icon
                name="shield"
                size={16}
              />{' '}
              {t(
                'Access is limited to your assigned roles and branches.',
              )}
            </span>


          </div>

          <ActionButton
            disabled={isSubmitting || Boolean(setupError)}
            type="submit"
            isLoading={isSubmitting}
            trailingIcon="arrow"
          >
            {t('Sign in securely')}
          </ActionButton>
        </form>

        <div className="support-note">
          <Icon
            name="alert"
            size={18}
          />

          <p>
            <strong>
              {t('Cannot sign in?')}
            </strong>{' '}
            {t(
              'Use your assigned account. If access is denied, contact your salon administrator.',
            )}
          </p>
        </div>
      </div>
    </AuthLayout>
  );
}

function isInitialSetupStatus(
  value: unknown,
): value is InitialSetupStatus {
  if (
    !value ||
    typeof value !== 'object'
  ) {
    return false;
  }

  return (
    typeof (
      value as {
        isSetupCompleted?: unknown;
      }
    ).isSetupCompleted === 'boolean'
  );
}
