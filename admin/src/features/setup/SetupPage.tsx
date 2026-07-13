import { type FormEvent, useEffect, useMemo, useState } from 'react';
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
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
} from '../../shared/ui';

type SetupStep = 0 | 1 | 2;
type ValidationErrors = Record<string, string>;

interface SetupFormState {
  countryCode: CountryCode;
  salonCode: string;
  salonName: string;
  businessPhone: string;
  businessEmail: string;
  branchCode: string;
  branchName: string;
  branchPhone: string;
  branchEmail: string;
  addressLine1: string;
  addressLine2: string;
  locality: string;
  administrativeArea: string;
  postalCode: string;
  ownerName: string;
  ownerEmail: string;
  ownerPhone: string;
  password: string;
  setupKey: string;
  enabledLanguageCodes: string[];
}

const initialForm: SetupFormState = {
  countryCode: 'KW',
  salonCode: 'KAIFAC',
  salonName: '',
  businessPhone: '',
  businessEmail: '',
  branchCode: 'MAIN',
  branchName: 'Main Branch',
  branchPhone: '',
  branchEmail: '',
  addressLine1: '',
  addressLine2: '',
  locality: '',
  administrativeArea: '',
  postalCode: '',
  ownerName: '',
  ownerEmail: '',
  ownerPhone: '',
  password: '',
  setupKey: '',
  enabledLanguageCodes: ['ar', 'en'],
};

const languageOptions = {
  IN: [
    { code: 'en', label: 'English' },
    { code: 'hi', label: 'हिन्दी' },
  ],
  KW: [
    { code: 'ar', label: 'العربية' },
    { code: 'en', label: 'English' },
  ],
} satisfies Record<CountryCode, Array<{ code: string; label: string }>>;

const setupSteps = [
  { number: '01', title: 'Business', caption: 'Salon identity' },
  { number: '02', title: 'Main branch', caption: 'Primary location' },
  { number: '03', title: 'Owner access', caption: 'Secure account' },
] as const;

const fieldStepMap: Record<string, SetupStep> = {
  countrycode: 0,
  saloncode: 0,
  salonname: 0,
  businessphone: 0,
  businessemail: 0,
  enabledlanguagecodes: 0,
  branchcode: 1,
  branchname: 1,
  branchphone: 1,
  branchemail: 1,
  addressline1: 1,
  addressline2: 1,
  locality: 1,
  administrativearea: 1,
  postalcode: 1,
  ownername: 2,
  owneremail: 2,
  ownerphone: 2,
  password: 2,
  setupkey: 2,
};

export function SetupPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState<SetupFormState>(initialForm);
  const [currentStep, setCurrentStep] = useState<SetupStep>(0);
  const [isChecking, setIsChecking] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [validationErrors, setValidationErrors] = useState<ValidationErrors>({});
  const [result, setResult] = useState<InitializeSalonResponse | null>(null);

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
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to check setup status'),
        );
        setIsChecking(false);
      });

    return () => {
      isMounted = false;
    };
  }, [navigate]);

  const selectedLanguages = useMemo(
    () => languageOptions[form.countryCode],
    [form.countryCode],
  );

  function updateField<K extends keyof SetupFormState>(
    field: K,
    value: SetupFormState[K],
  ) {
    setForm((current) => ({ ...current, [field]: value }));
    setValidationErrors((current) => {
      const next = { ...current };
      delete next[toServerFieldName(field)];
      return next;
    });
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
    setForm((current) => {
      const isSelected = current.enabledLanguageCodes.includes(code);
      const nextCodes = isSelected
        ? current.enabledLanguageCodes.filter((item) => item !== code)
        : [...current.enabledLanguageCodes, code];

      return { ...current, enabledLanguageCodes: nextCodes };
    });
    setValidationErrors((current) => {
      const next = { ...current };
      delete next.EnabledLanguageCodes;
      return next;
    });
  }

  function moveToStep(step: SetupStep) {
    setCurrentStep(step);
    setError(null);
    setValidationErrors({});
  }

  function continueToNextStep() {
    const stepErrors = validateStep(currentStep, form);
    if (Object.keys(stepErrors).length > 0) {
      setValidationErrors(stepErrors);
      focusFirstInvalidField(stepErrors);
      return;
    }

    setValidationErrors({});
    setError(null);
    setCurrentStep((current) => Math.min(current + 1, 2) as SetupStep);
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (currentStep < 2) {
      continueToNextStep();
      return;
    }

    const allErrors = {
      ...validateStep(0, form),
      ...validateStep(1, form),
      ...validateStep(2, form),
    };

    if (Object.keys(allErrors).length > 0) {
      const firstStep = resolveValidationStep(allErrors);
      setCurrentStep(firstStep);
      setValidationErrors(allErrors);
      setError(null);
      focusFirstInvalidField(allErrors);
      return;
    }

    setError(null);
    setValidationErrors({});
    setIsSubmitting(true);

    const request: InitializeSalonRequest = {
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

    try {
      const response = await apiRequest<InitializeSalonResponse>(
        '/api/setup/initialize',
        {
          method: 'POST',
          headers: { 'X-Setup-Key': form.setupKey },
          body: JSON.stringify(request),
        },
      );
      setResult(response);
    } catch (requestError) {
      const apiError = requestError instanceof ApiError
        ? requestError
        : new ApiError(0, 'Unable to complete setup');

      setError(apiError);
      const errorStep = resolveServerErrorStep(apiError.fieldErrors);
      if (errorStep !== null) {
        setCurrentStep(errorStep);
      }
    } finally {
      setIsSubmitting(false);
    }
  }

  if (isChecking) {
    return <PageLoader label="Checking salon setup" />;
  }

  if (result) {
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
          <Button onClick={() => navigate('/login', { replace: true })} trailingIcon="arrow">
            Continue to owner sign in
          </Button>
        </div>
      </AuthLayout>
    );
  }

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

        {error && (
          <InlineAlert
            title={error.title}
            message={error.message}
          />
        )}

        <form className="enterprise-form setup-wizard__form" noValidate onSubmit={handleSubmit}>
          {currentStep === 0 && (
            <section className="setup-wizard__stage" aria-labelledby="business-step-title">
              <div className="form-section__heading setup-wizard__stage-heading">
                <span>01</span>
                <div>
                  <h3 id="business-step-title">Business profile</h3>
                  <p>Country rules, salon identity and supported languages.</p>
                </div>
              </div>
              <div className="form-grid form-grid--three">
                <Field htmlFor="countryCode" label="Country" error={fieldError('CountryCode')}>
                  <span className="select-shell">
                    <Icon name="globe" size={18} />
                    <select
                      id="countryCode"
                      value={form.countryCode}
                      onChange={(event) => changeCountry(event.target.value as CountryCode)}
                    >
                      <option value="KW">Kuwait</option>
                      <option value="IN">India</option>
                    </select>
                  </span>
                </Field>
                <Field htmlFor="salonCode" label="Salon code" error={fieldError('SalonCode')}>
                  <TextInput
                    id="salonCode"
                    icon="building"
                    maxLength={50}
                    value={form.salonCode}
                    onChange={(event) => updateField('salonCode', event.target.value.toUpperCase())}
                    required
                  />
                </Field>
                <Field htmlFor="salonName" label="Salon name" error={fieldError('SalonName')}>
                  <TextInput
                    id="salonName"
                    icon="sparkles"
                    maxLength={160}
                    placeholder="Registered salon name"
                    value={form.salonName}
                    onChange={(event) => updateField('salonName', event.target.value)}
                    required
                  />
                </Field>
                <Field htmlFor="businessPhone" label="Business phone" optional error={fieldError('BusinessPhone')}>
                  <TextInput id="businessPhone" icon="phone" inputMode="tel" value={form.businessPhone} onChange={(event) => updateField('businessPhone', event.target.value)} />
                </Field>
                <Field htmlFor="businessEmail" label="Business email" optional error={fieldError('BusinessEmail')}>
                  <TextInput id="businessEmail" icon="mail" type="email" value={form.businessEmail} onChange={(event) => updateField('businessEmail', event.target.value)} />
                </Field>
                <Field htmlFor="languages" label="Enabled languages" error={fieldError('EnabledLanguageCodes')}>
                  <div className="choice-row" id="languages">
                    {selectedLanguages.map((language) => (
                      <label className="choice-chip" key={language.code}>
                        <input
                          type="checkbox"
                          checked={form.enabledLanguageCodes.includes(language.code)}
                          onChange={() => toggleLanguage(language.code)}
                        />
                        <span>{language.label}</span>
                      </label>
                    ))}
                  </div>
                </Field>
              </div>
            </section>
          )}

          {currentStep === 1 && (
            <section className="setup-wizard__stage" aria-labelledby="branch-step-title">
              <div className="form-section__heading setup-wizard__stage-heading">
                <span>02</span>
                <div>
                  <h3 id="branch-step-title">Main branch</h3>
                  <p>Primary location for staff, appointments, billing and stock.</p>
                </div>
              </div>
              <div className="form-grid form-grid--three">
                <Field htmlFor="branchCode" label="Branch code" error={fieldError('BranchCode')}>
                  <TextInput id="branchCode" icon="branch" value={form.branchCode} onChange={(event) => updateField('branchCode', event.target.value.toUpperCase())} required />
                </Field>
                <Field htmlFor="branchName" label="Branch name" error={fieldError('BranchName')}>
                  <TextInput id="branchName" icon="building" value={form.branchName} onChange={(event) => updateField('branchName', event.target.value)} required />
                </Field>
                <Field htmlFor="branchPhone" label="Branch phone" optional error={fieldError('BranchPhone')}>
                  <TextInput id="branchPhone" icon="phone" inputMode="tel" value={form.branchPhone} onChange={(event) => updateField('branchPhone', event.target.value)} />
                </Field>
                <Field htmlFor="branchEmail" label="Branch email" optional error={fieldError('BranchEmail')}>
                  <TextInput id="branchEmail" icon="mail" type="email" value={form.branchEmail} onChange={(event) => updateField('branchEmail', event.target.value)} />
                </Field>
                <Field htmlFor="addressLine1" label="Address line 1" optional error={fieldError('AddressLine1')}>
                  <TextInput id="addressLine1" icon="map" value={form.addressLine1} onChange={(event) => updateField('addressLine1', event.target.value)} />
                </Field>
                <Field htmlFor="addressLine2" label="Address line 2" optional error={fieldError('AddressLine2')}>
                  <TextInput id="addressLine2" icon="map" value={form.addressLine2} onChange={(event) => updateField('addressLine2', event.target.value)} />
                </Field>
                <Field htmlFor="locality" label="City / locality" optional error={fieldError('Locality')}>
                  <TextInput id="locality" icon="map" value={form.locality} onChange={(event) => updateField('locality', event.target.value)} />
                </Field>
                <Field htmlFor="administrativeArea" label="State / governorate" optional error={fieldError('AdministrativeArea')}>
                  <TextInput id="administrativeArea" icon="map" value={form.administrativeArea} onChange={(event) => updateField('administrativeArea', event.target.value)} />
                </Field>
                <Field htmlFor="postalCode" label="Postal code" optional error={fieldError('PostalCode')}>
                  <TextInput id="postalCode" icon="map" value={form.postalCode} onChange={(event) => updateField('postalCode', event.target.value)} />
                </Field>
              </div>
            </section>
          )}

          {currentStep === 2 && (
            <section className="setup-wizard__stage" aria-labelledby="owner-step-title">
              <div className="form-section__heading setup-wizard__stage-heading">
                <span>03</span>
                <div>
                  <h3 id="owner-step-title">Owner security</h3>
                  <p>Create the first protected account and authorize this deployment.</p>
                </div>
              </div>
              <div className="form-grid form-grid--three">
                <Field htmlFor="ownerName" label="Owner name" error={fieldError('OwnerName')}>
                  <TextInput id="ownerName" icon="user" value={form.ownerName} onChange={(event) => updateField('ownerName', event.target.value)} required />
                </Field>
                <Field htmlFor="ownerEmail" label="Owner email" hint="Email or phone is required." error={fieldError('OwnerEmail')}>
                  <TextInput id="ownerEmail" icon="mail" type="email" value={form.ownerEmail} onChange={(event) => updateField('ownerEmail', event.target.value)} />
                </Field>
                <Field htmlFor="ownerPhone" label="Owner phone" hint="Local or international format." error={fieldError('OwnerPhone')}>
                  <TextInput id="ownerPhone" icon="phone" inputMode="tel" value={form.ownerPhone} onChange={(event) => updateField('ownerPhone', event.target.value)} />
                </Field>
                <Field htmlFor="password" label="Owner password" hint="10+ chars: upper, lower, number and special." error={fieldError('Password')}>
                  <TextInput
                    id="password"
                    icon="lock"
                    type={showPassword ? 'text' : 'password'}
                    autoComplete="new-password"
                    value={form.password}
                    onChange={(event) => updateField('password', event.target.value)}
                    action={
                      <button className="icon-button" type="button" onClick={() => setShowPassword((value) => !value)} aria-label={showPassword ? 'Hide password' : 'Show password'}>
                        <Icon name={showPassword ? 'eyeOff' : 'eye'} size={18} />
                      </button>
                    }
                    required
                  />
                </Field>
                <Field htmlFor="setupKey" label="Deployment setup key" hint="Never stored by the browser." error={fieldError('SetupKey')}>
                  <TextInput id="setupKey" icon="shield" type="password" autoComplete="off" value={form.setupKey} onChange={(event) => updateField('setupKey', event.target.value)} required />
                </Field>
                <div className="setup-wizard__security-card">
                  <Icon name="shield" size={20} />
                  <span>
                    <strong>Protected one-time action</strong>
                    <small>A second salon cannot be created after completion.</small>
                  </span>
                </div>
              </div>
            </section>
          )}

          <div className="setup-wizard__actions">
            <Button
              type="button"
              variant="secondary"
              onClick={() => moveToStep(Math.max(currentStep - 1, 0) as SetupStep)}
              disabled={currentStep === 0 || isSubmitting}
            >
              Back
            </Button>
            <span className="setup-wizard__progress-copy">
              Step {currentStep + 1} of {setupSteps.length}
            </span>
            <Button
              type="submit"
              isLoading={isSubmitting}
              trailingIcon="arrow"
            >
              {currentStep === 2 ? 'Create salon workspace' : 'Continue'}
            </Button>
          </div>
        </form>
      </div>
    </AuthLayout>
  );
}

function validateStep(step: SetupStep, form: SetupFormState): ValidationErrors {
  const errors: ValidationErrors = {};

  if (step === 0) {
    if (!form.salonCode.trim()) errors.SalonCode = 'Salon code is required.';
    if (!form.salonName.trim()) errors.SalonName = 'Salon name is required.';
    if (!isValidBusinessCode(form.salonCode)) errors.SalonCode = 'Use letters, numbers, hyphens or underscores only.';
    if (form.businessEmail && !isValidEmail(form.businessEmail)) errors.BusinessEmail = 'Enter a valid business email.';
    if (form.enabledLanguageCodes.length === 0) errors.EnabledLanguageCodes = 'Select at least one language.';
  }

  if (step === 1) {
    if (!form.branchCode.trim()) errors.BranchCode = 'Branch code is required.';
    if (!form.branchName.trim()) errors.BranchName = 'Branch name is required.';
    if (!isValidBusinessCode(form.branchCode)) errors.BranchCode = 'Use letters, numbers, hyphens or underscores only.';
    if (form.branchEmail && !isValidEmail(form.branchEmail)) errors.BranchEmail = 'Enter a valid branch email.';
  }

  if (step === 2) {
    if (!form.ownerName.trim()) errors.OwnerName = 'Owner name is required.';
    if (!form.ownerEmail.trim() && !form.ownerPhone.trim()) {
      errors.OwnerEmail = 'Owner email or phone is required for login.';
    }
    if (form.ownerEmail && !isValidEmail(form.ownerEmail)) errors.OwnerEmail = 'Enter a valid owner email.';
    if (!form.password) {
      errors.Password = 'Owner password is required.';
    } else if (
      form.password.length < 10
      || !/[A-Z]/.test(form.password)
      || !/[a-z]/.test(form.password)
      || !/\d/.test(form.password)
      || !/[^A-Za-z0-9]/.test(form.password)
    ) {
      errors.Password = 'Use 10+ characters with uppercase, lowercase, number and special character.';
    }
    if (!form.setupKey.trim()) errors.SetupKey = 'Deployment setup key is required.';
  }

  return errors;
}

function resolveValidationStep(errors: ValidationErrors): SetupStep {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? fieldStepMap[firstField] ?? 0 : 0;
}

function resolveServerErrorStep(errors: Record<string, string[]>): SetupStep | null {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? fieldStepMap[firstField] ?? null : null;
}

function focusFirstInvalidField(errors: ValidationErrors) {
  const firstField = Object.keys(errors)[0];
  if (!firstField) return;

  window.setTimeout(() => {
    const element = document.getElementById(toClientFieldName(firstField));
    element?.focus();
  }, 0);
}

function toServerFieldName(field: keyof SetupFormState): string {
  return field.charAt(0).toUpperCase() + field.slice(1);
}

function toClientFieldName(field: string): string {
  return field.charAt(0).toLowerCase() + field.slice(1);
}

function isValidEmail(value: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());
}

function isValidBusinessCode(value: string): boolean {
  return /^[A-Za-z0-9][A-Za-z0-9_-]*$/.test(value.trim());
}

function emptyToNull(value: string): string | null {
  const trimmedValue = value.trim();
  return trimmedValue.length > 0 ? trimmedValue : null;
}
