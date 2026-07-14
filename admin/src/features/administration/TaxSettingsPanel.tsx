import { type FormEvent, useMemo, useRef, useState } from 'react';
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

const emptyScheme = {
  id: '',
  code: '',
  name: '',
  pricesIncludeTax: false,
  versionNumber: 0,
};

const emptyComponent = {
  id: '',
  taxSchemeId: '',
  code: '',
  name: '',
  calculationOrder: 0,
  versionNumber: 0,
};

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

export function TaxSettingsPanel({
  token,
  schemes,
  branchSettings,
  onChanged,
}: TaxSettingsPanelProps) {
  const [schemeDraft, setSchemeDraft] = useState(emptyScheme);
  const [componentDraft, setComponentDraft] = useState(emptyComponent);
  const [rateDraft, setRateDraft] = useState<RateDraft>(createEmptyRate);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);

  const activeBranches = useMemo(
    () => branchSettings.filter((branch) => branch.branchIsActive),
    [branchSettings],
  );
  const components = useMemo(
    () => schemes.flatMap((scheme) =>
      scheme.components.map((component) => ({
        ...component,
        schemeName: scheme.name,
        schemeIsActive: scheme.isActive,
      }))),
    [schemes],
  );

  async function run(
    operation: () => Promise<unknown>,
    message: string,
  ): Promise<boolean> {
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
          : new ApiError(0, 'Unable to update tax settings'),
      );
      return false;
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function editScheme(scheme: TaxSchemeSetting) {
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
    let saved = false;
    if (schemeDraft.id) {
      const existing = schemes.find((scheme) => scheme.id === schemeDraft.id);
      if (!existing) return;
      saved = await run(
        () => updateTaxScheme(token, {
          ...existing,
          name: schemeDraft.name,
          pricesIncludeTax: schemeDraft.pricesIncludeTax,
          versionNumber: schemeDraft.versionNumber,
        }),
        'Tax scheme updated.',
      );
    } else {
      saved = await run(
        () => createTaxScheme(token, {
          code: schemeDraft.code,
          name: schemeDraft.name,
          pricesIncludeTax: schemeDraft.pricesIncludeTax,
        }),
        'Tax scheme created.',
      );
    }

    if (saved) setSchemeDraft(emptyScheme);
  }

  function editComponent(component: TaxComponentSetting) {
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
    let saved = false;
    if (componentDraft.id) {
      const existing = components.find((component) => component.id === componentDraft.id);
      if (!existing) return;
      saved = await run(
        () => updateTaxComponent(token, {
          ...existing,
          name: componentDraft.name,
          calculationOrder: componentDraft.calculationOrder,
          versionNumber: componentDraft.versionNumber,
        }),
        'Tax component updated.',
      );
    } else {
      saved = await run(
        () => createTaxComponent(token, {
          taxSchemeId: componentDraft.taxSchemeId,
          code: componentDraft.code,
          name: componentDraft.name,
          calculationOrder: componentDraft.calculationOrder,
        }),
        'Tax component created.',
      );
    }

    if (saved) setComponentDraft(emptyComponent);
  }

  function editRate(rate: TaxRateSetting) {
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
    let saved = false;
    if (rateDraft.id) {
      const existing = components
        .flatMap((component) => component.rates)
        .find((rate) => rate.id === rateDraft.id);
      if (!existing) return;
      saved = await run(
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
        'Tax rate updated.',
      );
    } else {
      saved = await run(
        () => createTaxRate(token, {
          taxComponentId: rateDraft.taxComponentId,
          scopeType: rateDraft.scopeType,
          branchId: rateDraft.scopeType === 'BRANCH' ? rateDraft.branchId : null,
          percentage: rateDraft.percentage,
          effectiveFrom: rateDraft.effectiveFrom,
          effectiveTo: rateDraft.effectiveTo || null,
        }),
        'Effective-dated tax rate created.',
      );
    }

    if (saved) setRateDraft(createEmptyRate());
  }

  return (
    <div className="foundation-settings-panel">
      <InlineAlert
        title="Tax foundation only"
        message="Tax schemes and rates are configured here. POS will later resolve and commit tax totals on the backend inside the atomic sale transaction."
        tone="info"
      />
      {error && <InlineAlert title={error.title} message={error.message} />}
      {notice && <InlineAlert title="Saved" message={notice} tone="success" />}

      <div className="tax-settings-layout">
        <section className="foundation-subcard">
          <div className="administration-card__header">
            <div><span className="eyebrow">Configured tax</span><h3>Schemes, components and rates</h3></div>
          </div>
          <div className="tax-scheme-list">
            {schemes.map((scheme) => (
              <article className="tax-scheme-card" key={scheme.id}>
                <div className="tax-scheme-card__header">
                  <div>
                    <span className={`status-pill ${scheme.isActive ? 'is-active' : 'is-inactive'}`}>{scheme.isActive ? 'Active' : 'Inactive'}</span>
                    <h4>{scheme.name}</h4>
                    <small>{scheme.code} · {scheme.countryCode} · {scheme.pricesIncludeTax ? 'Tax inclusive' : 'Tax exclusive'}</small>
                  </div>
                  <div className="administration-list-item__actions">
                    <Button onClick={() => editScheme(scheme)} type="button" variant="secondary">Edit</Button>
                    <Button disabled={isSubmitting} onClick={() => void run(() => changeTaxSchemeStatus(token, scheme), scheme.isActive ? 'Tax scheme deactivated.' : 'Tax scheme activated.')} type="button" variant="ghost">{scheme.isActive ? 'Deactivate' : 'Activate'}</Button>
                  </div>
                </div>
                <div className="tax-component-list">
                  {scheme.components.map((component) => (
                    <div className="tax-component-card" key={component.id}>
                      <div>
                        <strong>{component.name}</strong>
                        <small>{component.code} · order {component.calculationOrder} · {component.isActive ? 'active' : 'inactive'}</small>
                      </div>
                      <div className="administration-list-item__actions">
                        <Button onClick={() => editComponent(component)} type="button" variant="secondary">Edit</Button>
                        <Button disabled={isSubmitting} onClick={() => void run(() => changeTaxComponentStatus(token, component), component.isActive ? 'Tax component deactivated.' : 'Tax component activated.')} type="button" variant="ghost">{component.isActive ? 'Deactivate' : 'Activate'}</Button>
                      </div>
                      <div className="tax-rate-list">
                        {component.rates.map((rate) => (
                          <button className="tax-rate-chip" key={rate.id} onClick={() => editRate(rate)} type="button">
                            <strong>{rate.percentage}%</strong>
                            <span>{rate.scopeType}{rate.branchId ? ` · ${activeBranches.find((branch) => branch.branchId === rate.branchId)?.branchName ?? 'Branch'}` : ''}</span>
                            <small>{rate.effectiveFrom} → {rate.effectiveTo || 'open'} · {rate.isEnabled ? 'enabled' : 'disabled'}</small>
                          </button>
                        ))}
                        {component.rates.length === 0 && <small>No effective rates yet.</small>}
                      </div>
                    </div>
                  ))}
                  {scheme.components.length === 0 && <p className="administration-empty">No components yet.</p>}
                </div>
              </article>
            ))}
            {schemes.length === 0 && <p className="administration-empty">No tax schemes configured.</p>}
          </div>
        </section>

        <div className="tax-editor-stack">
          <form className="foundation-subcard administration-form" onSubmit={submitScheme}>
            <div className="administration-card__header"><div><span className="eyebrow">Tax scheme</span><h3>{schemeDraft.id ? 'Edit scheme' : 'Create scheme'}</h3></div></div>
            <Field htmlFor="tax-scheme-code" label="Code"><TextInput disabled={Boolean(schemeDraft.id)} id="tax-scheme-code" maxLength={50} required value={schemeDraft.code} onChange={(event) => setSchemeDraft({ ...schemeDraft, code: event.target.value })} /></Field>
            <Field htmlFor="tax-scheme-name" label="Name"><TextInput id="tax-scheme-name" maxLength={120} required value={schemeDraft.name} onChange={(event) => setSchemeDraft({ ...schemeDraft, name: event.target.value })} /></Field>
            <label className="administration-check"><input checked={schemeDraft.pricesIncludeTax} onChange={(event) => setSchemeDraft({ ...schemeDraft, pricesIncludeTax: event.target.checked })} type="checkbox" /><span><strong>Prices include tax</strong><small>Scheme-level tax interpretation.</small></span></label>
            <div className="administration-form__actions">{schemeDraft.id && <Button onClick={() => setSchemeDraft(emptyScheme)} type="button" variant="ghost">Cancel</Button>}<Button isLoading={isSubmitting} type="submit">{schemeDraft.id ? 'Save scheme' : 'Create scheme'}</Button></div>
          </form>

          <form className="foundation-subcard administration-form" onSubmit={submitComponent}>
            <div className="administration-card__header"><div><span className="eyebrow">Tax component</span><h3>{componentDraft.id ? 'Edit component' : 'Create component'}</h3></div></div>
            <Field htmlFor="tax-component-scheme" label="Scheme"><span className="select-shell"><select disabled={Boolean(componentDraft.id)} id="tax-component-scheme" required value={componentDraft.taxSchemeId} onChange={(event) => setComponentDraft({ ...componentDraft, taxSchemeId: event.target.value })}><option value="">Select active scheme</option>{schemes.filter((scheme) => scheme.isActive).map((scheme) => <option key={scheme.id} value={scheme.id}>{scheme.name}</option>)}</select></span></Field>
            <div className="administration-form__grid">
              <Field htmlFor="tax-component-code" label="Code"><TextInput disabled={Boolean(componentDraft.id)} id="tax-component-code" maxLength={50} required value={componentDraft.code} onChange={(event) => setComponentDraft({ ...componentDraft, code: event.target.value })} /></Field>
              <Field htmlFor="tax-component-order" label="Calculation order"><TextInput id="tax-component-order" min="0" max="100" required type="number" value={componentDraft.calculationOrder} onChange={(event) => setComponentDraft({ ...componentDraft, calculationOrder: Number(event.target.value) })} /></Field>
            </div>
            <Field htmlFor="tax-component-name" label="Name"><TextInput id="tax-component-name" maxLength={120} required value={componentDraft.name} onChange={(event) => setComponentDraft({ ...componentDraft, name: event.target.value })} /></Field>
            <div className="administration-form__actions">{componentDraft.id && <Button onClick={() => setComponentDraft(emptyComponent)} type="button" variant="ghost">Cancel</Button>}<Button disabled={!componentDraft.taxSchemeId} isLoading={isSubmitting} type="submit">{componentDraft.id ? 'Save component' : 'Create component'}</Button></div>
          </form>

          <form className="foundation-subcard administration-form" onSubmit={submitRate}>
            <div className="administration-card__header"><div><span className="eyebrow">Effective tax rate</span><h3>{rateDraft.id ? 'Edit rate' : 'Create rate'}</h3></div></div>
            <Field htmlFor="tax-rate-component" label="Component"><span className="select-shell"><select disabled={Boolean(rateDraft.id)} id="tax-rate-component" required value={rateDraft.taxComponentId} onChange={(event) => setRateDraft({ ...rateDraft, taxComponentId: event.target.value })}><option value="">Select active component</option>{components.filter((component) => component.isActive && component.schemeIsActive).map((component) => <option key={component.id} value={component.id}>{component.schemeName} · {component.name}</option>)}</select></span></Field>
            <div className="administration-form__grid">
              <Field htmlFor="tax-rate-scope" label="Scope"><span className="select-shell"><select id="tax-rate-scope" value={rateDraft.scopeType} onChange={(event) => setRateDraft({ ...rateDraft, scopeType: event.target.value as 'SALON' | 'BRANCH', branchId: event.target.value === 'SALON' ? '' : rateDraft.branchId })}><option value="SALON">Salon</option><option value="BRANCH">Branch</option></select></span></Field>
              {rateDraft.scopeType === 'BRANCH' && <Field htmlFor="tax-rate-branch" label="Branch"><span className="select-shell"><select id="tax-rate-branch" required value={rateDraft.branchId} onChange={(event) => setRateDraft({ ...rateDraft, branchId: event.target.value })}><option value="">Select branch</option>{activeBranches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.branchName}</option>)}</select></span></Field>}
              <Field htmlFor="tax-rate-percentage" label="Percentage"><TextInput id="tax-rate-percentage" min="0" max="100" required step="0.0001" type="number" value={rateDraft.percentage} onChange={(event) => setRateDraft({ ...rateDraft, percentage: Number(event.target.value) })} /></Field>
              <Field htmlFor="tax-rate-from" label="Effective from"><TextInput id="tax-rate-from" required type="date" value={rateDraft.effectiveFrom} onChange={(event) => setRateDraft({ ...rateDraft, effectiveFrom: event.target.value })} /></Field>
              <Field htmlFor="tax-rate-to" label="Effective to" optional><TextInput id="tax-rate-to" min={rateDraft.effectiveFrom} type="date" value={rateDraft.effectiveTo} onChange={(event) => setRateDraft({ ...rateDraft, effectiveTo: event.target.value })} /></Field>
            </div>
            {rateDraft.id && <label className="administration-check"><input checked={rateDraft.isEnabled} onChange={(event) => setRateDraft({ ...rateDraft, isEnabled: event.target.checked })} type="checkbox" /><span><strong>Rate enabled</strong><small>Disabled rates remain preserved for audit history.</small></span></label>}
            <div className="administration-form__actions">{rateDraft.id && <Button onClick={() => setRateDraft(createEmptyRate())} type="button" variant="ghost">Cancel</Button>}<Button disabled={!rateDraft.taxComponentId || (rateDraft.scopeType === 'BRANCH' && !rateDraft.branchId)} isLoading={isSubmitting} type="submit">{rateDraft.id ? 'Save rate' : 'Create rate'}</Button></div>
          </form>
        </div>
      </div>
    </div>
  );
}
