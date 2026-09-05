import { type FormEvent, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { LanguageSelect, useLocale } from '../../app/LocaleProvider';
import { ApiError, apiRequest, getFieldError } from '../../core/apiClient';
import type {
  CountryCode,
  InitializeSalonRequest,
  InitializeSalonResponse,
  InitialSetupStatus,
} from '../../core/types';
import { AuthLayout, Icon, InlineAlert, PageLoader, ActionButton } from '../../shared/ui';
import { initialSetupForm, setupSteps } from './setupConfig';
import { SetupStepContent } from './SetupStepContent';
import type { SetupFormState, SetupStep, ValidationErrors } from './setupTypes';
import {
  emptyToNull,
  focusFirstInvalidField,
  resolveServerErrorStep,
  resolveValidationStep,
  toServerFieldName,
  validateSetupStep,
} from './setupValidation';

export function SetupPage() {
  const navigate = useNavigate();
  const { t } = useLocale();
  const [form, setForm] = useState<SetupFormState>(initialSetupForm);
  const [currentStep, setCurrentStep] = useState<SetupStep>(0);
  const [statusRefreshKey, setStatusRefreshKey] = useState(0);
  const [isChecking, setIsChecking] = useState(true);
  const [statusCheckFailed, setStatusCheckFailed] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [validationErrors, setValidationErrors] = useState<ValidationErrors>({});
  const [result, setResult] = useState<InitializeSalonResponse | null>(null);
  const submitLock = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    let isMounted = true;
    setIsChecking(true);
    setStatusCheckFailed(false);
    setError(null);

    apiRequest<InitialSetupStatus>('/api/setup/status', { signal: controller.signal })
      .then((status) => {
        if (!isMounted) return;
        if (!isInitialSetupStatus(status)) {
          throw new ApiError(
            502,
            t('Invalid setup status'),
            t('The server returned an invalid setup status response.'),
          );
        }
        if (status.isSetupCompleted) {
          navigate('/login', { replace: true });
          return;
        }
        setIsChecking(false);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || controller.signal.aborted) return;
        setError(toApiError(requestError, t('Unable to check setup status')));
        setStatusCheckFailed(true);
        setIsChecking(false);
      });

    return () => {
      isMounted = false;
      controller.abort();
    };
  }, [navigate, statusRefreshKey, t]);

  useEffect(() => {
    if (!isSubmitting) submitLock.current = false;
  }, [currentStep, isSubmitting]);

  function updateField<K extends keyof SetupFormState>(field: K, value: SetupFormState[K]) {
    setForm((current) => ({ ...current, [field]: value }));
    clearFieldError(toServerFieldName(field));
  }

  function changeCountry(countryCode: CountryCode) {
    setForm((current) => ({
      ...current,
      countryCode,
      enabledLanguageCodes: countryCode === 'KW' ? ['ar', 'en'] : ['en', 'hi'],
    }));
    setValidationErrors({});
  }

  function toggleLanguage(code: string) {
    setForm((current) => ({
      ...current,
      enabledLanguageCodes: current.enabledLanguageCodes.includes(code)
        ? current.enabledLanguageCodes.filter((item) => item !== code)
        : [...current.enabledLanguageCodes, code],
    }));
    clearFieldError('EnabledLanguageCodes');
  }

  function clearFieldError(fieldName: string) {
    setValidationErrors((current) => {
      if (!current[fieldName]) return current;
      const next = { ...current };
      delete next[fieldName];
      return next;
    });
  }

  function goBack() {
    if (submitLock.current || isSubmitting || currentStep === 0) return;
    submitLock.current = true;
    setCurrentStep((current) => Math.max(current - 1, 0) as SetupStep);
    setError(null);
    setValidationErrors({});
  }

  function continueToNextStep(): boolean {
    const errors = validateSetupStep(currentStep, form);
    if (Object.keys(errors).length > 0) {
      setValidationErrors(errors);
      focusFirstInvalidField(errors);
      return false;
    }

    setValidationErrors({});
    setError(null);
    setCurrentStep((current) => Math.min(current + 1, 2) as SetupStep);
    return true;
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || statusCheckFailed) return;
    submitLock.current = true;

    if (currentStep < 2) {
      const advanced = continueToNextStep();
      if (!advanced) submitLock.current = false;
      return;
    }

    const errors = getAllValidationErrors(form);
    if (Object.keys(errors).length > 0) {
      setCurrentStep(resolveValidationStep(errors));
      setValidationErrors(errors);
      setError(null);
      focusFirstInvalidField(errors);
      submitLock.current = false;
      return;
    }

    setError(null);
    setValidationErrors({});
    setIsSubmitting(true);

    try {
      const response = await apiRequest<InitializeSalonResponse>('/api/setup/initialize', {
        method: 'POST',
        headers: { 'X-Setup-Key': form.setupKey.trim() },
        body: JSON.stringify(toInitializeRequest(form)),
      });
      if (!isInitializeSalonResponse(response)) {
        throw new ApiError(
          502,
          t('Invalid setup response'),
          t('The server returned an incomplete setup result.'),
        );
      }

      setForm((current) => ({
        ...current,
        setupKey: '',
        password: '',
      }));
      setShowPassword(false);
      setResult(response);
    } catch (requestError) {
      const apiError = toApiError(requestError, t('Unable to complete setup'));
      setError(apiError);
      setForm((current) => ({ ...current, password: '' }));
      setShowPassword(false);

      const errorStep = resolveServerErrorStep(apiError.fieldErrors);
      if (errorStep !== null) setCurrentStep(errorStep);
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  if (isChecking) return <PageLoader label={t('Checking salon setup')} />;
  if (statusCheckFailed) {
    return (
      <AuthLayout
        eyebrow={t('Secure setup check')}
        title={t('The salon setup status could not be verified.')}
        description={t(
          'The one-time setup form stays locked until the backend confirms that initialization is still allowed.',
        )}
        points={[
          {
            icon: 'shield',
            title: t('Safe by default'),
            description: t('Unknown setup state never opens the initialization form.'),
          },
          {
            icon: 'building',
            title: t('Single salon protection'),
            description: t('A second salon cannot be created accidentally.'),
          },
          {
            icon: 'globe',
            title: t('Backend required'),
            description: t('Start the API and retry the secure status check.'),
          },
        ]}
      >
        <div className="form-container form-container--compact">
          <div className="login-language-control">
            <LanguageSelect />
          </div>
          {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
          <ActionButton
            onClick={() => setStatusRefreshKey((value) => value + 1)}
            trailingIcon="arrow"
          >
            {t('Retry setup status')}
          </ActionButton>
        </div>
      </AuthLayout>
    );
  }
  if (result)
    return (
      <SetupSuccess result={result} onContinue={() => navigate('/login', { replace: true })} />
    );

  const fieldError = (name: string) => {
    const message = validationErrors[name] ?? getFieldError(error?.fieldErrors ?? {}, name);
    return message ? t(message) : undefined;
  };

  return (
    <AuthLayout
      eyebrow={t('One-time configuration')}
      title={t('Build the foundation once. Operate with confidence every day.')}
      description={t(
        'Create the real salon workspace, owner account and main branch through one protected setup flow.',
      )}
      points={[
        {
          icon: 'building',
          title: t('Single salon deployment'),
          description: t('A second salon is permanently blocked after setup.'),
        },
        {
          icon: 'globe',
          title: t('India & Kuwait ready'),
          description: t('Currency, time zone and languages follow the selected country.'),
        },
        {
          icon: 'shield',
          title: t('Transactional security'),
          description: t('Every setup record succeeds together or rolls back together.'),
        },
      ]}
    >
      <div className="form-container form-container--wide setup-wizard">
        <div className="login-language-control">
          <LanguageSelect />
        </div>
        <div className="form-heading setup-wizard__heading">
          <div>
            <span className="eyebrow">{t('Initial setup')}</span>
            <h2>{t('Create your salon workspace')}</h2>
          </div>
          <p>
            {t(
              'Three short steps. Use the real client details because setup can be completed only once.',
            )}
          </p>
        </div>

        <SetupStepper currentStep={currentStep} />

        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

        <form className="enterprise-form setup-wizard__form" noValidate onSubmit={handleSubmit}>
          <fieldset disabled={isSubmitting}>
            <SetupStepContent
              currentStep={currentStep}
              form={form}
              showPassword={showPassword}
              fieldError={fieldError}
              onCountryChange={changeCountry}
              onLanguageToggle={toggleLanguage}
              onPasswordVisibilityToggle={() => setShowPassword((value) => !value)}
              onFieldChange={updateField}
            />
          </fieldset>

          <div className="setup-wizard__actions">
            <ActionButton
              type="button"
              variant="secondary"
              onClick={goBack}
              disabled={currentStep === 0 || isSubmitting}
            >
              {t('Back')}
            </ActionButton>
            <span className="setup-wizard__progress-copy">
              {t('Step {current} of {total}', {
                current: currentStep + 1,
                total: setupSteps.length,
              })}
            </span>
            <ActionButton type="submit" isLoading={isSubmitting} trailingIcon="arrow">
              {t(currentStep === 2 ? 'Create salon workspace' : 'Continue')}
            </ActionButton>
          </div>
        </form>
      </div>
    </AuthLayout>
  );
}

function SetupStepper({ currentStep }: { currentStep: SetupStep }) {
  const { t } = useLocale();
  return (
    <div className="setup-stepper" aria-label={t('Initial setup progress')}>
      {setupSteps.map((step, index) => {
        const stepIndex = index as SetupStep;
        const isActive = stepIndex === currentStep;
        const isComplete = stepIndex < currentStep;

        return (
          <div
            aria-current={isActive ? 'step' : undefined}
            className={`setup-stepper__item ${isActive ? 'is-active' : ''} ${isComplete ? 'is-complete' : ''}`}
            key={step.number}
          >
            <span className="setup-stepper__number">
              {isComplete ? <Icon name="check" size={17} /> : step.number}
            </span>
            <span className="setup-stepper__copy">
              <strong>{t(step.title)}</strong>
              <small>{t(step.caption)}</small>
            </span>
          </div>
        );
      })}
    </div>
  );
}

function SetupSuccess({
  result,
  onContinue,
}: {
  result: InitializeSalonResponse;
  onContinue: () => void;
}) {
  const { t } = useLocale();
  return (
    <AuthLayout
      eyebrow={t('Workspace ready')}
      title={t('Your salon command centre is live.')}
      description={t(
        'The secure owner account, main branch and country settings have been created successfully.',
      )}
      points={[
        {
          icon: 'shield',
          title: t('Owner access secured'),
          description: t('Password hashing and role permissions are active.'),
        },
        {
          icon: 'branch',
          title: t('Main branch connected'),
          description: t('Branch-aware operations are ready for the next modules.'),
        },
        {
          icon: 'globe',
          title: t('Country profile applied'),
          description: t('{country} defaults and language settings are active.', {
            country: result.countryCode,
          }),
        },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="login-language-control">
          <LanguageSelect />
        </div>
        <div className="success-hero">
          <span className="success-hero__icon">
            <Icon name="check" size={28} />
          </span>
          <span className="eyebrow">{t('Initial setup complete')}</span>
          <h2>{t('{salonCode} is ready', { salonCode: result.salonCode })}</h2>
          <p>{t('Your owner can now sign in and continue from the protected admin dashboard.')}</p>
        </div>
        <div className="result-grid">
          <div>
            <small>{t('Salon code')}</small>
            <strong>{result.salonCode}</strong>
          </div>
          <div>
            <small>{t('Main branch')}</small>
            <strong>{result.branchCode}</strong>
          </div>
          <div>
            <small>{t('Default language')}</small>
            <strong>{result.defaultLanguageCode.toUpperCase()}</strong>
          </div>
          <div>
            <small>{t('Country')}</small>
            <strong>{result.countryCode}</strong>
          </div>
        </div>
        <ActionButton onClick={onContinue} trailingIcon="arrow">
          {t('Continue to owner sign in')}
        </ActionButton>
      </div>
    </AuthLayout>
  );
}

function getAllValidationErrors(form: SetupFormState): ValidationErrors {
  return {
    ...validateSetupStep(0, form),
    ...validateSetupStep(1, form),
    ...validateSetupStep(2, form),
  };
}

function toInitializeRequest(form: SetupFormState): InitializeSalonRequest {
  return {
    countryCode: form.countryCode,
    salonCode: form.salonCode.trim().toUpperCase(),
    salonName: form.salonName.trim(),
    businessPhone: emptyToNull(form.businessPhone),
    businessEmail: emptyToNull(form.businessEmail),
    branchCode: form.branchCode.trim().toUpperCase(),
    branchName: form.branchName.trim(),
    branchPhone: emptyToNull(form.branchPhone),
    branchEmail: emptyToNull(form.branchEmail),
    addressLine1: emptyToNull(form.addressLine1),
    addressLine2: emptyToNull(form.addressLine2),
    locality: emptyToNull(form.locality),
    administrativeArea: emptyToNull(form.administrativeArea),
    postalCode: emptyToNull(form.postalCode),
    ownerName: form.ownerName.trim(),
    ownerEmail: emptyToNull(form.ownerEmail),
    ownerPhone: emptyToNull(form.ownerPhone),
    password: form.password,
    enabledLanguageCodes: [...form.enabledLanguageCodes],
  };
}

function toApiError(error: unknown, fallbackTitle: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallbackTitle);
}

function isInitialSetupStatus(value: unknown): value is InitialSetupStatus {
  return Boolean(
    value &&
      typeof value === 'object' &&
      typeof (value as Partial<InitialSetupStatus>).isSetupCompleted === 'boolean',
  );
}

function isInitializeSalonResponse(value: unknown): value is InitializeSalonResponse {
  if (!value || typeof value !== 'object') return false;
  const result = value as Partial<InitializeSalonResponse>;
  return (
    typeof result.salonCode === 'string' &&
    result.salonCode.trim().length > 0 &&
    typeof result.branchCode === 'string' &&
    result.branchCode.trim().length > 0 &&
    typeof result.defaultLanguageCode === 'string' &&
    result.defaultLanguageCode.trim().length > 0 &&
    (result.countryCode === 'IN' || result.countryCode === 'KW')
  );
}
