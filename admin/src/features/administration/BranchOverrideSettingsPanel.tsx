import { type FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { FilterBar, SaveBar } from '../../shared/AdminSystem';
import { Field, InlineAlert, TextInput, ActionButton, SelectInput } from '../../shared/ui';
import { updateBranchSettingsOverride } from './foundationSettingsApi';
import type { BranchSettingsOverride } from './foundationSettingsTypes';

interface BranchOverrideSettingsPanelProps {
  token: string;
  settings: BranchSettingsOverride[];
  onChanged: () => void;
}

function optionalText(value: string | null | undefined): string | null {
  const normalized = value?.trim() ?? '';
  return normalized.length > 0 ? normalized : null;
}

export function BranchOverrideSettingsPanel({
  token,
  settings,
  onChanged,
}: BranchOverrideSettingsPanelProps) {
  const { t } = useLocale();
  const [selectedBranchId, setSelectedBranchId] = useState<number | null>(
    settings[0]?.branchId ?? null,
  );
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

  if (!draft)
    return (
      <p className="administration-empty">
        {t('Create a branch before configuring branch overrides.')}
      </p>
    );

  function nullableNumber(value: string): number | null {
    if (value.trim().length === 0) return null;
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : null;
  }

  function nullableBoolean(value: string): boolean | null {
    if (value === 'inherit') return null;
    return value === 'true';
  }

  const effectiveTaxEnabled = draft.isTaxEnabled ?? draft.salonIsTaxEnabled;
  const canSubmit =
    (draft.currencyCode == null || /^[A-Za-z]{3}$/.test(draft.currencyCode.trim())) &&
    (draft.currencyDecimalDigits == null ||
      (Number.isInteger(draft.currencyDecimalDigits) &&
        draft.currencyDecimalDigits >= 0 &&
        draft.currencyDecimalDigits <= 4)) &&
    (draft.invoiceRoundingDecimalDigits == null ||
      (Number.isInteger(draft.invoiceRoundingDecimalDigits) &&
        draft.invoiceRoundingDecimalDigits >= 0 &&
        draft.invoiceRoundingDecimalDigits <= 4)) &&
    (effectiveTaxEnabled || draft.pricesIncludeTax !== true);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!draft || !canSubmit || submitLock.current) return;
    const currentDraft: BranchSettingsOverride = draft;
    const currentEffectiveTaxEnabled = currentDraft.isTaxEnabled ?? currentDraft.salonIsTaxEnabled;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await updateBranchSettingsOverride(token, {
        ...currentDraft,
        currencyCode: optionalText(currentDraft.currencyCode)?.toUpperCase() ?? null,
        currencySymbol: optionalText(currentDraft.currencySymbol),
        currencyDecimalDigits: currentDraft.currencyDecimalDigits ?? null,
        timeZoneId: optionalText(currentDraft.timeZoneId),
        dateFormat: optionalText(currentDraft.dateFormat),
        timeFormat: optionalText(currentDraft.timeFormat),
        invoiceRoundingMode: optionalText(currentDraft.invoiceRoundingMode)?.toUpperCase() ?? null,
        invoiceRoundingDecimalDigits: currentDraft.invoiceRoundingDecimalDigits ?? null,
        isTaxEnabled: currentDraft.isTaxEnabled ?? null,
        pricesIncludeTax: currentEffectiveTaxEnabled
          ? (currentDraft.pricesIncludeTax ?? null)
          : false,
      });
      setNotice(t('Branch overrides saved. Empty fields continue to inherit salon settings.'));
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save branch overrides')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function clearOverrides() {
    if (isSubmitting) return;
    setError(null);
    setNotice(null);
    // Ye action sirf local draft clear karta hai; actual branch settings tab badlenge jab operator Save karega.
    setDraft((current) =>
      current
        ? {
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
          }
        : current,
    );
  }

  return (
    <form className="foundation-settings-panel" onSubmit={submit}>
      <FilterBar summary={draft.branchIsActive ? t('Active branch') : t('Inactive branch')}>
        <Field htmlFor="branch-override-select" label={t('Branch')}>
          <SelectInput
            disabled={isSubmitting}
            id="branch-override-select"
            value={selectedBranchId ?? ''}
            onChange={(event) => {
              setError(null);
              setNotice(null);
              setSelectedBranchId(event.target.value ? Number(event.target.value) : null);
            }}
          >
            {settings.map((item) => (
              <option key={item.branchId} value={item.branchId}>
                {item.branchName} · {item.branchCode}
                {item.branchIsActive ? '' : ` · ${t('Inactive')}`}
              </option>
            ))}
          </SelectInput>
        </Field>
        <ActionButton
          disabled={isSubmitting}
          onClick={clearOverrides}
          type="button"
          variant="secondary"
        >
          {t('Clear overrides (save to apply)')}
        </ActionButton>
      </FilterBar>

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
      {!canSubmit && (
        <InlineAlert
          title={t('Invalid branch override')}
          message={t(
            'Use whole-number decimal settings, a three-letter currency code and tax-inclusive prices only when tax is enabled.',
          )}
        />
      )}
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <fieldset disabled={isSubmitting}>
        <div className="administration-form__grid administration-form__grid--three">
          <Field htmlFor="branch-override-currency" label={t('Currency code')} optional>
            <TextInput
              id="branch-override-currency"
              maxLength={3}
              placeholder={draft.salonCurrencyCode}
              value={draft.currencyCode ?? ''}
              onChange={(event) => setDraft({ ...draft, currencyCode: event.target.value || null })}
            />
          </Field>
          <Field htmlFor="branch-override-symbol" label={t('Currency symbol')} optional>
            <TextInput
              id="branch-override-symbol"
              maxLength={12}
              placeholder={draft.salonCurrencySymbol}
              value={draft.currencySymbol ?? ''}
              onChange={(event) =>
                setDraft({ ...draft, currencySymbol: event.target.value || null })
              }
            />
          </Field>
          <Field htmlFor="branch-override-digits" label={t('Currency decimal digits')} optional>
            <TextInput
              id="branch-override-digits"
              min="0"
              max="4"
              placeholder={String(draft.salonCurrencyDecimalDigits)}
              type="number"
              value={draft.currencyDecimalDigits ?? ''}
              onChange={(event) =>
                setDraft({ ...draft, currencyDecimalDigits: nullableNumber(event.target.value) })
              }
            />
          </Field>
          <Field htmlFor="branch-override-timezone" label={t('Timezone')} optional>
            <TextInput
              id="branch-override-timezone"
              maxLength={100}
              placeholder={draft.salonTimeZoneId}
              value={draft.timeZoneId ?? ''}
              onChange={(event) => setDraft({ ...draft, timeZoneId: event.target.value || null })}
            />
          </Field>
          <Field htmlFor="branch-override-date" label={t('Date format')} optional>
            <TextInput
              id="branch-override-date"
              maxLength={40}
              placeholder={draft.salonDateFormat}
              value={draft.dateFormat ?? ''}
              onChange={(event) => setDraft({ ...draft, dateFormat: event.target.value || null })}
            />
          </Field>
          <Field htmlFor="branch-override-time" label={t('Time format')} optional>
            <TextInput
              id="branch-override-time"
              maxLength={40}
              placeholder={draft.salonTimeFormat}
              value={draft.timeFormat ?? ''}
              onChange={(event) => setDraft({ ...draft, timeFormat: event.target.value || null })}
            />
          </Field>
          <Field htmlFor="branch-override-rounding" label={t('Invoice rounding mode')} optional>
            <SelectInput
              id="branch-override-rounding"
              value={draft.invoiceRoundingMode ?? ''}
              onChange={(event) =>
                setDraft({ ...draft, invoiceRoundingMode: event.target.value || null })
              }
            >
              <option value="">
                {t('Inherit')} · {draft.salonInvoiceRoundingMode}
              </option>
              <option value="HALF_UP">{t('Half up')}</option>
              <option value="HALF_EVEN">{t('Half even')}</option>
              <option value="DOWN">{t('Down')}</option>
              <option value="UP">{t('Up')}</option>
            </SelectInput>
          </Field>
          <Field
            htmlFor="branch-override-rounding-digits"
            label={t('Rounding decimal digits')}
            optional
          >
            <TextInput
              id="branch-override-rounding-digits"
              min="0"
              max="4"
              placeholder={String(draft.salonInvoiceRoundingDecimalDigits)}
              type="number"
              value={draft.invoiceRoundingDecimalDigits ?? ''}
              onChange={(event) =>
                setDraft({
                  ...draft,
                  invoiceRoundingDecimalDigits: nullableNumber(event.target.value),
                })
              }
            />
          </Field>
          <Field htmlFor="branch-override-tax" label={t('Tax enabled')}>
            <SelectInput
              id="branch-override-tax"
              value={draft.isTaxEnabled == null ? 'inherit' : String(draft.isTaxEnabled)}
              onChange={(event) => {
                const isTaxEnabled = nullableBoolean(event.target.value);
                const nextEffectiveTax = isTaxEnabled ?? draft.salonIsTaxEnabled;
                setDraft({
                  ...draft,
                  isTaxEnabled,
                  pricesIncludeTax: nextEffectiveTax ? draft.pricesIncludeTax : false,
                });
              }}
            >
              <option value="inherit">
                {t('Inherit')} · {t(draft.salonIsTaxEnabled ? 'Enabled' : 'Disabled')}
              </option>
              <option value="true">{t('Enabled')}</option>
              <option value="false">{t('Disabled')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="branch-override-tax-inclusive" label={t('Prices include tax')}>
            <SelectInput
              disabled={!effectiveTaxEnabled}
              id="branch-override-tax-inclusive"
              value={draft.pricesIncludeTax == null ? 'inherit' : String(draft.pricesIncludeTax)}
              onChange={(event) =>
                setDraft({ ...draft, pricesIncludeTax: nullableBoolean(event.target.value) })
              }
            >
              <option value="inherit">
                {t('Inherit')} · {t(draft.salonPricesIncludeTax ? 'Yes' : 'No')}
              </option>
              <option value="true">{t('Yes')}</option>
              <option value="false">{t('No')}</option>
            </SelectInput>
          </Field>
        </div>
      </fieldset>

      <SaveBar
        message={t('Save branch-specific overrides. Empty values inherit salon defaults.')}
        primaryAction={
          <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
            {t('Save branch overrides')}
          </ActionButton>
        }
      />
    </form>
  );
}
