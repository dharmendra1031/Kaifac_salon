import { useEffect, useMemo, useState } from 'react';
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

export function SetupPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState<SetupFormState>(initialForm);
  const [isChecking, setIsChecking] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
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
  }

  function changeCountry(countryCode: CountryCode) {
    updateField('countryCode', countryCode);
    updateField(
      'enabledLanguageCodes',
      countryCode === 'KW' ? ['ar', 'en'] : ['en', 'hi'],
    );
  }

  function toggleLanguage(code: string) {
    setForm((current) => {
      const isSelected = current.enabledLanguageCodes.includes(code);
      const nextCodes = isSelected
        ? current.enabledLanguageCodes.filter((item) => item !== code)
        : [...current.enabledLanguageCodes, code];

      return { ...current, enabledLanguageCodes: nextCodes };
    });
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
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
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to complete setup'),
      );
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

  const fieldError = (name: string) => getFieldError(error?.fieldErrors ?? {}, name);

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
      <div className="form-container form-container--wide">
        <div className="form-heading">
          <span className="eyebrow">Initial setup</span>
          <h2>Create your salon workspace</h2>
          <p>Use the real client details. This setup can be completed only once.</p>
        </div>

        {error && (
          <InlineAlert
            title={error.title}
            message={error.message}
          />
        )}

        <form className="enterprise-form" onSubmit={handleSubmit}>
          <section className="form-section">
            <div className="form-section__heading">
              <span>01</span><div><h3>Business profile</h3><p>Country rules and primary salon identity.</p></div>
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
                  placeholder="Enter the registered salon name"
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

          <section className="form-section">
            <div className="form-section__heading">
              <span>02</span><div><h3>Main branch</h3><p>The operational location for staff, appointments and billing.</p></div>
            </div>
            <div className="form-grid form-grid--two">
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

          <section className="form-section">
            <div className="form-section__heading">
              <span>03</span><div><h3>Owner security</h3><p>Create the first protected account and authorize this deployment.</p></div>
            </div>
            <div className="form-grid form-grid--two">
              <Field htmlFor="ownerName" label="Owner name" error={fieldError('OwnerName')}>
                <TextInput id="ownerName" icon="user" value={form.ownerName} onChange={(event) => updateField('ownerName', event.target.value)} required />
              </Field>
              <Field htmlFor="ownerEmail" label="Owner email" hint="Email or phone is required for login." error={fieldError('OwnerEmail')}>
                <TextInput id="ownerEmail" icon="mail" type="email" value={form.ownerEmail} onChange={(event) => updateField('ownerEmail', event.target.value)} />
              </Field>
              <Field htmlFor="ownerPhone" label="Owner phone" hint="Local or international format is accepted." error={fieldError('OwnerPhone')}>
                <TextInput id="ownerPhone" icon="phone" inputMode="tel" value={form.ownerPhone} onChange={(event) => updateField('ownerPhone', event.target.value)} />
              </Field>
              <Field htmlFor="password" label="Owner password" hint="10+ characters with upper, lower, number and special character." error={fieldError('Password')}>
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
              <Field htmlFor="setupKey" label="Deployment setup key" hint="This secret is checked by the backend and is never stored by the browser." error={fieldError('SetupKey')}>
                <TextInput id="setupKey" icon="shield" type="password" autoComplete="off" value={form.setupKey} onChange={(event) => updateField('setupKey', event.target.value)} required />
              </Field>
            </div>
          </section>

          <div className="form-actions">
            <div className="security-note"><Icon name="shield" size={18} /><span><strong>Protected one-time action</strong><small>A second salon cannot be created after completion.</small></span></div>
            <Button type="submit" isLoading={isSubmitting} trailingIcon="arrow">Create salon workspace</Button>
          </div>
        </form>
      </div>
    </AuthLayout>
  );
}

function emptyToNull(value: string): string | null {
  const trimmedValue = value.trim();
  return trimmedValue.length > 0 ? trimmedValue : null;
}
