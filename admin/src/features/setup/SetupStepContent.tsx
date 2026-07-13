import type { ReactNode } from 'react';
import type { CountryCode } from '../../core/types';
import { Field, Icon, TextInput } from '../../shared/ui';
import { setupLanguageOptions } from './setupConfig';
import type { SetupFormState, SetupStep } from './setupTypes';

interface SetupStepContentProps {
  currentStep: SetupStep;
  form: SetupFormState;
  showPassword: boolean;
  fieldError: (name: string) => string | undefined;
  onCountryChange: (countryCode: CountryCode) => void;
  onLanguageToggle: (code: string) => void;
  onPasswordVisibilityToggle: () => void;
  onFieldChange: <K extends keyof SetupFormState>(
    field: K,
    value: SetupFormState[K],
  ) => void;
}

export function SetupStepContent(props: SetupStepContentProps) {
  if (props.currentStep === 0) return <BusinessStep {...props} />;
  if (props.currentStep === 1) return <BranchStep {...props} />;
  return <OwnerStep {...props} />;
}

function BusinessStep({
  form,
  fieldError,
  onCountryChange,
  onLanguageToggle,
  onFieldChange,
}: SetupStepContentProps) {
  const languages = setupLanguageOptions[form.countryCode];

  return (
    <StepSection
      number="01"
      title="Business profile"
      description="Country rules, salon identity and supported languages."
      titleId="business-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="countryCode" label="Country" error={fieldError('CountryCode')}>
          <span className="select-shell">
            <Icon name="globe" size={18} />
            <select
              id="countryCode"
              value={form.countryCode}
              onChange={(event) => onCountryChange(event.target.value as CountryCode)}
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
            onChange={(event) => onFieldChange('salonCode', event.target.value.toUpperCase())}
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
            onChange={(event) => onFieldChange('salonName', event.target.value)}
            required
          />
        </Field>
        <Field htmlFor="businessPhone" label="Business phone" optional error={fieldError('BusinessPhone')}>
          <TextInput id="businessPhone" icon="phone" inputMode="tel" value={form.businessPhone} onChange={(event) => onFieldChange('businessPhone', event.target.value)} />
        </Field>
        <Field htmlFor="businessEmail" label="Business email" optional error={fieldError('BusinessEmail')}>
          <TextInput id="businessEmail" icon="mail" type="email" value={form.businessEmail} onChange={(event) => onFieldChange('businessEmail', event.target.value)} />
        </Field>
        <Field htmlFor="languages" label="Enabled languages" error={fieldError('EnabledLanguageCodes')}>
          <div className="choice-row" id="languages">
            {languages.map((language) => (
              <label className="choice-chip" key={language.code}>
                <input
                  type="checkbox"
                  checked={form.enabledLanguageCodes.includes(language.code)}
                  onChange={() => onLanguageToggle(language.code)}
                />
                <span>{language.label}</span>
              </label>
            ))}
          </div>
        </Field>
      </div>
    </StepSection>
  );
}

function BranchStep({ form, fieldError, onFieldChange }: SetupStepContentProps) {
  return (
    <StepSection
      number="02"
      title="Main branch"
      description="Primary location for staff, appointments, billing and stock."
      titleId="branch-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="branchCode" label="Branch code" error={fieldError('BranchCode')}>
          <TextInput id="branchCode" icon="branch" value={form.branchCode} onChange={(event) => onFieldChange('branchCode', event.target.value.toUpperCase())} required />
        </Field>
        <Field htmlFor="branchName" label="Branch name" error={fieldError('BranchName')}>
          <TextInput id="branchName" icon="building" value={form.branchName} onChange={(event) => onFieldChange('branchName', event.target.value)} required />
        </Field>
        <Field htmlFor="branchPhone" label="Branch phone" optional error={fieldError('BranchPhone')}>
          <TextInput id="branchPhone" icon="phone" inputMode="tel" value={form.branchPhone} onChange={(event) => onFieldChange('branchPhone', event.target.value)} />
        </Field>
        <Field htmlFor="branchEmail" label="Branch email" optional error={fieldError('BranchEmail')}>
          <TextInput id="branchEmail" icon="mail" type="email" value={form.branchEmail} onChange={(event) => onFieldChange('branchEmail', event.target.value)} />
        </Field>
        <Field htmlFor="addressLine1" label="Address line 1" optional error={fieldError('AddressLine1')}>
          <TextInput id="addressLine1" icon="map" value={form.addressLine1} onChange={(event) => onFieldChange('addressLine1', event.target.value)} />
        </Field>
        <Field htmlFor="addressLine2" label="Address line 2" optional error={fieldError('AddressLine2')}>
          <TextInput id="addressLine2" icon="map" value={form.addressLine2} onChange={(event) => onFieldChange('addressLine2', event.target.value)} />
        </Field>
        <Field htmlFor="locality" label="City / locality" optional error={fieldError('Locality')}>
          <TextInput id="locality" icon="map" value={form.locality} onChange={(event) => onFieldChange('locality', event.target.value)} />
        </Field>
        <Field htmlFor="administrativeArea" label="State / governorate" optional error={fieldError('AdministrativeArea')}>
          <TextInput id="administrativeArea" icon="map" value={form.administrativeArea} onChange={(event) => onFieldChange('administrativeArea', event.target.value)} />
        </Field>
        <Field htmlFor="postalCode" label="Postal code" optional error={fieldError('PostalCode')}>
          <TextInput id="postalCode" icon="map" value={form.postalCode} onChange={(event) => onFieldChange('postalCode', event.target.value)} />
        </Field>
      </div>
    </StepSection>
  );
}

function OwnerStep({
  form,
  showPassword,
  fieldError,
  onPasswordVisibilityToggle,
  onFieldChange,
}: SetupStepContentProps) {
  return (
    <StepSection
      number="03"
      title="Owner security"
      description="Create the first protected account and authorize this deployment."
      titleId="owner-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="ownerName" label="Owner name" error={fieldError('OwnerName')}>
          <TextInput id="ownerName" icon="user" value={form.ownerName} onChange={(event) => onFieldChange('ownerName', event.target.value)} required />
        </Field>
        <Field htmlFor="ownerEmail" label="Owner email" hint="Email or phone is required." error={fieldError('OwnerEmail')}>
          <TextInput id="ownerEmail" icon="mail" type="email" value={form.ownerEmail} onChange={(event) => onFieldChange('ownerEmail', event.target.value)} />
        </Field>
        <Field htmlFor="ownerPhone" label="Owner phone" hint="Local or international format." error={fieldError('OwnerPhone')}>
          <TextInput id="ownerPhone" icon="phone" inputMode="tel" value={form.ownerPhone} onChange={(event) => onFieldChange('ownerPhone', event.target.value)} />
        </Field>
        <Field htmlFor="password" label="Owner password" hint="10+ chars: upper, lower, number and special." error={fieldError('Password')}>
          <TextInput
            id="password"
            icon="lock"
            type={showPassword ? 'text' : 'password'}
            autoComplete="new-password"
            value={form.password}
            onChange={(event) => onFieldChange('password', event.target.value)}
            action={
              <button className="icon-button" type="button" onClick={onPasswordVisibilityToggle} aria-label={showPassword ? 'Hide password' : 'Show password'}>
                <Icon name={showPassword ? 'eyeOff' : 'eye'} size={18} />
              </button>
            }
            required
          />
        </Field>
        <Field htmlFor="setupKey" label="Deployment setup key" hint="Never stored by the browser." error={fieldError('SetupKey')}>
          <TextInput id="setupKey" icon="shield" type="password" autoComplete="off" value={form.setupKey} onChange={(event) => onFieldChange('setupKey', event.target.value)} required />
        </Field>
        <div className="setup-wizard__security-card">
          <Icon name="shield" size={20} />
          <span>
            <strong>Protected one-time action</strong>
            <small>A second salon cannot be created after completion.</small>
          </span>
        </div>
      </div>
    </StepSection>
  );
}

function StepSection({
  number,
  title,
  description,
  titleId,
  children,
}: {
  number: string;
  title: string;
  description: string;
  titleId: string;
  children: ReactNode;
}) {
  return (
    <section className="setup-wizard__stage" aria-labelledby={titleId}>
      <div className="form-section__heading setup-wizard__stage-heading">
        <span>{number}</span>
        <div>
          <h3 id={titleId}>{title}</h3>
          <p>{description}</p>
        </div>
      </div>
      {children}
    </section>
  );
}
