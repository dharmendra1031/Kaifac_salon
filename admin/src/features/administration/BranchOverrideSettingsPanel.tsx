import { type FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
import { updateBranchSettingsOverride } from './foundationSettingsApi';
import type { BranchSettingsOverride } from './foundationSettingsTypes';

interface BranchOverrideSettingsPanelProps {
  token: string;
  settings: BranchSettingsOverride[];
  onChanged: () => void;
}

export function BranchOverrideSettingsPanel({ token, settings, onChanged }: BranchOverrideSettingsPanelProps) {
  const { t } = useLocale();
  const [selectedBranchId, setSelectedBranchId] = useState(settings[0]?.branchId ?? '');
  const selected = useMemo(
    () => settings.find((item) => item.branchId === selectedBranchId) ?? settings[0] ?? null,
    [selectedBranchId, settings],
  );
  const [draft, setDraft] = useState<BranchSettingsOverride | null>(selected);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  useEffect(() => {
    setDraft(selected ? { ...selected } : null);
    if (selected && selected.branchId !== selectedBranchId) setSelectedBranchId(selected.branchId);
    setError(null);
  }, [selected, selectedBranchId]);

  if (!draft) return <p className="administration-empty">{t('Create a branch before configuring branch overrides.')}</p>;

  function nullableNumber(value: string): number | null {
    if (value.trim().length === 0) return null;
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  }

  function nullableBoolean(value: string): boolean | null {
    if (value === 'inherit') return null;
    return value === 'true';
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await updateBranchSettingsOverride(token, draft);
      setNotice(t('Branch overrides saved. Empty fields continue to inherit salon settings.'));
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to save branch overrides')));
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function clearOverrides() {
    setDraft((current) => current ? {
      ...current,
      currencyCode: null,
      currencySymbol: null,
      currencyDecimalDigits: null,
      timeZoneId: null,
      dateFormat: null,
      timeFormat: null,
      invoiceRoundingMode: null,
      invoiceRoundingDecimalDigits: null,
      isTaxEnabled: null,
      pricesIncludeTax: null,
    } : current);
  }

  const effectiveTaxEnabled = draft.isTaxEnabled ?? draft.salonIsTaxEnabled;

  return (
    <div className="foundation-settings-panel">
      <div className="foundation-settings-toolbar">
        <Field htmlFor="branch-override-select" label={t('Branch')}>
          <span className="select-shell">
            <select id="branch-override-select" value={selectedBranchId} onChange={(event) => setSelectedBranchId(event.target.value)}>
              {settings.map((item) => (
                <option key={item.branchId} value={item.branchId}>
                  {item.branchName} · {item.branchCode}{item.branchIsActive ? '' : ` · ${t('Inactive')}`}
                </option>
              ))}
            </select>
          </span>
        </Field>
        <Button onClick={clearOverrides} type="button" variant="ghost">{t('Reset to salon defaults')}</Button>
      </div>

      <InlineAlert
        title={t('Inheritance')}
        message={t(
          'Current salon defaults: {currency} {symbol}, {timezone}, tax {taxState}. Leave an override empty to inherit this value.',
          {
            currency: draft.salonCurrencyCode,
            symbol: draft.salonCurrencySymbol,
            timezone: draft.salonTimeZoneId,
            taxState: t(draft.salonIsTaxEnabled ? 'Enabled' : 'Disabled'),
          },
        )}
        tone="info"
      />
      {error && <InlineAlert title={error.title} message={error.message} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <form className="administration-form" onSubmit={submit}>
        <div className="administration-form__grid administration-form__grid--three">
          <Field htmlFor="branch-override-currency" label={t('Currency code')} optional>
            <TextInput id="branch-override-currency" maxLength={3} placeholder={draft.salonCurrencyCode} value={draft.currencyCode ?? ''} onChange={(event) => setDraft({ ...draft, currencyCode: event.target.value || null })} />
          </Field>
          <Field htmlFor="branch-override-symbol" label={t('Currency symbol')} optional>
            <TextInput id="branch-override-symbol" maxLength={12} placeholder={draft.salonCurrencySymbol} value={draft.currencySymbol ?? ''} onChange={(event) => setDraft({ ...draft, currencySymbol: event.target.value || null })} />
          </Field>
          <Field htmlFor="branch-override-digits" label={t('Currency decimal digits')} optional>
            <TextInput id="branch-override-digits" min="0" max="4" placeholder={String(draft.salonCurrencyDecimalDigits)} type="number" value={draft.currencyDecimalDigits ?? ''} onChange={(event) => setDraft({ ...draft, currencyDecimalDigits: nullableNumber(event.target.value) })} />
          </Field>
          <Field htmlFor="branch-override-timezone" label={t('Timezone')} optional>
            <TextInput id="branch-override-timezone" maxLength={100} placeholder={draft.salonTimeZoneId} value={draft.timeZoneId ?? ''} onChange={(event) => setDraft({ ...draft, timeZoneId: event.target.value || null })} />
          </Field>
          <Field htmlFor="branch-override-date" label={t('Date format')} optional>
            <TextInput id="branch-override-date" maxLength={40} placeholder={draft.salonDateFormat} value={draft.dateFormat ?? ''} onChange={(event) => setDraft({ ...draft, dateFormat: event.target.value || null })} />
          </Field>
          <Field htmlFor="branch-override-time" label={t('Time format')} optional>
            <TextInput id="branch-override-time" maxLength={40} placeholder={draft.salonTimeFormat} value={draft.timeFormat ?? ''} onChange={(event) => setDraft({ ...draft, timeFormat: event.target.value || null })} />
          </Field>
          <Field htmlFor="branch-override-rounding" label={t('Invoice rounding mode')} optional>
            <span className="select-shell">
              <select id="branch-override-rounding" value={draft.invoiceRoundingMode ?? ''} onChange={(event) => setDraft({ ...draft, invoiceRoundingMode: event.target.value || null })}>
                <option value="">{t('Inherit')} · {draft.salonInvoiceRoundingMode}</option>
                <option value="HALF_UP">{t('Half up')}</option>
                <option value="HALF_EVEN">{t('Half even')}</option>
                <option value="DOWN">{t('Down')}</option>
                <option value="UP">{t('Up')}</option>
              </select>
            </span>
          </Field>
          <Field htmlFor="branch-override-rounding-digits" label={t('Rounding decimal digits')} optional>
            <TextInput id="branch-override-rounding-digits" min="0" max="4" placeholder={String(draft.salonInvoiceRoundingDecimalDigits)} type="number" value={draft.invoiceRoundingDecimalDigits ?? ''} onChange={(event) => setDraft({ ...draft, invoiceRoundingDecimalDigits: nullableNumber(event.target.value) })} />
          </Field>
          <Field htmlFor="branch-override-tax" label={t('Tax enabled')}>
            <span className="select-shell">
              <select
                id="branch-override-tax"
                value={draft.isTaxEnabled === null || draft.isTaxEnabled === undefined ? 'inherit' : String(draft.isTaxEnabled)}
                onChange={(event) => {
                  const isTaxEnabled = nullableBoolean(event.target.value);
                  setDraft({ ...draft, isTaxEnabled, pricesIncludeTax: isTaxEnabled === false ? false : draft.pricesIncludeTax });
                }}
              >
                <option value="inherit">{t('Inherit')} · {t(draft.salonIsTaxEnabled ? 'Enabled' : 'Disabled')}</option>
                <option value="true">{t('Enabled')}</option>
                <option value="false">{t('Disabled')}</option>
              </select>
            </span>
          </Field>
          <Field htmlFor="branch-override-tax-inclusive" label={t('Prices include tax')}>
            <span className="select-shell">
              <select
                disabled={!effectiveTaxEnabled}
                id="branch-override-tax-inclusive"
                value={draft.pricesIncludeTax === null || draft.pricesIncludeTax === undefined ? 'inherit' : String(draft.pricesIncludeTax)}
                onChange={(event) => setDraft({ ...draft, pricesIncludeTax: nullableBoolean(event.target.value) })}
              >
                <option value="inherit">{t('Inherit')} · {t(draft.salonPricesIncludeTax ? 'Yes' : 'No')}</option>
                <option value="true">{t('Yes')}</option>
                <option value="false">{t('No')}</option>
              </select>
            </span>
          </Field>
        </div>
        <div className="administration-form__actions">
          <Button isLoading={isSubmitting} type="submit">{t('Save branch overrides')}</Button>
        </div>
      </form>
    </div>
  );
}
