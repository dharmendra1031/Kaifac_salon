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
import { normalizePhoneInput, phoneLengthError, type PhoneRules } from '../../shared/phone';
import { revealEditor } from '../../shared/revealEditor';
import { SearchableSelect } from '../../shared/SearchableSelect';
import {
  Field,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import {
  changeAdministrationUserStatus,
  createAdministrationUser,
  updateAdministrationUser,
} from './administrationApi';
import type {
  AdministrationBranch,
  AdministrationEmployeeOption,
  AdministrationRole,
  AdministrationUser,
  AdministrationUserRoleInput,
} from './administrationTypes';

interface UserAdministrationPanelProps {
  token: string;
  users: AdministrationUser[];
  employees: AdministrationEmployeeOption[];
  branches: AdministrationBranch[];
  roles: AdministrationRole[];
  canManage: boolean;
  onChanged: () => void;
  phoneRules: PhoneRules;
}

interface RoleAssignmentDraft extends AdministrationUserRoleInput {
  key: string;
}

interface UserDraft {
  id: number | null;
  employeeId: number | null;
  fullName: string;
  avatarUrl: string;
  email: string;
  phone: string;
  userType: string;
  password: string;
  newPassword: string;
  selectedBranchIds: number[];
  defaultBranchId: number | null;
  roleAssignments: RoleAssignmentDraft[];
  versionNumber: number;
  isProtected: boolean;
}

const emptyDraft: UserDraft = {
  id: null,
  employeeId: null,
  fullName: '',
  avatarUrl: '',
  email: '',
  phone: '',
  userType: 'RECEPTIONIST',
  password: '',
  newPassword: '',
  selectedBranchIds: [],
  defaultBranchId: null,
  roleAssignments: [],
  versionNumber: 0,
  isProtected: false,
};

const userFieldIds = {
  fullName: 'admin-user-name',
  userType: 'admin-user-type',
  employeeId: 'admin-user-employee',
  email: 'admin-user-email',
  phone: 'admin-user-phone',
  password: 'admin-user-password',
  newPassword: 'admin-user-new-password',
  branches: 'admin-user-branch-access',
  roles: 'admin-user-role-section',
} satisfies Record<string, string>;

function uniqueKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }

  return `${Date.now()}-${Math.random().toString(36).slice(2)}`;
}

function assignmentKey(
  roleId: number,
  scopeType: string,
  branchId?: number | null,
) {
  return `${roleId}|${scopeType}|${branchId ?? ''}|${uniqueKey()}`;
}

function userTypeLabel(value: string): string {
  switch (value.toUpperCase()) {
    case 'ADMIN':
      return 'Admin';

    case 'BRANCH_MANAGER':
      return 'Branch manager';

    case 'RECEPTIONIST':
      return 'Receptionist';

    case 'EMPLOYEE':
      return 'Employee';

    default:
      return value.replaceAll('_', ' ');
  }
}

export function UserAdministrationPanel({
  token,
  users,
  employees,
  branches,
  roles,
  canManage,
  onChanged,
  phoneRules,
}: UserAdministrationPanelProps) {
  const { t } = useLocale();

  const [draft, setDraft] = useState<UserDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);

  const [clientFieldError, setClientFieldError] = useState<{
    fieldName: string;
    message: string;
  } | null>(null);

  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const submitLock = useRef(false);

  const isEditing = draft.id !== null;

  const selectedEmployee =
    employees.find((employee) => employee.id === draft.employeeId) ?? null;

  const assignableBranches = useMemo(() => {
    const activeBranches = branches.filter((branch) => branch.isActive);

    if (!selectedEmployee) {
      return activeBranches;
    }

    const employeeBranchIds = new Set(selectedEmployee.branchIds);

    return activeBranches.filter((branch) =>
      employeeBranchIds.has(branch.id),
    );
  }, [branches, selectedEmployee]);

  const assignableRoles = useMemo(
    () =>
      roles.filter(
        (role) => role.isActive && !role.isSystemOwnerRole,
      ),
    [roles],
  );

  const assignableBranchIds = useMemo(
    () => new Set(assignableBranches.map((branch) => branch.id)),
    [assignableBranches],
  );

  const assignableRoleIds = useMemo(
    () => new Set(assignableRoles.map((role) => role.id)),
    [assignableRoles],
  );

  const linkableEmployees = useMemo(
    () =>
      employees.filter(
        (employee) =>
          (employee.isActive || employee.id === draft.employeeId) &&
          (employee.linkedUserId == null ||
            employee.linkedUserId === draft.id),
      ),
    [draft.employeeId, draft.id, employees],
  );

  const hasMultipleSelectedBranches =
    draft.selectedBranchIds.length > 1;

  const duplicateRoleAssignment = useMemo(() => {
    const keys = draft.roleAssignments.map(
      (assignment) =>
        `${assignment.roleId}|${assignment.scopeType}|${assignment.branchId ?? ''
        }`,
    );

    return new Set(keys).size !== keys.length;
  }, [draft.roleAssignments]);

  const hasInvalidRoleAssignment = draft.roleAssignments.some(
    (assignment) =>
      !assignableRoleIds.has(assignment.roleId) ||
      (assignment.scopeType === 'BRANCH' &&
        (!assignment.branchId ||
          !draft.selectedBranchIds.includes(assignment.branchId))),
  );

  const hasSalonRole = draft.roleAssignments.some(
    (assignment) => assignment.scopeType === 'SALON',
  );

  const coveredBranchIds = new Set(
    draft.roleAssignments
      .filter(
        (assignment) =>
          assignment.scopeType === 'BRANCH' &&
          assignment.branchId !== null,
      )
      .map((assignment) => assignment.branchId as number),
  );

  const uncoveredBranchIds = hasSalonRole
    ? []
    : draft.selectedBranchIds.filter(
      (branchId) => !coveredBranchIds.has(branchId),
    );

  const uncoveredBranchNames = uncoveredBranchIds
    .map(
      (branchId) =>
        branches.find((branch) => branch.id === branchId)?.name,
    )
    .filter((name): name is string => Boolean(name));

  const phoneError = phoneLengthError(
    draft.phone.trim(),
    phoneRules,
  );

  function fieldError(fieldName: string): string | undefined {
    if (clientFieldError?.fieldName === fieldName) {
      return clientFieldError.message;
    }

    const message = getFieldError(
      error?.fieldErrors ?? {},
      fieldName,
    );

    return message ? t(message) : undefined;
  }

  function clearClientError() {
    setClientFieldError(null);
  }

  function reset(focusName = false) {
    if (isSubmitting) {
      return;
    }

    setDraft(emptyDraft);
    setError(null);
    setClientFieldError(null);
    setNotice(null);

    if (focusName) {
      focusField('admin-user-name');
      revealEditor(
        'user-editor-workspace',
        'admin-user-name',
      );
    }
  }

  function edit(user: AdministrationUser) {
    if (isSubmitting) {
      return;
    }

    const employee =
      employees.find((item) => item.id === user.employeeId) ??
      null;

    const employeeBranchIds = employee
      ? new Set(employee.branchIds)
      : null;

    const activeBranchIds = new Set(
      branches
        .filter((branch) => branch.isActive)
        .map((branch) => branch.id),
    );

    const availableBranches = user.branches.filter(
      (branch) =>
        activeBranchIds.has(branch.branchId) &&
        (!employeeBranchIds ||
          employeeBranchIds.has(branch.branchId)) &&
        (!user.isActive || branch.isActive),
    );

    const availableBranchIds = new Set(
      availableBranches.map((branch) => branch.branchId),
    );

    const defaultBranchId =
      availableBranches.find((branch) => branch.isDefault)
        ?.branchId ??
      availableBranches[0]?.branchId ??
      null;

    const availableRoles = user.roles.filter(
      (assignment) =>
        assignableRoleIds.has(assignment.roleId) &&
        (!user.isActive || assignment.isActive) &&
        (assignment.scopeType === 'SALON' ||
          (assignment.branchId != null &&
            availableBranchIds.has(assignment.branchId))),
    );

    setError(null);
    setClientFieldError(null);
    setNotice(null);

    setDraft({
      id: user.id,
      employeeId: user.employeeId ?? null,
      fullName: user.fullName,
      avatarUrl: user.avatarUrl ?? '',
      email: user.email ?? '',
      phone: user.phone ?? '',
      userType: user.userType,
      password: '',
      newPassword: '',

      selectedBranchIds: availableBranches.map(
        (branch) => branch.branchId,
      ),

      defaultBranchId,

      roleAssignments: availableRoles.map((assignment) => ({
        key: assignmentKey(
          assignment.roleId,
          assignment.scopeType,
          assignment.branchId,
        ),

        roleId: assignment.roleId,
        scopeType: assignment.scopeType,
        branchId: assignment.branchId ?? null,
      })),

      versionNumber: user.versionNumber,

      isProtected:
        user.isCurrentUser ||
        user.userType.toUpperCase() === 'OWNER',
    });

    revealEditor(
      'user-editor-workspace',
      'admin-user-name',
    );
  }

  function selectEmployee(rawEmployeeId: string) {
    const employeeId = rawEmployeeId
      ? Number(rawEmployeeId)
      : null;

    const employee =
      employees.find((item) => item.id === employeeId) ??
      null;

    setDraft((current) => {
      if (!employee) {
        return {
          ...current,
          employeeId: null,
        };
      }

      const allowedBranchIds = new Set(
        employee.branchIds,
      );

      const activeEmployeeBranchIds = branches
        .filter(
          (branch) =>
            branch.isActive &&
            allowedBranchIds.has(branch.id),
        )
        .map((branch) => branch.id);

      const keptBranchIds =
        current.selectedBranchIds.filter((branchId) =>
          activeEmployeeBranchIds.includes(branchId),
        );

      const selectedBranchIds =
        keptBranchIds.length > 0
          ? keptBranchIds
          : activeEmployeeBranchIds;

      const defaultBranchId =
        current.defaultBranchId &&
          selectedBranchIds.includes(
            current.defaultBranchId,
          )
          ? current.defaultBranchId
          : selectedBranchIds[0] ?? null;

      const roleAssignments =
        current.roleAssignments.filter(
          (assignment) =>
            assignment.scopeType === 'SALON' ||
            (assignment.branchId != null &&
              selectedBranchIds.includes(
                assignment.branchId,
              )),
        );

      return {
        ...current,

        employeeId: employee.id,

        fullName: current.fullName.trim()
          ? current.fullName
          : employee.name,

        email: current.email.trim()
          ? current.email
          : employee.email ?? '',

        phone: current.phone.trim()
          ? current.phone
          : employee.phone ?? '',

        selectedBranchIds,
        defaultBranchId,
        roleAssignments,
      };
    });

    setError(null);
    setClientFieldError(null);
  }

  function toggleBranch(branchId: number) {
    setClientFieldError(null);

    setDraft((current) => {
      const selected =
        current.selectedBranchIds.includes(branchId);

      const nextIds = selected
        ? current.selectedBranchIds.filter(
          (id) => id !== branchId,
        )
        : [...current.selectedBranchIds, branchId];

      const defaultBranchId =
        nextIds.length === 1
          ? nextIds[0] ?? null
          : selected &&
            current.defaultBranchId === branchId
            ? nextIds[0] ?? null
            : current.defaultBranchId ?? branchId;

      const roleAssignments = selected
        ? current.roleAssignments.filter(
          (assignment) =>
            assignment.scopeType !== 'BRANCH' ||
            assignment.branchId !== branchId,
        )
        : current.roleAssignments;

      return {
        ...current,
        selectedBranchIds: nextIds,
        defaultBranchId,
        roleAssignments,
      };
    });
  }

  function addRoleAssignment() {
    setClientFieldError(null);

    const firstRole = assignableRoles[0];

    if (!firstRole) {
      return;
    }

    setDraft((current) => {
      const hasExistingSalonRole =
        current.roleAssignments.some(
          (assignment) =>
            assignment.scopeType === 'SALON',
        );

      const coveredBranches = new Set(
        current.roleAssignments
          .filter(
            (assignment) =>
              assignment.scopeType === 'BRANCH' &&
              assignment.branchId !== null,
          )
          .map(
            (assignment) =>
              assignment.branchId as number,
          ),
      );

      const branchId =
        (!hasExistingSalonRole &&
          current.selectedBranchIds.find(
            (id) => !coveredBranches.has(id),
          )) ??
        current.defaultBranchId ??
        current.selectedBranchIds[0];

      if (!branchId) {
        return current;
      }

      return {
        ...current,

        roleAssignments: [
          ...current.roleAssignments,

          {
            key: assignmentKey(
              firstRole.id,
              'BRANCH',
              branchId,
            ),

            roleId: firstRole.id,
            scopeType: 'BRANCH',
            branchId,
          },
        ],
      };
    });
  }

  function updateRoleAssignment(
    key: string,
    change: Partial<RoleAssignmentDraft>,
  ) {
    setClientFieldError(null);

    setDraft((current) => ({
      ...current,

      roleAssignments: current.roleAssignments.map(
        (assignment) => {
          if (assignment.key !== key) {
            return assignment;
          }

          const next = {
            ...assignment,
            ...change,
          };

          if (next.scopeType === 'SALON') {
            next.branchId = null;
          }

          if (
            next.scopeType === 'BRANCH' &&
            !next.branchId
          ) {
            next.branchId =
              current.defaultBranchId ??
              current.selectedBranchIds[0] ??
              null;
          }

          return next;
        },
      ),
    }));
  }

  function removeRoleAssignment(key: string) {
    setClientFieldError(null);

    setDraft((current) => ({
      ...current,

      roleAssignments:
        current.roleAssignments.filter(
          (assignment) => assignment.key !== key,
        ),
    }));
  }

  function validateUserDraft():
    | {
      fieldId: string;
      fieldName: string;
      message: string;
    }
    | null {
    if (!draft.fullName.trim()) {
      return {
        fieldId: 'admin-user-name',
        fieldName: 'fullName',
        message: t('Full name is required.'),
      };
    }

    if (
      !draft.email.trim() &&
      !draft.phone.trim()
    ) {
      return {
        fieldId: 'admin-user-email',
        fieldName: 'email',
        message: t(
          'Enter an email address or phone number.',
        ),
      };
    }

    if (phoneError) {
      return {
        fieldId: 'admin-user-phone',
        fieldName: 'phone',
        message: t(phoneError),
      };
    }

    if (
      !isEditing &&
      draft.password.length < 10
    ) {
      return {
        fieldId: 'admin-user-password',
        fieldName: 'password',
        message: t(
          'Temporary password must contain at least 10 characters.',
        ),
      };
    }

    if (
      isEditing &&
      draft.newPassword.length > 0 &&
      draft.newPassword.length < 10
    ) {
      return {
        fieldId: 'admin-user-new-password',
        fieldName: 'newPassword',
        message: t(
          'New password must contain at least 10 characters.',
        ),
      };
    }

    if (draft.selectedBranchIds.length === 0) {
      return {
        fieldId: 'admin-user-branch-access',
        fieldName: 'branches',
        message: t(
          'Select at least one branch.',
        ),
      };
    }

    if (
      !draft.selectedBranchIds.every(
        (branchId) =>
          assignableBranchIds.has(branchId),
      )
    ) {
      return {
        fieldId: 'admin-user-branch-access',
        fieldName: 'branches',
        message: t(
          'Remove branch access that is not available for the selected employee.',
        ),
      };
    }

    if (
      draft.defaultBranchId === null ||
      !draft.selectedBranchIds.includes(
        draft.defaultBranchId,
      )
    ) {
      return {
        fieldId: 'admin-user-branch-access',
        fieldName: 'branches',
        message: t(
          'Select one default branch.',
        ),
      };
    }

    if (
      draft.roleAssignments.length === 0
    ) {
      return {
        fieldId: 'admin-user-role-section',
        fieldName: 'roles',
        message: t(
          'Assign at least one role.',
        ),
      };
    }

    if (uncoveredBranchIds.length > 0) {
      const missingNames = uncoveredBranchIds
        .map(
          (id) =>
            branches.find(
              (branch) => branch.id === id,
            )?.name,
        )
        .filter(
          (name): name is string =>
            Boolean(name),
        )
        .join(', ');

      return {
        fieldId: 'admin-user-role-section',
        fieldName: 'roles',

        message:
          uncoveredBranchIds.length === 1
            ? t(
              'Select a role for {branch} before creating this user.',
              {
                branch: missingNames,
              },
            )
            : t(
              'Select roles for these branches before creating this user: {branches}.',
              {
                branches: missingNames,
              },
            ),
      };
    }

    if (duplicateRoleAssignment) {
      return {
        fieldId: 'admin-user-role-section',
        fieldName: 'roles',

        message: t(
          'The same role and branch scope cannot be assigned more than once.',
        ),
      };
    }

    if (hasInvalidRoleAssignment) {
      return {
        fieldId: 'admin-user-role-section',
        fieldName: 'roles',

        message: t(
          'Each branch role must belong to one of the selected branches.',
        ),
      };
    }

    return null;
  }

  async function submit(
    event: FormEvent<HTMLFormElement>,
  ) {
    event.preventDefault();

    if (submitLock.current) {
      return;
    }

    const clientError =
      validateUserDraft();

    if (clientError) {
      setError(null);

      setClientFieldError({
        fieldName: clientError.fieldName,
        message: clientError.message,
      });

      focusField(clientError.fieldId);

      return;
    }

    setClientFieldError(null);

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    const payload = {
      fullName: draft.fullName.trim(),

      avatarUrl:
        draft.avatarUrl.trim() || null,

      email:
        draft.email.trim() || null,

      phone:
        draft.phone.trim() || null,

      userType: draft.userType,

      employeeId: draft.employeeId,

      password: draft.password,

      newPassword:
        draft.newPassword.trim() || null,

      branches:
        draft.selectedBranchIds.map(
          (branchId) => ({
            branchId,

            isDefault:
              branchId ===
              draft.defaultBranchId,
          }),
        ),

      roles:
        draft.roleAssignments.map(
          ({
            roleId,
            scopeType,
            branchId,
          }) => ({
            roleId,
            scopeType,

            branchId:
              scopeType === 'BRANCH'
                ? branchId
                : null,
          }),
        ),

      versionNumber:
        draft.versionNumber,
    };

    try {
      if (draft.id !== null) {
        await updateAdministrationUser(
          token,
          draft.id,
          payload,
        );

        setNotice(
          t(
            'User profile, branches and role scopes updated.',
          ),
        );
      } else {
        await createAdministrationUser(
          token,
          payload,
        );

        setNotice(
          t(
            'User created with secure branch and role assignments.',
          ),
        );
      }

      setDraft(emptyDraft);

      onChanged();
    } catch (requestError) {
      const apiError =
        requestError instanceof ApiError
          ? requestError
          : new ApiError(
            0,
            t('Unable to save user'),
          );

      setError(apiError);

      focusFirstErrorField(
        apiError.fieldErrors,
        userFieldIds,
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(
    user: AdministrationUser,
  ) {
    if (
      submitLock.current ||
      user.isCurrentUser ||
      user.userType.toUpperCase() === 'OWNER'
    ) {
      return;
    }

    const action = t(
      user.isActive
        ? 'Deactivate'
        : 'Activate',
    );

    if (
      !window.confirm(
        t('{action} {name}?', {
          action,
          name: user.fullName,
        }),
      )
    ) {
      return;
    }

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setClientFieldError(null);
    setNotice(null);

    try {
      await changeAdministrationUserStatus(
        token,
        user,
      );

      setNotice(
        t(
          user.isActive
            ? 'User deactivated.'
            : 'User activated.',
        ),
      );

      if (draft.id === user.id) {
        setDraft(emptyDraft);
      }

      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(
            0,
            t(
              'Unable to change user status',
            ),
          ),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="admin-resource-editor administration-users-panel">
      <div>
        <div className="administration-panel-heading">
          <div>
            <h2>
              {t('{count} users', {
                count: users.length,
              })}
            </h2>

            <p>
              {t(
                'Each staff account needs branch access and at least one role.',
              )}
            </p>
          </div>

          {canManage && (
            <ActionButton
              disabled={isSubmitting}
              onClick={() => reset(true)}
              type="button"
              variant="primary"
            >
              {t('New User')}
            </ActionButton>
          )}
        </div>

        <IndexTable
          ariaLabel={t(
            'User access directory',
          )}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 92px"
          empty={t('No users found.')}
          headers={[
            t('User'),
            t('Status'),
          ]}
        >
          {users.map((user) => {
            const roleCount =
              user.isActive
                ? user.roles.filter(
                  (role) => role.isActive,
                ).length
                : user.roles.length;

            const visibleBranches =
              user.isActive
                ? user.branches.filter(
                  (branch) => branch.isActive,
                )
                : user.branches;

            const linkedEmployee =
              employees.find(
                (employee) =>
                  employee.id ===
                  user.employeeId,
              );

            return (
              <IndexRow
                className={
                  draft.id === user.id
                    ? 'is-selected'
                    : ''
                }
                key={user.id}
                onClick={() => edit(user)}
              >
                <IndexCell>
                  <strong>
                    {user.fullName}
                  </strong>

                  <small>
                    {t(
                      userTypeLabel(
                        user.userType,
                      ),
                    )}{' '}
                    ·{' '}
                    {t('{count} roles', {
                      count: roleCount,
                    })}
                  </small>

                  {linkedEmployee && (
                    <small>
                      {t('Employee')} ·{' '}
                      {linkedEmployee.code} ·{' '}
                      {linkedEmployee.name}
                    </small>
                  )}

                  <small>
                    {user.email ||
                      user.phone ||
                      t(
                        'No login identity',
                      )}
                  </small>

                  <small>
                    {visibleBranches
                      .map(
                        (branch) =>
                          branch.branchName,
                      )
                      .join(', ') ||
                      t(
                        'No branch access',
                      )}
                  </small>
                </IndexCell>

                <IndexCell>
                  <StatusBadge
                    tone={
                      user.isActive
                        ? 'success'
                        : 'neutral'
                    }
                  >
                    {t(
                      user.isCurrentUser
                        ? 'Current account'
                        : user.isActive
                          ? 'Active'
                          : 'Inactive',
                    )}
                  </StatusBadge>
                </IndexCell>
              </IndexRow>
            );
          })}
        </IndexTable>
      </div>

      <form
        autoComplete="off"
        className="admin-resource-editor__workspace"
        id="user-editor-workspace"
        noValidate
        onSubmit={submit}
      >
        <FormCard
          title={
            isEditing
              ? draft.fullName ||
              t('User account')
              : t(
                'New secure account',
              )
          }
          description={t(
            isEditing
              ? 'User details'
              : 'Create staff user',
          )}
        >
          {draft.isProtected && (
            <InlineAlert
              title={t(
                'Protected account',
              )}
              message={t(
                'The current user and OWNER account cannot be edited or deactivated from staff administration.',
              )}
              tone="info"
            />
          )}

          {selectedEmployee &&
            !selectedEmployee.isActive && (
              <InlineAlert
                title={t(
                  'Linked employee is inactive',
                )}
                message={t(
                  'Unlink this employee or reactivate the employee before saving this account.',
                )}
              />
            )}

          {duplicateRoleAssignment && (
            <InlineAlert
              title={t(
                'Duplicate role assignment',
              )}
              message={t(
                'The same role and scope can only be assigned once.',
              )}
            />
          )}

          {hasInvalidRoleAssignment && (
            <InlineAlert
              title={t(
                'Invalid role assignment',
              )}
              message={t(
                'Each branch-scoped role must use one of the selected active branches.',
              )}
            />
          )}

          {uncoveredBranchNames.length >
            0 && (
              <InlineAlert
                title={t(
                  uncoveredBranchNames.length ===
                    1
                    ? 'Role required for selected branch'
                    : 'Roles required for selected branches',
                )}
                message={
                  uncoveredBranchNames.length ===
                    1
                    ? t(
                      'Select a role for {branch} before creating this user.',
                      {
                        branch:
                          uncoveredBranchNames[0] ??
                          '',
                      },
                    )
                    : t(
                      'Select roles for these branches before creating this user: {branches}.',
                      {
                        branches:
                          uncoveredBranchNames.join(
                            ', ',
                          ),
                      },
                    )
                }
              />
            )}

          {error && (
            <InlineAlert
              title={t(error.title)}
              message={t(error.message)}
            />
          )}

          {notice && (
            <InlineAlert
              title={t('Saved')}
              message={notice}
              tone="success"
            />
          )}

          <fieldset
            disabled={
              isSubmitting ||
              draft.isProtected ||
              !canManage
            }
          >
            {canManage && (
              <ImageUploadField
                label={t('User avatar')}
                onChange={(avatarUrl) => {
                  clearClientError();

                  setDraft({
                    ...draft,
                    avatarUrl,
                  });
                }}
                purpose="user"
                token={token}
                value={draft.avatarUrl}
              />
            )}

            <div className="administration-form__grid">
              <Field
                htmlFor="admin-user-name"
                label={t('Full name')}
                error={fieldError(
                  'fullName',
                )}
              >
                <TextInput
                  autoComplete="off"
                  id="admin-user-name"
                  maxLength={160}
                  name="staff-full-name"
                  required
                  value={draft.fullName}
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,
                      fullName:
                        event.target.value,
                    });
                  }}
                />
              </Field>

              <Field
                htmlFor="admin-user-type"
                label={t('Account type')}
                error={fieldError(
                  'userType',
                )}
              >
                <SelectInput
                  id="admin-user-type"
                  value={draft.userType}
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,
                      userType:
                        event.target.value,
                    });
                  }}
                >
                  <option value="ADMIN">
                    {t('Admin')}
                  </option>

                  <option value="BRANCH_MANAGER">
                    {t(
                      'Branch manager',
                    )}
                  </option>

                  <option value="RECEPTIONIST">
                    {t('Receptionist')}
                  </option>

                  <option value="EMPLOYEE">
                    {t('Employee')}
                  </option>
                </SelectInput>
              </Field>

              <Field
                htmlFor="admin-user-employee"
                label={t(
                  'Linked employee',
                )}
                optional
                hint={t(
                  'Link this login to an employee profile to keep branch access aligned.',
                )}
                error={fieldError(
                  'employeeId',
                )}
              >
                <SearchableSelect
                  id="admin-user-employee"
                  onChange={selectEmployee}
                  options={linkableEmployees.map(
                    (employee) => ({
                      value: String(
                        employee.id,
                      ),

                      label: `${employee.code
                        } · ${employee.name
                        }${employee.isActive
                          ? ''
                          : ` (${t(
                            'Inactive',
                          )})`
                        }`,
                    }),
                  )}
                  placeholder={t(
                    'No employee link',
                  )}
                  searchPlaceholder={t(
                    'Search employees',
                  )}
                  value={
                    draft.employeeId
                      ? String(
                        draft.employeeId,
                      )
                      : ''
                  }
                />
              </Field>

              <Field
                htmlFor="admin-user-email"
                label={t('Email')}
                hint={t(
                  'Email or phone number is required.',
                )}
                error={fieldError(
                  'email',
                )}
              >
                <TextInput
                  autoComplete="off"
                  id="admin-user-email"
                  name="staff-email"
                  type="email"
                  value={draft.email}
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,
                      email:
                        event.target.value,
                    });
                  }}
                />
              </Field>

              <Field
                htmlFor="admin-user-phone"
                label={t('Phone')}
                hint={t(
                  'Email or phone number is required.',
                )}
                error={
                  fieldError('phone') ??
                  (phoneError
                    ? t(phoneError)
                    : undefined)
                }
              >
                <TextInput
                  autoComplete="off"
                  id="admin-user-phone"
                  inputMode="numeric"
                  maxLength={
                    phoneRules.phoneMaxLength ??
                    30
                  }
                  name="staff-phone"
                  pattern="[0-9]*"
                  type="tel"
                  value={draft.phone}
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,

                      phone:
                        normalizePhoneInput(
                          event.target
                            .value,
                          phoneRules,
                        ),
                    });
                  }}
                />
              </Field>
            </div>

            {!isEditing ? (
              <Field
                htmlFor="admin-user-password"
                label={t(
                  'Temporary password',
                )}
                hint={t(
                  'Use at least 10 characters.',
                )}
                error={fieldError(
                  'password',
                )}
              >
                <TextInput
                  autoComplete="new-password"
                  id="admin-user-password"
                  minLength={10}
                  name="staff-new-password"
                  required
                  type="password"
                  value={draft.password}
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,
                      password:
                        event.target.value,
                    });
                  }}
                />
              </Field>
            ) : (
              <Field
                htmlFor="admin-user-new-password"
                label={t(
                  'New password',
                )}
                optional
                hint={t(
                  'Leave blank to keep the current password.',
                )}
                error={fieldError(
                  'newPassword',
                )}
              >
                <TextInput
                  autoComplete="new-password"
                  id="admin-user-new-password"
                  minLength={10}
                  name="staff-replacement-password"
                  type="password"
                  value={
                    draft.newPassword
                  }
                  onChange={(event) => {
                    clearClientError();

                    setDraft({
                      ...draft,

                      newPassword:
                        event.target.value,
                    });
                  }}
                />
              </Field>
            )}

            <fieldset
              className="administration-fieldset"
              id="admin-user-branch-access"
              tabIndex={-1}
            >
              <legend>
                {t('Branch access')}
              </legend>

              {fieldError('branches') && (
                <InlineAlert
                  title={t(
                    'Branch access required',
                  )}
                  message={
                    fieldError(
                      'branches',
                    ) ?? ''
                  }
                />
              )}

              {selectedEmployee &&
                assignableBranches.length ===
                0 && (
                  <InlineAlert
                    title={t(
                      'Employee has no active branch',
                    )}
                    message={t(
                      'Assign an active branch to the employee before creating login access.',
                    )}
                  />
                )}

              <div className="administration-check-grid">
                {assignableBranches.map(
                  (branch) => {
                    const selected =
                      draft.selectedBranchIds.includes(
                        branch.id,
                      );

                    return (
                      <label
                        className="administration-check"
                        key={branch.id}
                      >
                        <InputControl
                          checked={selected}
                          onChange={() =>
                            toggleBranch(
                              branch.id,
                            )
                          }
                          type="checkbox"
                        />

                        <span>
                          <strong>
                            {branch.name}
                          </strong>

                          <small>
                            {branch.code}
                          </small>
                        </span>

                        {selected &&
                          hasMultipleSelectedBranches && (
                            <InputControl
                              aria-label={t(
                                'Make {name} default',
                                {
                                  name: branch.name,
                                },
                              )}
                              checked={
                                draft.defaultBranchId ===
                                branch.id
                              }
                              name="default-branch"
                              onChange={() => {
                                clearClientError();

                                setDraft({
                                  ...draft,

                                  defaultBranchId:
                                    branch.id,
                                });
                              }}
                              type="radio"
                            />
                          )}
                      </label>
                    );
                  },
                )}
              </div>
            </fieldset>

            <fieldset
              className="administration-fieldset"
              id="admin-user-role-section"
              tabIndex={-1}
            >
              <div className="administration-fieldset__header">
                <legend>
                  {t('Role')}
                </legend>

                {canManage && (
                  <ActionButton
                    disabled={
                      assignableRoles.length ===
                      0 ||
                      draft
                        .selectedBranchIds
                        .length === 0
                    }
                    onClick={
                      addRoleAssignment
                    }
                    type="button"
                    variant="secondary"
                  >
                    {t(
                      draft
                        .roleAssignments
                        .length === 0
                        ? 'Add role'
                        : 'Add another role',
                    )}
                  </ActionButton>
                )}
              </div>

              {fieldError('roles') && (
                <InlineAlert
                  title={t(
                    'Role required',
                  )}
                  message={
                    fieldError(
                      'roles',
                    ) ?? ''
                  }
                />
              )}

              <div className="role-assignment-list">
                {draft.roleAssignments.map(
                  (assignment) => {
                    const showScope =
                      hasMultipleSelectedBranches ||
                      assignment.scopeType ===
                      'SALON' ||
                      draft.userType ===
                      'ADMIN';

                    return (
                      <div
                        className="role-assignment-row"
                        key={
                          assignment.key
                        }
                      >
                        <SearchableSelect
                          id={`admin-user-role-${assignment.key}`}
                          onChange={(
                            value,
                          ) =>
                            updateRoleAssignment(
                              assignment.key,
                              {
                                roleId:
                                  Number(
                                    value,
                                  ),
                              },
                            )
                          }
                          options={assignableRoles.map(
                            (role) => ({
                              value: String(
                                role.id,
                              ),

                              label: `${role.code} · ${role.name}`,
                            }),
                          )}
                          placeholder={t(
                            'Select role',
                          )}
                          searchPlaceholder={t(
                            'Search roles',
                          )}
                          value={String(
                            assignment.roleId,
                          )}
                        />

                        {showScope && (
                          <SelectInput
                            value={
                              assignment.scopeType
                            }
                            onChange={(
                              event,
                            ) =>
                              updateRoleAssignment(
                                assignment.key,
                                {
                                  scopeType:
                                    event
                                      .target
                                      .value as
                                    | 'SALON'
                                    | 'BRANCH',
                                },
                              )
                            }
                          >
                            <option value="BRANCH">
                              {t(
                                'Branch scope',
                              )}
                            </option>

                            <option value="SALON">
                              {t(
                                'Salon scope',
                              )}
                            </option>
                          </SelectInput>
                        )}

                        {assignment.scopeType ===
                          'BRANCH' &&
                          hasMultipleSelectedBranches && (
                            <SelectInput
                              required
                              value={
                                assignment.branchId ??
                                ''
                              }
                              onChange={(
                                event,
                              ) =>
                                updateRoleAssignment(
                                  assignment.key,
                                  {
                                    branchId:
                                      event
                                        .target
                                        .value
                                        ? Number(
                                          event
                                            .target
                                            .value,
                                        )
                                        : null,
                                  },
                                )
                              }
                            >
                              <option value="">
                                {t(
                                  'Select branch',
                                )}
                              </option>

                              {assignableBranches
                                .filter(
                                  (branch) =>
                                    draft.selectedBranchIds.includes(
                                      branch.id,
                                    ),
                                )
                                .map(
                                  (
                                    branch,
                                  ) => (
                                    <option
                                      key={
                                        branch.id
                                      }
                                      value={
                                        branch.id
                                      }
                                    >
                                      {
                                        branch.name
                                      }
                                    </option>
                                  ),
                                )}
                            </SelectInput>
                          )}

                        <ActionButton
                          onClick={() =>
                            removeRoleAssignment(
                              assignment.key,
                            )
                          }
                          type="button"
                          variant="ghost"
                        >
                          {t('Remove')}
                        </ActionButton>
                      </div>
                    );
                  },
                )}

                {draft.roleAssignments
                  .length === 0 && (
                    <p className="administration-empty">
                      {t(
                        'Select a branch, then add a role.',
                      )}
                    </p>
                  )}
              </div>
            </fieldset>
          </fieldset>
        </FormCard>

        {canManage && (
          <SaveBar
            message={t(
              isEditing
                ? 'Save user, branch and role changes.'
                : 'Create the staff account with secure access.',
            )}
            primaryAction={
              !draft.isProtected ? (
                <ActionButton
                  disabled={
                    isSubmitting ||
                    !canManage ||
                    draft.isProtected
                  }
                  isLoading={
                    isSubmitting
                  }
                  type="submit"
                >
                  {t(
                    isEditing
                      ? 'Save user'
                      : 'Create user',
                  )}
                </ActionButton>
              ) : (
                <span />
              )
            }
            secondaryActions={
              isEditing ? (
                <>
                  <ActionButton
                    disabled={
                      isSubmitting
                    }
                    onClick={() =>
                      reset()
                    }
                    type="button"
                    variant="secondary"
                  >
                    {t('Close')}
                  </ActionButton>

                  {!draft.isProtected && (
                    <ActionButton
                      disabled={
                        isSubmitting
                      }
                      onClick={() => {
                        const user =
                          users.find(
                            (item) =>
                              item.id ===
                              draft.id,
                          );

                        if (user) {
                          void toggleStatus(
                            user,
                          );
                        }
                      }}
                      type="button"
                      variant="ghost"
                    >
                      {t(
                        users.find(
                          (item) =>
                            item.id ===
                            draft.id,
                        )?.isActive
                          ? 'Deactivate'
                          : 'Activate',
                      )}
                    </ActionButton>
                  )}
                </>
              ) : undefined
            }
          />
        )}
      </form>
    </div>
  );
}
