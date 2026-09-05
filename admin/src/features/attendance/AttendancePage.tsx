import {
  type FormEvent,
  type Dispatch,
  type SetStateAction,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  SaveBar,
} from '../../shared/AdminSystem';
import { focusFirstErrorField } from '../../shared/formFocus';
import { SearchableSelect } from '../../shared/SearchableSelect';
import {
  Field,
  InlineAlert,
  PageLoader,
  TextInput,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import {
  createTimeOff,
  decideTimeOff,
  getAttendance,
  getAttendanceOptions,
  getTimeOff,
  saveAttendance,
} from './attendanceApi';
import type {
  AttendanceOptions,
  AttendanceBranchOption,
  AttendanceEmployeeOption,
  AttendanceRecord,
  CreateTimeOffPayload,
  SaveAttendancePayload,
  TimeOffRecord,
} from './attendanceTypes';

type Tab = 'attendance' | 'time-off';
type Translate = ReturnType<typeof useLocale>['t'];

interface AttendanceFormProps {
  draft: SaveAttendancePayload;
  setDraft: Dispatch<SetStateAction<SaveAttendancePayload>>;
  branches: AttendanceBranchOption[];
  employees: AttendanceEmployeeOption[];
  saving: boolean;
  error: ApiError | null;
  onSubmit: (event: FormEvent) => Promise<void>;
  t: Translate;
}

interface LeaveFormProps {
  draft: CreateTimeOffPayload;
  setDraft: Dispatch<SetStateAction<CreateTimeOffPayload>>;
  branches: AttendanceBranchOption[];
  employees: AttendanceEmployeeOption[];
  saving: boolean;
  error: ApiError | null;
  onSubmit: (event: FormEvent) => Promise<void>;
  t: Translate;
}

interface AttendanceTableProps {
  rows: AttendanceRecord[];
  branches: AttendanceBranchOption[];
  canManage: boolean;
  onEdit: (row: AttendanceRecord) => void;
  t: Translate;
}

interface LeaveTableProps {
  rows: TimeOffRecord[];
  branches: AttendanceBranchOption[];
  canManage: boolean;
  saving: boolean;
  onDecide: (row: TimeOffRecord, status: string) => Promise<void>;
  t: Translate;
}

const attendanceFieldIds = {
  branchId: 'record-branch',
  employeeId: 'record-employee',
  date: 'record-date',
  status: 'record-status',
  scheduledMinutes: 'record-scheduledMinutes',
  workedMinutes: 'record-workedMinutes',
  breakMinutes: 'record-breakMinutes',
  lateMinutes: 'record-lateMinutes',
  overtimeMinutes: 'record-overtimeMinutes',
  checkInAtUtc: 'record-in',
  checkOutAtUtc: 'record-out',
} satisfies Record<string, string>;

const leaveFieldIds = {
  branchId: 'leave-branch',
  employeeId: 'leave-employee',
  type: 'leave-type',
  startDate: 'leave-start',
  endDate: 'leave-end',
  startTime: 'leave-start-time',
  endTime: 'leave-end-time',
  reason: 'leave-reason',
} satisfies Record<string, string>;

const emptyAttendance = (date = ''): SaveAttendancePayload => ({
  branchId: 0,
  employeeId: 0,
  date,
  status: 'PRESENT',
  checkInAtUtc: null,
  checkOutAtUtc: null,
  scheduledMinutes: 480,
  workedMinutes: 480,
  breakMinutes: 30,
  lateMinutes: 0,
  overtimeMinutes: 0,
  notes: null,
  versionNumber: null,
});

const emptyLeave = (date = ''): CreateTimeOffPayload => ({
  employeeId: 0,
  branchId: null,
  startDate: date,
  endDate: date,
  startTime: null,
  endTime: null,
  type: 'ANNUAL_LEAVE',
  reason: '',
});

function displayDate(value: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  return match ? `${match[3]}/${match[2]}/${match[1]}` : value;
}

export function AttendancePage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken ?? '';
  const canManage = session?.user.permissions.includes('attendance.manage') ?? false;
  const [tab, setTab] = useState<Tab>('attendance');
  const [options, setOptions] = useState<AttendanceOptions | null>(null);
  const [branchId, setBranchId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [attendance, setAttendance] = useState<AttendanceRecord[]>([]);
  const [timeOff, setTimeOff] = useState<TimeOffRecord[]>([]);
  const [attendanceDraft, setAttendanceDraft] = useState<SaveAttendancePayload>(emptyAttendance());
  const [leaveDraft, setLeaveDraft] = useState<CreateTimeOffPayload>(emptyLeave());
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const rowRequestSequence = useRef(0);

  const employees = useMemo(
    () =>
      options?.employees.filter((item) => !branchId || item.branchIds.includes(Number(branchId))) ??
      [],
    [options, branchId],
  );
  const manageableBranches = options?.branches.filter((item) => item.canManage) ?? [];

  const loadRows = useCallback(
    async (currentTab = tab) => {
      if (!token || !from || !to) return;
      const requestId = ++rowRequestSequence.current;
      setLoading(true);
      setError(null);
      try {
        if (currentTab === 'attendance') {
          const rows = await getAttendance(token, { branchId, employeeId, from, to });
          if (rowRequestSequence.current === requestId) setAttendance(rows);
        } else {
          const rows = await getTimeOff(token, { branchId, employeeId, from, to });
          if (rowRequestSequence.current === requestId) setTimeOff(rows);
        }
      } catch (value) {
        if (rowRequestSequence.current === requestId) {
          setError(
            value instanceof ApiError
              ? value
              : new ApiError(0, t('Unable to load attendance records')),
          );
        }
      } finally {
        if (rowRequestSequence.current === requestId) setLoading(false);
      }
    },
    [token, tab, branchId, employeeId, from, to, t],
  );

  useEffect(() => {
    if (!token) {
      setLoading(false);
      return;
    }
    let active = true;
    getAttendanceOptions(token)
      .then((value) => {
        if (!active) return;
        setOptions(value);
        setFrom(value.todayLocalDate);
        setTo(value.todayLocalDate);
        setAttendanceDraft(emptyAttendance(value.todayLocalDate));
        setLeaveDraft(emptyLeave(value.todayLocalDate));
      })
      .catch((value: unknown) => {
        if (!active) return;
        setLoading(false);
        setError(
          value instanceof ApiError
            ? value
            : new ApiError(0, t('Unable to load attendance options')),
        );
      });
    return () => {
      active = false;
    };
  }, [t, token]);

  useEffect(
    () => () => {
      rowRequestSequence.current += 1;
    },
    [],
  );

  useEffect(() => {
    if (options && from && to) void loadRows();
  }, [options, from, to, loadRows]);

  function editAttendance(row: AttendanceRecord) {
    setAttendanceDraft({
      branchId: row.branchId,
      employeeId: row.employeeId,
      date: row.date,
      status: row.status,
      checkInAtUtc: toLocalInput(row.checkInAtUtc),
      checkOutAtUtc: toLocalInput(row.checkOutAtUtc),
      scheduledMinutes: row.scheduledMinutes,
      workedMinutes: row.workedMinutes,
      breakMinutes: row.breakMinutes,
      lateMinutes: row.lateMinutes,
      overtimeMinutes: row.overtimeMinutes,
      notes: row.notes ?? null,
      versionNumber: row.versionNumber,
    });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  async function submitAttendance(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setNotice('');
    try {
      await saveAttendance(token, {
        ...attendanceDraft,
        checkInAtUtc: toUtc(attendanceDraft.checkInAtUtc),
        checkOutAtUtc: toUtc(attendanceDraft.checkOutAtUtc),
      });
      setNotice(t('Attendance saved successfully.'));
      setAttendanceDraft(emptyAttendance(options?.todayLocalDate));
      await loadRows('attendance');
    } catch (value) {
      const apiError =
        value instanceof ApiError ? value : new ApiError(0, t('Unable to save attendance'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, attendanceFieldIds);
    } finally {
      setSaving(false);
    }
  }

  async function submitLeave(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setNotice('');
    try {
      await createTimeOff(token, leaveDraft);
      setNotice(t('Time-off request created.'));
      setLeaveDraft(emptyLeave(options?.todayLocalDate));
      await loadRows('time-off');
    } catch (value) {
      const apiError =
        value instanceof ApiError ? value : new ApiError(0, t('Unable to create time-off request'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, leaveFieldIds);
    } finally {
      setSaving(false);
    }
  }

  async function decide(row: TimeOffRecord, status: string) {
    setSaving(true);
    setError(null);
    try {
      await decideTimeOff(token, row.id, status, row.versionNumber);
      setNotice(t('Time-off request {status}.', { status: t(status.toLowerCase()) }));
      await loadRows('time-off');
    } catch (value) {
      setError(value instanceof ApiError ? value : new ApiError(0, t('Unable to update request')));
    } finally {
      setSaving(false);
    }
  }

  if (!options && loading) return <PageLoader label={t('Loading attendance workspace...')} />;

  const rowCount = tab === 'attendance' ? attendance.length : timeOff.length;

  return (
    <AdminPage
      badge={`${rowCount} ${tab === 'attendance' ? t('records') : t('requests')}`}
      breadcrumbs={[t('Employees')]}
      className="attendance-page"
      subtitle={t(
        'Record attendance, review leave requests and keep branch-scoped employee operations clear.',
      )}
      title={t('Attendance & time off')}
    >
      {error && <InlineAlert title={t(error.title || 'Request failed')} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      <PageTabs label={t('Attendance workspace')}>
        <ActionButton
          aria-selected={tab === 'attendance'}
          className={tab === 'attendance' ? 'is-active' : ''}
          onClick={() => setTab('attendance')}
          type="button"
        >
          {t('Attendance')}
        </ActionButton>
        <ActionButton
          aria-selected={tab === 'time-off'}
          className={tab === 'time-off' ? 'is-active' : ''}
          onClick={() => setTab('time-off')}
          type="button"
        >
          {t('Time off')}
        </ActionButton>
      </PageTabs>

      <FilterBar summary={`${rowCount} ${tab === 'attendance' ? t('records') : t('requests')}`}>
        <Field label={t('Branch')} htmlFor="attendance-branch">
          <SearchableSelect
            id="attendance-branch"
            onChange={(value) => {
              setBranchId(value);
              setEmployeeId('');
            }}
            options={(options?.branches ?? []).map((item) => ({
              value: String(item.id),
              label: `${item.code} · ${item.name}`,
            }))}
            placeholder={t('All accessible branches')}
            searchPlaceholder={t('Search branches')}
            value={branchId}
          />
        </Field>
        <Field label={t('Employee')} htmlFor="attendance-employee">
          <SearchableSelect
            id="attendance-employee"
            onChange={setEmployeeId}
            options={employees.map((item) => ({
              value: String(item.id),
              label: `${item.code} · ${item.name}`,
            }))}
            placeholder={t('All employees')}
            searchPlaceholder={t('Search employees')}
            value={employeeId}
          />
        </Field>
        <Field label={t('From')} htmlFor="attendance-from">
          <TextInput
            id="attendance-from"
            type="date"
            value={from}
            onChange={(event) => setFrom(event.target.value)}
          />
        </Field>
        <Field label={t('To')} htmlFor="attendance-to">
          <TextInput
            id="attendance-to"
            type="date"
            value={to}
            onChange={(event) => setTo(event.target.value)}
          />
        </Field>
      </FilterBar>

      {canManage && tab === 'attendance' && (
        <AttendanceForm
          draft={attendanceDraft}
          setDraft={setAttendanceDraft}
          branches={manageableBranches}
          employees={options?.employees ?? []}
          saving={saving}
          error={error}
          onSubmit={submitAttendance}
          t={t}
        />
      )}

      {canManage && tab === 'time-off' && (
        <LeaveForm
          draft={leaveDraft}
          setDraft={setLeaveDraft}
          branches={manageableBranches}
          employees={options?.employees ?? []}
          saving={saving}
          error={error}
          onSubmit={submitLeave}
          t={t}
        />
      )}

      {loading ? (
        <PageLoader label={t('Loading records...')} />
      ) : tab === 'attendance' ? (
        <AttendanceTable
          rows={attendance}
          branches={options?.branches ?? []}
          canManage={canManage}
          onEdit={editAttendance}
          t={t}
        />
      ) : (
        <LeaveTable
          rows={timeOff}
          branches={options?.branches ?? []}
          canManage={canManage}
          saving={saving}
          onDecide={decide}
          t={t}
        />
      )}
    </AdminPage>
  );
}

function AttendanceForm({
  draft,
  setDraft,
  branches,
  employees,
  saving,
  error,
  onSubmit,
  t,
}: AttendanceFormProps) {
  const scopedEmployees = employees.filter(
    (item) => !draft.branchId || item.branchIds.includes(draft.branchId),
  );
  const fieldError = (name: string) => getFieldError(error?.fieldErrors ?? {}, name);
  return (
    <form onSubmit={onSubmit}>
      <FormCard
        title={draft.versionNumber ? t('Edit attendance') : t('Record attendance')}
        description={t('Save one employee attendance record for the selected business date.')}
      >
        <div className="attendance-grid">
          <Field error={fieldError('branchId')} label={t('Branch')} htmlFor="record-branch">
            <SearchableSelect
              id="record-branch"
              required
              value={draft.branchId ? String(draft.branchId) : ''}
              onChange={(value) =>
                setDraft({ ...draft, branchId: Number(value), employeeId: 0 })
              }
              options={branches.map((item) => ({ value: String(item.id), label: item.name }))}
              placeholder={t('Select branch')}
              searchPlaceholder={t('Search branches')}
            />
          </Field>
          <Field error={fieldError('employeeId')} label={t('Employee')} htmlFor="record-employee">
            <SearchableSelect
              id="record-employee"
              required
              value={draft.employeeId ? String(draft.employeeId) : ''}
              onChange={(value) => setDraft({ ...draft, employeeId: Number(value) })}
              options={scopedEmployees.map((item) => ({
                value: String(item.id),
                label: `${item.code} · ${item.name}`,
              }))}
              placeholder={t('Select employee')}
              searchPlaceholder={t('Search employees')}
            />
          </Field>
          <Field error={fieldError('date')} label={t('Date')} htmlFor="record-date">
            <TextInput
              id="record-date"
              required
              type="date"
              value={draft.date}
              onChange={(event) => setDraft({ ...draft, date: event.target.value })}
            />
          </Field>
          <Field error={fieldError('status')} label={t('Status')} htmlFor="record-status">
            <SelectInput
              id="record-status"
              value={draft.status}
              onChange={(event) => setDraft({ ...draft, status: event.target.value })}
            >
              {['PRESENT', 'ABSENT', 'LEAVE', 'HALF_DAY'].map((value) => (
                <option key={value} value={value}>
                  {t(value.replace('_', ' '))}
                </option>
              ))}
            </SelectInput>
          </Field>
          {(
            [
              ['Scheduled', 'scheduledMinutes'],
              ['Worked', 'workedMinutes'],
              ['Break', 'breakMinutes'],
              ['Late', 'lateMinutes'],
              ['Overtime', 'overtimeMinutes'],
            ] as const
          ).map(([label, key]) => (
            <Field error={fieldError(key)} key={key} label={t(`${label} minutes`)} htmlFor={`record-${key}`}>
              <TextInput
                id={`record-${key}`}
                type="number"
                min="0"
                max="1440"
                value={draft[key]}
                onChange={(event) => setDraft({ ...draft, [key]: Number(event.target.value) })}
              />
            </Field>
          ))}
          <Field error={fieldError('checkInAtUtc')} label={t('Check in')} htmlFor="record-in" optional>
            <TextInput
              id="record-in"
              type="datetime-local"
              value={draft.checkInAtUtc ?? ''}
              onChange={(event) => setDraft({ ...draft, checkInAtUtc: event.target.value || null })}
            />
          </Field>
          <Field error={fieldError('checkOutAtUtc')} label={t('Check out')} htmlFor="record-out" optional>
            <TextInput
              id="record-out"
              type="datetime-local"
              value={draft.checkOutAtUtc ?? ''}
              onChange={(event) =>
                setDraft({ ...draft, checkOutAtUtc: event.target.value || null })
              }
            />
          </Field>
        </div>
      </FormCard>
      <SaveBar
        message={t('Save attendance for the selected employee and business date.')}
        primaryAction={
          <ActionButton isLoading={saving} type="submit">
            {t('Save attendance')}
          </ActionButton>
        }
        secondaryActions={
          draft.versionNumber ? (
            <ActionButton
              type="button"
              variant="secondary"
              onClick={() => setDraft(emptyAttendance(draft.date))}
            >
              {t('Discard')}
            </ActionButton>
          ) : undefined
        }
      />
    </form>
  );
}

function LeaveForm({ draft, setDraft, branches, employees, saving, error, onSubmit, t }: LeaveFormProps) {
  const scopedEmployees = employees.filter(
    (employee) => !draft.branchId || employee.branchIds.includes(draft.branchId),
  );
  const fieldError = (name: string) => getFieldError(error?.fieldErrors ?? {}, name);
  return (
    <form onSubmit={onSubmit}>
      <FormCard
        title={t('New time-off request')}
        description={t('Create a branch-scoped or employee-wide leave request.')}
      >
        <div className="attendance-grid">
          <Field error={fieldError('branchId')} label={t('Branch')} htmlFor="leave-branch" optional>
            <SearchableSelect
              id="leave-branch"
              value={draft.branchId ? String(draft.branchId) : ''}
              onChange={(value) =>
                setDraft({
                  ...draft,
                  branchId: value ? Number(value) : null,
                  employeeId: 0,
                })
              }
              options={branches.map((branch) => ({ value: String(branch.id), label: branch.name }))}
              placeholder={t('All assigned branches')}
              searchPlaceholder={t('Search branches')}
            />
          </Field>
          <Field error={fieldError('employeeId')} label={t('Employee')} htmlFor="leave-employee">
            <SearchableSelect
              id="leave-employee"
              required
              value={draft.employeeId ? String(draft.employeeId) : ''}
              onChange={(value) => setDraft({ ...draft, employeeId: Number(value) })}
              options={scopedEmployees.map((employee) => ({
                value: String(employee.id),
                label: `${employee.code} · ${employee.name}`,
              }))}
              placeholder={t('Select employee')}
              searchPlaceholder={t('Search employees')}
            />
          </Field>
          <Field error={fieldError('type')} label={t('Type')} htmlFor="leave-type">
            <SelectInput
              id="leave-type"
              value={draft.type}
              onChange={(event) => setDraft({ ...draft, type: event.target.value })}
            >
              {['ANNUAL_LEAVE', 'SICK_LEAVE', 'UNPAID_LEAVE', 'OTHER'].map((value) => (
                <option key={value} value={value}>
                  {t(value.replaceAll('_', ' '))}
                </option>
              ))}
            </SelectInput>
          </Field>
          <Field error={fieldError('startDate')} label={t('Start date')} htmlFor="leave-start">
            <TextInput
              id="leave-start"
              required
              type="date"
              value={draft.startDate}
              onChange={(event) => setDraft({ ...draft, startDate: event.target.value })}
            />
          </Field>
          <Field error={fieldError('endDate')} label={t('End date')} htmlFor="leave-end">
            <TextInput
              id="leave-end"
              required
              type="date"
              min={draft.startDate}
              value={draft.endDate}
              onChange={(event) => setDraft({ ...draft, endDate: event.target.value })}
            />
          </Field>
          <Field error={fieldError('startTime')} label={t('Start time')} htmlFor="leave-start-time" optional>
            <TextInput
              id="leave-start-time"
              type="time"
              value={draft.startTime ?? ''}
              onChange={(event) => setDraft({ ...draft, startTime: event.target.value || null })}
            />
          </Field>
          <Field error={fieldError('endTime')} label={t('End time')} htmlFor="leave-end-time" optional>
            <TextInput
              id="leave-end-time"
              type="time"
              value={draft.endTime ?? ''}
              onChange={(event) => setDraft({ ...draft, endTime: event.target.value || null })}
            />
          </Field>
          <Field error={fieldError('reason')} label={t('Reason')} htmlFor="leave-reason">
            <TextInput
              id="leave-reason"
              required
              maxLength={1000}
              value={draft.reason}
              onChange={(event) => setDraft({ ...draft, reason: event.target.value })}
            />
          </Field>
        </div>
      </FormCard>
      <SaveBar
        message={t('Create the time-off request for approval.')}
        primaryAction={
          <ActionButton isLoading={saving} type="submit">
            {t('Create request')}
          </ActionButton>
        }
      />
    </form>
  );
}

function AttendanceTable({ rows, branches, canManage, onEdit, t }: AttendanceTableProps) {
  const names = new Map(branches.map((branch) => [branch.id, branch.name]));
  const manageable = new Set(
    branches.filter((branch) => branch.canManage).map((branch) => branch.id),
  );
  return (
    <IndexTable
      ariaLabel={t('Attendance records')}
      columns="110px minmax(190px, 1fr) minmax(160px, .8fr) 110px 90px 90px 80px"
      empty={t('No attendance records in this period.')}
      headers={[
        t('Date'),
        t('Employee'),
        t('Branch'),
        t('Status'),
        t('Worked'),
        t('Late'),
        t('Actions'),
      ]}
    >
      {rows.map((row) => (
        <IndexRow key={row.id}>
          <IndexCell>{displayDate(row.date)}</IndexCell>
          <IndexCell>
            <strong>{row.employeeName}</strong>
            <small>{row.employeeCode}</small>
          </IndexCell>
          <IndexCell>{names.get(row.branchId) as string}</IndexCell>
          <IndexCell>
            <span className={`status-pill status-${row.status.toLowerCase()}`}>
              {t(row.status.replace('_', ' '))}
            </span>
          </IndexCell>
          <IndexCell className="is-numeric">{row.workedMinutes}m</IndexCell>
          <IndexCell className="is-numeric">{row.lateMinutes}m</IndexCell>
          <IndexCell className="resource-index__actions">
            {canManage && manageable.has(row.branchId) && (
              <ActionButton type="button" onClick={() => onEdit(row)}>
                {t('Edit')}
              </ActionButton>
            )}
          </IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

function LeaveTable({ rows, branches, canManage, saving, onDecide, t }: LeaveTableProps) {
  const names = new Map(branches.map((item) => [item.id, item.name]));
  return (
    <IndexTable
      ariaLabel={t('Time-off requests')}
      columns="minmax(190px, 1fr) 130px minmax(160px, .8fr) minmax(160px, 1fr) 100px minmax(210px, auto)"
      empty={t('No time-off requests in this period.')}
      headers={[t('Employee'), t('Period'), t('Branch'), t('Reason'), t('Status'), t('Actions')]}
    >
      {rows.map((item) => (
        <IndexRow key={item.id}>
          <IndexCell>
            <strong>{item.employeeName}</strong>
            <small>{t(item.type.replaceAll('_', ' '))}</small>
          </IndexCell>
          <IndexCell>
            {displayDate(item.startDate)} → {displayDate(item.endDate)}
          </IndexCell>
          <IndexCell>
            {(item.branchId ? names.get(item.branchId) : null) || t('All assigned branches')}
          </IndexCell>
          <IndexCell>{item.reason}</IndexCell>
          <IndexCell>
            <span className={`status-pill status-${item.status.toLowerCase()}`}>
              {t(item.status)}
            </span>
          </IndexCell>
          <IndexCell className="resource-index__actions">
            {canManage && item.status === 'PENDING' && (
              <>
                <ActionButton
                  disabled={saving}
                  onClick={() => onDecide(item, 'APPROVED')}
                  type="button"
                >
                  {t('Approve')}
                </ActionButton>
                <ActionButton
                  disabled={saving}
                  onClick={() => onDecide(item, 'REJECTED')}
                  type="button"
                >
                  {t('Reject')}
                </ActionButton>
                <ActionButton
                  disabled={saving}
                  onClick={() => onDecide(item, 'CANCELLED')}
                  type="button"
                >
                  {t('Cancel')}
                </ActionButton>
              </>
            )}
          </IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

function toUtc(value?: string | null) {
  return value ? new Date(value).toISOString() : null;
}

function toLocalInput(value?: string | null) {
  if (!value) return null;
  const date = new Date(value);
  const local = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return local.toISOString().slice(0, 16);
}
