import type { ReactNode } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import type { CountryCode } from '../../core/types';
import { Field, Icon, TextInput, InputControl, ActionButton, SelectInput } from '../../shared/ui';
import { setupCountryRules, setupLanguageOptions } from './setupConfig';
import type { SetupFormState, SetupStep } from './setupTypes';

interface SetupStepContentProps {
  currentStep: SetupStep;
  form: SetupFormState;
  showPassword: boolean;
  fieldError: (name: string) => string | undefined;
  onCountryChange: (countryCode: CountryCode) => void;
  onLanguageToggle: (code: string) => void;
  onPasswordVisibilityToggle: () => void;
  onFieldChange: <K extends keyof SetupFormState>(field: K, value: SetupFormState[K]) => void;
}

export function SetupStepContent(props: SetupStepContentProps) {
  if (props.currentStep === 0) return <BusinessStep {...props} />;
  if (props.currentStep === 1) return <BranchStep {...props} />;
  return <OwnerStep {...props} />;
}

function localPhone(value: string, countryCode: CountryCode): string {
  const rules = setupCountryRules[countryCode];
  let digits = value.replace(/\D/g, '');
  const prefix = rules.phoneCountryCode.replace(/\D/g, '');
  if (digits.startsWith(prefix) && digits.length > rules.phoneDigits) {
    digits = digits.slice(prefix.length);
  }
  return digits.slice(0, rules.phoneDigits);
}

function BusinessStep({
  form,
  fieldError,
  onCountryChange,
  onLanguageToggle,
  onFieldChange,
}: SetupStepContentProps) {
  const { t } = useLocale();
  const languages = setupLanguageOptions[form.countryCode];
  const defaultLanguageCode = setupCountryRules[form.countryCode].defaultLanguageCode;
  const firstEditableLanguageCode =
    languages.find((language) => language.code !== defaultLanguageCode)?.code ??
    defaultLanguageCode;
  const optionalLabel = (label: string) => `${label} · ${t('Optional')}`;

  return (
    <StepSection
      number="01"
      title={t('Business profile')}
      description={t('Country rules, salon identity and supported languages.')}
      titleId="business-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="countryCode" label={t('Country')} error={fieldError('CountryCode')}>
          <span className="select-shell">
            <Icon name="globe" size={18} />
            <SelectInput
              id="countryCode"
              value={form.countryCode}
              onChange={(event) => onCountryChange(event.target.value as CountryCode)}
            >
              <option value="KW">{t('Kuwait')}</option>
              <option value="IN">{t('India')}</option>
            </SelectInput>
          </span>
        </Field>
        <Field htmlFor="salonCode" label={t('Salon code')} error={fieldError('SalonCode')}>
          <TextInput
            id="salonCode"
            icon="building"
            maxLength={50}
            value={form.salonCode}
            onChange={(event) => onFieldChange('salonCode', event.target.value.toUpperCase())}
            required
          />
        </Field>
        <Field htmlFor="salonName" label={t('Salon name')} error={fieldError('SalonName')}>
          <TextInput
            id="salonName"
            icon="sparkles"
            maxLength={160}
            placeholder={t('Registered salon name')}
            value={form.salonName}
            onChange={(event) => onFieldChange('salonName', event.target.value)}
            required
          />
        </Field>
        <Field
          htmlFor="businessPhone"
          label={optionalLabel(t('Business phone'))}
          error={fieldError('BusinessPhone')}
        >
          <TextInput
            id="businessPhone"
            icon="phone"
            inputMode="numeric"
            maxLength={setupCountryRules[form.countryCode].phoneDigits}
            pattern="[0-9]*"
            value={form.businessPhone}
            onChange={(event) => onFieldChange('businessPhone', localPhone(event.target.value, form.countryCode))}
          />
        </Field>
        <Field
          htmlFor="businessEmail"
          label={optionalLabel(t('Business email'))}
          error={fieldError('BusinessEmail')}
        >
          <TextInput
            id="businessEmail"
            icon="mail"
            maxLength={254}
            type="email"
            value={form.businessEmail}
            onChange={(event) => onFieldChange('businessEmail', event.target.value)}
          />
        </Field>
        <Field
          htmlFor={`language-${firstEditableLanguageCode}`}
          label={t('Enabled languages')}
          error={fieldError('EnabledLanguageCodes')}
        >
          <div
            className="choice-row"
            id="languages"
            role="group"
            aria-label={t('Enabled languages')}
            tabIndex={-1}
          >
            {languages.map((language) => {
              const isRequired = language.code === defaultLanguageCode;
              return (
                <label className="choice-chip" key={language.code}>
                  <InputControl
                    id={`language-${language.code}`}
                    type="checkbox"
                    checked={form.enabledLanguageCodes.includes(language.code)}
                    disabled={isRequired}
                    onChange={() => onLanguageToggle(language.code)}
                  />
                  <span>
                    {t(language.label)}
                    {isRequired ? ` · ${t('Default')}` : ''}
                  </span>
                </label>
              );
            })}
          </div>
        </Field>
      </div>
    </StepSection>
  );
}

function BranchStep({ form, fieldError, onFieldChange }: SetupStepContentProps) {
  const { t } = useLocale();
  const optionalLabel = (label: string) => `${label} · ${t('Optional')}`;
  return (
    <StepSection
      number="02"
      title={t('Main branch')}
      description={t('Primary location for staff, appointments, billing and stock.')}
      titleId="branch-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="branchCode" label={t('Branch code')} error={fieldError('BranchCode')}>
          <TextInput
            id="branchCode"
            icon="branch"
            maxLength={50}
            value={form.branchCode}
            onChange={(event) => onFieldChange('branchCode', event.target.value.toUpperCase())}
            required
          />
        </Field>
        <Field htmlFor="branchName" label={t('Branch name')} error={fieldError('BranchName')}>
          <TextInput
            id="branchName"
            icon="building"
            maxLength={160}
            value={form.branchName}
            onChange={(event) => onFieldChange('branchName', event.target.value)}
            required
          />
        </Field>
        <Field
          htmlFor="branchPhone"
          label={optionalLabel(t('Branch phone'))}
          error={fieldError('BranchPhone')}
        >
          <TextInput
            id="branchPhone"
            icon="phone"
            inputMode="numeric"
            maxLength={setupCountryRules[form.countryCode].phoneDigits}
            pattern="[0-9]*"
            value={form.branchPhone}
            onChange={(event) => onFieldChange('branchPhone', localPhone(event.target.value, form.countryCode))}
          />
        </Field>
        <Field
          htmlFor="branchEmail"
          label={optionalLabel(t('Branch email'))}
          error={fieldError('BranchEmail')}
        >
          <TextInput
            id="branchEmail"
            icon="mail"
            maxLength={254}
            type="email"
            value={form.branchEmail}
            onChange={(event) => onFieldChange('branchEmail', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="addressLine1"
          label={optionalLabel(t('Address line 1'))}
          error={fieldError('AddressLine1')}
        >
          <TextInput
            id="addressLine1"
            icon="map"
            maxLength={250}
            value={form.addressLine1}
            onChange={(event) => onFieldChange('addressLine1', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="addressLine2"
          label={optionalLabel(t('Address line 2'))}
          error={fieldError('AddressLine2')}
        >
          <TextInput
            id="addressLine2"
            icon="map"
            maxLength={250}
            value={form.addressLine2}
            onChange={(event) => onFieldChange('addressLine2', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="locality"
          label={optionalLabel(t('City / locality'))}
          error={fieldError('Locality')}
        >
          <TextInput
            id="locality"
            icon="map"
            maxLength={120}
            value={form.locality}
            onChange={(event) => onFieldChange('locality', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="administrativeArea"
          label={optionalLabel(t('State / governorate'))}
          error={fieldError('AdministrativeArea')}
        >
          <TextInput
            id="administrativeArea"
            icon="map"
            maxLength={120}
            value={form.administrativeArea}
            onChange={(event) => onFieldChange('administrativeArea', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="postalCode"
          label={optionalLabel(t('Postal code'))}
          error={fieldError('PostalCode')}
        >
          <TextInput
            id="postalCode"
            icon="map"
            maxLength={20}
            value={form.postalCode}
            onChange={(event) => onFieldChange('postalCode', event.target.value)}
          />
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
  const { t } = useLocale();
  return (
    <StepSection
      number="03"
      title={t('Owner security')}
      description={t('Create the first protected account and authorize this deployment.')}
      titleId="owner-step-title"
    >
      <div className="form-grid form-grid--three">
        <Field htmlFor="ownerName" label={t('Owner name')} error={fieldError('OwnerName')}>
          <TextInput
            id="ownerName"
            icon="user"
            maxLength={160}
            value={form.ownerName}
            onChange={(event) => onFieldChange('ownerName', event.target.value)}
            required
          />
        </Field>
        <Field
          htmlFor="ownerEmail"
          label={t('Owner email')}
          hint={t('Email or phone is required.')}
          error={fieldError('OwnerEmail')}
        >
          <TextInput
            id="ownerEmail"
            icon="mail"
            maxLength={254}
            type="email"
            value={form.ownerEmail}
            onChange={(event) => onFieldChange('ownerEmail', event.target.value)}
          />
        </Field>
        <Field
          htmlFor="ownerPhone"
          label={t('Owner phone')}
          hint={t('Local or international format.')}
          error={fieldError('OwnerPhone')}
        >
          <TextInput
            id="ownerPhone"
            icon="phone"
            inputMode="numeric"
            maxLength={setupCountryRules[form.countryCode].phoneDigits}
            pattern="[0-9]*"
            value={form.ownerPhone}
            onChange={(event) => onFieldChange('ownerPhone', localPhone(event.target.value, form.countryCode))}
          />
        </Field>
        <Field
          htmlFor="password"
          label={t('Owner password')}
          hint={t('10+ chars: upper, lower, number and special.')}
          error={fieldError('Password')}
        >
          <TextInput
            id="password"
            icon="lock"
            type={showPassword ? 'text' : 'password'}
            autoComplete="new-password"
            maxLength={128}
            value={form.password}
            onChange={(event) => onFieldChange('password', event.target.value)}
            action={
              <ActionButton
                className="icon-button"
                type="button"
                onClick={onPasswordVisibilityToggle}
                aria-label={t(showPassword ? 'Hide password' : 'Show password')}
              >
                <Icon name={showPassword ? 'eyeOff' : 'eye'} size={18} />
              </ActionButton>
            }
            required
          />
        </Field>
        <Field
          htmlFor="setupKey"
          label={t('Deployment setup key')}
          hint={t(
            'Use the one-time key printed by setup-project.ps1 or the InitialSetup__Key value from the local .env file. The browser never stores it.',
          )}
          error={fieldError('SetupKey')}
        >
          <TextInput
            id="setupKey"
            icon="shield"
            type="password"
            autoComplete="off"
            value={form.setupKey}
            onChange={(event) => onFieldChange('setupKey', event.target.value)}
            required
          />
        </Field>
        <div className="setup-wizard__security-card">
          <Icon name="shield" size={20} />
          <span>
            <strong>{t('Protected one-time action')}</strong>
            <small>{t('A second salon cannot be created after completion.')}</small>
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
