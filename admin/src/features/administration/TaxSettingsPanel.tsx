import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import {
  Field,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import {
  changeTaxComponentStatus,
  changeTaxSchemeStatus,
  createTaxComponent,
  createTaxRate,
  createTaxScheme,
  updateTaxComponent,
  updateTaxRate,
  updateTaxScheme,
} from './foundationSettingsApi';
import type {
  BranchSettingsOverride,
  TaxComponentSetting,
  TaxRateSetting,
  TaxSchemeSetting,
} from './foundationSettingsTypes';

interface TaxSettingsPanelProps {
  token: string;
  schemes: TaxSchemeSetting[];
  branchSettings: BranchSettingsOverride[];
  onChanged: () => void;
}

interface SchemeDraft {
  id: number | null;
  code: string;
  name: string;
  pricesIncludeTax: boolean;
  versionNumber: number;
}

interface ComponentDraft {
  id: number | null;
  taxSchemeId: number | null;
  code: string;
  name: string;
  calculationOrder: number;
  versionNumber: number;
}

interface RateDraft {
  id: number | null;
  taxComponentId: number | null;
  scopeType: 'SALON' | 'BRANCH';
  branchId: number | null;
  percentage: number;
  effectiveFrom: string;
  effectiveTo: string;
  isEnabled: boolean;
  versionNumber: number;
}

type TaxComponentView = TaxComponentSetting & {
  schemeName: string;
  schemeIsActive: boolean;
};

type TaxRateView = TaxRateSetting & {
  componentName: string;
  schemeName: string;
  componentIsActive: boolean;
  schemeIsActive: boolean;
};

const emptyScheme: SchemeDraft = {
  id: null,
  code: '',
  name: '',
  pricesIncludeTax: false,
  versionNumber: 0,
};

const emptyComponent: ComponentDraft = {
  id: null,
  taxSchemeId: null,
  code: '',
  name: '',
  calculationOrder: 0,
  versionNumber: 0,
};

function localDateValue(date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

function createEmptyRate(): RateDraft {
  return {
    id: null,
    taxComponentId: null,
    scopeType: 'SALON',
    branchId: null,
    percentage: 0,
    effectiveFrom: localDateValue(),
    effectiveTo: '',
    isEnabled: true,
    versionNumber: 0,
  };
}

function isDateValue(value: string): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
  const timestamp = Date.parse(`${value}T00:00:00Z`);
  return Number.isFinite(timestamp) && new Date(timestamp).toISOString().slice(0, 10) === value;
}

export function TaxSettingsPanel({
  token,
  schemes,
  branchSettings,
  onChanged,
}: TaxSettingsPanelProps) {
  const { t } = useLocale();
  const [schemeDraft, setSchemeDraft] = useState<SchemeDraft>(emptyScheme);
  const [componentDraft, setComponentDraft] = useState<ComponentDraft>(emptyComponent);
  const [rateDraft, setRateDraft] = useState<RateDraft>(createEmptyRate);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  const branchById = useMemo(
    () => new Map(branchSettings.map((branch) => [branch.branchId, branch])),
    [branchSettings],
  );
  const components = useMemo<TaxComponentView[]>(
    () =>
      schemes.flatMap((scheme) =>
        scheme.components.map((component) => ({
          ...component,
          schemeName: scheme.name,
          schemeIsActive: scheme.isActive,
        })),
      ),
    [schemes],
  );
  const componentById = useMemo(
    () => new Map(components.map((component) => [component.id, component])),
    [components],
  );
  const rates = useMemo<TaxRateView[]>(
    () =>
      components.flatMap((component) =>
        component.rates.map((rate) => ({
          ...rate,
          componentName: component.name,
          schemeName: component.schemeName,
          componentIsActive: component.isActive,
          schemeIsActive: component.schemeIsActive,
        })),
      ),
    [components],
  );

  const selectedRateComponent =
    rateDraft.taxComponentId !== null ? componentById.get(rateDraft.taxComponentId) : undefined;
  const selectedRateBranch =
    rateDraft.branchId !== null ? branchById.get(rateDraft.branchId) : undefined;
  const enabledRateContextIsValid =
    rateDraft.taxComponentId === null ||
    !rateDraft.isEnabled ||
    (selectedRateComponent?.isActive === true &&
      selectedRateComponent.schemeIsActive &&
      (rateDraft.scopeType === 'SALON' || selectedRateBranch?.branchIsActive === true));
  const schemeCanSubmit = schemeDraft.code.trim().length > 0 && schemeDraft.name.trim().length > 0;
  const componentCanSubmit =
    componentDraft.taxSchemeId !== null &&
    componentDraft.code.trim().length > 0 &&
    componentDraft.name.trim().length > 0 &&
    Number.isInteger(componentDraft.calculationOrder) &&
    componentDraft.calculationOrder >= 0 &&
    componentDraft.calculationOrder <= 100;
  const rateCanSubmit =
    rateDraft.taxComponentId !== null &&
    Number.isFinite(rateDraft.percentage) &&
    rateDraft.percentage >= 0 &&
    rateDraft.percentage <= 100 &&
    isDateValue(rateDraft.effectiveFrom) &&
    (rateDraft.effectiveTo.length === 0 ||
      (isDateValue(rateDraft.effectiveTo) && rateDraft.effectiveTo >= rateDraft.effectiveFrom)) &&
    (rateDraft.scopeType === 'SALON' || rateDraft.branchId !== null) &&
    enabledRateContextIsValid;

  async function run(operation: () => Promise<unknown>, message: string): Promise<boolean> {
    if (submitLock.current) return false;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await operation();
      setNotice(message);
      onChanged();
      return true;
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to update tax settings')),
      );
      return false;
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function editScheme(scheme: TaxSchemeSetting) {
    if (isSubmitting) return;
    setSchemeDraft({
      id: scheme.id,
      code: scheme.code,
      name: scheme.name,
      pricesIncludeTax: scheme.pricesIncludeTax,
      versionNumber: scheme.versionNumber,
    });
    setError(null);
    setNotice(null);
  }

  async function submitScheme(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!schemeCanSubmit) return;
    const existing =
      schemeDraft.id !== null ? schemes.find((scheme) => scheme.id === schemeDraft.id) : null;
    if (schemeDraft.id !== null && !existing) {
      setError(new ApiError(409, t('Tax scheme changed'), t('Refresh and try again.')));
      return;
    }
    const saved = existing
      ? await run(
          () =>
            updateTaxScheme(token, {
              ...existing,
              name: schemeDraft.name.trim(),
              pricesIncludeTax: schemeDraft.pricesIncludeTax,
              versionNumber: schemeDraft.versionNumber,
            }),
          t('Tax scheme updated.'),
        )
      : await run(
          () =>
            createTaxScheme(token, {
              code: schemeDraft.code.trim(),
              name: schemeDraft.name.trim(),
              pricesIncludeTax: schemeDraft.pricesIncludeTax,
            }),
          t('Tax scheme created.'),
        );
    if (saved) setSchemeDraft(emptyScheme);
  }

  function editComponent(component: TaxComponentSetting) {
    if (isSubmitting) return;
    setComponentDraft({
      id: component.id,
      taxSchemeId: component.taxSchemeId,
      code: component.code,
      name: component.name,
      calculationOrder: component.calculationOrder,
      versionNumber: component.versionNumber,
    });
    setError(null);
    setNotice(null);
  }

  async function submitComponent(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!componentCanSubmit || componentDraft.taxSchemeId === null) return;
    const taxSchemeId = componentDraft.taxSchemeId;
    const existing =
      componentDraft.id !== null
        ? components.find((component) => component.id === componentDraft.id)
        : null;
    if (componentDraft.id !== null && !existing) {
      setError(new ApiError(409, t('Tax component changed'), t('Refresh and try again.')));
      return;
    }
    const saved = existing
      ? await run(
          () =>
            updateTaxComponent(token, {
              ...existing,
              name: componentDraft.name.trim(),
              calculationOrder: componentDraft.calculationOrder,
              versionNumber: componentDraft.versionNumber,
            }),
          t('Tax component updated.'),
        )
      : await run(
          () =>
            createTaxComponent(token, {
              taxSchemeId,
              code: componentDraft.code.trim(),
              name: componentDraft.name.trim(),
              calculationOrder: componentDraft.calculationOrder,
            }),
          t('Tax component created.'),
        );
    if (saved) setComponentDraft(emptyComponent);
  }

  function editRate(rate: TaxRateSetting) {
    if (isSubmitting) return;
    setRateDraft({
      id: rate.id,
      taxComponentId: rate.taxComponentId,
      scopeType: rate.scopeType,
      branchId: rate.branchId ?? null,
      percentage: rate.percentage,
      effectiveFrom: rate.effectiveFrom,
      effectiveTo: rate.effectiveTo ?? '',
      isEnabled: rate.isEnabled,
      versionNumber: rate.versionNumber,
    });
    setError(null);
    setNotice(null);
  }

  async function submitRate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!rateCanSubmit || rateDraft.taxComponentId === null) return;
    const taxComponentId = rateDraft.taxComponentId;
    const existing = rateDraft.id !== null ? rates.find((rate) => rate.id === rateDraft.id) : null;
    if (rateDraft.id !== null && !existing) {
      setError(new ApiError(409, t('Tax rate changed'), t('Refresh and try again.')));
      return;
    }
    const saved = existing
      ? await run(
          () =>
            updateTaxRate(token, {
              ...existing,
              scopeType: rateDraft.scopeType,
              branchId: rateDraft.scopeType === 'BRANCH' ? rateDraft.branchId : null,
              percentage: rateDraft.percentage,
              effectiveFrom: rateDraft.effectiveFrom,
              effectiveTo: rateDraft.effectiveTo || null,
              isEnabled: rateDraft.isEnabled,
              versionNumber: rateDraft.versionNumber,
            }),
          t('Tax rate updated.'),
        )
      : await run(
          () =>
            createTaxRate(token, {
              taxComponentId,
              scopeType: rateDraft.scopeType,
              branchId: rateDraft.scopeType === 'BRANCH' ? rateDraft.branchId : null,
              percentage: rateDraft.percentage,
              effectiveFrom: rateDraft.effectiveFrom,
              effectiveTo: rateDraft.effectiveTo || null,
            }),
          t('Effective-dated tax rate created.'),
        );
    if (saved) setRateDraft(createEmptyRate());
  }

  async function toggleSchemeStatus(scheme: TaxSchemeSetting) {
    const action = t(scheme.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: scheme.name }))) return;
    const saved = await run(
      () => changeTaxSchemeStatus(token, scheme),
      t(scheme.isActive ? 'Tax scheme deactivated.' : 'Tax scheme activated.'),
    );
    if (saved && schemeDraft.id === scheme.id) setSchemeDraft(emptyScheme);
  }

  async function toggleComponentStatus(component: TaxComponentView) {
    if (!component.isActive && !component.schemeIsActive) return;
    const action = t(component.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: component.name }))) return;
    const saved = await run(
      () => changeTaxComponentStatus(token, component),
      t(component.isActive ? 'Tax component deactivated.' : 'Tax component activated.'),
    );
    if (saved && componentDraft.id === component.id) setComponentDraft(emptyComponent);
  }

  const selectableSchemes = schemes.filter(
    (scheme) => scheme.isActive || scheme.id === componentDraft.taxSchemeId,
  );
  const selectableComponents = components.filter(
    (component) =>
      (component.isActive && component.schemeIsActive) || component.id === rateDraft.taxComponentId,
  );
  const selectableBranches = branchSettings.filter(
    (branch) => branch.branchIsActive || branch.branchId === rateDraft.branchId,
  );

  return (
    <div className="foundation-settings-panel tax-settings-panel">
      <InlineAlert
        title={t('Tax foundation only')}
        message={t(
          'Tax schemes and rates are configured here. POS will later resolve and commit tax totals on the backend inside the atomic sale transaction.',
        )}
        tone="info"
      />
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {!enabledRateContextIsValid && (
        <InlineAlert
          title={t('Inactive tax context')}
          message={t(
            'An enabled rate requires an active scheme, component and branch. Disable the rate or choose active records.',
          )}
        />
      )}

      <div className="admin-split-grid">
        <div className="tax-directory-stack">
          <IndexTable
            ariaLabel={t('Tax schemes')}
            columns="minmax(210px, 1fr) 110px 130px"
            empty={t('No tax schemes configured.')}
            headers={[t('Scheme'), t('Status'), t('Actions')]}
          >
            {schemes.map((scheme) => (
              <IndexRow
                className={schemeDraft.id === scheme.id ? 'is-selected' : ''}
                key={scheme.id}
              >
                <IndexCell>
                  <strong>{scheme.name}</strong>
                  <small>
                    {scheme.code} · {scheme.countryCode}
                  </small>
                  <small>
                    {t(scheme.pricesIncludeTax ? 'Tax inclusive' : 'Tax exclusive')} ·{' '}
                    {scheme.components.length} {t('components')}
                  </small>
                </IndexCell>
                <IndexCell>
                  <StatusBadge tone={scheme.isActive ? 'success' : 'neutral'}>
                    {t(scheme.isActive ? 'Active' : 'Inactive')}
                  </StatusBadge>
                </IndexCell>
                <IndexCell className="resource-index__actions">
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => editScheme(scheme)}
                    type="button"
                  >
                    {t('Edit')}
                  </ActionButton>
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => void toggleSchemeStatus(scheme)}
                    type="button"
                  >
                    {t(scheme.isActive ? 'Deactivate' : 'Activate')}
                  </ActionButton>
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>

          <IndexTable
            ariaLabel={t('Tax components')}
            columns="minmax(210px, 1fr) minmax(150px, .8fr) 90px 130px"
            empty={t('No components yet.')}
            headers={[t('Component'), t('Scheme'), t('Status'), t('Actions')]}
          >
            {components.map((component) => (
              <IndexRow
                className={componentDraft.id === component.id ? 'is-selected' : ''}
                key={component.id}
              >
                <IndexCell>
                  <strong>{component.name}</strong>
                  <small>
                    {component.code} · {t('Order')} {component.calculationOrder}
                  </small>
                </IndexCell>
                <IndexCell>{component.schemeName}</IndexCell>
                <IndexCell>
                  <StatusBadge
                    tone={component.isActive && component.schemeIsActive ? 'success' : 'neutral'}
                  >
                    {t(component.isActive ? 'Active' : 'Inactive')}
                  </StatusBadge>
                </IndexCell>
                <IndexCell className="resource-index__actions">
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => editComponent(component)}
                    type="button"
                  >
                    {t('Edit')}
                  </ActionButton>
                  <ActionButton
                    disabled={isSubmitting || (!component.isActive && !component.schemeIsActive)}
                    onClick={() => void toggleComponentStatus(component)}
                    type="button"
                  >
                    {t(component.isActive ? 'Deactivate' : 'Activate')}
                  </ActionButton>
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>

          <IndexTable
            ariaLabel={t('Effective tax rates')}
            columns="minmax(200px, 1fr) minmax(160px, .8fr) 100px 170px 90px"
            empty={t('No effective rates yet.')}
            headers={[t('Component'), t('Scope'), t('Rate'), t('Effective'), t('Status')]}
          >
            {rates.map((rate) => {
              const branch = rate.branchId ? branchById.get(rate.branchId) : undefined;
              return (
                <IndexRow
                  className={rateDraft.id === rate.id ? 'is-selected' : ''}
                  key={rate.id}
                  onClick={() => editRate(rate)}
                >
                  <IndexCell>
                    <strong>{rate.componentName}</strong>
                    <small>{rate.schemeName}</small>
                  </IndexCell>
                  <IndexCell>
                    {t(rate.scopeType === 'SALON' ? 'Salon' : 'Branch')}
                    {branch ? ` · ${branch.branchName}` : ''}
                  </IndexCell>
                  <IndexCell className="is-numeric">
                    <strong>{rate.percentage}%</strong>
                  </IndexCell>
                  <IndexCell>
                    {formatDate(rate.effectiveFrom)} →{' '}
                    {formatDate(rate.effectiveTo) || t('Open ended')}
                  </IndexCell>
                  <IndexCell>
                    <StatusBadge
                      tone={
                        rate.isEnabled && rate.componentIsActive && rate.schemeIsActive
                          ? 'success'
                          : 'neutral'
                      }
                    >
                      {t(rate.isEnabled ? 'Enabled' : 'Disabled')}
                    </StatusBadge>
                  </IndexCell>
                </IndexRow>
              );
            })}
          </IndexTable>
        </div>

        <div className="tax-editor-stack">
          <form onSubmit={submitScheme}>
            <FormCard
              title={t(schemeDraft.id !== null ? 'Edit scheme' : 'Create scheme')}
              description={t('Tax scheme identity and tax-inclusive behavior.')}
            >
              <fieldset disabled={isSubmitting}>
                <Field htmlFor="tax-scheme-code" label={t('Code')}>
                  <TextInput
                    disabled={schemeDraft.id !== null}
                    id="tax-scheme-code"
                    maxLength={50}
                    required
                    value={schemeDraft.code}
                    onChange={(event) =>
                      setSchemeDraft({ ...schemeDraft, code: event.target.value })
                    }
                  />
                </Field>
                <Field htmlFor="tax-scheme-name" label={t('Name')}>
                  <TextInput
                    id="tax-scheme-name"
                    maxLength={120}
                    required
                    value={schemeDraft.name}
                    onChange={(event) =>
                      setSchemeDraft({ ...schemeDraft, name: event.target.value })
                    }
                  />
                </Field>
                <label className="administration-check">
                  <InputControl
                    checked={schemeDraft.pricesIncludeTax}
                    onChange={(event) =>
                      setSchemeDraft({ ...schemeDraft, pricesIncludeTax: event.target.checked })
                    }
                    type="checkbox"
                  />
                  <span>
                    <strong>{t('Prices include tax')}</strong>
                    <small>{t('Scheme-level tax interpretation.')}</small>
                  </span>
                </label>
              </fieldset>
            </FormCard>
            <SaveBar
              message={t('Save the tax scheme.')}
              primaryAction={
                <ActionButton disabled={!schemeCanSubmit} isLoading={isSubmitting} type="submit">
                  {t(schemeDraft.id !== null ? 'Save scheme' : 'Create scheme')}
                </ActionButton>
              }
              secondaryActions={
                schemeDraft.id !== null ? (
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => setSchemeDraft(emptyScheme)}
                    type="button"
                    variant="secondary"
                  >
                    {t('Cancel')}
                  </ActionButton>
                ) : undefined
              }
            />
          </form>

          <form onSubmit={submitComponent}>
            <FormCard
              title={t(componentDraft.id !== null ? 'Edit component' : 'Create component')}
              description={t('Component code, name and calculation order.')}
            >
              <fieldset disabled={isSubmitting}>
                <Field htmlFor="tax-component-scheme" label={t('Scheme')}>
                  <SelectInput
                    disabled={componentDraft.id !== null}
                    id="tax-component-scheme"
                    required
                    value={componentDraft.taxSchemeId ?? ''}
                    onChange={(event) =>
                      setComponentDraft({
                        ...componentDraft,
                        taxSchemeId: event.target.value ? Number(event.target.value) : null,
                      })
                    }
                  >
                    <option value="">{t('Select active scheme')}</option>
                    {selectableSchemes.map((scheme) => (
                      <option key={scheme.id} value={scheme.id}>
                        {scheme.name}
                        {scheme.isActive ? '' : ` · ${t('Inactive')}`}
                      </option>
                    ))}
                  </SelectInput>
                </Field>
                <div className="administration-form__grid">
                  <Field htmlFor="tax-component-code" label={t('Code')}>
                    <TextInput
                      disabled={componentDraft.id !== null}
                      id="tax-component-code"
                      maxLength={50}
                      required
                      value={componentDraft.code}
                      onChange={(event) =>
                        setComponentDraft({ ...componentDraft, code: event.target.value })
                      }
                    />
                  </Field>
                  <Field htmlFor="tax-component-order" label={t('Calculation order')}>
                    <TextInput
                      id="tax-component-order"
                      min="0"
                      max="100"
                      required
                      type="number"
                      value={componentDraft.calculationOrder}
                      onChange={(event) =>
                        setComponentDraft({
                          ...componentDraft,
                          calculationOrder: Number(event.target.value),
                        })
                      }
                    />
                  </Field>
                </div>
                <Field htmlFor="tax-component-name" label={t('Name')}>
                  <TextInput
                    id="tax-component-name"
                    maxLength={120}
                    required
                    value={componentDraft.name}
                    onChange={(event) =>
                      setComponentDraft({ ...componentDraft, name: event.target.value })
                    }
                  />
                </Field>
              </fieldset>
            </FormCard>
            <SaveBar
              message={t('Save the tax component.')}
              primaryAction={
                <ActionButton disabled={!componentCanSubmit} isLoading={isSubmitting} type="submit">
                  {t(componentDraft.id !== null ? 'Save component' : 'Create component')}
                </ActionButton>
              }
              secondaryActions={
                componentDraft.id !== null ? (
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => setComponentDraft(emptyComponent)}
                    type="button"
                    variant="secondary"
                  >
                    {t('Cancel')}
                  </ActionButton>
                ) : undefined
              }
            />
          </form>

          <form onSubmit={submitRate}>
            <FormCard
              title={t(rateDraft.id !== null ? 'Edit rate' : 'Create rate')}
              description={t('Effective-dated salon or branch tax rate.')}
            >
              <fieldset disabled={isSubmitting}>
                <Field htmlFor="tax-rate-component" label={t('Component')}>
                  <SelectInput
                    disabled={rateDraft.id !== null}
                    id="tax-rate-component"
                    required
                    value={rateDraft.taxComponentId ?? ''}
                    onChange={(event) =>
                      setRateDraft({
                        ...rateDraft,
                        taxComponentId: event.target.value ? Number(event.target.value) : null,
                      })
                    }
                  >
                    <option value="">{t('Select active component')}</option>
                    {selectableComponents.map((component) => (
                      <option key={component.id} value={component.id}>
                        {component.schemeName} · {component.name}
                        {component.isActive && component.schemeIsActive
                          ? ''
                          : ` · ${t('Inactive')}`}
                      </option>
                    ))}
                  </SelectInput>
                </Field>
                <div className="administration-form__grid">
                  <Field htmlFor="tax-rate-scope" label={t('Scope')}>
                    <SelectInput
                      id="tax-rate-scope"
                      value={rateDraft.scopeType}
                      onChange={(event) =>
                        setRateDraft({
                          ...rateDraft,
                          scopeType: event.target.value as 'SALON' | 'BRANCH',
                          branchId: event.target.value === 'SALON' ? null : rateDraft.branchId,
                        })
                      }
                    >
                      <option value="SALON">{t('Salon')}</option>
                      <option value="BRANCH">{t('Branch')}</option>
                    </SelectInput>
                  </Field>
                  {rateDraft.scopeType === 'BRANCH' && (
                    <Field htmlFor="tax-rate-branch" label={t('Branch')}>
                      <SelectInput
                        id="tax-rate-branch"
                        required
                        value={rateDraft.branchId ?? ''}
                        onChange={(event) =>
                          setRateDraft({
                            ...rateDraft,
                            branchId: event.target.value ? Number(event.target.value) : null,
                          })
                        }
                      >
                        <option value="">{t('Select branch')}</option>
                        {selectableBranches.map((branch) => (
                          <option key={branch.branchId} value={branch.branchId}>
                            {branch.branchName}
                            {branch.branchIsActive ? '' : ` · ${t('Inactive')}`}
                          </option>
                        ))}
                      </SelectInput>
                    </Field>
                  )}
                  <Field htmlFor="tax-rate-percentage" label={t('Percentage')}>
                    <TextInput
                      id="tax-rate-percentage"
                      min="0"
                      max="100"
                      required
                      step="0.0001"
                      type="number"
                      value={rateDraft.percentage}
                      onChange={(event) =>
                        setRateDraft({ ...rateDraft, percentage: Number(event.target.value) })
                      }
                    />
                  </Field>
                  <Field htmlFor="tax-rate-from" label={t('Effective from')}>
                    <DateInput
                      id="tax-rate-from"
                      required
                      type="date"
                      value={rateDraft.effectiveFrom}
                      onChange={(isoDate) => setRateDraft({ ...rateDraft, effectiveFrom: isoDate })}
                    />
                  </Field>
                  <Field htmlFor="tax-rate-to" label={t('Effective to')} optional>
                    <DateInput
                      id="tax-rate-to"
                      min={rateDraft.effectiveFrom}
                      type="date"
                      value={rateDraft.effectiveTo}
                      onChange={(isoDate) => setRateDraft({ ...rateDraft, effectiveTo: isoDate })}
                    />
                  </Field>
                </div>
                {rateDraft.id !== null && (
                  <label className="administration-check">
                    <InputControl
                      checked={rateDraft.isEnabled}
                      onChange={(event) =>
                        setRateDraft({ ...rateDraft, isEnabled: event.target.checked })
                      }
                      type="checkbox"
                    />
                    <span>
                      <strong>{t('Rate enabled')}</strong>
                      <small>{t('Disabled rates remain preserved for audit history.')}</small>
                    </span>
                  </label>
                )}
              </fieldset>
            </FormCard>
            <SaveBar
              message={t('Save the effective-dated tax rate.')}
              primaryAction={
                <ActionButton disabled={!rateCanSubmit} isLoading={isSubmitting} type="submit">
                  {t(rateDraft.id !== null ? 'Save rate' : 'Create rate')}
                </ActionButton>
              }
              secondaryActions={
                rateDraft.id !== null ? (
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => setRateDraft(createEmptyRate())}
                    type="button"
                    variant="secondary"
                  >
                    {t('Cancel')}
                  </ActionButton>
                ) : undefined
              }
            />
          </form>
        </div>
      </div>
    </div>
  );
}
