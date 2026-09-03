import { useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { SaveBar } from '../../shared/AdminSystem';
import { ActionButton, Field, InlineAlert, SelectInput } from '../../shared/ui';
import { getCustomerSignupSettings, updateCustomerSignupSettings } from './foundationSettingsApi';
import type { CustomerSignupSettings } from './foundationSettingsTypes';

export function CustomerSignupSettingsPanel({ token }: { token: string }) {
  const { t } = useLocale();
  const [settings, setSettings] = useState<CustomerSignupSettings | null>(null);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [loadKey, setLoadKey] = useState(0);

  useEffect(() => {
    let active = true;
    setSettings(null);
    setError(null);
    setSaved(false);

    // Stale auth/retry response ko current screen state overwrite nahi karne dete.
    void getCustomerSignupSettings(token)
      .then((result) => {
        if (active) setSettings(result);
      })
      .catch((value: unknown) => {
        if (active)
          setError(value instanceof ApiError ? value.message : t('Unable to load signup settings'));
      });

    return () => {
      active = false;
    };
  }, [loadKey, t, token]);

  if (!settings) {
    if (error) {
      return (
        <div className="foundation-settings-panel">
          <InlineAlert title={t('Unable to load')} message={error} />
          <ActionButton
            onClick={() => setLoadKey((value) => value + 1)}
            type="button"
            variant="secondary"
          >
            {t('Try again')}
          </ActionButton>
        </div>
      );
    }
    return <p>{t('Loading…')}</p>;
  }

  const valid = settings.mobileOtpEnabled || settings.activationCodeEnabled;
  const bool = (value: string) => value === 'true';
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid || saving) return;
        setSaving(true);
        setError(null);
        setSaved(false);
        void updateCustomerSignupSettings(token, settings)
          .then((result) => {
            setSettings(result);
            setSaved(true);
          })
          .catch((value: unknown) =>
            setError(
              value instanceof ApiError ? value.message : t('Unable to save signup settings'),
            ),
          )
          .finally(() => setSaving(false));
      }}
    >
      {error && <InlineAlert title={t('Error')} message={error} />}
      {saved && (
        <InlineAlert
          title={t('Saved')}
          message={t('Customer signup settings updated.')}
          tone="success"
        />
      )}
      {!valid && (
        <InlineAlert
          title={t('At least one method required')}
          message={t('Keep mobile OTP or activation-code signup enabled.')}
        />
      )}
      <div className="administration-form__grid">
        <Field htmlFor="mobile-otp-signup" label={t('Mobile OTP signup')}>
          <SelectInput
            id="mobile-otp-signup"
            value={String(settings.mobileOtpEnabled)}
            onChange={(event) =>
              setSettings({ ...settings, mobileOtpEnabled: bool(event.target.value) })
            }
          >
            <option value="true">{t('Enabled')}</option>
            <option value="false">{t('Disabled')}</option>
          </SelectInput>
        </Field>
        <Field htmlFor="activation-signup" label={t('Activation-code signup')}>
          <SelectInput
            id="activation-signup"
            value={String(settings.activationCodeEnabled)}
            onChange={(event) =>
              setSettings({ ...settings, activationCodeEnabled: bool(event.target.value) })
            }
          >
            <option value="true">{t('Enabled')}</option>
            <option value="false">{t('Disabled')}</option>
          </SelectInput>
        </Field>
      </div>
      <SaveBar
        message={t('These switches control which signup choices customers see.')}
        primaryAction={
          <ActionButton disabled={!valid} isLoading={saving} type="submit">
            {t('Save signup settings')}
          </ActionButton>
        }
      />
    </form>
  );
}
