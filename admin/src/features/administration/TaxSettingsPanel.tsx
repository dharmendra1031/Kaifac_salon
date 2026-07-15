import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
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
  id: string;
  code: string;
  name: string;
  pricesIncludeTax: boolean;
  versionNumber: number;
}

interface ComponentDraft {
  id: string;
  taxSchemeId: string;
  code: string;
  name: string;
  calculationOrder: number;
  versionNumber: number;
}

interface RateDraft {
  id: string;
  taxComponentId: string;
  scopeType: 'SALON' | 'BRANCH';
  branchId: string;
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

const emptyScheme: SchemeDraft = {
  id: '',
  code: '',
  name: '',
  pricesIncludeTax: false,
  versionNumber: 0,
};

const emptyComponent: ComponentDraft = {
  id: '',
  taxSchemeId: '',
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
    id: '',
    taxComponentId: '',
    scopeType: 'SALON',
    branchId: '',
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

export function TaxSettingsPanel({ token, schemes, branchSettings, onChanged }: TaxSettingsPanelProps) {
  const { t } = useLocale();
  const [schemeDraft, setSchemeDraft] = useState<SchemeDraft>(emptyScheme);
  const [componentDraft, setComponentDraft] = useState<ComponentDraft>(emptyComponent);
  const [rateDraft, setRateDraft] = useState<RateDraft>(createEmptyRate);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  const activeBranches = useMemo(
    () => branchSettings.filter((branch) => branch.branchIsActive),
    [branchSettings],
  );
  const branchById = useMemo(
    () => new Map(branchSettings.map((branch) => [branch.branchId, branch])),
    [branchSettings],
  );
  const components = useMemo<TaxComponentView[]>(
    () => schemes.flatMap((scheme) =>
      scheme.components.map((component) => ({
        ...component,
        schemeName: scheme.name,
        schemeIsActive: scheme.isActive,
      }))),
    [schemes],
  );
  const componentById = useMemo(
    () => new Map(components.map((component) => [component.id, component])),
    [components],
  );

  const selectedRateComponent = componentById.get(rateDraft.taxComponentId);
  const selectedRateBranch = rateDraft.branchId ? branchById.get(rateDraft.branchId) : undefined;
  const enabledRateContextIsValid =
    rateDraft.taxComponentId.length === 0 ||
    !rateDraft.isEnabled ||
    (selectedRateComponent?.isActive === true &&
      selectedRateComponent.schemeIsActive &&
      (rateDraft.scopeType === 'SALON' || selectedRateBranch?.branchIsActive === true));
  const schemeCanSubmit =
    schemeDraft.code.trim().length > 0 &&
    schemeDraft.name.trim().length > 0;
  const componentCanSubmit =
    componentDraft.taxSchemeId.length > 0 &&
    componentDraft.code.trim().length > 0 &&
    componentDraft.name.trim().length > 0 &&
    Number.isInteger(componentDraft.calculationOrder) &&
    componentDraft.calculationOrder >= 0 &&
    componentDraft.calculationOrder <= 100;
  const rateCanSubmit =
    rateDraft.taxComponentId.length > 0 &&
    Number.isFinite(rateDraft.percentage) &&
    rateDraft.percentage >= 0 &&
    rateDraft.percentage <= 100 &&
    isDateValue(rateDraft.effectiveFrom) &&
    (rateDraft.effectiveTo.length === 0 ||
      (isDateValue(rateDraft.effectiveTo) && rateDraft.effectiveTo >= rateDraft.effectiveFrom)) &&
    (rateDraft.scopeType === 'SALON' || rateDraft.branchId.length > 0) &&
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
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to update tax settings')));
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

    const existing = schemeDraft.id
      ? schemes.find((scheme) => scheme.id === schemeDraft.id)
      : null;
    if (schemeDraft.id && !existing) {
      setError(new ApiError(409, t('Tax scheme changed'), t('Refresh and try again.')));
      return;
    }

    const saved = existing
      ? await run(
          () => updateTaxScheme(token, {
            ...existing,
            name: schemeDraft.name.trim(),
            pricesIncludeTax: schemeDraft.pricesIncludeTax,
            versionNumber: schemeDraft.versionNumber,
          }),
          t('Tax scheme updated.'),
        )
      : await run(
          () => createTaxScheme(token, {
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
    if (!componentCanSubmit) return;

    const existing = componentDraft.id
      ? components.find((component) => component.id === componentDraft.id)
      : null;
    if (componentDraft.id && !existing) {
      setError(new ApiError(409, t('Tax component changed'), t('Refresh and try again.')));
      return;
    }

    const saved = existing
      ? await run(
          () => updateTaxComponent(token, {
            ...existing,
            name: componentDraft.name.trim(),
            calculationOrder: componentDraft.calculationOrder,
            versionNumber: componentDraft.versionNumber,
          }),
          t('Tax component updated.'),
        )
      : await run(
          () => createTaxComponent(token, {
            taxSchemeId: componentDraft.taxSchemeId,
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
      branchId: rate.branchId ?? '',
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
    if (!rateCanSubmit) return;

    const existing = rateDraft.id
      ? components.flatMap((component) => component.rates).find((rate) => rate.id === rateDraft.id)
      : null;
    if (rateDraft.id && !existing) {
      setError(new ApiError(409, t('Tax rate changed'), t('Refresh and try again.')));
      return;
    }

    const saved = existing
      ? await run(
          () => updateTaxRate(token, {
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
          () => createTaxRate(token, {
            taxComponentId: rateDraft.taxComponentId,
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
      (component.isActive && component.schemeIsActive) ||
      component.id === rateDraft.taxComponentId,
  );
  const selectableBranches = branchSettings.filter(
    (branch) => branch.branchIsActive || branch.branchId === rateDraft.branchId,
  );

  return (
    <div className="foundation-settings-panel">
      <InlineAlert
        title={t('Tax foundation only')}
        message={t('Tax schemes and rates are configured here. POS will later resolve and commit tax totals on the backend inside the atomic sale transaction.')}
        tone="info"
      />
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {!enabledRateContextIsValid && (
        <InlineAlert
          title={t('Inactive tax context')}
          message={t('An enabled rate requires an active scheme, component and branch. Disable the rate or choose active records.')}
        />
      )}

      <div className="tax-settings-layout">
        <section className="foundation-subcard">
          <div className="administration-card__header">
            <div><span className="eyebrow">{t('Configured tax')}</span><h3>{t('Schemes, components and rates')}</h3></div>
          </div>
          <div className="tax-scheme-list">
            {schemes.map((scheme) => (
              <article className="tax-scheme-card" key={scheme.id}>
                <div className="tax-scheme-card__header">
                  <div>
                    <span className={`status-pill ${scheme.isActive ? 'is-active' : 'is-inactive'}`}>{t(scheme.isActive ? 'Active' : 'Inactive')}</span>
                    <h4>{scheme.name}</h4>
                    <small>{scheme.code} · {scheme.countryCode} · {t(scheme.pricesIncludeTax ? 'Tax inclusive' : 'Tax exclusive')}</small>
                  </div>
                  <div className="administration-list-item__actions">
                    <Button disabled={isSubmitting} onClick={() => editScheme(scheme)} type="button" variant="secondary">{t('Edit')}</Button>
                    <Button
                      disabled={isSubmitting}
                      onClick={() => void toggleSchemeStatus(scheme)}
                      type="button"
                      variant="ghost"
                    >
                      {t(scheme.isActive ? 'Deactivate' : 'Activate')}
                    </Button>
                  </div>
                </div>
                <div className="tax-component-list">
                  {scheme.components.map((component) => {
                    const componentView = componentById.get(component.id)!;
                    return (
                      <div className="tax-component-card" key={component.id}>
                        <div>
                          <strong>{component.name}</strong>
                          <small>{t('{code} · order {order} · {status}', {
                            code: component.code,
                            order: component.calculationOrder,
                            status: t(component.isActive ? 'Active' : 'Inactive'),
                          })}</small>
                        </div>
                        <div className="administration-list-item__actions">
                          <Button disabled={isSubmitting} onClick={() => editComponent(component)} type="button" variant="secondary">{t('Edit')}</Button>
                          <Button
                            disabled={isSubmitting || (!component.isActive && !scheme.isActive)}
                            onClick={() => void toggleComponentStatus(componentView)}
                            type="button"
                            variant="ghost"
                          >
                            {t(component.isActive ? 'Deactivate' : 'Activate')}
                          </Button>
                        </div>
                        <div className="tax-rate-list">
                          {component.rates.map((rate) => {
                            const branch = rate.branchId ? branchById.get(rate.branchId) : undefined;
                            return (
                              <button
                                className="tax-rate-chip"
                                disabled={isSubmitting}
                                key={rate.id}
                                onClick={() => editRate(rate)}
                                type="button"
                              >
                                <strong>{rate.percentage}%</strong>
                                <span>
                                  {t(rate.scopeType === 'SALON' ? 'Salon' : 'Branch')}
                                  {branch ? ` · ${branch.branchName}${branch.branchIsActive ? '' : ` · ${t('Inactive')}`}` : ''}
                                </span>
                                <small>{rate.effectiveFrom} → {rate.effectiveTo || t('Open ended')} · {t(rate.isEnabled ? 'Enabled' : 'Disabled')}</small>
                              </button>
                            );
                          })}
                          {component.rates.length === 0 && <small>{t('No effective rates yet.')}</small>}
                        </div>
                      </div>
                    );
                  })}
                  {scheme.components.length === 0 && <p className="administration-empty">{t('No components yet.')}</p>}
                </div>
              </article>
            ))}
            {schemes.length === 0 && <p className="administration-empty">{t('No tax schemes configured.')}</p>}
          </div>
        </section>

        <div className="tax-editor-stack">
          <form className="foundation-subcard administration-form" onSubmit={submitScheme}>
            <fieldset disabled={isSubmitting}>
              <div className="administration-card__header"><div><span className="eyebrow">{t('Tax scheme')}</span><h3>{t(schemeDraft.id ? 'Edit scheme' : 'Create scheme')}</h3></div></div>
              <Field htmlFor="tax-scheme-code" label={t('Code')}><TextInput disabled={Boolean(schemeDraft.id)} id="tax-scheme-code" maxLength={50} required value={schemeDraft.code} onChange={(event) => setSchemeDraft({ ...schemeDraft, code: event.target.value })} /></Field>
              <Field htmlFor="tax-scheme-name" label={t('Name')}><TextInput id="tax-scheme-name" maxLength={120} required value={schemeDraft.name} onChange={(event) => setSchemeDraft({ ...schemeDraft, name: event.target.value })} /></Field>
              <label className="administration-check"><input checked={schemeDraft.pricesIncludeTax} onChange={(event) => setSchemeDraft({ ...schemeDraft, pricesIncludeTax: event.target.checked })} type="checkbox" /><span><strong>{t('Prices include tax')}</strong><small>{t('Scheme-level tax interpretation.')}</small></span></label>
            </fieldset>
            <div className="administration-form__actions">{schemeDraft.id && <Button disabled={isSubmitting} onClick={() => setSchemeDraft(emptyScheme)} type="button" variant="ghost">{t('Cancel')}</Button>}<Button disabled={!schemeCanSubmit} isLoading={isSubmitting} type="submit">{t(schemeDraft.id ? 'Save scheme' : 'Create scheme')}</Button></div>
          </form>

          <form className="foundation-subcard administration-form" onSubmit={submitComponent}>
            <fieldset disabled={isSubmitting}>
              <div className="administration-card__header"><div><span className="eyebrow">{t('Tax component')}</span><h3>{t(componentDraft.id ? 'Edit component' : 'Create component')}</h3></div></div>
              <Field htmlFor="tax-component-scheme" label={t('Scheme')}><span className="select-shell"><select disabled={Boolean(componentDraft.id)} id="tax-component-scheme" required value={componentDraft.taxSchemeId} onChange={(event) => setComponentDraft({ ...componentDraft, taxSchemeId: event.target.value })}><option value="">{t('Select active scheme')}</option>{selectableSchemes.map((scheme) => <option key={scheme.id} value={scheme.id}>{scheme.name}{scheme.isActive ? '' : ` · ${t('Inactive')}`}</option>)}</select></span></Field>
              <div className="administration-form__grid">
                <Field htmlFor="tax-component-code" label={t('Code')}><TextInput disabled={Boolean(componentDraft.id)} id="tax-component-code" maxLength={50} required value={componentDraft.code} onChange={(event) => setComponentDraft({ ...componentDraft, code: event.target.value })} /></Field>
                <Field htmlFor="tax-component-order" label={t('Calculation order')}><TextInput id="tax-component-order" min="0" max="100" required type="number" value={componentDraft.calculationOrder} onChange={(event) => setComponentDraft({ ...componentDraft, calculationOrder: Number(event.target.value) })} /></Field>
              </div>
              <Field htmlFor="tax-component-name" label={t('Name')}><TextInput id="tax-component-name" maxLength={120} required value={componentDraft.name} onChange={(event) => setComponentDraft({ ...componentDraft, name: event.target.value })} /></Field>
            </fieldset>
            <div className="administration-form__actions">{componentDraft.id && <Button disabled={isSubmitting} onClick={() => setComponentDraft(emptyComponent)} type="button" variant="ghost">{t('Cancel')}</Button>}<Button disabled={!componentCanSubmit} isLoading={isSubmitting} type="submit">{t(componentDraft.id ? 'Save component' : 'Create component')}</Button></div>
          </form>

          <form className="foundation-subcard administration-form" onSubmit={submitRate}>
            <fieldset disabled={isSubmitting}>
              <div className="administration-card__header"><div><span className="eyebrow">{t('Effective tax rate')}</span><h3>{t(rateDraft.id ? 'Edit rate' : 'Create rate')}</h3></div></div>
              <Field htmlFor="tax-rate-component" label={t('Component')}><span className="select-shell"><select disabled={Boolean(rateDraft.id)} id="tax-rate-component" required value={rateDraft.taxComponentId} onChange={(event) => setRateDraft({ ...rateDraft, taxComponentId: event.target.value })}><option value="">{t('Select active component')}</option>{selectableComponents.map((component) => <option key={component.id} value={component.id}>{component.schemeName} · {component.name}{component.isActive && component.schemeIsActive ? '' : ` · ${t('Inactive')}`}</option>)}</select></span></Field>
              <div className="administration-form__grid">
                <Field htmlFor="tax-rate-scope" label={t('Scope')}><span className="select-shell"><select id="tax-rate-scope" value={rateDraft.scopeType} onChange={(event) => setRateDraft({ ...rateDraft, scopeType: event.target.value as 'SALON' | 'BRANCH', branchId: event.target.value === 'SALON' ? '' : rateDraft.branchId })}><option value="SALON">{t('Salon')}</option><option value="BRANCH">{t('Branch')}</option></select></span></Field>
                {rateDraft.scopeType === 'BRANCH' && <Field htmlFor="tax-rate-branch" label={t('Branch')}><span className="select-shell"><select id="tax-rate-branch" required value={rateDraft.branchId} onChange={(event) => setRateDraft({ ...rateDraft, branchId: event.target.value })}><option value="">{t('Select branch')}</option>{selectableBranches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.branchName}{branch.branchIsActive ? '' : ` · ${t('Inactive')}`}</option>)}</select></span></Field>}
                <Field htmlFor="tax-rate-percentage" label={t('Percentage')}><TextInput id="tax-rate-percentage" min="0" max="100" required step="0.0001" type="number" value={rateDraft.percentage} onChange={(event) => setRateDraft({ ...rateDraft, percentage: Number(event.target.value) })} /></Field>
                <Field htmlFor="tax-rate-from" label={t('Effective from')}><TextInput id="tax-rate-from" required type="date" value={rateDraft.effectiveFrom} onChange={(event) => setRateDraft({ ...rateDraft, effectiveFrom: event.target.value })} /></Field>
                <Field htmlFor="tax-rate-to" label={t('Effective to')} optional><TextInput id="tax-rate-to" min={rateDraft.effectiveFrom} type="date" value={rateDraft.effectiveTo} onChange={(event) => setRateDraft({ ...rateDraft, effectiveTo: event.target.value })} /></Field>
              </div>
              {rateDraft.id && <label className="administration-check"><input checked={rateDraft.isEnabled} onChange={(event) => setRateDraft({ ...rateDraft, isEnabled: event.target.checked })} type="checkbox" /><span><strong>{t('Rate enabled')}</strong><small>{t('Disabled rates remain preserved for audit history.')}</small></span></label>}
            </fieldset>
            <div className="administration-form__actions">{rateDraft.id && <Button disabled={isSubmitting} onClick={() => setRateDraft(createEmptyRate())} type="button" variant="ghost">{t('Cancel')}</Button>}<Button disabled={!rateCanSubmit} isLoading={isSubmitting} type="submit">{t(rateDraft.id ? 'Save rate' : 'Create rate')}</Button></div>
          </form>
        </div>
      </div>
    </div>
  );
}
