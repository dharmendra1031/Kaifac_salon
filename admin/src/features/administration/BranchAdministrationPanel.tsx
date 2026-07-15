import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
import {
  changeAdministrationBranchStatus,
  createAdministrationBranch,
  updateAdministrationBranch,
} from './administrationApi';
import type { AdministrationBranch } from './administrationTypes';

interface BranchAdministrationPanelProps {
  token: string;
  branches: AdministrationBranch[];
  onChanged: () => void;
}

type BranchDraft = Omit<AdministrationBranch, 'countryCode'>;

const emptyDraft: BranchDraft = {
  id: '',
  code: '',
  name: '',
  phone: '',
  email: '',
  addressLine1: '',
  addressLine2: '',
  locality: '',
  administrativeArea: '',
  postalCode: '',
  timeZoneId: 'Asia/Kuwait',
  isActive: true,
  versionNumber: 0,
};

function optionalText(value: string | null | undefined): string | null {
  const normalized = value?.trim() ?? '';
  return normalized.length > 0 ? normalized : null;
}

export function BranchAdministrationPanel({ token, branches, onChanged }: BranchAdministrationPanelProps) {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const { t } = useLocale();
  const [draft, setDraft] = useState<BranchDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id.length > 0;
  const activeCount = useMemo(() => branches.filter((branch) => branch.isActive).length, [branches]);
  const canSubmit =
    draft.code.trim().length > 0 &&
    draft.name.trim().length > 0 &&
    draft.timeZoneId.trim().length > 0;

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  function edit(branch: AdministrationBranch) {
    if (isSubmitting) return;
    setError(null);
    setNotice(null);
    setDraft({
      id: branch.id,
      code: branch.code,
      name: branch.name,
      phone: branch.phone ?? '',
      email: branch.email ?? '',
      addressLine1: branch.addressLine1 ?? '',
      addressLine2: branch.addressLine2 ?? '',
      locality: branch.locality ?? '',
      administrativeArea: branch.administrativeArea ?? '',
      postalCode: branch.postalCode ?? '',
      timeZoneId: branch.timeZoneId,
      isActive: branch.isActive,
      versionNumber: branch.versionNumber,
    });
  }

  function reset() {
    if (isSubmitting) return;
    setDraft(emptyDraft);
    setError(null);
    setNotice(null);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSubmit || submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    const normalized = {
      code: draft.code.trim(),
      name: draft.name.trim(),
      phone: optionalText(draft.phone),
      email: optionalText(draft.email),
      addressLine1: optionalText(draft.addressLine1),
      addressLine2: optionalText(draft.addressLine2),
      locality: optionalText(draft.locality),
      administrativeArea: optionalText(draft.administrativeArea),
      postalCode: optionalText(draft.postalCode),
      timeZoneId: draft.timeZoneId.trim(),
    };

    try {
      if (isEditing) {
        await updateAdministrationBranch(token, {
          ...normalized,
          id: draft.id,
          countryCode: null,
          isActive: draft.isActive,
          versionNumber: draft.versionNumber,
        });
        setNotice(t('Branch details updated.'));
      } else {
        await createAdministrationBranch(token, normalized);
        setNotice(t('Branch created and your owner access was added.'));
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to save branch')));
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(branch: AdministrationBranch) {
    if (submitLock.current || (branch.isActive && activeCount <= 1)) return;

    const action = t(branch.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: branch.name }))) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationBranchStatus(token, branch);
      const deactivatedCurrentBranch =
        branch.isActive && branch.id === session?.user.defaultBranchId;
      if (deactivatedCurrentBranch) {
        signOut();
        navigate('/login', { replace: true });
        return;
      }

      setNotice(t(branch.isActive ? 'Branch deactivated.' : 'Branch activated.'));
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to change branch status')));
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="administration-grid administration-grid--editor">
      <section className="administration-card">
        <div className="administration-card__header">
          <div>
            <span className="eyebrow">{t('Branch directory')}</span>
            <h2>{t('{count} branches', { count: branches.length })}</h2>
            <p>{t('{count} active branches are available for user assignment.', { count: activeCount })}</p>
          </div>
          <Button disabled={isSubmitting} onClick={reset} type="button" variant="ghost">{t('New branch')}</Button>
        </div>

        <div className="administration-list">
          {branches.map((branch) => (
            <article className="administration-list-item" key={branch.id}>
              <div>
                <span className={`status-pill ${branch.isActive ? 'is-active' : 'is-inactive'}`}>
                  {t(branch.isActive ? 'Active' : 'Inactive')}
                </span>
                <h3>{branch.name}</h3>
                <p>{branch.code} · {branch.timeZoneId}</p>
                <small>{[branch.locality, branch.administrativeArea, branch.countryCode].filter(Boolean).join(', ') || t('Address not configured')}</small>
              </div>
              <div className="administration-list-item__actions">
                <Button disabled={isSubmitting} onClick={() => edit(branch)} type="button" variant="secondary">{t('Edit')}</Button>
                <Button
                  disabled={isSubmitting || (branch.isActive && activeCount <= 1)}
                  onClick={() => void toggleStatus(branch)}
                  type="button"
                  variant="ghost"
                >
                  {t(branch.isActive ? 'Deactivate' : 'Activate')}
                </Button>
              </div>
            </article>
          ))}
        </div>
      </section>

      <section className="administration-card administration-card--sticky">
        <div className="administration-card__header">
          <div>
            <span className="eyebrow">{t(isEditing ? 'Edit branch' : 'Create branch')}</span>
            <h2>{isEditing ? draft.name || t('Branch details') : t('New salon branch')}</h2>
          </div>
        </div>

        {activeCount <= 1 && (
          <InlineAlert
            title={t('Last active branch protected')}
            message={t('Create or activate another branch before deactivating the last active branch.')}
            tone="info"
          />
        )}
        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
        {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

        <form className="administration-form" onSubmit={submit}>
          <fieldset disabled={isSubmitting}>
            <div className="administration-form__grid">
              <Field htmlFor="branch-code" label={t('Branch code')} error={fieldError('code')}>
                <TextInput id="branch-code" maxLength={50} required value={draft.code} onChange={(event) => setDraft({ ...draft, code: event.target.value })} />
              </Field>
              <Field htmlFor="branch-name" label={t('Branch name')} error={fieldError('name')}>
                <TextInput id="branch-name" maxLength={160} required value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} />
              </Field>
              <Field htmlFor="branch-phone" label={t('Phone')} optional error={fieldError('phone')}>
                <TextInput id="branch-phone" value={draft.phone ?? ''} onChange={(event) => setDraft({ ...draft, phone: event.target.value })} />
              </Field>
              <Field htmlFor="branch-email" label={t('Email')} optional error={fieldError('email')}>
                <TextInput id="branch-email" type="email" value={draft.email ?? ''} onChange={(event) => setDraft({ ...draft, email: event.target.value })} />
              </Field>
              <Field htmlFor="branch-timezone" label={t('Timezone')} error={fieldError('timeZoneId')}>
                <TextInput id="branch-timezone" required value={draft.timeZoneId} onChange={(event) => setDraft({ ...draft, timeZoneId: event.target.value })} />
              </Field>
              <Field htmlFor="branch-postal" label={t('Postal code')} optional error={fieldError('postalCode')}>
                <TextInput id="branch-postal" value={draft.postalCode ?? ''} onChange={(event) => setDraft({ ...draft, postalCode: event.target.value })} />
              </Field>
            </div>
            <Field htmlFor="branch-address-1" label={t('Address line 1')} optional error={fieldError('addressLine1')}>
              <TextInput id="branch-address-1" value={draft.addressLine1 ?? ''} onChange={(event) => setDraft({ ...draft, addressLine1: event.target.value })} />
            </Field>
            <Field htmlFor="branch-address-2" label={t('Address line 2')} optional error={fieldError('addressLine2')}>
              <TextInput id="branch-address-2" value={draft.addressLine2 ?? ''} onChange={(event) => setDraft({ ...draft, addressLine2: event.target.value })} />
            </Field>
            <div className="administration-form__grid">
              <Field htmlFor="branch-locality" label={t('Locality')} optional error={fieldError('locality')}>
                <TextInput id="branch-locality" value={draft.locality ?? ''} onChange={(event) => setDraft({ ...draft, locality: event.target.value })} />
              </Field>
              <Field htmlFor="branch-area" label={t('Administrative area')} optional error={fieldError('administrativeArea')}>
                <TextInput id="branch-area" value={draft.administrativeArea ?? ''} onChange={(event) => setDraft({ ...draft, administrativeArea: event.target.value })} />
              </Field>
            </div>
          </fieldset>
          <div className="administration-form__actions">
            {isEditing && <Button disabled={isSubmitting} onClick={reset} type="button" variant="ghost">{t('Cancel')}</Button>}
            <Button disabled={!canSubmit} isLoading={isSubmitting} type="submit">{t(isEditing ? 'Save changes' : 'Create branch')}</Button>
          </div>
        </form>
      </section>
    </div>
  );
}
