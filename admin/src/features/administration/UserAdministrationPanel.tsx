import { type FormEvent, useMemo, useRef, useState } from 'react';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
import {
  changeAdministrationUserStatus,
  createAdministrationUser,
  updateAdministrationUser,
} from './administrationApi';
import type {
  AdministrationBranch,
  AdministrationRole,
  AdministrationUser,
  AdministrationUserRoleInput,
} from './administrationTypes';

interface UserAdministrationPanelProps {
  token: string;
  users: AdministrationUser[];
  branches: AdministrationBranch[];
  roles: AdministrationRole[];
  onChanged: () => void;
}

interface RoleAssignmentDraft extends AdministrationUserRoleInput {
  key: string;
}

interface UserDraft {
  id: string;
  fullName: string;
  email: string;
  phone: string;
  userType: string;
  password: string;
  newPassword: string;
  selectedBranchIds: string[];
  defaultBranchId: string;
  roleAssignments: RoleAssignmentDraft[];
  versionNumber: number;
  isProtected: boolean;
}

const emptyDraft: UserDraft = {
  id: '',
  fullName: '',
  email: '',
  phone: '',
  userType: 'RECEPTIONIST',
  password: '',
  newPassword: '',
  selectedBranchIds: [],
  defaultBranchId: '',
  roleAssignments: [],
  versionNumber: 0,
  isProtected: false,
};

function assignmentKey(roleId: string, scopeType: string, branchId?: string | null) {
  return `${roleId}|${scopeType}|${branchId ?? ''}|${crypto.randomUUID()}`;
}

export function UserAdministrationPanel({
  token,
  users,
  branches,
  roles,
  onChanged,
}: UserAdministrationPanelProps) {
  const [draft, setDraft] = useState<UserDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id.length > 0;

  const assignableBranches = useMemo(
    () => branches.filter((branch) => branch.isActive),
    [branches],
  );
  const assignableRoles = useMemo(
    () => roles.filter((role) => role.isActive && !role.isSystemOwnerRole),
    [roles],
  );

  function reset() {
    setDraft(emptyDraft);
    setError(null);
  }

  function edit(user: AdministrationUser) {
    const activeBranches = user.branches.filter((branch) => branch.isActive);
    setError(null);
    setNotice(null);
    setDraft({
      id: user.id,
      fullName: user.fullName,
      email: user.email ?? '',
      phone: user.phone ?? '',
      userType: user.userType,
      password: '',
      newPassword: '',
      selectedBranchIds: activeBranches.map((branch) => branch.branchId),
      defaultBranchId: activeBranches.find((branch) => branch.isDefault)?.branchId ?? '',
      roleAssignments: user.roles
        .filter((assignment) => assignment.isActive)
        .map((assignment) => ({
          key: assignmentKey(assignment.roleId, assignment.scopeType, assignment.branchId),
          roleId: assignment.roleId,
          scopeType: assignment.scopeType,
          branchId: assignment.branchId ?? null,
        })),
      versionNumber: user.versionNumber,
      isProtected: user.isCurrentUser || user.userType.toUpperCase() === 'OWNER',
    });
  }

  function toggleBranch(branchId: string) {
    setDraft((current) => {
      const selected = current.selectedBranchIds.includes(branchId);
      const nextIds = selected
        ? current.selectedBranchIds.filter((id) => id !== branchId)
        : [...current.selectedBranchIds, branchId];
      const defaultBranchId = selected && current.defaultBranchId === branchId
        ? nextIds[0] ?? ''
        : current.defaultBranchId || branchId;
      const roleAssignments = selected
        ? current.roleAssignments.filter(
            (assignment) => assignment.scopeType !== 'BRANCH' || assignment.branchId !== branchId,
          )
        : current.roleAssignments;
      return { ...current, selectedBranchIds: nextIds, defaultBranchId, roleAssignments };
    });
  }

  function addRoleAssignment() {
    const firstRole = assignableRoles[0];
    if (!firstRole) return;
    setDraft((current) => ({
      ...current,
      roleAssignments: [
        ...current.roleAssignments,
        {
          key: assignmentKey(firstRole.id, 'SALON', null),
          roleId: firstRole.id,
          scopeType: 'SALON',
          branchId: null,
        },
      ],
    }));
  }

  function updateRoleAssignment(key: string, change: Partial<RoleAssignmentDraft>) {
    setDraft((current) => ({
      ...current,
      roleAssignments: current.roleAssignments.map((assignment) => {
        if (assignment.key !== key) return assignment;
        const next = { ...assignment, ...change };
        if (next.scopeType === 'SALON') next.branchId = null;
        if (next.scopeType === 'BRANCH' && !next.branchId) {
          next.branchId = current.defaultBranchId || current.selectedBranchIds[0] || null;
        }
        return next;
      }),
    }));
  }

  function removeRoleAssignment(key: string) {
    setDraft((current) => ({
      ...current,
      roleAssignments: current.roleAssignments.filter((assignment) => assignment.key !== key),
    }));
  }

  const duplicateRoleAssignment = useMemo(() => {
    const keys = draft.roleAssignments.map(
      (assignment) => `${assignment.roleId}|${assignment.scopeType}|${assignment.branchId ?? ''}`,
    );
    return new Set(keys).size !== keys.length;
  }, [draft.roleAssignments]);

  const canSubmit =
    !draft.isProtected &&
    draft.fullName.trim().length > 0 &&
    (draft.email.trim().length > 0 || draft.phone.trim().length > 0) &&
    draft.selectedBranchIds.length > 0 &&
    draft.defaultBranchId.length > 0 &&
    draft.roleAssignments.length > 0 &&
    !duplicateRoleAssignment &&
    (isEditing || draft.password.length >= 10);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSubmit || submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    const payload = {
      fullName: draft.fullName,
      email: draft.email.trim() || null,
      phone: draft.phone.trim() || null,
      userType: draft.userType,
      password: draft.password,
      newPassword: draft.newPassword.trim() || null,
      branches: draft.selectedBranchIds.map((branchId) => ({
        branchId,
        isDefault: branchId === draft.defaultBranchId,
      })),
      roles: draft.roleAssignments.map(({ roleId, scopeType, branchId }) => ({
        roleId,
        scopeType,
        branchId: scopeType === 'BRANCH' ? branchId : null,
      })),
      versionNumber: draft.versionNumber,
    };

    try {
      if (isEditing) {
        await updateAdministrationUser(token, draft.id, payload);
        setNotice('User profile, branches and role scopes updated.');
      } else {
        await createAdministrationUser(token, payload);
        setNotice('User created with secure branch and role assignments.');
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to save user'),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(user: AdministrationUser) {
    if (submitLock.current || user.isCurrentUser || user.userType.toUpperCase() === 'OWNER') return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationUserStatus(token, user);
      setNotice(user.isActive ? 'User deactivated.' : 'User activated.');
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to change user status'),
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
            <span className="eyebrow">User access directory</span>
            <h2>{users.length} users</h2>
            <p>Each staff account requires one default branch and at least one scoped role.</p>
          </div>
          <Button onClick={reset} type="button" variant="ghost">New user</Button>
        </div>

        <div className="administration-list">
          {users.map((user) => (
            <article className="administration-list-item" key={user.id}>
              <div>
                <span className={`status-pill ${user.isActive ? 'is-active' : 'is-inactive'}`}>
                  {user.isCurrentUser ? 'Current account' : user.isActive ? 'Active' : 'Inactive'}
                </span>
                <h3>{user.fullName}</h3>
                <p>{user.userType.replaceAll('_', ' ')} · {user.roles.filter((role) => role.isActive).length} roles</p>
                <small>{user.email || user.phone || 'No login identity'} · {user.branches.filter((branch) => branch.isActive).map((branch) => branch.branchName).join(', ')}</small>
              </div>
              <div className="administration-list-item__actions">
                <Button onClick={() => edit(user)} type="button" variant="secondary">
                  {user.isCurrentUser || user.userType.toUpperCase() === 'OWNER' ? 'View' : 'Edit'}
                </Button>
                {!user.isCurrentUser && user.userType.toUpperCase() !== 'OWNER' && (
                  <Button
                    disabled={isSubmitting}
                    onClick={() => void toggleStatus(user)}
                    type="button"
                    variant="ghost"
                  >
                    {user.isActive ? 'Deactivate' : 'Activate'}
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
            <span className="eyebrow">{isEditing ? 'User details' : 'Create staff user'}</span>
            <h2>{isEditing ? draft.fullName || 'User account' : 'New secure account'}</h2>
          </div>
        </div>

        {draft.isProtected && (
          <InlineAlert
            title="Protected account"
            message="The current user and OWNER account cannot be edited or deactivated from staff administration."
            tone="info"
          />
        )}
        {duplicateRoleAssignment && (
          <InlineAlert
            title="Duplicate role assignment"
            message="The same role and scope can only be assigned once."
          />
        )}
        {error && <InlineAlert title={error.title} message={error.message} />}
        {notice && <InlineAlert title="Saved" message={notice} tone="success" />}

        <form className="administration-form" onSubmit={submit}>
          <div className="administration-form__grid">
            <Field htmlFor="admin-user-name" label="Full name" error={getFieldError(error?.fieldErrors ?? {}, 'fullName')}>
              <TextInput disabled={draft.isProtected} id="admin-user-name" maxLength={160} required value={draft.fullName} onChange={(event) => setDraft({ ...draft, fullName: event.target.value })} />
            </Field>
            <Field htmlFor="admin-user-type" label="User type" error={getFieldError(error?.fieldErrors ?? {}, 'userType')}>
              <span className="select-shell">
                <select disabled={draft.isProtected} id="admin-user-type" value={draft.userType} onChange={(event) => setDraft({ ...draft, userType: event.target.value })}>
                  <option value="ADMIN">Admin</option>
                  <option value="BRANCH_MANAGER">Branch manager</option>
                  <option value="RECEPTIONIST">Receptionist</option>
                  <option value="EMPLOYEE">Employee</option>
                </select>
              </span>
            </Field>
            <Field htmlFor="admin-user-email" label="Email" optional error={getFieldError(error?.fieldErrors ?? {}, 'email')}>
              <TextInput disabled={draft.isProtected} id="admin-user-email" type="email" value={draft.email} onChange={(event) => setDraft({ ...draft, email: event.target.value })} />
            </Field>
            <Field htmlFor="admin-user-phone" label="Phone" optional error={getFieldError(error?.fieldErrors ?? {}, 'phone')}>
              <TextInput disabled={draft.isProtected} id="admin-user-phone" value={draft.phone} onChange={(event) => setDraft({ ...draft, phone: event.target.value })} />
            </Field>
          </div>

          {!isEditing ? (
            <Field htmlFor="admin-user-password" label="Temporary password" hint="Use at least 10 characters." error={getFieldError(error?.fieldErrors ?? {}, 'password')}>
              <TextInput disabled={draft.isProtected} id="admin-user-password" minLength={10} required type="password" value={draft.password} onChange={(event) => setDraft({ ...draft, password: event.target.value })} />
            </Field>
          ) : (
            <Field htmlFor="admin-user-new-password" label="New password" optional hint="Leave blank to keep the current password.">
              <TextInput disabled={draft.isProtected} id="admin-user-new-password" minLength={10} type="password" value={draft.newPassword} onChange={(event) => setDraft({ ...draft, newPassword: event.target.value })} />
            </Field>
          )}

          <fieldset className="administration-fieldset" disabled={draft.isProtected}>
            <legend>Branch access</legend>
            <div className="administration-check-grid">
              {assignableBranches.map((branch) => {
                const selected = draft.selectedBranchIds.includes(branch.id);
                return (
                  <label className="administration-check" key={branch.id}>
                    <input checked={selected} onChange={() => toggleBranch(branch.id)} type="checkbox" />
                    <span><strong>{branch.name}</strong><small>{branch.code}</small></span>
                    {selected && (
                      <input
                        aria-label={`Make ${branch.name} the default branch`}
                        checked={draft.defaultBranchId === branch.id}
                        name="default-branch"
                        onChange={() => setDraft({ ...draft, defaultBranchId: branch.id })}
                        type="radio"
                      />
                    )}
                  </label>
                );
              })}
            </div>
          </fieldset>

          <fieldset className="administration-fieldset" disabled={draft.isProtected}>
            <div className="administration-fieldset__header">
              <legend>Role assignments</legend>
              <Button disabled={assignableRoles.length === 0} onClick={addRoleAssignment} type="button" variant="ghost">Add role</Button>
            </div>
            <div className="role-assignment-list">
              {draft.roleAssignments.map((assignment) => (
                <div className="role-assignment-row" key={assignment.key}>
                  <span className="select-shell">
                    <select value={assignment.roleId} onChange={(event) => updateRoleAssignment(assignment.key, { roleId: event.target.value })}>
                      {assignableRoles.map((role) => <option key={role.id} value={role.id}>{role.name}</option>)}
                    </select>
                  </span>
                  <span className="select-shell">
                    <select value={assignment.scopeType} onChange={(event) => updateRoleAssignment(assignment.key, { scopeType: event.target.value as 'SALON' | 'BRANCH' })}>
                      <option value="SALON">Salon scope</option>
                      <option value="BRANCH">Branch scope</option>
                    </select>
                  </span>
                  {assignment.scopeType === 'BRANCH' && (
                    <span className="select-shell">
                      <select value={assignment.branchId ?? ''} onChange={(event) => updateRoleAssignment(assignment.key, { branchId: event.target.value })}>
                        <option value="">Select branch</option>
                        {assignableBranches.filter((branch) => draft.selectedBranchIds.includes(branch.id)).map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}
                      </select>
                    </span>
                  )}
                  <Button onClick={() => removeRoleAssignment(assignment.key)} type="button" variant="ghost">Remove</Button>
                </div>
              ))}
              {draft.roleAssignments.length === 0 && <p className="administration-empty">Add at least one scoped role.</p>}
            </div>
          </fieldset>

          <div className="administration-form__actions">
            {isEditing && <Button onClick={reset} type="button" variant="ghost">Close</Button>}
            {!draft.isProtected && (
              <Button disabled={!canSubmit} isLoading={isSubmitting} type="submit">
                {isEditing ? 'Save user' : 'Create user'}
              </Button>
            )}
          </div>
        </form>
      </section>
    </div>
  );
}
