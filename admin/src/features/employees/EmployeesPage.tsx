import { type FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  FormCard,
  FormLayout,
  IndexCell,
  IndexRow,
  IndexTable,
  ResourceWorkspaceHeader,
  ResourceWorkspaceTabs,
  SaveBar,
} from '../../shared/AdminSystem';
import { focusField, focusFirstErrorField } from '../../shared/formFocus';
import { SearchableSelect } from '../../shared/SearchableSelect';
import {
  ChoiceInput,
  InlineAlert,
  SelectInput,
  TextInput,
  ToggleInput,
  InputControl,
  ActionButton,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { mediaUrl } from '../../shared/mediaApi';
import { revealEditor } from '../../shared/revealEditor';
import {
  changeAvailabilityStatus,
  changeEmployeeStatus,
  changeShiftStatus,
  createAvailability,
  createEmployee,
  createShift,
  getEmployee,
  getEmployeeAvailability,
  getEmployeeOptions,
  getEmployees,
  getEmployeeShifts,
  updateAvailability,
  updateEmployee,
  updateShift,
} from './employeesApi';
import type {
  EmployeeAvailabilityRule,
  EmployeeDetails,
  EmployeeOptions,
  EmployeeShift,
  EmployeeSummary,
  SaveAvailabilityPayload,
  SaveEmployeePayload,
  SaveShiftPayload,
} from './employeeTypes';
import {
  addDays,
  asApiError,
  dayNames,
  emptyAvailability,
  emptyEmployee,
  emptyShift,
  phoneHint,
  toEmployeeDraft,
  validateMobile,
  type AvailabilityDraft,
  type EmployeeDraft,
  type EmployeeWorkspaceTab,
  type ShiftDraft,
} from './employeePageModel';
import { ReadOnlyEmployeeProfile } from './ReadOnlyEmployeeProfile';

const employeeFieldIds = {
  code: 'employee-code',
  hireDate: 'employee-hire-date',
  nameEnglish: 'employee-name-en',
  nameArabic: 'employee-name-ar',
  mobile: 'employee-mobile',
  email: 'employee-email',
  jobTitleEnglish: 'employee-job-title-en',
  jobTitleArabic: 'employee-job-title-ar',
  target: 'employee-target',
  branches: 'employee-branch-section',
} satisfies Record<string, string>;

const availabilityFieldIds = {
  branchId: 'availability-branch',
  dayOfWeek: 'availability-day',
  startTime: 'availability-start-time',
  endTime: 'availability-end-time',
  effectiveFrom: 'availability-effective-from',
  effectiveTo: 'availability-effective-to',
} satisfies Record<string, string>;

const shiftFieldIds = {
  branchId: 'shift-branch',
  shiftDate: 'shift-date',
  startTime: 'shift-start-time',
  endTime: 'shift-end-time',
  breakMinutes: 'shift-break-minutes',
} satisfies Record<string, string>;

export function EmployeesPage() {
  const { session } = useAuth();
  const { t, locale } = useLocale();
  const token = session?.accessToken;
  const canManage = session?.user.permissions.includes('employees.manage') ?? false;
  const [options, setOptions] = useState<EmployeeOptions | null>(null);
  const [employees, setEmployees] = useState<EmployeeSummary[]>([]);
  const [selected, setSelected] = useState<EmployeeDetails | null>(null);
  const [availability, setAvailability] = useState<EmployeeAvailabilityRule[]>([]);
  const [shifts, setShifts] = useState<EmployeeShift[]>([]);
  const [branchId, setBranchId] = useState('');
  const [search, setSearch] = useState('');
  const [includeInactive, setIncludeInactive] = useState(false);
  const [employeeDraft, setEmployeeDraft] = useState<EmployeeDraft>(emptyEmployee());
  const [availabilityDraft, setAvailabilityDraft] =
    useState<AvailabilityDraft>(emptyAvailability());
  const [shiftDraft, setShiftDraft] = useState<ShiftDraft>(emptyShift());
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [isDetailsLoading, setIsDetailsLoading] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const [workspaceTab, setWorkspaceTab] = useState<EmployeeWorkspaceTab>('profile');
  const [directoryPage, setDirectoryPage] = useState(1);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [actionsOpen, setActionsOpen] = useState(false);
  const [mobileTouched, setMobileTouched] = useState(false);
  const requestSequence = useRef(0);
  const detailRequestSequence = useRef(0);

  useEffect(
    () => () => {
      requestSequence.current += 1;
      detailRequestSequence.current += 1;
    },
    [],
  );

  const loadList = useCallback(async () => {
    if (!token) return;
    const requestId = ++requestSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getEmployees(token, {
        branchId,
        includeInactive,
        search,
      });
      if (requestSequence.current === requestId) setEmployees(result);
    } catch (requestError) {
      if (requestSequence.current === requestId)
        setError(asApiError(requestError, t('Unable to load employees')));
    } finally {
      if (requestSequence.current === requestId) setIsLoading(false);
    }
  }, [branchId, includeInactive, search, t, token]);

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    getEmployeeOptions(token)
      .then((result) => {
        if (!mounted) return;
        setOptions(result);
        //setEmployeeDraft(emptyEmployee(result.todayLocalDate));
        setEmployeeDraft({
          ...emptyEmployee(result.todayLocalDate),
          code: result.nextEmployeeCode,
        });
        setAvailabilityDraft(emptyAvailability(result.todayLocalDate));
        setShiftDraft(emptyShift(result.todayLocalDate));
        window.requestAnimationFrame(() => {
          focusField('employee-name-en');
        });
      })
      .catch(
        (requestError) =>
          mounted && setError(asApiError(requestError, t('Unable to load employee options'))),
      );
    return () => {
      mounted = false;
    };
  }, [t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 250);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  const loadSelected = useCallback(
    async (employeeId: number) => {
      if (!token || !options) return;
      const requestId = ++detailRequestSequence.current;
      setError(null);
      setIsDetailsLoading(true);
      try {
        const details = await getEmployee(token, employeeId);
        const from = options.todayLocalDate;
        const [rules, employeeShifts] = await Promise.all([
          getEmployeeAvailability(token, employeeId),
          getEmployeeShifts(token, {
            employeeId: String(employeeId),
            branchId: '',
            from,
            to: addDays(from, 30),
            includeInactive: true,
          }),
        ]);
        if (detailRequestSequence.current !== requestId) return;
        setSelected(details);
        setWorkspaceTab('profile');
        setAvailability(rules);
        setShifts(employeeShifts);
        setEmployeeDraft(toEmployeeDraft(details));
        setAvailabilityDraft(emptyAvailability(options.todayLocalDate));
        setShiftDraft(emptyShift(options.todayLocalDate));
        revealEditor('employee-editor-workspace', 'employee-code');
      } catch (requestError) {
        if (detailRequestSequence.current === requestId) {
          setError(asApiError(requestError, t('Unable to load employee details')));
        }
      } finally {
        if (detailRequestSequence.current === requestId) setIsDetailsLoading(false);
      }
    },
    [options, t, token],
  );

  const selectedBranchIds = useMemo(
    () => new Set(employeeDraft.branchIds),
    [employeeDraft.branchIds],
  );
  const assignedBranchOptions = useMemo(
    () => (options?.branches ?? []).filter((branch) => selectedBranchIds.has(branch.id)),
    [options?.branches, selectedBranchIds],
  );
  const availabilityEnabledForEmployee = assignedBranchOptions.some(
    (branch) => branch.availabilityEnabled,
  );
  const shiftsEnabledForEmployee = assignedBranchOptions.some((branch) => branch.shiftsEnabled);
  const allServicesSelected = Boolean(
    options?.services.length &&
      options.services.every((service) => Boolean(employeeDraft.skills[service.id])),
  );
  const directoryPageSize = 6;
  const directoryPageCount = Math.max(1, Math.ceil(employees.length / directoryPageSize));
  const visibleEmployees = employees.slice(
    (directoryPage - 1) * directoryPageSize,
    directoryPage * directoryPageSize,
  );
  useEffect(() => {
    setDirectoryPage(1);
  }, [branchId, includeInactive, search]);
  useEffect(() => {
    if (directoryPage > directoryPageCount) setDirectoryPage(directoryPageCount);
  }, [directoryPage, directoryPageCount]);
  const mobileError = useMemo(
    () => validateMobile(employeeDraft.mobile, options),
    [employeeDraft.mobile, options],
  );
  const fieldError = useCallback(
    (name: string) => getFieldError(error?.fieldErrors ?? {}, name),
    [error],
  );
  useEffect(() => {
    if (!error) {
      return;
    }

    const fieldErrors = error.fieldErrors ?? {};

    const hasProfileError = Object.keys(fieldErrors).some(
      (key) => {
        const normalizedKey = key.toLowerCase();

        return (
          normalizedKey !== 'branches' &&
          Object.keys(employeeFieldIds).some(
            (fieldName) =>
              fieldName.toLowerCase() === normalizedKey,
          )
        );
      },
    );

    if (!hasProfileError) {
      return;
    }

    if (workspaceTab !== 'profile') {
      setWorkspaceTab('profile');
      return;
    }

    window.requestAnimationFrame(() => {
      focusFirstErrorField(
        fieldErrors,
        employeeFieldIds,
      );
    });
  }, [error, workspaceTab]);

  const firstFieldError = useCallback(
    (names: string[]) => names.map((name) => fieldError(name)).find(Boolean),
    [fieldError],
  );
  const hasUnsavedEmployeeChanges = useMemo(() => {
    const baseline = selected ? toEmployeeDraft(selected) : emptyEmployee(options?.todayLocalDate);
    return JSON.stringify(employeeDraft) !== JSON.stringify(baseline);
  }, [employeeDraft, options?.todayLocalDate, selected]);
  useEffect(() => {
    if (!hasUnsavedEmployeeChanges) return;
    const warn = (event: BeforeUnloadEvent) => event.preventDefault();
    const guardNavigation = (event: MouseEvent) => {
      const link = event.target instanceof Element ? event.target.closest('a[href]') : null;
      if (
        !(link instanceof HTMLAnchorElement) ||
        link.target === '_blank' ||
        link.href === window.location.href
      )
        return;
      if (window.confirm(t('Discard unsaved employee changes?'))) return;
      event.preventDefault();
      event.stopPropagation();
    };
    window.addEventListener('beforeunload', warn);
    document.addEventListener('click', guardNavigation, true);
    return () => {
      window.removeEventListener('beforeunload', warn);
      document.removeEventListener('click', guardNavigation, true);
    };
  }, [hasUnsavedEmployeeChanges, t]);

  function confirmDiscardEmployeeChanges(): boolean {
    return !hasUnsavedEmployeeChanges || window.confirm(t('Discard unsaved employee changes?'));
  }

  function startNewEmployee() {
    if (!confirmDiscardEmployeeChanges()) return;
    detailRequestSequence.current += 1;
    setIsDetailsLoading(false);
    setSelected(null);
    setWorkspaceTab('profile');
    setAvailability([]);
    setShifts([]);
    //const nextEmployeeCode = employees
    //  .reduce((highest, employee) => {
    //    const numericCode = Number.parseInt(employee.code, 10);

    //    if (!Number.isFinite(numericCode)) {
    //      return highest;
    //    }

    //    return Math.max(highest, numericCode);
    //  }, 0) + 1;
    //setEmployeeDraft(emptyEmployee(options?.todayLocalDate));

    setEmployeeDraft({
      ...emptyEmployee(options?.todayLocalDate),
      code: options?.nextEmployeeCode ?? '',
    });
    setAvailabilityDraft(emptyAvailability(options?.todayLocalDate));
    setShiftDraft(emptyShift(options?.todayLocalDate));
    setNotice('');
    setError(null);

    revealEditor('employee-editor-workspace', 'employee-code');
    setMobileTouched(false);
    focusField('employee-name-en');
  }

  function discardEmployeeChanges() {
    setEmployeeDraft(selected ? toEmployeeDraft(selected) : emptyEmployee(options?.todayLocalDate));
    setNotice('');
    setError(null);
  }

  async function submitEmployee(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    if (!token || !options || isSaving) return;

    setMobileTouched(true);
    setError(null);

    const fieldErrors: Record<string, string[]> = {};

    if (!employeeDraft.code.trim()) {
      fieldErrors.code = [
        t('Employee code is required.'),
      ];
    }

    if (!employeeDraft.nameEnglish.trim()) {
      fieldErrors.nameEnglish = [
        t('English name is required.'),
      ];
    }

    if (!employeeDraft.nameArabic.trim()) {
      fieldErrors.nameArabic = [
        t('Arabic name is required.'),
      ];
    }

    if (!employeeDraft.hireDate) {
      fieldErrors.hireDate = [
        t('Hire date is required.'),
      ];
    }

    if (mobileError) {
      fieldErrors.mobile = [
        t(mobileError),
      ];
    }

    const target = Number(employeeDraft.target);

    if (
      !Number.isSafeInteger(target) ||
      target < 0
    ) {
      fieldErrors.target = [
        t(
          'Employee target must be zero or a positive whole number.',
        ),
      ];
    }

    if (Object.keys(fieldErrors).length > 0) {
      const validationError = new ApiError(
        400,
        t('Check employee details'),
        t(
          'Correct the highlighted fields and try again.',
        ),
        fieldErrors,
      );

      setError(validationError);

      setWorkspaceTab('profile');

      window.requestAnimationFrame(() => {
        focusFirstErrorField(
          validationError.fieldErrors,
          employeeFieldIds,
        );
      });

      return;
    }
    if (workspaceTab === 'profile') {
      setWorkspaceTab('branches');
      return;
    }

    if (
      employeeDraft.branchIds.length === 0 ||
      !employeeDraft.primaryBranchId
    ) {
      const branchError = t(
        'Select at least one branch and one primary branch.',
      );

      const validationError = new ApiError(
        400,
        t('Branch assignment required'),
        branchError,
        {
          branches: [branchError],
        },
      );

      setError(validationError);
      setWorkspaceTab('branches');

      window.requestAnimationFrame(() => {
        document
          .getElementById('employee-branch-section')
          ?.scrollIntoView({
            behavior: 'smooth',
            block: 'center',
          });
      });

      return;
    }


    const payload: SaveEmployeePayload = {
      code: employeeDraft.code.trim(),
      nameEnglish: employeeDraft.nameEnglish.trim(),
      nameArabic: employeeDraft.nameArabic.trim(),
      photoUrl: employeeDraft.photoUrl.trim() || null,
      mobile: employeeDraft.mobile.trim() || null,
      email: employeeDraft.email.trim() || null,
      jobTitleEnglish: employeeDraft.jobTitleEnglish.trim() || null,
      jobTitleArabic: employeeDraft.jobTitleArabic.trim() || null,
      hireDate: employeeDraft.hireDate,
      target,
      isBookable: employeeDraft.isBookable,
      notes: employeeDraft.notes.trim() || null,
      branches: employeeDraft.branchIds.map((id) => ({
        branchId: id,
        isPrimary: id === employeeDraft.primaryBranchId,
      })),
      skills: Object.entries(employeeDraft.skills).map(([serviceId, skill]) => ({
        serviceId: Number(serviceId),
        proficiencyLevel: skill.proficiencyLevel,
        customDurationMinutes: skill.customDurationMinutes
          ? Number(skill.customDurationMinutes)
          : null,
        isBookable: skill.isBookable,
      })),
      ...(employeeDraft.id ? { versionNumber: employeeDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const saved = employeeDraft.id
        ? await updateEmployee(token, employeeDraft.id, payload)
        : await createEmployee(token, payload);
      setNotice(t(employeeDraft.id ? 'Employee updated.' : 'Employee created.'));
      setSelected(saved);
      setEmployeeDraft(toEmployeeDraft(saved));
      await loadList();
      await loadSelected(saved.id);
      if (workspaceTab === 'branches') {
        const savedBranchIds = new Set(
          saved.branches.filter((branch) => branch.isActive).map((branch) => branch.branchId),
        );
        const savedBranchOptions = options.branches.filter((branch) => savedBranchIds.has(branch.id));
        setWorkspaceTab(
          savedBranchOptions.some((branch) => branch.availabilityEnabled)
            ? 'availability'
            : savedBranchOptions.some((branch) => branch.shiftsEnabled)
              ? 'shifts'
              : 'profile',
        );
      }
    }
    //catch (requestError) {
    //  const apiError = asApiError(requestError, t('Unable to save employee'));
    //  setError(apiError);
    //  focusFirstErrorField(apiError.fieldErrors, employeeFieldIds);
    //}
    //finally {
    //  setIsSaving(false);
    //}
     catch (requestError) {
    const apiError = asApiError(
      requestError,
      t('Unable to save employee'),
    );

    setError(apiError);

    const hasBranchError = Boolean(
      getFieldError(
        apiError.fieldErrors ?? {},
        'branches',
      ),
    );

    setWorkspaceTab(
      hasBranchError ? 'branches' : 'profile',
    );

    window.requestAnimationFrame(() => {
      window.requestAnimationFrame(() => {
        focusFirstErrorField(
          apiError.fieldErrors,
          employeeFieldIds,
        );
      });
    });
  } finally {
    setIsSaving(false);
  }
  }

  async function toggleEmployee() {
    if (!token || !selected || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      const saved = await changeEmployeeStatus(token, selected);
      setSelected(saved);
      setEmployeeDraft(toEmployeeDraft(saved));
      setNotice(t(saved.isActive ? 'Employee activated.' : 'Employee deactivated.'));
      await loadList();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change employee status')));
    } finally {
      setIsSaving(false);
    }
  }

  async function submitAvailability(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !selected || isSaving) return;
    const payload: SaveAvailabilityPayload = {
      employeeId: selected.id,
      branchId: availabilityDraft.branchId || null,
      dayOfWeek: availabilityDraft.dayOfWeek,
      startTime: availabilityDraft.startTime,
      endTime: availabilityDraft.endTime,
      effectiveFrom: availabilityDraft.effectiveFrom,
      effectiveTo: availabilityDraft.effectiveTo || null,
      isAvailable: availabilityDraft.isAvailable,
      ...(availabilityDraft.id ? { versionNumber: availabilityDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    try {
      if (availabilityDraft.id) await updateAvailability(token, availabilityDraft.id, payload);
      else await createAvailability(token, payload);
      setAvailability(await getEmployeeAvailability(token, selected.id));
      setAvailabilityDraft(emptyAvailability(options?.todayLocalDate));
      setNotice(t(availabilityDraft.id ? 'Availability updated.' : 'Availability created.'));
    } catch (requestError) {
      const apiError = asApiError(requestError, t('Unable to save availability'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, availabilityFieldIds);
    } finally {
      setIsSaving(false);
    }
  }

  async function toggleAvailability(rule: EmployeeAvailabilityRule) {
    if (!token || !selected || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      await changeAvailabilityStatus(token, rule);
      setAvailability(await getEmployeeAvailability(token, selected.id));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change availability status')));
    } finally {
      setIsSaving(false);
    }
  }

  async function submitShift(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !selected || isSaving) return;
    const payload: SaveShiftPayload = {
      employeeId: selected.id,
      branchId: shiftDraft.branchId ?? 0,
      shiftDate: shiftDraft.shiftDate,
      startTime: shiftDraft.startTime,
      endTime: shiftDraft.endTime,
      breakMinutes: shiftDraft.breakMinutes,
      ...(shiftDraft.id ? { versionNumber: shiftDraft.versionNumber } : {}),
    };
    setIsSaving(true);
    setError(null);
    try {
      if (shiftDraft.id) await updateShift(token, shiftDraft.id, payload);
      else await createShift(token, payload);

      // Backend multi-year future shifts allow karta hai. Save ke baad list ko saved
      // date se anchor karo, warna today + 30 days reload valid future shift ko chhupa deta hai.
      const from = shiftDraft.shiftDate;
      setShifts(
        await getEmployeeShifts(token, {
          employeeId: String(selected.id),
          branchId: '',
          from,
          to: addDays(from, 30),
          includeInactive: true,
        }),
      );
      setShiftDraft(emptyShift(from));
      setNotice(t(shiftDraft.id ? 'Shift updated.' : 'Shift created.'));
    } catch (requestError) {
      const apiError = asApiError(requestError, t('Unable to save shift'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, shiftFieldIds);
    } finally {
      setIsSaving(false);
    }
  }

  async function toggleShift(shift: EmployeeShift) {
    if (!token || !selected || isSaving) return;
    setIsSaving(true);
    setError(null);
    try {
      await changeShiftStatus(token, shift);
      const from = shift.shiftDate;
      setShifts(
        await getEmployeeShifts(token, {
          employeeId: String(selected.id),
          branchId: '',
          from,
          to: addDays(from, 30),
          includeInactive: true,
        }),
      );
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change shift status')));
    } finally {
      setIsSaving(false);
    }
  }

  const nextWorkspaceTab: EmployeeWorkspaceTab | null =
    workspaceTab === 'profile'
      ? 'branches'
      : workspaceTab === 'branches'
        ? availabilityEnabledForEmployee
          ? 'availability'
          : shiftsEnabledForEmployee
            ? 'shifts'
            : null
        : workspaceTab === 'availability' && shiftsEnabledForEmployee
          ? 'shifts'
          : null;

  return (
    <AdminPage
      badge={`${employees.length} ${t('employees')}`}
      breadcrumbs={[t('Employees')]}
      className="employees-page"
      primaryAction={
        canManage ? (
          <ActionButton leadingIcon="user" onClick={startNewEmployee}>
            {t('Add employee')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Manage employee profiles, branches, service skills, availability and shifts.')}
      title={t('Employees')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <FilterBar summary={isLoading ? t('Loading…') : `${employees.length} ${t('employees')}`}>
        <TextInput
          aria-label={t('Search employees')}
          icon="user"
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Search code, name, phone or job title')}
          value={search}
        />
        <div className="employee-directory-filter">
          <ActionButton
            aria-expanded={filtersOpen}
            aria-label={t('Filter employees')}
            onClick={() => setFiltersOpen((open) => !open)}
            variant="secondary"
          >
            ▽
          </ActionButton>
          {filtersOpen && (
            <div className="employee-directory-filter__menu">
              <label>
                {t('Branch')}
                <SearchableSelect
                  id="employee-directory-branch"
                  onChange={setBranchId}
                  options={(options?.branches ?? []).map((branch) => ({
                    value: String(branch.id),
                    label: `${branch.code} · ${branch.name}`,
                  }))}
                  placeholder={t('All accessible branches')}
                  searchPlaceholder={t('Search branches')}
                  value={branchId}
                />
              </label>
              <ChoiceInput
                checked={includeInactive}
                label={t('Include inactive employees')}
                onChange={(event) => setIncludeInactive(event.target.checked)}
              />
            </div>
          )}
        </div>
      </FilterBar>

      <div className="admin-resource-editor">
        <IndexTable
          ariaLabel={t('Employees')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 110px"
          empty={t('No employees match the current filters.')}
          headers={[t('Employee'), t('Status')]}
        >
          {visibleEmployees.map((employee) => (
            <IndexRow
              className={`employee-directory-row ${selected?.id === employee.id ? 'is-selected' : ''}`}
              key={employee.id}
              onClick={() => {
                if (confirmDiscardEmployeeChanges()) void loadSelected(employee.id);
              }}
            >
              <IndexCell>
                <span className="employee-directory-avatar">
                  {employee.photoUrl ? (
                    <img alt="" src={mediaUrl(employee.photoUrl)} />
                  ) : (
                    employee.nameEnglish.slice(0, 1).toUpperCase()
                  )}
                </span>
                <strong>{locale === 'ar' ? employee.nameArabic : employee.nameEnglish}</strong>
                <small>
                  {employee.code} ·{' '}
                  {locale === 'ar'
                    ? employee.jobTitleArabic
                    : employee.jobTitleEnglish || t('No job title')}
                </small>
                <small>
                  {employee.branches
                    .filter((item) => item.isActive)
                    .map((item) => item.branchName)
                    .join(' · ') || t('No branch')}
                </small>
                <small>{t('Target')}: {employee.target}</small>
              </IndexCell>
              <IndexCell>
                <div className="employee-directory-status">
                  <span className={`phase2-status ${employee.isActive ? 'is-active' : ''}`}>
                    {t(employee.isActive ? 'Active' : 'Inactive')}
                  </span>
                  <span aria-hidden="true">›</span>
                </div>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>
        <nav aria-label={t('Employee pages')} className="employee-directory-pagination">
          <ActionButton
            disabled={directoryPage === 1}
            onClick={() => setDirectoryPage((page) => page - 1)}
            variant="secondary"
          >
            ‹
          </ActionButton>
          {Array.from({ length: directoryPageCount }, (_, index) => index + 1).map((page) => (
            <ActionButton
              className={page === directoryPage ? 'is-active' : ''}
              key={page}
              onClick={() => setDirectoryPage(page)}
              variant="secondary"
            >
              {page}
            </ActionButton>
          ))}
          <ActionButton
            disabled={directoryPage === directoryPageCount}
            onClick={() => setDirectoryPage((page) => page + 1)}
            variant="secondary"
          >
            ›
          </ActionButton>
        </nav>

        <div className={`admin-resource-editor__workspace ${isDetailsLoading ? 'is-loading' : ''}`} id="employee-editor-workspace">
          {isDetailsLoading && (
            <div aria-live="polite" className="employee-workspace-loading">
              {t('Loading employee details…')}
            </div>
          )}
          {(canManage || selected) && (
            <>
              <ResourceWorkspaceHeader
                avatar={
                  canManage ? (
                    <ImageUploadField
                      label={t('Employee photo')}
                      onChange={(photoUrl) => setEmployeeDraft((draft) => ({ ...draft, photoUrl }))}
                      purpose="employee"
                      token={token ?? ''}
                      value={employeeDraft.photoUrl}
                    />
                  ) : (
                    <span className="employee-workspace-avatar">
                      {employeeDraft.photoUrl ? (
                        <img alt="" src={mediaUrl(employeeDraft.photoUrl)} />
                      ) : (
                        (employeeDraft.nameEnglish || t('New employee')).slice(0, 1).toUpperCase()
                      )}
                    </span>
                  )
                }
                title={employeeDraft.nameEnglish || t('New employee')}
                subtitle={employeeDraft.jobTitleEnglish || t('Employee profile')}
                meta={
                  selected?.branches.find((branch) => branch.isActive && branch.isPrimary)
                    ?.branchName || t('Branch not assigned')
                }
                actions={
                  selected ? (
                    <div className="employee-header-actions">
                      <ActionButton
                        disabled={!canManage || isSaving}
                        onClick={() => void toggleEmployee()}
                        variant="secondary"
                      >
                        {t(selected.isActive ? 'Active' : 'Inactive')}
                      </ActionButton>
                      <ActionButton
                        aria-expanded={actionsOpen}
                        aria-label={t('More employee actions')}
                        onClick={() => setActionsOpen((open) => !open)}
                        variant="secondary"
                      >
                        ⋮
                      </ActionButton>
                      {actionsOpen && (
                        <div className="employee-header-actions__menu">
                          <ActionButton
                            onClick={() => {
                              setActionsOpen(false);
                              discardEmployeeChanges();
                            }}
                            variant="ghost"
                          >
                            {t('Discard changes')}
                          </ActionButton>
                        </div>
                      )}
                    </div>
                  ) : undefined
                }
              />
              <div hidden>
                {selected && (
                  <div className="employee-header-actions">
                    <ActionButton
                      disabled={!canManage || isSaving}
                      onClick={() => void toggleEmployee()}
                      variant="secondary"
                    >
                      {t(selected.isActive ? 'Active' : 'Inactive')} ⌄
                    </ActionButton>
                    <ActionButton
                      aria-expanded={actionsOpen}
                      aria-label={t('More employee actions')}
                      onClick={() => setActionsOpen((open) => !open)}
                      variant="secondary"
                    >
                      ⋮
                    </ActionButton>
                    {actionsOpen && (
                      <div className="employee-header-actions__menu">
                        <ActionButton
                          onClick={() => {
                            setActionsOpen(false);
                            discardEmployeeChanges();
                          }}
                          variant="ghost"
                        >
                          {t('Discard changes')}
                        </ActionButton>
                      </div>
                    )}
                  </div>
                )}
              </div>
              <ResourceWorkspaceTabs
                active={workspaceTab}
                items={[
                  { id: 'profile', label: t('Profile') },
                  { id: 'branches', label: t('Branches & Skills') },
                  {
                    id: 'availability',
                    label: t('Availability'),
                    disabled: !selected || !availabilityEnabledForEmployee,
                  },
                  {
                    id: 'shifts',
                    label: t('Shifts'),
                    disabled: !selected || !shiftsEnabledForEmployee,
                  },
                ]}
                label={t('Employee workspace')}
                onChange={setWorkspaceTab}
              />
            </>
          )}
          {canManage && (workspaceTab === 'profile' || workspaceTab === 'branches') && (
            <form autoComplete="off" onSubmit={submitEmployee}>
              <FormLayout
                main={
                  <>
                    {workspaceTab === 'profile' && (
                      <FormCard
                        title={t(employeeDraft.id ? 'Edit employee' : 'Add employee')}
                        description={t('Profile and contact information.')}
                      >
                        <div className="phase2-grid">
                          <label className={fieldError('code') ? 'has-error' : ''} htmlFor="employee-code">
                            {t('Employee code')}
                            {/*<InputControl*/}
                            {/*  aria-invalid={Boolean(fieldError('code'))}*/}
                            {/*  id="employee-code"*/}
                            {/*  inputMode="numeric"*/}
                            {/*  pattern="[0-9]+"*/}
                            {/*  required*/}
                            {/*  value={employeeDraft.code}*/}
                            {/*  onChange={(event) =>*/}
                            {/*    setEmployeeDraft((draft) => ({*/}
                            {/*      ...draft,*/}
                            {/*      code: event.target.value.replace(/\D/g, ''),*/}
                            {/*    }))*/}
                            {/*  }*/}
                            {/*/>*/}

                            <InputControl
                              aria-invalid={Boolean(fieldError('code'))}
                              disabled
                              id="employee-code"
                              value={employeeDraft.code}
                            />
                            {fieldError('code') && (
                              <small className="field-error">{t(fieldError('code') ?? '')}</small>
                            )}
                          </label>
                          <label className={fieldError('hireDate') ? 'has-error' : ''} htmlFor="employee-hire-date">
                            {t('Hire date')}
                            <InputControl
                              aria-invalid={Boolean(fieldError('hireDate'))}
                              id="employee-hire-date"
                              required
                              type="date"
                              value={employeeDraft.hireDate}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  hireDate: event.target.value,
                                }))
                              }
                            />
                            {fieldError('hireDate') && (
                              <small className="field-error">
                                {t(fieldError('hireDate') ?? '')}
                              </small>
                            )}
                          </label>
                          <label className={fieldError('nameEnglish') ? 'has-error' : ''} htmlFor="employee-name-en">
                            {t('English name')}
                            {/*<InputControl*/}
                            {/*  aria-invalid={Boolean(fieldError('nameEnglish'))}*/}
                            {/*  id="employee-name-en"*/}
                            {/*  required*/}
                            {/*  value={employeeDraft.nameEnglish}*/}
                            {/*  onChange={(event) =>*/}
                            {/*    setEmployeeDraft((draft) => ({*/}
                            {/*      ...draft,*/}
                            {/*      nameEnglish: event.target.value,*/}
                            {/*    }))*/}
                            {/*  }*/}
                            {/*/>*/}
                            <InputControl
                              aria-invalid={Boolean(fieldError('nameEnglish'))}
                              id="employee-name-en"
                              required
                              value={employeeDraft.nameEnglish}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  nameEnglish: event.target.value,
                                }))
                              }
                              onBlur={() =>
                                setEmployeeDraft((draft) => {
                                  if (
                                    draft.nameArabic.trim() ||
                                    !draft.nameEnglish.trim()
                                  ) {
                                    return draft;
                                  }

                                  return {
                                    ...draft,
                                    nameArabic: draft.nameEnglish.trim(),
                                  };
                                })
                              }
                            />
                            {fieldError('nameEnglish') && (
                              <small className="field-error">
                                {t(fieldError('nameEnglish') ?? '')}
                              </small>
                            )}
                          </label>
                          <label className={fieldError('nameArabic') ? 'has-error' : ''} htmlFor="employee-name-ar">
                            {t('Arabic name')}
                            <InputControl
                              aria-invalid={Boolean(fieldError('nameArabic'))}
                              dir="rtl"
                              id="employee-name-ar"
                              required
                              value={employeeDraft.nameArabic}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  nameArabic: event.target.value,
                                }))
                              }
                            />
                            {fieldError('nameArabic') && (
                              <small className="field-error">
                                {t(fieldError('nameArabic') ?? '')}
                              </small>
                            )}
                          </label>
                          <label className={mobileTouched && mobileError ? 'has-error' : ''} htmlFor="employee-mobile">
                            {t('Mobile')}
                            <div className="employee-phone-input">
                              <span>{options?.phoneCountryCode}</span>
                              <InputControl
                                aria-describedby="employee-mobile-hint"
                                aria-invalid={Boolean(mobileTouched && mobileError)}
                                autoComplete="off"
                                id="employee-mobile"
                                inputMode="numeric"
                                maxLength={options?.phoneMaxLength ?? 30}
                                pattern="[0-9]*"
                                value={employeeDraft.mobile}
                                onBlur={() => setMobileTouched(true)}
                                onChange={(event) =>
                                  setEmployeeDraft((draft) => ({
                                    ...draft,
                                    mobile: event.target.value.replace(/\D/g, ''),
                                  }))
                                }
                              />
                            </div>
                            <small
                              className={mobileTouched && mobileError ? 'field-error' : ''}
                              id="employee-mobile-hint"
                            >
                              {mobileTouched && mobileError ? t(mobileError) : phoneHint(options)}
                            </small>
                          </label>
                          <label className={fieldError('email') ? 'has-error' : ''} htmlFor="employee-email">
                            {t('Email')}
                            <InputControl
                              aria-invalid={Boolean(fieldError('email'))}
                              autoComplete="off"
                              id="employee-email"
                              type="email"
                              value={employeeDraft.email}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  email: event.target.value,
                                }))
                              }
                            />
                            {fieldError('email') && (
                              <small className="field-error">{t(fieldError('email') ?? '')}</small>
                            )}
                          </label>
                          <label htmlFor="employee-job-title-en">
                            {t('English job title')}
                            <InputControl
                              id="employee-job-title-en"
                              value={employeeDraft.jobTitleEnglish}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  jobTitleEnglish: event.target.value,
                                }))
                              }
                              onBlur={() =>
                                setEmployeeDraft((draft) => {
                                  if (
                                    draft.jobTitleArabic.trim() ||
                                    !draft.jobTitleEnglish.trim()
                                  ) {
                                    return draft;
                                  }

                                  return {
                                    ...draft,
                                    jobTitleArabic: draft.jobTitleEnglish.trim(),
                                  };
                                })
                              }
                            />
                          </label>
                          <label htmlFor="employee-job-title-ar">
                            {t('Arabic job title')}
                            <InputControl
                              dir="rtl"
                              id="employee-job-title-ar"
                              value={employeeDraft.jobTitleArabic}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  jobTitleArabic: event.target.value,
                                }))
                              }
                            />
                          </label>
                          <label className={fieldError('target') ? 'has-error' : ''} htmlFor="employee-target">
                            {t('Target')}
                            <InputControl
                              aria-invalid={Boolean(fieldError('target'))}
                              id="employee-target"
                              inputMode="numeric"
                              min={0}
                              step={1}
                              type="number"
                              value={employeeDraft.target}
                              onChange={(event) =>
                                setEmployeeDraft((draft) => ({
                                  ...draft,
                                  target: event.target.value,
                                }))
                              }
                            />
                            {fieldError('target') && (
                              <small className="field-error">{t(fieldError('target') ?? '')}</small>
                            )}
                          </label>
                        </div>
                        <label>
                          {t('Internal notes')}
                          <TextAreaInput
                            rows={3}
                            value={employeeDraft.notes}
                            onChange={(event) =>
                              setEmployeeDraft((draft) => ({
                                ...draft,
                                notes: event.target.value,
                              }))
                            }
                          />
                        </label>
                      </FormCard>
                    )}

                    {workspaceTab === 'branches' && (
                      <>
                        <div
                          id="employee-branch-section"
                          tabIndex={-1}
                        >
                        <FormCard
                          title={t('Branch assignments')}
                          description={t('Select assigned branches and one primary branch.')}
                        >
                          {(fieldError('branches') ||
                            (error?.title === t('Branch assignment required')
                              ? error.message
                              : '')) && (
                            <small className="field-error">
                              {t(fieldError('branches') || error?.message || '')}
                            </small>
                          )}
                          <div className="phase2-choice-grid">
                            {options?.branches
                              .filter((branch) => branch.canManage)
                              .map((branch) => {
                                const checked = selectedBranchIds.has(branch.id);
                                return (
                                  <div className="phase2-choice" key={branch.id}>
                                    <label>
                                      <InputControl
                                        checked={checked}
                                        onChange={(event) =>
                                          setEmployeeDraft((draft) => {
                                            const next = event.target.checked
                                              ? [...draft.branchIds, branch.id]
                                              : draft.branchIds.filter((id) => id !== branch.id);
                                            return {
                                              ...draft,
                                              branchIds: next,
                                              primaryBranchId: event.target.checked
                                                ? (draft.primaryBranchId ?? branch.id)
                                                : draft.primaryBranchId === branch.id
                                                  ? (next[0] ?? null)
                                                  : draft.primaryBranchId,
                                            };
                                          })
                                        }
                                        type="checkbox"
                                      />
                                      {branch.name}
                                    </label>
                                    <label>
                                      <InputControl
                                        checked={employeeDraft.primaryBranchId === branch.id}
                                        disabled={!checked}
                                        name="primaryBranch"
                                        onChange={() =>
                                          setEmployeeDraft((draft) => ({
                                            ...draft,
                                            primaryBranchId: branch.id,
                                          }))
                                        }
                                        type="radio"
                                      />
                                      {t('Primary')}
                                    </label>
                                  </div>
                                );
                              })}
                          </div>
                        </FormCard>
                        </div>
                        <FormCard
                          title={t('Service skills')}
                          description={t('Choose the services this employee can perform.')}
                        >
                          {(options?.services.length ?? 0) > 0 && (
                            <div className="phase2-skill-toolbar">
                              <span>
                                {Object.keys(employeeDraft.skills).length} / {options!.services.length}{' '}
                                {t('selected')}
                              </span>
                              <ActionButton
                                onClick={() =>
                                  setEmployeeDraft((draft) => ({
                                    ...draft,
                                    skills: allServicesSelected
                                      ? {}
                                      : Object.fromEntries(
                                          options!.services.map((service) => [
                                            service.id,
                                            draft.skills[service.id] ?? {
                                              proficiencyLevel: 3,
                                              customDurationMinutes: '',
                                              isBookable: true,
                                            },
                                          ]),
                                        ),
                                  }))
                                }
                                type="button"
                                variant="secondary"
                              >
                                {t(allServicesSelected ? 'Clear all' : 'Select all')}
                              </ActionButton>
                            </div>
                          )}
                          {options?.services.length === 0 && (
                            <div className="employee-empty-state">
                              {t(
                                'No active services are available. Create a service before assigning employee skills.',
                              )}
                            </div>
                          )}
                          <div className="phase2-skill-list">
                            {options?.services.map((service) => {
                              const skill = employeeDraft.skills[service.id];
                              return (
                                <div className="phase2-skill" key={service.id}>
                                  <label>
                                    <InputControl
                                      checked={Boolean(skill)}
                                      onChange={(event) =>
                                        setEmployeeDraft((draft) => {
                                          const next = { ...draft.skills };
                                          if (event.target.checked)
                                            next[service.id] = {
                                              proficiencyLevel: 3,
                                              customDurationMinutes: '',
                                              isBookable: true,
                                            };
                                          else delete next[service.id];
                                          return { ...draft, skills: next };
                                        })
                                      }
                                      type="checkbox"
                                    />
                                    <span>
                                      <strong>
                                        {locale === 'ar' ? service.nameArabic : service.nameEnglish}
                                      </strong>
                                      <small>
                                        {service.code} · {service.durationMinutes} {t('min')}
                                      </small>
                                    </span>
                                  </label>
                                  {skill && (
                                    <>
                                      <SelectInput
                                        aria-label={`${service.nameEnglish} ${t('Level')}`}
                                        value={skill.proficiencyLevel}
                                        onChange={(event) =>
                                          setEmployeeDraft((draft) => ({
                                            ...draft,
                                            skills: {
                                              ...draft.skills,
                                              [service.id]: {
                                                ...skill,
                                                proficiencyLevel: Number(event.target.value),
                                              },
                                            },
                                          }))
                                        }
                                      >
                                        {[1, 2, 3, 4, 5].map((level) => (
                                          <option key={level} value={level}>
                                            {t('Level')} {level}
                                          </option>
                                        ))}
                                      </SelectInput>
                                      <InputControl
                                        aria-label={`${service.nameEnglish} ${t('Custom minutes')}`}
                                        min={5}
                                        max={720}
                                        placeholder={t('Custom minutes')}
                                        type="number"
                                        value={skill.customDurationMinutes}
                                        onChange={(event) =>
                                          setEmployeeDraft((draft) => ({
                                            ...draft,
                                            skills: {
                                              ...draft.skills,
                                              [service.id]: {
                                                ...skill,
                                                customDurationMinutes: event.target.value,
                                              },
                                            },
                                          }))
                                        }
                                      />
                                      <label className="phase2-check">
                                        <InputControl
                                          checked={skill.isBookable}
                                          onChange={(event) =>
                                            setEmployeeDraft((draft) => ({
                                              ...draft,
                                              skills: {
                                                ...draft.skills,
                                                [service.id]: {
                                                  ...skill,
                                                  isBookable: event.target.checked,
                                                },
                                              },
                                            }))
                                          }
                                          type="checkbox"
                                        />
                                        {t('Bookable')}
                                      </label>
                                    </>
                                  )}
                                </div>
                              );
                            })}
                          </div>
                        </FormCard>
                      </>
                    )}
                  </>
                }
                aside={
                  workspaceTab === 'profile' ? (
                    <FormCard
                      title={t('Booking status')}
                      description={t('Control whether clients can book this employee.')}
                    >
                      <div className="employee-booking-card">
                        <span className="employee-booking-card__icon">✓</span>
                        <strong>{t('Available for appointment booking')}</strong>
                        <p>{t('Clients can book appointments with this employee.')}</p>
                        <ToggleInput
                          aria-label={t('Available for appointment booking')}
                          checked={employeeDraft.isBookable}
                          onChange={(event) =>
                            setEmployeeDraft((draft) => ({
                              ...draft,
                              isBookable: event.target.checked,
                            }))
                          }
                        />
                      </div>
                    </FormCard>
                  ) : undefined
                }
              />
              {(workspaceTab === 'profile' || workspaceTab === 'branches') && (
                <SaveBar
                  primaryAction={
                    workspaceTab === 'profile' ? (
                      //<ActionButton
                      //  disabled={isSaving}
                      //  onClick={() => setWorkspaceTab('branches')}
                      //  trailingIcon="arrow"
                      //  type="button"
                      //>
                      //  {t('Next')}
                      //</ActionButton>

                      <ActionButton
                        disabled={isSaving}
                        trailingIcon="arrow"
                        type="submit"
                      >
                        {t('Next')}
                      </ActionButton>
                    ) : (
                      <ActionButton
                        disabled={isSaving}
                        isLoading={isSaving}
                        trailingIcon="arrow"
                        type="submit"
                      >
                        {t('Next')}
                      </ActionButton>
                    )
                  }
                  secondaryActions={
                    <ActionButton
                      disabled={isSaving}
                      onClick={discardEmployeeChanges}
                      type="button"
                      variant="secondary"
                    >
                      {t('Discard')}
                    </ActionButton>
                  }
                />
              )}
            </form>
          )}

          {selected && canManage && (
            <div className="phase2-schedule-grid">
              {workspaceTab === 'availability' && (
                <form onSubmit={submitAvailability}>
                  <FormCard
                    title={t('Availability')}
                    description={t('Recurring working hours and branch scope.')}
                  >
                    {firstFieldError([
                      'branchId',
                      'dayOfWeek',
                      'startTime',
                      'endTime',
                      'effectiveFrom',
                      'effectiveTo',
                    ]) && (
                      <small className="field-error">
                        {t(
                          firstFieldError([
                            'branchId',
                            'dayOfWeek',
                            'startTime',
                            'endTime',
                            'effectiveFrom',
                            'effectiveTo',
                          ]) ?? '',
                        )}
                      </small>
                    )}
                    <div className="phase2-grid">
                      <label htmlFor="availability-branch">
                        {t('Scope')}
                        <SelectInput
                          id="availability-branch"
                          value={availabilityDraft.branchId ?? ''}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              branchId: event.target.value ? Number(event.target.value) : null,
                            }))
                          }
                        >
                          <option value="">{t('All assigned branches')}</option>
                          {selected.branches
                            .filter((item) => item.isActive)
                            .map((branch) => {
                              const option = options?.branches.find(
                                (item) => item.id === branch.branchId,
                              );
                              return (
                                <option
                                  disabled={!option?.availabilityEnabled}
                                  key={branch.branchId}
                                  value={branch.branchId}
                                >
                                  {branch.branchName}
                                </option>
                              );
                            })}
                        </SelectInput>
                      </label>
                      <label htmlFor="availability-day">
                        {t('Day')}
                        <SelectInput
                          id="availability-day"
                          value={availabilityDraft.dayOfWeek}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              dayOfWeek: Number(event.target.value),
                            }))
                          }
                        >
                          {dayNames.map((day, index) => (
                            <option key={day} value={index}>
                              {t(day)}
                            </option>
                          ))}
                        </SelectInput>
                      </label>
                      <label htmlFor="availability-start-time">
                        {t('Start time')}
                        <InputControl
                          id="availability-start-time"
                          type="time"
                          value={availabilityDraft.startTime}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              startTime: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="availability-end-time">
                        {t('End time')}
                        <InputControl
                          id="availability-end-time"
                          type="time"
                          value={availabilityDraft.endTime}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              endTime: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="availability-effective-from">
                        {t('Effective from')}
                        <InputControl
                          id="availability-effective-from"
                          type="date"
                          value={availabilityDraft.effectiveFrom}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              effectiveFrom: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="availability-effective-to">
                        {t('Effective to')}
                        <InputControl
                          id="availability-effective-to"
                          type="date"
                          value={availabilityDraft.effectiveTo}
                          onChange={(event) =>
                            setAvailabilityDraft((draft) => ({
                              ...draft,
                              effectiveTo: event.target.value,
                            }))
                          }
                        />
                      </label>
                    </div>
                    <label className="phase2-check">
                      <InputControl
                        checked={availabilityDraft.isAvailable}
                        onChange={(event) =>
                          setAvailabilityDraft((draft) => ({
                            ...draft,
                            isAvailable: event.target.checked,
                          }))
                        }
                        type="checkbox"
                      />
                      {t('Available during this period')}
                    </label>
                    <ActionButton disabled={isSaving} type="submit">
                      {t(availabilityDraft.id ? 'Update rule' : 'Add rule')}
                    </ActionButton>
                    {availability.length === 0 && (
                      <div className="employee-empty-state">
                        {t('No availability rules configured yet.')}
                      </div>
                    )}
                    <div className="phase2-record-list">
                      {availability.map((rule) => (
                        <article key={rule.id}>
                          <span>
                            <strong>
                              {t(dayNames[rule.dayOfWeek] ?? '')} · {rule.startTime.slice(0, 5)}–
                              {rule.endTime.slice(0, 5)}
                            </strong>
                            <small>
                              {rule.branchName ?? t('All assigned branches')} · {rule.effectiveFrom}
                              {rule.effectiveTo ? ` – ${rule.effectiveTo}` : ''}
                            </small>
                          </span>
                          <div>
                            <ActionButton
                              disabled={isSaving}
                              onClick={() =>
                                setAvailabilityDraft({
                                  id: rule.id,
                                  branchId: rule.branchId ?? null,
                                  dayOfWeek: rule.dayOfWeek,
                                  startTime: rule.startTime.slice(0, 5),
                                  endTime: rule.endTime.slice(0, 5),
                                  effectiveFrom: rule.effectiveFrom,
                                  effectiveTo: rule.effectiveTo ?? '',
                                  isAvailable: rule.isAvailable,
                                  versionNumber: rule.versionNumber,
                                })
                              }
                              type="button"
                            >
                              {t('Edit')}
                            </ActionButton>
                            <ActionButton
                              disabled={isSaving}
                              onClick={() => void toggleAvailability(rule)}
                              type="button"
                            >
                              {t(rule.isActive ? 'Disable' : 'Enable')}
                            </ActionButton>
                          </div>
                        </article>
                      ))}
                    </div>
                  </FormCard>
                </form>
              )}

              {workspaceTab === 'shifts' && (
                <form onSubmit={submitShift}>
                  <FormCard
                    title={t('Shifts')}
                    description={t('Date-specific employee schedule changes.')}
                  >
                    {firstFieldError([
                      'branchId',
                      'shiftDate',
                      'startTime',
                      'endTime',
                      'breakMinutes',
                    ]) && (
                      <small className="field-error">
                        {t(
                          firstFieldError([
                            'branchId',
                            'shiftDate',
                            'startTime',
                            'endTime',
                            'breakMinutes',
                          ]) ?? '',
                        )}
                      </small>
                    )}
                    <div className="phase2-grid">
                      <label htmlFor="shift-branch">
                        {t('Branch')}
                        <SelectInput
                          id="shift-branch"
                          required
                          value={shiftDraft.branchId ?? ''}
                          onChange={(event) =>
                            setShiftDraft((draft) => ({
                              ...draft,
                              branchId: event.target.value ? Number(event.target.value) : null,
                            }))
                          }
                        >
                          <option value="">{t('Select branch')}</option>
                          {selected.branches
                            .filter((item) => item.isActive)
                            .map((branch) => {
                              const option = options?.branches.find(
                                (item) => item.id === branch.branchId,
                              );
                              return (
                                <option
                                  disabled={!option?.shiftsEnabled}
                                  key={branch.branchId}
                                  value={branch.branchId}
                                >
                                  {branch.branchName}
                                </option>
                              );
                            })}
                        </SelectInput>
                      </label>
                      <label htmlFor="shift-date">
                        {t('Shift date')}
                        <InputControl
                          id="shift-date"
                          required
                          type="date"
                          value={shiftDraft.shiftDate}
                          onChange={(event) =>
                            setShiftDraft((draft) => ({
                              ...draft,
                              shiftDate: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="shift-start-time">
                        {t('Start time')}
                        <InputControl
                          id="shift-start-time"
                          type="time"
                          value={shiftDraft.startTime}
                          onChange={(event) =>
                            setShiftDraft((draft) => ({
                              ...draft,
                              startTime: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="shift-end-time">
                        {t('End time')}
                        <InputControl
                          id="shift-end-time"
                          type="time"
                          value={shiftDraft.endTime}
                          onChange={(event) =>
                            setShiftDraft((draft) => ({
                              ...draft,
                              endTime: event.target.value,
                            }))
                          }
                        />
                      </label>
                      <label htmlFor="shift-break-minutes">
                        {t('Break minutes')}
                        <InputControl
                          id="shift-break-minutes"
                          min={0}
                          type="number"
                          value={shiftDraft.breakMinutes}
                          onChange={(event) =>
                            setShiftDraft((draft) => ({
                              ...draft,
                              breakMinutes: Number(event.target.value),
                            }))
                          }
                        />
                      </label>
                    </div>
                    <ActionButton disabled={isSaving} type="submit">
                      {t(shiftDraft.id ? 'Update shift' : 'Add shift')}
                    </ActionButton>
                    {shifts.length === 0 && (
                      <div className="employee-empty-state">
                        {t('No shifts scheduled in this 30-day window.')}
                      </div>
                    )}
                    <div className="phase2-record-list">
                      {shifts.map((shift) => (
                        <article key={shift.id}>
                          <span>
                            <strong>
                              {shift.shiftDate} · {shift.startTime.slice(0, 5)}–
                              {shift.endTime.slice(0, 5)}
                            </strong>
                            <small>
                              {shift.branchName} · {shift.breakMinutes} {t('break minutes')}
                            </small>
                          </span>
                          <div>
                            <ActionButton
                              disabled={isSaving}
                              onClick={() =>
                                setShiftDraft({
                                  id: shift.id,
                                  branchId: shift.branchId,
                                  shiftDate: shift.shiftDate,
                                  startTime: shift.startTime.slice(0, 5),
                                  endTime: shift.endTime.slice(0, 5),
                                  breakMinutes: shift.breakMinutes,
                                  versionNumber: shift.versionNumber,
                                })
                              }
                              type="button"
                            >
                              {t('Edit')}
                            </ActionButton>
                            <ActionButton
                              disabled={isSaving}
                              onClick={() => void toggleShift(shift)}
                              type="button"
                            >
                              {t(shift.isActive ? 'Disable' : 'Enable')}
                            </ActionButton>
                          </div>
                        </article>
                      ))}
                    </div>
                  </FormCard>
                </form>
              )}
            </div>
          )}

          {!canManage && selected && (
            <ReadOnlyEmployeeProfile
              employee={selected}
              availability={availability}
              locale={locale}
              shifts={shifts}
              t={t}
              tab={workspaceTab}
            />
          )}
          {(canManage || selected) &&
            nextWorkspaceTab &&
            workspaceTab !== 'profile' &&
            workspaceTab !== 'branches' && (
              <div className="employee-workspace-tab-actions">
                <ActionButton
                  disabled={!selected}
                  onClick={() => setWorkspaceTab(nextWorkspaceTab)}
                  trailingIcon="arrow"
                  type="button"
                >
                  {t('Next')}
                </ActionButton>
              </div>
            )}
          {!canManage && selected && (
            <InlineAlert
              title={t('Read-only employee access')}
              message={t(
                'Your current role can view employee profiles and schedules but cannot change them.',
              )}
              tone="info"
            />
          )}
          {!selected && !canManage && (
            <FormCard title={t('Select an employee')}>
              <p>
                {t('Open an employee to view branch assignments, skills, availability and shifts.')}
              </p>
            </FormCard>
          )}
        </div>
      </div>
    </AdminPage>
  );
}
