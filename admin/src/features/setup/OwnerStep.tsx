import { useLocale } from '../../app/LocaleProvider';
import { ActionButton, Field, Icon, TextInput } from '../../shared/ui';
import { setupCountryRules } from './setupConfig';
import type { SetupStepContentProps } from './SetupStepContent';
import { StepSection } from './StepSection';
import { normalizeLocalPhone } from './setupValidation';

export function OwnerStep({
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
            onChange={(event) =>
              onFieldChange('ownerPhone', normalizeLocalPhone(event.target.value, form.countryCode))
            }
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
        <fieldset className="setup-wizard__security-card">
          <legend>{t('Create staff role templates?')}</legend>
          <p>{t('Creates branch manager, receptionist, service staff, inventory manager, accountant and payroll manager roles. Staff accounts are added later.')}</p>
          <label>
            <input type="radio" name="createStarterRoles" checked={form.createStarterRoles}
              onChange={() => onFieldChange('createStarterRoles', true)} />
            {t('Yes, create roles')}
          </label>
          <label>
            <input type="radio" name="createStarterRoles" checked={!form.createStarterRoles}
              onChange={() => onFieldChange('createStarterRoles', false)} />
            {t('No, I will add them later')}
          </label>
        </fieldset>
      </div>
    </StepSection>
  );
}
