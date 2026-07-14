import { type FormEvent, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { ApiError, apiRequest, getFieldError } from '../../core/apiClient';
import type {
  CountryCode,
  InitializeSalonRequest,
  InitializeSalonResponse,
  InitialSetupStatus,
} from '../../core/types';
import {
  AuthLayout,
  Button,
  Icon,
  InlineAlert,
  PageLoader,
} from '../../shared/ui';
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
  const [form, setForm] = useState<SetupFormState>(initialSetupForm);
  const [currentStep, setCurrentStep] = useState<SetupStep>(0);
  const [isChecking, setIsChecking] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [validationErrors, setValidationErrors] = useState<ValidationErrors>({});
  const [result, setResult] = useState<InitializeSalonResponse | null>(null);
  const submitLock = useRef(false);

  useEffect(() => {
    let isMounted = true;

    apiRequest<InitialSetupStatus>('/api/setup/status')
      .then((status) => {
        if (!isMounted) return;
        if (status.isSetupCompleted) {
          navigate('/login', { replace: true });
          return;
        }
        setIsChecking(false);
      })
      .catch((requestError: unknown) => {
        if (!isMounted) return;
        setError(toApiError(requestError, 'Unable to check setup status'));
        setIsChecking(false);
      });

    return () => {
      isMounted = false;
    };
  }, [navigate]);

  useEffect(() => {
    if (!isSubmitting) submitLock.current = false;
  }, [currentStep, isSubmitting]);

  function updateField<K extends keyof SetupFormState>(
    field: K,
    value: SetupFormState[K],
  ) {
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
    if (submitLock.current) return;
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
      const response = await apiRequest<InitializeSalonResponse>(
        '/api/setup/initialize',
        {
          method: 'POST',
          headers: { 'X-Setup-Key': form.setupKey },
          body: JSON.stringify(toInitializeRequest(form)),
        },
      );
      setResult(response);
    } catch (requestError) {
      const apiError = toApiError(requestError, 'Unable to complete setup');
      setError(apiError);

      const errorStep = resolveServerErrorStep(apiError.fieldErrors);
      if (errorStep !== null) setCurrentStep(errorStep);
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  if (isChecking) return <PageLoader label="Checking salon setup" />;
  if (result) return <SetupSuccess result={result} onContinue={() => navigate('/login', { replace: true })} />;

  const fieldError = (name: string) =>
    validationErrors[name] ?? getFieldError(error?.fieldErrors ?? {}, name);

  return (
    <AuthLayout
      eyebrow="One-time configuration"
      title="Build the foundation once. Operate with confidence every day."
      description="Create the real salon workspace, owner account and main branch through one protected setup flow."
      points={[
        { icon: 'building', title: 'Single salon deployment', description: 'A second salon is permanently blocked after setup.' },
        { icon: 'globe', title: 'India & Kuwait ready', description: 'Currency, time zone and languages follow the selected country.' },
        { icon: 'shield', title: 'Transactional security', description: 'Every setup record succeeds together or rolls back together.' },
      ]}
    >
      <div className="form-container form-container--wide setup-wizard">
        <div className="form-heading setup-wizard__heading">
          <div>
            <span className="eyebrow">Initial setup</span>
            <h2>Create your salon workspace</h2>
          </div>
          <p>Three short steps. Use the real client details because setup can be completed only once.</p>
        </div>

        <SetupStepper currentStep={currentStep} />

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="enterprise-form setup-wizard__form" noValidate onSubmit={handleSubmit}>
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

          <div className="setup-wizard__actions">
            <Button
              type="button"
              variant="secondary"
              onClick={goBack}
              disabled={currentStep === 0 || isSubmitting}
            >
              Back
            </Button>
            <span className="setup-wizard__progress-copy">
              Step {currentStep + 1} of {setupSteps.length}
            </span>
            <Button type="submit" isLoading={isSubmitting} trailingIcon="arrow">
              {currentStep === 2 ? 'Create salon workspace' : 'Continue'}
            </Button>
          </div>
        </form>
      </div>
    </AuthLayout>
  );
}

function SetupStepper({ currentStep }: { currentStep: SetupStep }) {
  return (
    <div className="setup-stepper" aria-label="Initial setup progress">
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
              <strong>{step.title}</strong>
              <small>{step.caption}</small>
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
  return (
    <AuthLayout
      eyebrow="Workspace ready"
      title="Your salon command centre is live."
      description="The secure owner account, main branch and country settings have been created successfully."
      points={[
        { icon: 'shield', title: 'Owner access secured', description: 'Password hashing and role permissions are active.' },
        { icon: 'branch', title: 'Main branch connected', description: 'Branch-aware operations are ready for the next modules.' },
        { icon: 'globe', title: 'Country profile applied', description: `${result.countryCode} defaults and language settings are active.` },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="success-hero">
          <span className="success-hero__icon"><Icon name="check" size={28} /></span>
          <span className="eyebrow">Initial setup complete</span>
          <h2>{result.salonCode} is ready</h2>
          <p>Your owner can now sign in and continue from the protected admin dashboard.</p>
        </div>
        <div className="result-grid">
          <div><small>Salon code</small><strong>{result.salonCode}</strong></div>
          <div><small>Main branch</small><strong>{result.branchCode}</strong></div>
          <div><small>Default language</small><strong>{result.defaultLanguageCode.toUpperCase()}</strong></div>
          <div><small>Country</small><strong>{result.countryCode}</strong></div>
        </div>
        <Button onClick={onContinue} trailingIcon="arrow">
          Continue to owner sign in
        </Button>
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
    enabledLanguageCodes: form.enabledLanguageCodes,
  };
}

function toApiError(error: unknown, fallbackTitle: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallbackTitle);
}
