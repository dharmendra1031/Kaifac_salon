import { type FormEvent, useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { FormCard, SaveBar, StatusBadge } from '../../shared/AdminSystem';
import {
  Field,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { loadBranding } from '../../core/branding';
import {
  updateAdministrationLanguages,
  updateAdministrationPaymentMethods,
  updateAdministrationSalonSettings,
} from './administrationApi';
import type {
  AdministrationLanguage,
  AdministrationPaymentMethod,
  AdministrationSalonSettings,
} from './administrationTypes';
import { FoundationSettingsPanel } from './FoundationSettingsPanel';

interface SettingsAdministrationPanelProps {
  token: string;
  currentBranchId: number;
  settings: AdministrationSalonSettings;
  languages: AdministrationLanguage[];
  paymentMethods: AdministrationPaymentMethod[];
  permissions: ReadonlySet<string>;
  onChanged: () => void;
}

type SalonSettingsField = keyof AdministrationSalonSettings;

const roundingModes = new Set(['HALF_UP', 'HALF_EVEN', 'DOWN', 'UP']);
const salonSettingsPermissions = [
  'settings.currency.manage',
  'settings.tax.manage',
  'settings.languages.manage',
  'settings.branch.manage',
] as const;

function rebaseSettingsDraft(
  latest: AdministrationSalonSettings,
  current: AdministrationSalonSettings,
  dirtyFields: ReadonlySet<SalonSettingsField>,
): AdministrationSalonSettings {
  const localChanges = Object.fromEntries(
    Array.from(dirtyFields, (field) => [field, current[field]]),
  ) as Partial<AdministrationSalonSettings>;
  return { ...latest, ...localChanges };
}

export function SettingsAdministrationPanel({
  token,
  currentBranchId,
  settings,
  languages,
  paymentMethods,
  permissions,
  onChanged,
}: SettingsAdministrationPanelProps) {
  const { t } = useLocale();
  const canManageSalonSettings = salonSettingsPermissions.every((permission) =>
    permissions.has(permission),
  );
  const canManageLanguages = permissions.has('settings.languages.manage');
  const canManagePayments = permissions.has('settings.payments.manage');
  const canManageFoundation = permissions.has('settings.branch.manage');
  const hasVisibleSection =
    canManageSalonSettings || canManageLanguages || canManagePayments || canManageFoundation;
  const [settingsDraft, setSettingsDraft] = useState(settings);
  const [languageDraft, setLanguageDraft] = useState(languages);
  const [paymentDraft, setPaymentDraft] = useState(paymentMethods);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const settingsDirty = useRef(false);
  const settingsDirtyFields = useRef<Set<SalonSettingsField>>(new Set());
  const settingsBase = useRef(settings);
  const languagesDirty = useRef(false);
  const paymentsDirty = useRef(false);

  useEffect(() => {
    if (!settingsDirty.current || settingsDirtyFields.current.size === 0) {
      settingsBase.current = settings;
      settingsDirtyFields.current.clear();
      setSettingsDraft(settings);
      return;
    }

    const base = settingsBase.current;
    const editedFieldChangedOnServer = Array.from(settingsDirtyFields.current).some(
      (field) => settings[field] !== base[field],
    );

    // Sibling form save par latest version/server fields lo, par user ke edited fields bachao.
    // Agar wahi edited field server par bhi badla hai to stale version rakho taaki 409 protection overwrite roke.
    if (editedFieldChangedOnServer) return;

    setSettingsDraft((current) =>
      rebaseSettingsDraft(settings, current, settingsDirtyFields.current),
    );
    settingsBase.current = settings;
  }, [settings]);
  useEffect(() => {
    if (!languagesDirty.current) setLanguageDraft(languages);
  }, [languages]);
  useEffect(() => {
    if (!paymentsDirty.current) setPaymentDraft(paymentMethods);
  }, [paymentMethods]);

  async function run<T>(
    operation: () => Promise<T>,
    message: string,
    onSuccess: (result: T) => void,
  ) {
    if (submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      const result = await operation();
      onSuccess(result);
      setNotice(message);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to update salon settings')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  function updateSettings(change: Partial<AdministrationSalonSettings>) {
    settingsDirty.current = true;
    Object.keys(change).forEach((field) =>
      settingsDirtyFields.current.add(field as SalonSettingsField),
    );
    setSettingsDraft((current) => ({ ...current, ...change }));
  }

  const fiscalMaximumDay =
    settingsDraft.fiscalYearStartMonth >= 1 && settingsDraft.fiscalYearStartMonth <= 12
      ? new Date(2001, settingsDraft.fiscalYearStartMonth, 0).getDate()
      : 0;
  const settingsCanSubmit =
    /^[A-Za-z]{3}$/.test(settingsDraft.currencyCode.trim()) &&
    settingsDraft.currencySymbol.trim().length > 0 &&
    Number.isInteger(settingsDraft.currencyDecimalDigits) &&
    settingsDraft.currencyDecimalDigits >= 0 &&
    settingsDraft.currencyDecimalDigits <= 4 &&
    settingsDraft.timeZoneId.trim().length > 0 &&
    settingsDraft.dateFormat.trim().length > 0 &&
    settingsDraft.timeFormat.trim().length > 0 &&
    Number.isInteger(settingsDraft.weekStartDay) &&
    settingsDraft.weekStartDay >= 0 &&
    settingsDraft.weekStartDay <= 6 &&
    fiscalMaximumDay > 0 &&
    Number.isInteger(settingsDraft.fiscalYearStartDay) &&
    settingsDraft.fiscalYearStartDay >= 1 &&
    settingsDraft.fiscalYearStartDay <= fiscalMaximumDay &&
    roundingModes.has(settingsDraft.invoiceRoundingMode) &&
    Number.isInteger(settingsDraft.invoiceRoundingDecimalDigits) &&
    settingsDraft.invoiceRoundingDecimalDigits >= 0 &&
    settingsDraft.invoiceRoundingDecimalDigits <= 4 &&
    (settingsDraft.isTaxEnabled || !settingsDraft.pricesIncludeTax);

  function submitSettings(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManageSalonSettings || !settingsCanSubmit) return;
    void run(
      () =>
        updateAdministrationSalonSettings(token, {
          ...settingsDraft,
          currencyCode: settingsDraft.currencyCode.trim().toUpperCase(),
          currencySymbol: settingsDraft.currencySymbol.trim(),
          timeZoneId: settingsDraft.timeZoneId.trim(),
          dateFormat: settingsDraft.dateFormat.trim(),
          timeFormat: settingsDraft.timeFormat.trim(),
        }),
      t('Currency, timezone, invoice and tax settings updated.'),
      (result) => {
        settingsDirty.current = false;
        settingsDirtyFields.current.clear();
        settingsBase.current = result;
        setSettingsDraft(result);
        void loadBranding();
      },
    );
  }

  function toggleLanguage(code: string) {
    languagesDirty.current = true;
    setLanguageDraft((current) =>
      current.map((language) => {
        if (language.code !== code || language.isRequired) return language;
        const isEnabled = !language.isEnabled;
        return { ...language, isEnabled, isDefault: isEnabled ? language.isDefault : false };
      }),
    );
  }

  function makeDefaultLanguage(code: string) {
    languagesDirty.current = true;
    setLanguageDraft((current) =>
      current.map((language) => ({
        ...language,
        isDefault: language.code === code,
        isEnabled: language.code === code ? true : language.isEnabled,
      })),
    );
  }

  const enabledLanguages = languageDraft.filter((language) => language.isEnabled);
  const defaultLanguages = enabledLanguages.filter((language) => language.isDefault);
  const languagesCanSubmit =
    enabledLanguages.length > 0 &&
    defaultLanguages.length === 1 &&
    languageDraft.every((language) => !language.isRequired || language.isEnabled);

  function submitLanguages(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManageLanguages) return;
    const defaultLanguage = defaultLanguages[0];
    if (!languagesCanSubmit || !defaultLanguage) {
      setError(
        new ApiError(
          400,
          t('Default language required'),
          t('Select one enabled default language.'),
        ),
      );
      return;
    }
    void run(
      () =>
        updateAdministrationLanguages(
          token,
          defaultLanguage.code,
          enabledLanguages.map((language) => language.code),
        ),
      t('Salon languages updated.'),
      (result) => {
        languagesDirty.current = false;
        setLanguageDraft(result);
      },
    );
  }

  function updatePayment(id: number, change: Partial<AdministrationPaymentMethod>) {
    paymentsDirty.current = true;
    setPaymentDraft((current) =>
      current.map((method) => (method.id === id ? { ...method, ...change } : method)),
    );
  }

  const paymentsCanSubmit = paymentDraft.every(
    (method) =>
      method.displayName.trim().length > 0 &&
      Number.isInteger(method.displayOrder) &&
      method.displayOrder >= 0 &&
      method.displayOrder <= 9999,
  );

  function submitPayments(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManagePayments || !paymentsCanSubmit) return;
    void run(
      () =>
        updateAdministrationPaymentMethods(
          token,
          paymentDraft.map((method) => ({
            ...method,
            displayName: method.displayName.trim(),
            providerCode: method.providerCode?.trim() || null,
            secretReference: method.secretReference?.trim() || null,
          })),
        ),
      t('Payment method display and provider settings updated.'),
      (result) => {
        paymentsDirty.current = false;
        setPaymentDraft(result);
      },
    );
  }

  return (
    <div className="settings-stack administration-settings-panel">
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {!hasVisibleSection && (
        <InlineAlert
          title={t('Limited access')}
          message={t(
            'Your active role does not grant access to any editable salon settings section.',
          )}
        />
      )}

      {canManageSalonSettings && (
        <form onSubmit={submitSettings}>
          <FormCard
            title={t('Currency, timezone and tax')}
            description={t(
              'These values are trusted backend settings and are never calculated independently by client applications.',
            )}
          >
            <ImageUploadField
              label={t('Salon logo')}
              onChange={(logoUrl) => updateSettings({ logoUrl })}
              purpose="salon"
              token={token}
              value={settingsDraft.logoUrl ?? ''}
            />
            <StatusBadge tone="info">{settingsDraft.countryCode}</StatusBadge>
            <fieldset disabled={isSubmitting}>
              <div className="administration-form__grid administration-form__grid--three">
                <Field
                  htmlFor="settings-currency"
                  label={t('Currency code')}
                  error={fieldError('currencyCode')}
                >
                  <TextInput
                    id="settings-currency"
                    maxLength={3}
                    required
                    value={settingsDraft.currencyCode}
                    onChange={(event) => updateSettings({ currencyCode: event.target.value })}
                  />
                </Field>
                <Field
                  htmlFor="settings-symbol"
                  label={t('Currency symbol')}
                  error={fieldError('currencySymbol')}
                >
                  <TextInput
                    id="settings-symbol"
                    maxLength={12}
                    required
                    value={settingsDraft.currencySymbol}
                    onChange={(event) => updateSettings({ currencySymbol: event.target.value })}
                  />
                </Field>
                <Field
                  htmlFor="settings-digits"
                  label={t('Currency decimal digits')}
                  error={fieldError('currencyDecimalDigits')}
                >
                  <TextInput
                    id="settings-digits"
                    min="0"
                    max="4"
                    required
                    type="number"
                    value={settingsDraft.currencyDecimalDigits}
                    onChange={(event) =>
                      updateSettings({ currencyDecimalDigits: Number(event.target.value) })
                    }
                  />
                </Field>
                <Field
                  htmlFor="settings-timezone"
                  label={t('Salon timezone')}
                  error={fieldError('timeZoneId')}
                >
                  <TextInput
                    id="settings-timezone"
                    maxLength={100}
                    required
                    value={settingsDraft.timeZoneId}
                    onChange={(event) => updateSettings({ timeZoneId: event.target.value })}
                  />
                </Field>
                <Field
                  htmlFor="settings-date-format"
                  label={t('Date format')}
                  error={fieldError('dateFormat')}
                >
                  <TextInput
                    id="settings-date-format"
                    maxLength={40}
                    required
                    value={settingsDraft.dateFormat}
                    onChange={(event) => updateSettings({ dateFormat: event.target.value })}
                  />
                </Field>
                <Field
                  htmlFor="settings-time-format"
                  label={t('Time format')}
                  error={fieldError('timeFormat')}
                >
                  <TextInput
                    id="settings-time-format"
                    maxLength={40}
                    required
                    value={settingsDraft.timeFormat}
                    onChange={(event) => updateSettings({ timeFormat: event.target.value })}
                  />
                </Field>
                <Field
                  htmlFor="settings-week-start"
                  label={t('Week start day')}
                  error={fieldError('weekStartDay')}
                >
                  <TextInput
                    id="settings-week-start"
                    min="0"
                    max="6"
                    required
                    type="number"
                    value={settingsDraft.weekStartDay}
                    onChange={(event) =>
                      updateSettings({ weekStartDay: Number(event.target.value) })
                    }
                  />
                </Field>
                <Field
                  htmlFor="settings-fiscal-month"
                  label={t('Fiscal start month')}
                  error={fieldError('fiscalYearStartMonth')}
                >
                  <TextInput
                    id="settings-fiscal-month"
                    min="1"
                    max="12"
                    required
                    type="number"
                    value={settingsDraft.fiscalYearStartMonth}
                    onChange={(event) =>
                      updateSettings({ fiscalYearStartMonth: Number(event.target.value) })
                    }
                  />
                </Field>
                <Field
                  htmlFor="settings-fiscal-day"
                  label={t('Fiscal start day')}
                  error={fieldError('fiscalYearStartDay')}
                >
                  <TextInput
                    id="settings-fiscal-day"
                    min="1"
                    max={String(fiscalMaximumDay || 31)}
                    required
                    type="number"
                    value={settingsDraft.fiscalYearStartDay}
                    onChange={(event) =>
                      updateSettings({ fiscalYearStartDay: Number(event.target.value) })
                    }
                  />
                </Field>
                <Field
                  htmlFor="settings-rounding"
                  label={t('Invoice rounding mode')}
                  error={fieldError('invoiceRoundingMode')}
                >
                  <SelectInput
                    id="settings-rounding"
                    value={settingsDraft.invoiceRoundingMode}
                    onChange={(event) =>
                      updateSettings({ invoiceRoundingMode: event.target.value })
                    }
                  >
                    <option value="HALF_UP">{t('Half up')}</option>
                    <option value="HALF_EVEN">{t('Half even')}</option>
                    <option value="DOWN">{t('Down')}</option>
                    <option value="UP">{t('Up')}</option>
                  </SelectInput>
                </Field>
                <Field
                  htmlFor="settings-rounding-digits"
                  label={t('Rounding decimal digits')}
                  error={fieldError('invoiceRoundingDecimalDigits')}
                >
                  <TextInput
                    id="settings-rounding-digits"
                    min="0"
                    max="4"
                    required
                    type="number"
                    value={settingsDraft.invoiceRoundingDecimalDigits}
                    onChange={(event) =>
                      updateSettings({ invoiceRoundingDecimalDigits: Number(event.target.value) })
                    }
                  />
                </Field>
              </div>
              <div className="administration-toggle-row">
                <label className="administration-check">
                  <InputControl
                    checked={settingsDraft.isTaxEnabled}
                    onChange={(event) =>
                      updateSettings({
                        isTaxEnabled: event.target.checked,
                        pricesIncludeTax: event.target.checked
                          ? settingsDraft.pricesIncludeTax
                          : false,
                      })
                    }
                    type="checkbox"
                  />
                  <span>
                    <strong>{t('Tax enabled')}</strong>
                    <small>{t('Tax rates remain effective-dated backend records.')}</small>
                  </span>
                </label>
                <label className="administration-check">
                  <InputControl
                    checked={settingsDraft.pricesIncludeTax}
                    disabled={!settingsDraft.isTaxEnabled}
                    onChange={(event) => updateSettings({ pricesIncludeTax: event.target.checked })}
                    type="checkbox"
                  />
                  <span>
                    <strong>{t('Prices include tax')}</strong>
                    <small>{t('Controls how invoice totals are interpreted later in POS.')}</small>
                  </span>
                </label>
              </div>
            </fieldset>
          </FormCard>
          <SaveBar
            message={t('Save currency, timezone, invoice and tax settings.')}
            primaryAction={
              <ActionButton disabled={!settingsCanSubmit} isLoading={isSubmitting} type="submit">
                {t('Save salon settings')}
              </ActionButton>
            }
          />
        </form>
      )}

      {canManageLanguages && (
        <form onSubmit={submitLanguages}>
          <FormCard
            title={t('Enabled salon languages')}
            description={t(
              'Required languages cannot be disabled. One enabled language must remain the default.',
            )}
          >
            <fieldset disabled={isSubmitting}>
              <div className="administration-check-grid">
                {languageDraft.map((language) => (
                  <label className="administration-check" key={language.id}>
                    <InputControl
                      checked={language.isEnabled}
                      disabled={language.isRequired}
                      onChange={() => toggleLanguage(language.code)}
                      type="checkbox"
                    />
                    <span>
                      <strong>
                        {language.name} · {language.nativeName}
                      </strong>
                      <small>
                        {language.code.toUpperCase()}
                        {language.isRequired ? ` · ${t('Required')}` : ''}
                        {language.isRightToLeft ? ' · RTL' : ''}
                      </small>
                    </span>
                    <InputControl
                      aria-label={t('Make {name} default', { name: language.name })}
                      checked={language.isDefault}
                      disabled={!language.isEnabled}
                      name="default-language"
                      onChange={() => makeDefaultLanguage(language.code)}
                      type="radio"
                    />
                  </label>
                ))}
              </div>
            </fieldset>
          </FormCard>
          <SaveBar
            message={t('Save enabled and default salon languages.')}
            primaryAction={
              <ActionButton disabled={!languagesCanSubmit} isLoading={isSubmitting} type="submit">
                {t('Save languages')}
              </ActionButton>
            }
          />
        </form>
      )}

      {canManagePayments && (
        <form onSubmit={submitPayments}>
          <FormCard
            title={t('Payment methods')}
            description={t(
              'Provider secrets are referenced by name only. Live KNET/card integrations still require approved provider credentials.',
            )}
          >
            <fieldset disabled={isSubmitting}>
              <div className="payment-method-list">
                {paymentDraft.map((method) => (
                  <article className="payment-method-row" key={method.id}>
                    <label className="administration-check">
                      <InputControl
                        checked={method.isEnabled}
                        onChange={(event) =>
                          updatePayment(method.id, { isEnabled: event.target.checked })
                        }
                        type="checkbox"
                      />
                      <span>
                        <strong>{method.catalogName}</strong>
                        <small>{method.code}</small>
                      </span>
                    </label>
                    <TextInput
                      aria-label={`${method.catalogName} ${t('Display name')}`}
                      maxLength={120}
                      required
                      value={method.displayName}
                      onChange={(event) =>
                        updatePayment(method.id, { displayName: event.target.value })
                      }
                    />
                    <TextInput
                      aria-label={`${method.catalogName} ${t('Display order')}`}
                      min="0"
                      max="9999"
                      required
                      type="number"
                      value={method.displayOrder}
                      onChange={(event) =>
                        updatePayment(method.id, { displayOrder: Number(event.target.value) })
                      }
                    />
                    <TextInput
                      aria-label={`${method.catalogName} ${t('Provider code')}`}
                      maxLength={100}
                      placeholder={t('Provider code')}
                      value={method.providerCode ?? ''}
                      onChange={(event) =>
                        updatePayment(method.id, { providerCode: event.target.value })
                      }
                    />
                    <TextInput
                      aria-label={`${method.catalogName} ${t('Secret reference')}`}
                      maxLength={250}
                      placeholder={t('Secret reference')}
                      value={method.secretReference ?? ''}
                      onChange={(event) =>
                        updatePayment(method.id, { secretReference: event.target.value })
                      }
                    />
                  </article>
                ))}
              </div>
            </fieldset>
          </FormCard>
          <SaveBar
            message={t('Save payment display and provider settings.')}
            primaryAction={
              <ActionButton disabled={!paymentsCanSubmit} isLoading={isSubmitting} type="submit">
                {t('Save payment methods')}
              </ActionButton>
            }
          />
        </form>
      )}

      {canManageFoundation && (
        <FoundationSettingsPanel
          token={token}
          currentBranchId={currentBranchId}
          languages={languages}
          permissions={permissions}
        />
      )}
    </div>
  );
}
