import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
import {
  changeAdministrationRoleStatus,
  createAdministrationRole,
  updateAdministrationRole,
} from './administrationApi';
import type { AdministrationPermission, AdministrationRole } from './administrationTypes';

interface RoleAdministrationPanelProps {
  token: string;
  roles: AdministrationRole[];
  permissions: AdministrationPermission[];
  onChanged: () => void;
}

interface RoleDraft {
  id: string;
  code: string;
  name: string;
  description: string;
  permissionIds: string[];
  versionNumber: number;
  isSystemOwnerRole: boolean;
  isActive: boolean;
}

const emptyDraft: RoleDraft = {
  id: '',
  code: '',
  name: '',
  description: '',
  permissionIds: [],
  versionNumber: 0,
  isSystemOwnerRole: false,
  isActive: true,
};

export function RoleAdministrationPanel({ token, roles, permissions, onChanged }: RoleAdministrationPanelProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<RoleDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id.length > 0;

  const permissionGroups = useMemo(() => {
    const groups = new Map<string, AdministrationPermission[]>();
    permissions.forEach((permission) => {
      const key = permission.moduleCode || 'Platform';
      groups.set(key, [...(groups.get(key) ?? []), permission]);
    });
    return [...groups.entries()].sort(([left], [right]) => left.localeCompare(right));
  }, [permissions]);

  const canSubmit =
    !draft.isSystemOwnerRole &&
    draft.code.trim().length > 0 &&
    draft.name.trim().length > 0 &&
    draft.permissionIds.length > 0;

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  function edit(role: AdministrationRole) {
    if (isSubmitting) return;
    setError(null);
    setNotice(null);
    setDraft({
      id: role.id,
      code: role.code,
      name: role.name,
      description: role.description ?? '',
      permissionIds: [...role.permissionIds],
      versionNumber: role.versionNumber,
      isSystemOwnerRole: role.isSystemOwnerRole,
      isActive: role.isActive,
    });
  }

  function reset() {
    if (isSubmitting) return;
    setDraft(emptyDraft);
    setError(null);
    setNotice(null);
  }

  function togglePermission(permissionId: string) {
    setDraft((current) => ({
      ...current,
      permissionIds: current.permissionIds.includes(permissionId)
        ? current.permissionIds.filter((id) => id !== permissionId)
        : [...current.permissionIds, permissionId],
    }));
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSubmit || submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    try {
      if (isEditing) {
        await updateAdministrationRole(token, {
          id: draft.id,
          code: draft.code.trim(),
          name: draft.name.trim(),
          description: draft.description.trim() || null,
          permissionIds: draft.permissionIds,
          isSystemOwnerRole: false,
          isActive: draft.isActive,
          versionNumber: draft.versionNumber,
        });
        setNotice(t('Role and permission assignments updated.'));
      } else {
        await createAdministrationRole(token, {
          code: draft.code.trim(),
          name: draft.name.trim(),
          description: draft.description.trim() || null,
          permissionIds: draft.permissionIds,
        });
        setNotice(t('Role created.'));
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to save role')));
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(role: AdministrationRole) {
    if (submitLock.current || role.isSystemOwnerRole) return;
    const action = t(role.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: role.name }))) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationRoleStatus(token, role);
      setNotice(t(role.isActive ? 'Role deactivated.' : 'Role activated.'));
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to change role status')));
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
            <span className="eyebrow">{t('Permission engine')}</span>
            <h2>{t('{count} roles', { count: roles.length })}</h2>
            <p>{t('Roles can be assigned at salon level or for an authorized branch.')}</p>
          </div>
          <Button disabled={isSubmitting} onClick={reset} type="button" variant="ghost">{t('New role')}</Button>
        </div>

        <div className="administration-list">
          {roles.map((role) => (
            <article className="administration-list-item" key={role.id}>
              <div>
                <span className={`status-pill ${role.isActive ? 'is-active' : 'is-inactive'}`}>
                  {t(role.isSystemOwnerRole ? 'Protected owner role' : role.isActive ? 'Active' : 'Inactive')}
                </span>
                <h3>{role.name}</h3>
                <p>{t('{code} · {count} permissions', { code: role.code, count: role.permissionIds.length })}</p>
                <small>{role.description || t('No description')}</small>
              </div>
              <div className="administration-list-item__actions">
                <Button disabled={isSubmitting} onClick={() => edit(role)} type="button" variant="secondary">
                  {t(role.isSystemOwnerRole ? 'View' : 'Edit')}
                </Button>
                {!role.isSystemOwnerRole && (
                  <Button
                    disabled={isSubmitting || (!role.isActive && role.permissionIds.length === 0)}
                    onClick={() => void toggleStatus(role)}
                    type="button"
                    variant="ghost"
                  >
                    {t(role.isActive ? 'Deactivate' : 'Activate')}
                  </Button>
                )}
              </div>
            </article>
          ))}
        </div>
      </section>

      <section className="administration-card administration-card--sticky">
        <div className="administration-card__header">
          <div>
            <span className="eyebrow">{t(isEditing ? 'Role details' : 'Create role')}</span>
            <h2>{draft.isSystemOwnerRole ? t('Protected OWNER role') : isEditing ? draft.name : t('New access role')}</h2>
          </div>
        </div>

        {draft.isSystemOwnerRole && (
          <InlineAlert
            title={t('Protected system role')}
            message={t('The OWNER role is synchronized with the permission catalog and cannot be edited or deactivated here.')}
            tone="info"
          />
        )}
        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
        {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

        <form className="administration-form" onSubmit={submit}>
          <fieldset disabled={isSubmitting || draft.isSystemOwnerRole}>
            <div className="administration-form__grid">
              <Field htmlFor="role-code" label={t('Role code')} error={fieldError('code')}>
                <TextInput disabled={isEditing} id="role-code" maxLength={80} required value={draft.code} onChange={(event) => setDraft({ ...draft, code: event.target.value })} />
              </Field>
              <Field htmlFor="role-name" label={t('Role name')} error={fieldError('name')}>
                <TextInput id="role-name" maxLength={120} required value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} />
              </Field>
            </div>
            <Field htmlFor="role-description" label={t('Description')} optional>
              <textarea
                className="textarea-input"
                id="role-description"
                maxLength={500}
                rows={3}
                value={draft.description}
                onChange={(event) => setDraft({ ...draft, description: event.target.value })}
              />
            </Field>

            <div className="permission-groups">
              {permissionGroups.map(([module, items]) => (
                <fieldset className="permission-group" key={module}>
                  <legend>{t(module)}</legend>
                  {items.map((permission) => (
                    <label className="administration-check" key={permission.id}>
                      <input
                        checked={draft.permissionIds.includes(permission.id)}
                        onChange={() => togglePermission(permission.id)}
                        type="checkbox"
                      />
                      <span>
                        <strong>{t(permission.name)}</strong>
                        <small>{permission.code}</small>
                      </span>
                    </label>
                  ))}
                </fieldset>
              ))}
            </div>
          </fieldset>

          <div className="administration-form__actions">
            {isEditing && <Button disabled={isSubmitting} onClick={reset} type="button" variant="ghost">{t('Close')}</Button>}
            {!draft.isSystemOwnerRole && (
              <Button disabled={!canSubmit} isLoading={isSubmitting} type="submit">
                {t(isEditing ? 'Save role' : 'Create role')}
              </Button>
            )}
          </div>
        </form>
      </section>
    </div>
  );
}
