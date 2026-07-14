import { type FormEvent, useMemo, useRef, useState } from 'react';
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
}

const emptyDraft: RoleDraft = {
  id: '',
  code: '',
  name: '',
  description: '',
  permissionIds: [],
  versionNumber: 0,
  isSystemOwnerRole: false,
};

export function RoleAdministrationPanel({
  token,
  roles,
  permissions,
  onChanged,
}: RoleAdministrationPanelProps) {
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

  function edit(role: AdministrationRole) {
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
    });
  }

  function reset() {
    setDraft(emptyDraft);
    setError(null);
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
    if (submitLock.current || draft.isSystemOwnerRole) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    try {
      if (isEditing) {
        await updateAdministrationRole(token, {
          id: draft.id,
          code: draft.code,
          name: draft.name,
          description: draft.description || null,
          permissionIds: draft.permissionIds,
          isSystemOwnerRole: false,
          isActive: true,
          versionNumber: draft.versionNumber,
        });
        setNotice('Role and permission assignments updated.');
      } else {
        await createAdministrationRole(token, {
          code: draft.code,
          name: draft.name,
          description: draft.description || null,
          permissionIds: draft.permissionIds,
        });
        setNotice('Role created.');
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to save role'),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(role: AdministrationRole) {
    if (submitLock.current || role.isSystemOwnerRole) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationRoleStatus(token, role);
      setNotice(role.isActive ? 'Role deactivated.' : 'Role activated.');
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to change role status'),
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
            <span className="eyebrow">Permission engine</span>
            <h2>{roles.length} roles</h2>
            <p>Roles can be assigned at salon level or for an authorized branch.</p>
          </div>
          <Button onClick={reset} type="button" variant="ghost">New role</Button>
        </div>

        <div className="administration-list">
          {roles.map((role) => (
            <article className="administration-list-item" key={role.id}>
              <div>
                <span className={`status-pill ${role.isActive ? 'is-active' : 'is-inactive'}`}>
                  {role.isSystemOwnerRole ? 'Protected owner role' : role.isActive ? 'Active' : 'Inactive'}
                </span>
                <h3>{role.name}</h3>
                <p>{role.code} · {role.permissionIds.length} permissions</p>
                <small>{role.description || 'No description'}</small>
              </div>
              <div className="administration-list-item__actions">
                <Button onClick={() => edit(role)} type="button" variant="secondary">
                  {role.isSystemOwnerRole ? 'View' : 'Edit'}
                </Button>
                {!role.isSystemOwnerRole && (
                  <Button
                    disabled={isSubmitting}
                    onClick={() => void toggleStatus(role)}
                    type="button"
                    variant="ghost"
                  >
                    {role.isActive ? 'Deactivate' : 'Activate'}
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
            <span className="eyebrow">{isEditing ? 'Role details' : 'Create role'}</span>
            <h2>{draft.isSystemOwnerRole ? 'Protected OWNER role' : isEditing ? draft.name : 'New access role'}</h2>
          </div>
        </div>

        {draft.isSystemOwnerRole && (
          <InlineAlert
            title="Protected system role"
            message="The OWNER role is synchronized with the permission catalog and cannot be edited or deactivated here."
            tone="info"
          />
        )}
        {error && <InlineAlert title={error.title} message={error.message} />}
        {notice && <InlineAlert title="Saved" message={notice} tone="success" />}

        <form className="administration-form" onSubmit={submit}>
          <div className="administration-form__grid">
            <Field htmlFor="role-code" label="Role code" error={getFieldError(error?.fieldErrors ?? {}, 'code')}>
              <TextInput
                disabled={isEditing}
                id="role-code"
                maxLength={80}
                required
                value={draft.code}
                onChange={(event) => setDraft({ ...draft, code: event.target.value })}
              />
            </Field>
            <Field htmlFor="role-name" label="Role name" error={getFieldError(error?.fieldErrors ?? {}, 'name')}>
              <TextInput
                disabled={draft.isSystemOwnerRole}
                id="role-name"
                maxLength={120}
                required
                value={draft.name}
                onChange={(event) => setDraft({ ...draft, name: event.target.value })}
              />
            </Field>
          </div>
          <Field htmlFor="role-description" label="Description" optional>
            <textarea
              className="textarea-input"
              disabled={draft.isSystemOwnerRole}
              id="role-description"
              maxLength={500}
              rows={3}
              value={draft.description}
              onChange={(event) => setDraft({ ...draft, description: event.target.value })}
            />
          </Field>

          <div className="permission-groups">
            {permissionGroups.map(([module, items]) => (
              <fieldset className="permission-group" key={module} disabled={draft.isSystemOwnerRole}>
                <legend>{module}</legend>
                {items.map((permission) => (
                  <label className="administration-check" key={permission.id}>
                    <input
                      checked={draft.permissionIds.includes(permission.id)}
                      onChange={() => togglePermission(permission.id)}
                      type="checkbox"
                    />
                    <span>
                      <strong>{permission.name}</strong>
                      <small>{permission.code}</small>
                    </span>
                  </label>
                ))}
              </fieldset>
            ))}
          </div>

          <div className="administration-form__actions">
            {isEditing && <Button onClick={reset} type="button" variant="ghost">Close</Button>}
            {!draft.isSystemOwnerRole && (
              <Button
                disabled={draft.permissionIds.length === 0}
                isLoading={isSubmitting}
                type="submit"
              >
                {isEditing ? 'Save role' : 'Create role'}
              </Button>
            )}
          </div>
        </form>
      </section>
    </div>
  );
}
