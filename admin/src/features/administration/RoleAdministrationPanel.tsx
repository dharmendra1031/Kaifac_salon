import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import { focusField, focusFirstErrorField } from '../../shared/formFocus';
import { revealEditor } from '../../shared/revealEditor';
import {
  Field,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  TextAreaInput,
} from '../../shared/ui';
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
  id: number | null;
  code: string;
  name: string;
  description: string;
  permissionIds: number[];
  versionNumber: number;
  isSystemOwnerRole: boolean;
  isActive: boolean;
}

const emptyDraft: RoleDraft = {
  id: null,
  code: '',
  name: '',
  description: '',
  permissionIds: [],
  versionNumber: 0,
  isSystemOwnerRole: false,
  isActive: true,
};

const roleFieldIds = {
  code: 'role-code',
  name: 'role-name',
  description: 'role-description',
} satisfies Record<string, string>;

function digitsOnly(value: string): string {
  return value.replace(/\D/g, '').slice(0, 80);
}

export function RoleAdministrationPanel({
  token,
  roles,
  permissions,
  onChanged,
}: RoleAdministrationPanelProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<RoleDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id !== null;

  const permissionsById = useMemo(
    () => new Map(permissions.map((permission) => [permission.id, permission])),
    [permissions],
  );
  const permissionsByCode = useMemo(
    () => new Map(permissions.map((permission) => [permission.code, permission])),
    [permissions],
  );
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
    (isEditing || /^\d+$/.test(draft.code.trim())) &&
    draft.name.trim().length > 0 &&
    draft.permissionIds.length > 0;

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  function addPermission(permissionId: number, selected: Set<number>) {
    const permission = permissionsById.get(permissionId);
    if (!permission || selected.has(permissionId)) return;
    permission.requiredPermissionCodes.forEach((code) => {
      const required = permissionsByCode.get(code);
      if (required) addPermission(required.id, selected);
    });
    selected.add(permissionId);
  }

  function removeInvalidDependents(selected: Set<number>) {
    let changed = true;
    while (changed) {
      changed = false;
      for (const permissionId of [...selected]) {
        const permission = permissionsById.get(permissionId);
        if (!permission) continue;
        const missingRequirement = permission.requiredPermissionCodes.some((code) => {
          const required = permissionsByCode.get(code);
          return required ? !selected.has(required.id) : false;
        });
        if (!missingRequirement) continue;
        selected.delete(permissionId);
        changed = true;
      }
    }
  }

  function edit(role: AdministrationRole) {
    if (isSubmitting) return;
    const selected = new Set<number>();
    role.permissionIds.forEach((permissionId) => addPermission(permissionId, selected));
    setError(null);
    setNotice(null);
    setDraft({
      id: role.id,
      code: role.code,
      name: role.name,
      description: role.description ?? '',
      permissionIds: [...selected],
      versionNumber: role.versionNumber,
      isSystemOwnerRole: role.isSystemOwnerRole,
      isActive: role.isActive,
    });
    revealEditor('role-editor-workspace', 'role-code');
  }

  function reset(focusCode = false) {
    if (isSubmitting) return;
    setDraft(emptyDraft);
    setError(null);
    setNotice(null);
    if (focusCode) {
      focusField('role-code');
      revealEditor('role-editor-workspace', 'role-code');
    }
  }

  function togglePermission(permissionId: number) {
    const permission = permissionsById.get(permissionId);
    if (permission?.isAvailable === false && !draft.permissionIds.includes(permissionId)) return;
    setDraft((current) => {
      const selected = new Set(current.permissionIds);
      if (selected.has(permissionId)) {
        selected.delete(permissionId);
        removeInvalidDependents(selected);
      } else {
        addPermission(permissionId, selected);
      }
      return { ...current, permissionIds: [...selected] };
    });
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSubmit || submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      if (draft.id !== null) {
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
      const apiError =
        requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to save role'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, roleFieldIds);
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
      if (draft.id === role.id) setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to change role status')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const selectedRole = roles.find((role) => role.id === draft.id);

  return (
    <div className="admin-resource-editor administration-roles-panel">
      <div>
        <div className="administration-panel-heading">
          <div>
            <h2>{t('{count} roles', { count: roles.length })}</h2>
            <p>{t('Roles can be assigned at salon level or for an authorized branch.')}</p>
          </div>
          <ActionButton
            disabled={isSubmitting}
            onClick={() => reset(true)}
            type="button"
            variant="primary"
          >
            {t('New Role')}
          </ActionButton>
        </div>
        <IndexTable
          ariaLabel={t('Permission roles')}
          className="admin-resource-editor__index"
          columns="minmax(180px, 1fr) 140px"
          empty={t('No roles found.')}
          headers={[t('Role'), t('Status')]}
        >
          {roles.map((role) => (
            <IndexRow
              className={draft.id === role.id ? 'is-selected' : ''}
              key={role.id}
              onClick={() => edit(role)}
            >
              <IndexCell>
                <strong>{role.name}</strong>
                <small>
                  {t('{code} · {count} permissions', {
                    code: role.code,
                    count: role.permissionIds.length,
                  })}
                </small>
                <small>{role.description || t('No description')}</small>
              </IndexCell>
              <IndexCell>
                <StatusBadge
                  tone={role.isSystemOwnerRole ? 'info' : role.isActive ? 'success' : 'neutral'}
                >
                  {t(
                    role.isSystemOwnerRole
                      ? 'Protected owner role'
                      : role.isActive
                        ? 'Active'
                        : 'Inactive',
                  )}
                </StatusBadge>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>
      </div>

      <form className="admin-resource-editor__workspace" id="role-editor-workspace" onSubmit={submit}>
        <FormCard
          title={
            draft.isSystemOwnerRole
              ? t('Protected OWNER role')
              : isEditing
                ? draft.name
                : t('New access role')
          }
          description={t(
            isEditing
              ? 'Role details and permission assignments.'
              : 'Create a reusable access role.',
          )}
        >
          {draft.isSystemOwnerRole && (
            <InlineAlert
              title={t('Protected system role')}
              message={t(
                'The OWNER role is synchronized with the permission catalog and cannot be edited or deactivated here.',
              )}
              tone="info"
            />
          )}
          {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
          {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

          <fieldset disabled={isSubmitting || draft.isSystemOwnerRole}>
            <div className="administration-form__grid">
              <Field htmlFor="role-code" label={t('Role code')} error={fieldError('code')}>
                <TextInput
                  disabled={isEditing}
                  id="role-code"
                  inputMode="numeric"
                  maxLength={80}
                  pattern="[0-9]+"
                  required
                  value={draft.code}
                  onChange={(event) => setDraft({ ...draft, code: digitsOnly(event.target.value) })}
                />
              </Field>
              <Field htmlFor="role-name" label={t('Role name')} error={fieldError('name')}>
                <TextInput
                  id="role-name"
                  maxLength={120}
                  required
                  value={draft.name}
                  onChange={(event) => setDraft({ ...draft, name: event.target.value })}
                />
              </Field>
            </div>
            <Field htmlFor="role-description" label={t('Description')} optional>
              <TextAreaInput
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
                      <InputControl
                        checked={draft.permissionIds.includes(permission.id)}
                        disabled={permission.isAvailable === false &&
                          !draft.permissionIds.includes(permission.id)}
                        onChange={() => togglePermission(permission.id)}
                        type="checkbox"
                      />
                      <span>
                        <strong>{t(permission.name)}</strong>
                        <small>{permission.code}</small>
                        {permission.isAvailable === false && (
                          <small>{t('Module disabled for this branch')}</small>
                        )}
                      </span>
                    </label>
                  ))}
                </fieldset>
              ))}
            </div>
          </fieldset>
        </FormCard>

        <SaveBar
          message={t(
            isEditing
              ? 'Save role and permission changes.'
              : 'Create the role with selected permissions.',
          )}
          primaryAction={
            !draft.isSystemOwnerRole ? (
              <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
                {t(isEditing ? 'Save role' : 'Create role')}
              </ActionButton>
            ) : (
              <span />
            )
          }
          secondaryActions={
            isEditing ? (
              <>
                <ActionButton
                  disabled={isSubmitting}
                  onClick={() => reset()}
                  type="button"
                  variant="secondary"
                >
                  {t('Close')}
                </ActionButton>
                {selectedRole && !selectedRole.isSystemOwnerRole && (
                  <ActionButton
                    disabled={
                      isSubmitting ||
                      (!selectedRole.isActive && selectedRole.permissionIds.length === 0)
                    }
                    onClick={() => void toggleStatus(selectedRole)}
                    type="button"
                    variant="ghost"
                  >
                    {t(selectedRole.isActive ? 'Deactivate' : 'Activate')}
                  </ActionButton>
                )}
              </>
            ) : undefined
          }
        />
      </form>
    </div>
  );
}
