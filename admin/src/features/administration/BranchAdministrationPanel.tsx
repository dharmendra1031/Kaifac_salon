import { type FormEvent, useMemo, useRef, useState } from 'react';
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

type BranchDraft = Omit<AdministrationBranch, 'countryCode' | 'isActive'>;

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
  versionNumber: 0,
};

export function BranchAdministrationPanel({
  token,
  branches,
  onChanged,
}: BranchAdministrationPanelProps) {
  const [draft, setDraft] = useState<BranchDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id.length > 0;
  const activeCount = useMemo(
    () => branches.filter((branch) => branch.isActive).length,
    [branches],
  );

  function edit(branch: AdministrationBranch) {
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
      versionNumber: branch.versionNumber,
    });
  }

  function reset() {
    setDraft(emptyDraft);
    setError(null);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      if (isEditing) {
        await updateAdministrationBranch(token, {
          ...draft,
          countryCode: null,
          isActive: true,
        });
        setNotice('Branch details updated.');
      } else {
        await createAdministrationBranch(token, {
          code: draft.code,
          name: draft.name,
          phone: draft.phone || null,
          email: draft.email || null,
          addressLine1: draft.addressLine1 || null,
          addressLine2: draft.addressLine2 || null,
          locality: draft.locality || null,
          administrativeArea: draft.administrativeArea || null,
          postalCode: draft.postalCode || null,
          timeZoneId: draft.timeZoneId,
          versionNumber: 0,
        });
        setNotice('Branch created and your owner access was added.');
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to save branch'),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(branch: AdministrationBranch) {
    if (submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationBranchStatus(token, branch);
      setNotice(branch.isActive ? 'Branch deactivated.' : 'Branch activated.');
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to change branch status'),
      );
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
            <span className="eyebrow">Branch directory</span>
            <h2>{branches.length} branches</h2>
            <p>{activeCount} active branches are available for user assignment.</p>
          </div>
          <Button onClick={reset} type="button" variant="ghost">New branch</Button>
        </div>

        <div className="administration-list">
          {branches.map((branch) => (
            <article className="administration-list-item" key={branch.id}>
              <div>
                <span className={`status-pill ${branch.isActive ? 'is-active' : 'is-inactive'}`}>
                  {branch.isActive ? 'Active' : 'Inactive'}
                </span>
                <h3>{branch.name}</h3>
                <p>{branch.code} · {branch.timeZoneId}</p>
                <small>{[branch.locality, branch.administrativeArea, branch.countryCode].filter(Boolean).join(', ') || 'Address not configured'}</small>
              </div>
              <div className="administration-list-item__actions">
                <Button onClick={() => edit(branch)} type="button" variant="secondary">Edit</Button>
                <Button
                  disabled={isSubmitting}
                  onClick={() => void toggleStatus(branch)}
                  type="button"
                  variant="ghost"
                >
                  {branch.isActive ? 'Deactivate' : 'Activate'}
                </Button>
              </div>
            </article>
          ))}
        </div>
      </section>

      <section className="administration-card administration-card--sticky">
        <div className="administration-card__header">
          <div>
            <span className="eyebrow">{isEditing ? 'Edit branch' : 'Create branch'}</span>
            <h2>{isEditing ? draft.name || 'Branch details' : 'New salon branch'}</h2>
          </div>
        </div>

        {error && <InlineAlert title={error.title} message={error.message} />}
        {notice && <InlineAlert title="Saved" message={notice} tone="success" />}

        <form className="administration-form" onSubmit={submit}>
          <div className="administration-form__grid">
            <Field htmlFor="branch-code" label="Branch code" error={getFieldError(error?.fieldErrors ?? {}, 'code')}>
              <TextInput id="branch-code" maxLength={50} required value={draft.code} onChange={(event) => setDraft({ ...draft, code: event.target.value })} />
            </Field>
            <Field htmlFor="branch-name" label="Branch name" error={getFieldError(error?.fieldErrors ?? {}, 'name')}>
              <TextInput id="branch-name" maxLength={160} required value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} />
            </Field>
            <Field htmlFor="branch-phone" label="Phone" optional error={getFieldError(error?.fieldErrors ?? {}, 'phone')}>
              <TextInput id="branch-phone" value={draft.phone ?? ''} onChange={(event) => setDraft({ ...draft, phone: event.target.value })} />
            </Field>
            <Field htmlFor="branch-email" label="Email" optional error={getFieldError(error?.fieldErrors ?? {}, 'email')}>
              <TextInput id="branch-email" type="email" value={draft.email ?? ''} onChange={(event) => setDraft({ ...draft, email: event.target.value })} />
            </Field>
            <Field htmlFor="branch-timezone" label="Timezone" error={getFieldError(error?.fieldErrors ?? {}, 'timeZoneId')}>
              <TextInput id="branch-timezone" required value={draft.timeZoneId} onChange={(event) => setDraft({ ...draft, timeZoneId: event.target.value })} />
            </Field>
            <Field htmlFor="branch-postal" label="Postal code" optional>
              <TextInput id="branch-postal" value={draft.postalCode ?? ''} onChange={(event) => setDraft({ ...draft, postalCode: event.target.value })} />
            </Field>
          </div>
          <Field htmlFor="branch-address-1" label="Address line 1" optional>
            <TextInput id="branch-address-1" value={draft.addressLine1 ?? ''} onChange={(event) => setDraft({ ...draft, addressLine1: event.target.value })} />
          </Field>
          <Field htmlFor="branch-address-2" label="Address line 2" optional>
            <TextInput id="branch-address-2" value={draft.addressLine2 ?? ''} onChange={(event) => setDraft({ ...draft, addressLine2: event.target.value })} />
          </Field>
          <div className="administration-form__grid">
            <Field htmlFor="branch-locality" label="Locality" optional>
              <TextInput id="branch-locality" value={draft.locality ?? ''} onChange={(event) => setDraft({ ...draft, locality: event.target.value })} />
            </Field>
            <Field htmlFor="branch-area" label="Administrative area" optional>
              <TextInput id="branch-area" value={draft.administrativeArea ?? ''} onChange={(event) => setDraft({ ...draft, administrativeArea: event.target.value })} />
            </Field>
          </div>
          <div className="administration-form__actions">
            {isEditing && <Button onClick={reset} type="button" variant="ghost">Cancel</Button>}
            <Button isLoading={isSubmitting} type="submit">{isEditing ? 'Save changes' : 'Create branch'}</Button>
          </div>
        </form>
      </section>
    </div>
  );
}
