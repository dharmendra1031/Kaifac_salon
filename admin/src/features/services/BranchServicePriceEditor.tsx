import { useState, type FormEvent } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { ActionButton, Field, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { updateCurrentBranchServicePrice } from './servicesApi';
import type { SalonService, ServiceBranchOption } from './serviceTypes';

interface BranchServicePriceEditorProps {
  token: string;
  service: SalonService;
  branch: ServiceBranchOption;
  currencyCode: string;
  decimalDigits: number;
  onClose: () => void;
  onSaved: () => void;
}

export function BranchServicePriceEditor({
  token, service, branch, currencyCode, decimalDigits, onClose, onSaved,
}: BranchServicePriceEditorProps) {
  const { t } = useLocale();
  const existing = service.branchPrices.find((item) => item.branchId === branch.id);
  const [custom, setCustom] = useState(existing !== undefined);
  const [price, setPrice] = useState(String(existing?.price ?? service.price));
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const isDirty = custom !== (existing !== undefined) ||
    (custom && Number(price) !== (existing?.price ?? service.price));

  function close() {
    if (saving) return;
    if (isDirty && !window.confirm(t('Discard unsaved changes?'))) return;
    onClose();
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving) return;
    const value = Number(price);
    if (custom && (!price.trim() || !Number.isFinite(value) ||
      value < 0 || value > 999999999999999 ||
      !(decimalDigits === 0
        ? /^\\d+$/.test(price.trim())
        : new RegExp(`^\\d+(?:\\.\\d{1,${decimalDigits}})?import { useState, type FormEvent } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { ActionButton, Field, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { updateCurrentBranchServicePrice } from './servicesApi';
import type { SalonService, ServiceBranchOption } from './serviceTypes';

interface BranchServicePriceEditorProps {
  token: string;
  service: SalonService;
  branch: ServiceBranchOption;
  currencyCode: string;
  decimalDigits: number;
  onClose: () => void;
  onSaved: () => void;
}

export function BranchServicePriceEditor({
  token, service, branch, currencyCode, decimalDigits, onClose, onSaved,
}: BranchServicePriceEditorProps) {
  const { t } = useLocale();
  const existing = service.branchPrices.find((item) => item.branchId === branch.id);
  const [custom, setCustom] = useState(existing !== undefined);
  const [price, setPrice] = useState(String(existing?.price ?? service.price));
  const [error, setError] = useState('');
  const [saving, setSaving] = useState(false);
  const isDirty = custom !== (existing !== undefined) ||
    (custom && Number(price) !== (existing?.price ?? service.price));

  function close() {
    if (saving) return;
    if (isDirty && !window.confirm(t('Discard unsaved changes?'))) return;
    onClose();
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving) return;
    const value = Number(price);
    if (custom && (!price.trim() || !Number.isFinite(value) ||
      value < 0 || value > 999999999999999 ||
).test(price.trim())))) {
      setError(t('Enter a valid price.'));
      return;
    }

    setError('');
    setSaving(true);
    try {
      await updateCurrentBranchServicePrice(
        token, service.id, service.versionNumber, custom ? value : null,
      );
      onSaved();
    } catch (requestError) {
      setError(requestError instanceof ApiError
        ? requestError.message : t('Unable to save service'));
    } finally {
      setSaving(false);
    }
  }

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={close}>
      <section
        aria-labelledby="branch-price-editor-title"
        aria-modal="true"
        className="editor-panel"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <h2 id="branch-price-editor-title">{t('Edit branch price')}</h2>
            <p>{service.nameEnglish} · {branch.name}</p>
          </div>
          <ActionButton aria-label={t('Close')} disabled={saving}
            onClick={close} type="button">
            <Icon name="close" size={20} />
          </ActionButton>
        </header>
        {error && <InlineAlert title={t('Unable to save service')} message={error} />}
        <form className="editor-form" onSubmit={submit}>
          <Field htmlFor="branch-price-mode" label={t('Price type')}>
            <select id="branch-price-mode" disabled={saving}
              value={custom ? 'custom' : 'base'}
              onChange={(event) => setCustom(event.target.value === 'custom')}>
              <option value="base">{t('Base price')}</option>
              <option value="custom">{t('Custom price')}</option>
            </select>
          </Field>
          <Field htmlFor="branch-price-value"
            label={t('Price ({currency})', { currency: currencyCode })}>
            <TextInput id="branch-price-value" type="number" min="0"
              inputMode="decimal" disabled={saving} readOnly={!custom}
              step={decimalDigits === 0 ? '1' : `0.${'0'.repeat(decimalDigits - 1)}1`}
              value={custom ? price : String(service.price)}
              onChange={(event) => setPrice(event.target.value)} />
          </Field>
          <footer className="editor-panel__actions">
            <ActionButton type="button" variant="ghost" disabled={saving} onClick={close}>
              {t('Cancel')}
            </ActionButton>
            <ActionButton type="submit" isLoading={saving}>
              {t('Save price')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}
