import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { ApiError, apiRequest, getFieldError } from '../../core/apiClient';
import type { InitialSetupStatus, LoginResponse } from '../../core/types';
import {
  AuthLayout,
  Button,
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
} from '../../shared/ui';

export function LoginPage() {
  const navigate = useNavigate();
  const { session, signIn } = useAuth();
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
            : new ApiError(0, 'Unable to check salon status'),
        );
        setIsChecking(false);
      });

    return () => {
      isMounted = false;
    };
  }, [navigate, session]);

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;

    submitLock.current = true;
    setError(null);
    setIsSubmitting(true);

    try {
      const response = await apiRequest<LoginResponse>('/api/auth/login', {
        method: 'POST',
        body: JSON.stringify({ login: login.trim(), password }),
      });
      signIn(response);
      navigate('/dashboard', { replace: true });
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to sign in'),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  if (isChecking) {
    return <PageLoader label="Preparing secure sign in" />;
  }

  return (
    <AuthLayout
      eyebrow="Secure owner access"
      title="A calm command centre for every salon decision."
      description="Sign in to manage your branch, team, services and operations from one protected workspace."
      points={[
        { icon: 'shield', title: 'Role-based protection', description: 'Every screen and action follows live backend permissions.' },
        { icon: 'branch', title: 'Branch-aware context', description: 'Your default branch is selected securely at login.' },
        { icon: 'reports', title: 'Decision-ready foundation', description: 'Operational modules will grow inside one consistent dashboard.' },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="form-heading">
          <span className="eyebrow">Welcome back</span>
          <h2>Sign in to Kaifac</h2>
          <p>Use the owner email address or phone number created during initial setup.</p>
        </div>

        {error && (
          <InlineAlert title={error.title} message={error.message} />
        )}

        <form className="login-form" onSubmit={handleSubmit}>
          <Field
            htmlFor="login"
            label="Email or phone"
            error={getFieldError(error?.fieldErrors ?? {}, 'Login')}
          >
            <TextInput
              id="login"
              icon="user"
              autoComplete="username"
              disabled={isSubmitting}
              placeholder="owner@example.com or phone number"
              value={login}
              onChange={(event) => {
                setError(null);
                setLogin(event.target.value);
              }}
              required
            />
          </Field>

          <Field
            htmlFor="password"
            label="Password"
            error={getFieldError(error?.fieldErrors ?? {}, 'Password')}
          >
            <TextInput
              id="password"
              icon="lock"
              type={showPassword ? 'text' : 'password'}
              autoComplete="current-password"
              disabled={isSubmitting}
              placeholder="Enter your secure password"
              value={password}
              onChange={(event) => {
                setError(null);
                setPassword(event.target.value);
              }}
              action={
                <button
                  className="icon-button"
                  type="button"
                  disabled={isSubmitting}
                  onClick={() => setShowPassword((value) => !value)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                >
                  <Icon name={showPassword ? 'eyeOff' : 'eye'} size={18} />
                </button>
              }
              required
            />
          </Field>

          <div className="login-form__meta">
            <span><Icon name="shield" size={16} /> Protected by signed JWT access</span>
            <span>Session ends when this browser tab session closes</span>
          </div>

          <Button type="submit" isLoading={isSubmitting} trailingIcon="arrow">
            Sign in securely
          </Button>
        </form>

        <div className="support-note">
          <Icon name="alert" size={18} />
          <p><strong>Cannot sign in?</strong> Confirm that the API is running and use the owner account created during setup.</p>
        </div>
      </div>
    </AuthLayout>
  );
}
