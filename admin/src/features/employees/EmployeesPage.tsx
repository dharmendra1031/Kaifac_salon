import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  FormCard,
  FormLayout,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  SaveBar,
} from '../../shared/AdminSystem';
import { Button, InlineAlert, TextInput } from '../../shared/ui';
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

interface EmployeeDraft {
  id: string;
  code: string;
  nameEnglish: string;
  nameArabic: string;
  mobile: string;
  email: string;
  jobTitleEnglish: string;
  jobTitleArabic: string;
  hireDate: string;
  isBookable: boolean;
  notes: string;
  branchIds: string[];
  primaryBranchId: string;
  skills: Record<string, { proficiencyLevel: number; customDurationMinutes: string; isBookable: boolean }>;
  versionNumber: number;
}

interface AvailabilityDraft {
  id: string;
  branchId: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  effectiveFrom: string;
  effectiveTo: string;
  isAvailable: boolean;
  versionNumber: number;
}

interface ShiftDraft {
  id: string;
  branchId: string;
  shiftDate: string;
  startTime: string;
  endTime: string;
  breakMinutes: number;
  versionNumber: number;
}

const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

function emptyEmployee(today = ''): EmployeeDraft {
  return {
    id: '', code: '', nameEnglish: '', nameArabic: '', mobile: '', email: '',
    jobTitleEnglish: '', jobTitleArabic: '', hireDate: today, isBookable: true,
    notes: '', branchIds: [], primaryBranchId: '', skills: {}, versionNumber: 0,
  };
}

function emptyAvailability(today = ''): AvailabilityDraft {
  return {
    id: '', branchId: '', dayOfWeek: 0, startTime: '09:00', endTime: '18:00',
    effectiveFrom: today, effectiveTo: '', isAvailable: true, versionNumber: 0,
  };
}

function emptyShift(today = ''): ShiftDraft {
  return {
    id: '', branchId: '', shiftDate: today, startTime: '09:00', endTime: '18:00',
    breakMinutes: 60, versionNumber: 0,
  };
}

function addDays(value: string, days: number): string {
  const date = new Date(`${value}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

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
  const [availabilityDraft, setAvailabilityDraft] = useState<AvailabilityDraft>(emptyAvailability());
  const [shiftDraft, setShiftDraft] = useState<ShiftDraft>(emptyShift());
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const requestSequence = useRef(0);

  const loadList = useCallback(async () => {
    if (!token) return;
    const requestId = ++requestSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getEmployees(token, { branchId, includeInactive, search });
      if (requestSequence.current === requestId) setEmployees(result);
    } catch (requestError) {
      if (requestSequence.current === requestId) setError(asApiError(requestError, t('Unable to load employees')));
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
        setEmployeeDraft(emptyEmployee(result.todayLocalDate));
        setAvailabilityDraft(emptyAvailability(result.todayLocalDate));
        setShiftDraft(emptyShift(result.todayLocalDate));
      })
      .catch((requestError) => mounted && setError(asApiError(requestError, t('Unable to load employee options'))));
    return () => { mounted = false; };
  }, [t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 250);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  const loadSelected = useCallback(async (employeeId: string) => {
    if (!token || !options) return;
    setError(null);
    try {
      const details = await getEmployee(token, employeeId);
      const from = options.todayLocalDate;
      const [rules, employeeShifts] = await Promise.all([
        getEmployeeAvailability(token, employeeId),
        getEmployeeShifts(token, { employeeId, branchId: '', from, to: addDays(from, 30), includeInactive: true }),
      ]);
      setSelected(details);
      setAvailability(rules);
      setShifts(employeeShifts);
      setEmployeeDraft(toEmployeeDraft(details));
      setAvailabilityDraft(emptyAvailability(options.todayLocalDate));
      setShiftDraft(emptyShift(options.todayLocalDate));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load employee details')));
    }
  }, [options, t, token]);

  const selectedBranchIds = useMemo(() => new Set(employeeDraft.branchIds), [employeeDraft.branchIds]);

  function startNewEmployee() {
    setSelected(null);
    setAvailability([]);
    setShifts([]);
    setEmployeeDraft(emptyEmployee(options?.todayLocalDate));
    setAvailabilityDraft(emptyAvailability(options?.todayLocalDate));
    setShiftDraft(emptyShift(options?.todayLocalDate));
    setNotice('');
    setError(null);
  }

  function discardEmployeeChanges() {
    setEmployeeDraft(selected ? toEmployeeDraft(selected) : emptyEmployee(options?.todayLocalDate));
    setNotice('');
    setError(null);
  }

  async function submitEmployee(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !options || isSaving) return;
    if (employeeDraft.branchIds.length === 0 || !employeeDraft.primaryBranchId) {
      setError(new ApiError(400, t('Branch assignment required'), t('Select at least one branch and one primary branch.')));
      return;
    }
    const payload: SaveEmployeePayload = {
      code: employeeDraft.code.trim(),
      nameEnglish: employeeDraft.nameEnglish.trim(),
      nameArabic: employeeDraft.nameArabic.trim(),
      mobile: employeeDraft.mobile.trim() || null,
      email: employeeDraft.email.trim() || null,
      jobTitleEnglish: employeeDraft.jobTitleEnglish.trim() || null,
      jobTitleArabic: employeeDraft.jobTitleArabic.trim() || null,
      hireDate: employeeDraft.hireDate,
      isBookable: employeeDraft.isBookable,
      notes: employeeDraft.notes.trim() || null,
      branches: employeeDraft.branchIds.map((id) => ({ branchId: id, isPrimary: id === employeeDraft.primaryBranchId })),
      skills: Object.entries(employeeDraft.skills).map(([serviceId, skill]) => ({
        serviceId,
        proficiencyLevel: skill.proficiencyLevel,
        customDurationMinutes: skill.customDurationMinutes ? Number(skill.customDurationMinutes) : null,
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
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save employee')));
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
      setError(asApiError(requestError, t('Unable to save availability')));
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
      branchId: shiftDraft.branchId,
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
      const from = options?.todayLocalDate ?? shiftDraft.shiftDate;
      setShifts(await getEmployeeShifts(token, { employeeId: selected.id, branchId: '', from, to: addDays(from, 30), includeInactive: true }));
      setShiftDraft(emptyShift(options?.todayLocalDate));
      setNotice(t(shiftDraft.id ? 'Shift updated.' : 'Shift created.'));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save shift')));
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
      const from = options?.todayLocalDate ?? shift.shiftDate;
      setShifts(await getEmployeeShifts(token, { employeeId: selected.id, branchId: '', from, to: addDays(from, 30), includeInactive: true }));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to change shift status')));
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <AdminPage
      badge={`${employees.length} ${t('employees')}`}
      breadcrumbs={[t('Employees')]}
      className="employees-page"
      primaryAction={canManage ? <Button leadingIcon="user" onClick={startNewEmployee}>{t('Add employee')}</Button> : undefined}
      subtitle={t('Manage employee profiles, branches, service skills, availability and shifts.')}
      title={t('Employees')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <PageTabs label={t('Employee views')}>
        <button aria-selected={!includeInactive} className={!includeInactive ? 'is-active' : ''} onClick={() => setIncludeInactive(false)} type="button">{t('Active')}</button>
        <button aria-selected={includeInactive} className={includeInactive ? 'is-active' : ''} onClick={() => setIncludeInactive(true)} type="button">{t('All employees')}</button>
      </PageTabs>

      <FilterBar summary={isLoading ? t('Loading…') : `${employees.length} ${t('employees')}`}>
        <TextInput aria-label={t('Search employees')} icon="user" onChange={(event) => setSearch(event.target.value)} placeholder={t('Search code, name, phone or job title')} value={search} />
        <select aria-label={t('Branch')} onChange={(event) => setBranchId(event.target.value)} value={branchId}><option value="">{t('All accessible branches')}</option>{options?.branches.map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}</select>
      </FilterBar>

      <div className="admin-resource-editor">
        <IndexTable
          ariaLabel={t('Employees')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 92px"
          empty={t('No employees match the current filters.')}
          headers={[t('Employee'), t('Status')]}
        >
          {employees.map((employee) => (
            <IndexRow className={selected?.id === employee.id ? 'is-selected' : ''} key={employee.id} onClick={() => void loadSelected(employee.id)}>
              <IndexCell>
                <strong>{locale === 'ar' ? employee.nameArabic : employee.nameEnglish}</strong>
                <small>{employee.code} · {locale === 'ar' ? employee.jobTitleArabic : employee.jobTitleEnglish || t('No job title')}</small>
                <small>{employee.branches.filter((item) => item.isActive).map((item) => item.branchName).join(' · ') || t('No branch')}</small>
              </IndexCell>
              <IndexCell><span className={`phase2-status ${employee.isActive ? 'is-active' : ''}`}>{t(employee.isActive ? 'Active' : 'Inactive')}</span></IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace">
          {canManage && (
            <form onSubmit={submitEmployee}>
              <FormLayout
                main={(
                  <>
                    <FormCard title={t(employeeDraft.id ? 'Edit employee' : 'Add employee')} description={t('Profile and contact information.')}>
                      <div className="phase2-grid">
                        <label>{t('Employee code')}<input required value={employeeDraft.code} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, code: event.target.value }))} /></label>
                        <label>{t('Hire date')}<input required type="date" value={employeeDraft.hireDate} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, hireDate: event.target.value }))} /></label>
                        <label>{t('English name')}<input required value={employeeDraft.nameEnglish} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, nameEnglish: event.target.value }))} /></label>
                        <label>{t('Arabic name')}<input dir="rtl" required value={employeeDraft.nameArabic} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, nameArabic: event.target.value }))} /></label>
                        <label>{t('Mobile')}<input value={employeeDraft.mobile} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, mobile: event.target.value }))} /></label>
                        <label>{t('Email')}<input type="email" value={employeeDraft.email} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, email: event.target.value }))} /></label>
                        <label>{t('English job title')}<input value={employeeDraft.jobTitleEnglish} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, jobTitleEnglish: event.target.value }))} /></label>
                        <label>{t('Arabic job title')}<input dir="rtl" value={employeeDraft.jobTitleArabic} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, jobTitleArabic: event.target.value }))} /></label>
                      </div>
                      <label>{t('Internal notes')}<textarea rows={3} value={employeeDraft.notes} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, notes: event.target.value }))} /></label>
                    </FormCard>

                    <FormCard title={t('Branch assignments')} description={t('Select assigned branches and one primary branch.')}>
                      <div className="phase2-choice-grid">{options?.branches.filter((branch) => branch.canManage).map((branch) => { const checked = selectedBranchIds.has(branch.id); return <div className="phase2-choice" key={branch.id}><label><input checked={checked} onChange={(event) => setEmployeeDraft((draft) => { const next = event.target.checked ? [...draft.branchIds, branch.id] : draft.branchIds.filter((id) => id !== branch.id); return { ...draft, branchIds: next, primaryBranchId: event.target.checked ? (draft.primaryBranchId || branch.id) : (draft.primaryBranchId === branch.id ? next[0] ?? '' : draft.primaryBranchId) }; })} type="checkbox" />{branch.name}</label><label><input checked={employeeDraft.primaryBranchId === branch.id} disabled={!checked} name="primaryBranch" onChange={() => setEmployeeDraft((draft) => ({ ...draft, primaryBranchId: branch.id }))} type="radio" />{t('Primary')}</label></div>; })}</div>
                    </FormCard>

                    <FormCard title={t('Service skills')} description={t('Choose the services this employee can perform.')}>
                      <div className="phase2-skill-list">{options?.services.map((service) => { const skill = employeeDraft.skills[service.id]; return <div className="phase2-skill" key={service.id}><label><input checked={Boolean(skill)} onChange={(event) => setEmployeeDraft((draft) => { const next = { ...draft.skills }; if (event.target.checked) next[service.id] = { proficiencyLevel: 3, customDurationMinutes: '', isBookable: true }; else delete next[service.id]; return { ...draft, skills: next }; })} type="checkbox" /><span><strong>{locale === 'ar' ? service.nameArabic : service.nameEnglish}</strong><small>{service.code} · {service.durationMinutes} {t('min')}</small></span></label>{skill && <><select value={skill.proficiencyLevel} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, skills: { ...draft.skills, [service.id]: { ...skill, proficiencyLevel: Number(event.target.value) } } }))}>{[1,2,3,4,5].map((level) => <option key={level} value={level}>{t('Level')} {level}</option>)}</select><input min={5} max={720} placeholder={t('Custom minutes')} type="number" value={skill.customDurationMinutes} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, skills: { ...draft.skills, [service.id]: { ...skill, customDurationMinutes: event.target.value } } }))} /></>}</div>; })}</div>
                    </FormCard>
                  </>
                )}
                aside={(
                  <FormCard title={t('Status')} description={t('Booking and account availability.')}>
                    <label className="phase2-check"><input checked={employeeDraft.isBookable} onChange={(event) => setEmployeeDraft((draft) => ({ ...draft, isBookable: event.target.checked }))} type="checkbox" />{t('Available for appointment booking')}</label>
                    {selected && <Button disabled={isSaving} onClick={toggleEmployee} type="button" variant="secondary">{t(selected.isActive ? 'Deactivate' : 'Activate')}</Button>}
                  </FormCard>
                )}
              />
              <SaveBar
                message={t(employeeDraft.id ? 'Save employee changes' : 'Create the employee to continue with availability and shifts.')}
                primaryAction={<Button disabled={isSaving} isLoading={isSaving} type="submit">{t(employeeDraft.id ? 'Save employee' : 'Create employee')}</Button>}
                secondaryActions={<Button disabled={isSaving} onClick={discardEmployeeChanges} type="button" variant="secondary">{t('Discard')}</Button>}
              />
            </form>
          )}

          {selected && (
            <div className="phase2-schedule-grid">
              <form onSubmit={submitAvailability}>
                <FormCard title={t('Availability')} description={t('Recurring working hours and branch scope.')}>
                  <div className="phase2-grid">
                    <label>{t('Scope')}<select value={availabilityDraft.branchId} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, branchId: event.target.value }))}><option value="">{t('All assigned branches')}</option>{selected.branches.filter((item) => item.isActive).map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.branchName}</option>)}</select></label>
                    <label>{t('Day')}<select value={availabilityDraft.dayOfWeek} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, dayOfWeek: Number(event.target.value) }))}>{dayNames.map((day, index) => <option key={day} value={index}>{t(day)}</option>)}</select></label>
                    <label>{t('Start time')}<input type="time" value={availabilityDraft.startTime} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, startTime: event.target.value }))} /></label>
                    <label>{t('End time')}<input type="time" value={availabilityDraft.endTime} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, endTime: event.target.value }))} /></label>
                    <label>{t('Effective from')}<input type="date" value={availabilityDraft.effectiveFrom} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, effectiveFrom: event.target.value }))} /></label>
                    <label>{t('Effective to')}<input type="date" value={availabilityDraft.effectiveTo} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, effectiveTo: event.target.value }))} /></label>
                  </div>
                  <label className="phase2-check"><input checked={availabilityDraft.isAvailable} onChange={(event) => setAvailabilityDraft((draft) => ({ ...draft, isAvailable: event.target.checked }))} type="checkbox" />{t('Available during this period')}</label>
                  <Button disabled={isSaving} type="submit">{t(availabilityDraft.id ? 'Update rule' : 'Add rule')}</Button>
                  <div className="phase2-record-list">{availability.map((rule) => <article key={rule.id}><span><strong>{t(dayNames[rule.dayOfWeek] ?? '')} · {rule.startTime.slice(0,5)}–{rule.endTime.slice(0,5)}</strong><small>{rule.branchName ?? t('All assigned branches')} · {rule.effectiveFrom}{rule.effectiveTo ? ` – ${rule.effectiveTo}` : ''}</small></span><div><button onClick={() => setAvailabilityDraft({ id: rule.id, branchId: rule.branchId ?? '', dayOfWeek: rule.dayOfWeek, startTime: rule.startTime.slice(0,5), endTime: rule.endTime.slice(0,5), effectiveFrom: rule.effectiveFrom, effectiveTo: rule.effectiveTo ?? '', isAvailable: rule.isAvailable, versionNumber: rule.versionNumber })} type="button">{t('Edit')}</button><button onClick={() => void toggleAvailability(rule)} type="button">{t(rule.isActive ? 'Disable' : 'Enable')}</button></div></article>)}</div>
                </FormCard>
              </form>

              <form onSubmit={submitShift}>
                <FormCard title={t('Shifts')} description={t('Date-specific employee schedule changes.')}>
                  <div className="phase2-grid">
                    <label>{t('Branch')}<select required value={shiftDraft.branchId} onChange={(event) => setShiftDraft((draft) => ({ ...draft, branchId: event.target.value }))}><option value="">{t('Select branch')}</option>{selected.branches.filter((item) => item.isActive).map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.branchName}</option>)}</select></label>
                    <label>{t('Shift date')}<input required type="date" value={shiftDraft.shiftDate} onChange={(event) => setShiftDraft((draft) => ({ ...draft, shiftDate: event.target.value }))} /></label>
                    <label>{t('Start time')}<input type="time" value={shiftDraft.startTime} onChange={(event) => setShiftDraft((draft) => ({ ...draft, startTime: event.target.value }))} /></label>
                    <label>{t('End time')}<input type="time" value={shiftDraft.endTime} onChange={(event) => setShiftDraft((draft) => ({ ...draft, endTime: event.target.value }))} /></label>
                    <label>{t('Break minutes')}<input min={0} type="number" value={shiftDraft.breakMinutes} onChange={(event) => setShiftDraft((draft) => ({ ...draft, breakMinutes: Number(event.target.value) }))} /></label>
                  </div>
                  <Button disabled={isSaving} type="submit">{t(shiftDraft.id ? 'Update shift' : 'Add shift')}</Button>
                  <div className="phase2-record-list">{shifts.map((shift) => <article key={shift.id}><span><strong>{shift.shiftDate} · {shift.startTime.slice(0,5)}–{shift.endTime.slice(0,5)}</strong><small>{shift.branchName} · {shift.breakMinutes} {t('break minutes')}</small></span><div><button onClick={() => setShiftDraft({ id: shift.id, branchId: shift.branchId, shiftDate: shift.shiftDate, startTime: shift.startTime.slice(0,5), endTime: shift.endTime.slice(0,5), breakMinutes: shift.breakMinutes, versionNumber: shift.versionNumber })} type="button">{t('Edit')}</button><button onClick={() => void toggleShift(shift)} type="button">{t(shift.isActive ? 'Disable' : 'Enable')}</button></div></article>)}</div>
                </FormCard>
              </form>
            </div>
          )}

          {!canManage && selected && <InlineAlert title={t('Read-only employee access')} message={t('Your current role can view employee profiles and schedules but cannot change them.')} tone="info" />}
          {!selected && !canManage && <FormCard title={t('Select an employee')}><p>{t('Open an employee to view branch assignments, skills, availability and shifts.')}</p></FormCard>}
        </div>
      </div>
    </AdminPage>
  );
}

function toEmployeeDraft(employee: EmployeeDetails): EmployeeDraft {
  return {
    id: employee.id,
    code: employee.code,
    nameEnglish: employee.nameEnglish,
    nameArabic: employee.nameArabic,
    mobile: employee.mobileNormalized ?? '',
    email: employee.emailNormalized ?? '',
    jobTitleEnglish: employee.jobTitleEnglish ?? '',
    jobTitleArabic: employee.jobTitleArabic ?? '',
    hireDate: employee.hireDate,
    isBookable: employee.isBookable,
    notes: employee.notes ?? '',
    branchIds: employee.branches.filter((item) => item.isActive).map((item) => item.branchId),
    primaryBranchId: employee.branches.find((item) => item.isActive && item.isPrimary)?.branchId ?? '',
    skills: Object.fromEntries(employee.skills.filter((item) => item.isActive).map((skill) => [skill.serviceId, {
      proficiencyLevel: skill.proficiencyLevel,
      customDurationMinutes: skill.customDurationMinutes?.toString() ?? '',
      isBookable: skill.isBookable,
    }])),
    versionNumber: employee.versionNumber,
  };
}

function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}
