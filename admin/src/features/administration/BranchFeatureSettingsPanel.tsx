import { type FormEvent, useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { FilterBar, SaveBar } from '../../shared/AdminSystem';
import { ActionButton, Field, InlineAlert, SelectInput } from '../../shared/ui';
import { updateBranchFeatures } from './foundationSettingsApi';
import type { BranchFeatureSettings } from './foundationSettingsTypes';

interface Props {
  token: string;
  features: BranchFeatureSettings[];
  onChanged: () => void;
}

const switches: Array<{
  key: keyof Pick<
    BranchFeatureSettings,
    | 'cashRegisterRequired'
    | 'appointmentsEnabled'
    | 'employeeAvailabilityEnabled'
    | 'employeeShiftsEnabled'
  >;
  label: string;
  help: string;
}> = [
  {
    key: 'cashRegisterRequired',
    label: 'Require cash register',
    help: 'Cash sales and refunds require an open register when enabled.',
  },
  {
    key: 'appointmentsEnabled',
    label: 'Appointments',
    help: 'Controls appointment scheduling and the POS appointment picker.',
  },
  {
    key: 'employeeAvailabilityEnabled',
    label: 'Employee availability',
    help: 'Controls availability rules for appointment booking.',
  },
  {
    key: 'employeeShiftsEnabled',
    label: 'Employee shifts',
    help: 'Controls shift rules for appointment booking.',
  },
];

export function BranchFeatureSettingsPanel({ token, features, onChanged }: Props) {
  const { t } = useLocale();
  const [branchId, setBranchId] = useState(features[0]?.branchId ?? 0);
  const selected = features.find((item) => item.branchId === branchId) ?? features[0] ?? null;
  const [draft, setDraft] = useState<BranchFeatureSettings | null>(selected);
  const [saved, setSaved] = useState<BranchFeatureSettings | null>(selected);
  const [reasonText, setReasonText] = useState(selected?.discountReasons.join('\n') ?? '');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const lock = useRef(false);

  useEffect(() => {
    setDraft(selected ? { ...selected } : null);
    setSaved(selected);
    setReasonText(selected?.discountReasons.join('\n') ?? '');
    setError(null);
    setNotice(null);
  }, [selected]);

  if (!draft) return <p className="administration-empty">{t('Create a branch first.')}</p>;

  function selectBranch(nextBranchId: number) {
    const next = features.find((item) => item.branchId === nextBranchId);
    if (!next || nextBranchId === branchId) return;
    const hasUnsavedChanges =
      JSON.stringify(draft) !== JSON.stringify(saved) ||
      reasonText !== saved?.discountReasons.join('\n');
    if (hasUnsavedChanges && !window.confirm(t('Discard unsaved branch changes?'))) return;
    setBranchId(nextBranchId);
    setDraft({ ...next });
    setSaved(next);
    setReasonText(next.discountReasons.join('\n'));
    setError(null);
    setNotice(null);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!draft || lock.current) return;
    lock.current = true;
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      const updated = await updateBranchFeatures(token, {
        ...draft,
        discountReasons: reasonText
          .split('\n')
          .map((item) => item.trim())
          .filter(Boolean),
      });
      setDraft(updated);
      setSaved(updated);
      setReasonText(updated.discountReasons.join('\n'));
      setNotice(t('Branch feature settings saved.'));
      onChanged();
    } catch (caught: unknown) {
      setError(caught instanceof ApiError ? caught.message : t('Unable to save branch features.'));
    } finally {
      setSaving(false);
      lock.current = false;
    }
  }

  return (
    <form className="foundation-settings-panel" onSubmit={(event) => void submit(event)}>
      <FilterBar summary={t('Enable each workflow for this branch')}>
        <Field htmlFor="branch-feature-select" label={t('Branch')}>
          <SelectInput
            id="branch-feature-select"
            disabled={saving}
            value={draft.branchId}
            onChange={(event) => selectBranch(Number(event.target.value))}
          >
            {features.map((item) => (
              <option key={item.branchId} value={item.branchId}>
                {item.branchName} · {item.branchCode}
              </option>
            ))}
          </SelectInput>
        </Field>
      </FilterBar>
      {error && <InlineAlert title={t('Unable to save')} message={error} tone="error" />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      <fieldset
        disabled={saving}
        className="administration-form__grid administration-form__grid--two"
      >
        {switches.map((item) => (
          <Field key={item.key} htmlFor={`branch-feature-${item.key}`} label={t(item.label)}>
            <SelectInput
              id={`branch-feature-${item.key}`}
              value={String(draft[item.key])}
              onChange={(event) =>
                setDraft((current) =>
                  current ? { ...current, [item.key]: event.target.value === 'true' } : current,
                )
              }
            >
              <option value="true">{t('Yes')}</option>
              <option value="false">{t('No')}</option>
            </SelectInput>
            <small>{t(item.help)}</small>
          </Field>
        ))}
      </fieldset>
      <Field htmlFor="branch-discount-reasons" label={t('Discount reasons')}>
        <textarea
          id="branch-discount-reasons"
          disabled={saving}
          maxLength={2020}
          onChange={(event) => setReasonText(event.target.value)}
          rows={5}
          value={reasonText}
        />
        <small>{t('One predefined reason per line. Staff can also enter a custom reason.')}</small>
      </Field>
      <SaveBar
        message={t('These switches apply to the selected branch after saving.')}
        primaryAction={
          <ActionButton isLoading={saving} type="submit">
            {t('Save branch features')}
          </ActionButton>
        }
      />
    </form>
  );
}
