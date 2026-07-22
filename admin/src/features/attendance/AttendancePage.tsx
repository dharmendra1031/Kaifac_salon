import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { Button, Field, InlineAlert, PageLoader, TextInput } from '../../shared/ui';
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
  AttendanceRecord,
  CreateTimeOffPayload,
  SaveAttendancePayload,
  TimeOffRecord,
} from './attendanceTypes';
import './attendance.css';

type Tab = 'attendance' | 'time-off';

const emptyAttendance = (date = ''): SaveAttendancePayload => ({
  branchId: '',
  employeeId: '',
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
  employeeId: '',
  branchId: null,
  startDate: date,
  endDate: date,
  startTime: null,
  endTime: null,
  type: 'ANNUAL_LEAVE',
  reason: '',
});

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

  const employees = useMemo(
    () => options?.employees.filter((item) => !branchId || item.branchIds.includes(branchId)) ?? [],
    [options, branchId],
  );
  const manageableBranches = options?.branches.filter((item) => item.canManage) ?? [];

  const loadRows = useCallback(async (currentTab = tab) => {
    if (!token || !from || !to) return;
    setLoading(true);
    setError(null);
    try {
      if (currentTab === 'attendance') {
        setAttendance(await getAttendance(token, { branchId, employeeId, from, to }));
      } else {
        setTimeOff(await getTimeOff(token, { branchId, employeeId, from, to }));
      }
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setLoading(false);
    }
  }, [token, tab, branchId, employeeId, from, to]);

  useEffect(() => {
    if (!token) return;
    getAttendanceOptions(token)
      .then((value) => {
        setOptions(value);
        setFrom(value.todayLocalDate);
        setTo(value.todayLocalDate);
        setAttendanceDraft(emptyAttendance(value.todayLocalDate));
        setLeaveDraft(emptyLeave(value.todayLocalDate));
      })
      .catch((value) => setError(value as ApiError));
  }, [token]);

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
      setError(value as ApiError);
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
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  async function decide(row: TimeOffRecord, status: string) {
    setSaving(true);
    setError(null);
    try {
      await decideTimeOff(token, row.id, status, row.versionNumber);
      setNotice(t(`Time-off request ${status.toLowerCase()}.`));
      await loadRows('time-off');
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  if (!options && loading) return <PageLoader label={t('Loading attendance workspace...')} />;

  const rowCount = tab === 'attendance' ? attendance.length : timeOff.length;

  return (
    <div className="attendance-page">
      <PageHeader
        breadcrumbs={['Employees']}
        title={t('Attendance & time off')}
        subtitle={t('Record attendance, review leave requests and keep branch-scoped employee operations clear.')}
        badge={`${rowCount} ${tab === 'attendance' ? t('records') : t('requests')}`}
      />

      {error && <InlineAlert title={t('Request failed')} message={error.message} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      <section className="resource-index attendance-resource-index">
        <nav className="resource-index__tabs attendance-tabs" aria-label={t('Attendance workspace')}>
          <button
            aria-current={tab === 'attendance' ? 'page' : undefined}
            className={tab === 'attendance' ? 'is-active' : ''}
            onClick={() => setTab('attendance')}
            type="button"
          >
            {t('Attendance')}
          </button>
          <button
            aria-current={tab === 'time-off' ? 'page' : undefined}
            className={tab === 'time-off' ? 'is-active' : ''}
            onClick={() => setTab('time-off')}
            type="button"
          >
            {t('Time off')}
          </button>
        </nav>

        <div className="resource-index__toolbar attendance-filters">
          <Field label={t('Branch')} htmlFor="attendance-branch">
            <select
              id="attendance-branch"
              value={branchId}
              onChange={(event) => {
                setBranchId(event.target.value);
                setEmployeeId('');
              }}
            >
              <option value="">{t('All accessible branches')}</option>
              {options?.branches.map((item) => (
                <option key={item.id} value={item.id}>{item.code} · {item.name}</option>
              ))}
            </select>
          </Field>
          <Field label={t('Employee')} htmlFor="attendance-employee">
            <select id="attendance-employee" value={employeeId} onChange={(event) => setEmployeeId(event.target.value)}>
              <option value="">{t('All employees')}</option>
              {employees.map((item) => (
                <option key={item.id} value={item.id}>{item.code} · {item.name}</option>
              ))}
            </select>
          </Field>
          <Field label={t('From')} htmlFor="attendance-from">
            <TextInput id="attendance-from" type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
          </Field>
          <Field label={t('To')} htmlFor="attendance-to">
            <TextInput id="attendance-to" type="date" value={to} onChange={(event) => setTo(event.target.value)} />
          </Field>
        </div>
      </section>

      {canManage && tab === 'attendance' && (
        <AttendanceForm
          draft={attendanceDraft}
          setDraft={setAttendanceDraft}
          branches={manageableBranches}
          employees={options?.employees ?? []}
          saving={saving}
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
    </div>
  );
}

function AttendanceForm({ draft, setDraft, branches, employees, saving, onSubmit, t }: any) {
  const scopedEmployees = employees.filter(
    (item: any) => !draft.branchId || item.branchIds.includes(draft.branchId),
  );
  return (
    <form className="attendance-editor" onSubmit={onSubmit}>
      <header className="shopify-section__header">
        <div>
          <h2>{draft.versionNumber ? t('Edit attendance') : t('Record attendance')}</h2>
          <p>{t('Save one employee attendance record for the selected business date.')}</p>
        </div>
      </header>
      <div className="attendance-grid">
        <Field label={t('Branch')} htmlFor="record-branch">
          <select
            id="record-branch"
            required
            value={draft.branchId}
            onChange={(event) => setDraft({ ...draft, branchId: event.target.value, employeeId: '' })}
          >
            <option value="">{t('Select branch')}</option>
            {branches.map((item: any) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
        </Field>
        <Field label={t('Employee')} htmlFor="record-employee">
          <select id="record-employee" required value={draft.employeeId} onChange={(event) => setDraft({ ...draft, employeeId: event.target.value })}>
            <option value="">{t('Select employee')}</option>
            {scopedEmployees.map((item: any) => <option key={item.id} value={item.id}>{item.code} · {item.name}</option>)}
          </select>
        </Field>
        <Field label={t('Date')} htmlFor="record-date">
          <TextInput id="record-date" required type="date" value={draft.date} onChange={(event) => setDraft({ ...draft, date: event.target.value })} />
        </Field>
        <Field label={t('Status')} htmlFor="record-status">
          <select id="record-status" value={draft.status} onChange={(event) => setDraft({ ...draft, status: event.target.value })}>
            {['PRESENT', 'ABSENT', 'LEAVE', 'HALF_DAY'].map((value) => <option key={value}>{value.replace('_', ' ')}</option>)}
          </select>
        </Field>
        {([
          ['Scheduled', 'scheduledMinutes'],
          ['Worked', 'workedMinutes'],
          ['Break', 'breakMinutes'],
          ['Late', 'lateMinutes'],
          ['Overtime', 'overtimeMinutes'],
        ] as const).map(([label, key]) => (
          <Field key={key} label={t(`${label} minutes`)} htmlFor={`record-${key}`}>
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
        <Field label={t('Check in')} htmlFor="record-in" optional>
          <TextInput id="record-in" type="datetime-local" value={draft.checkInAtUtc ?? ''} onChange={(event) => setDraft({ ...draft, checkInAtUtc: event.target.value || null })} />
        </Field>
        <Field label={t('Check out')} htmlFor="record-out" optional>
          <TextInput id="record-out" type="datetime-local" value={draft.checkOutAtUtc ?? ''} onChange={(event) => setDraft({ ...draft, checkOutAtUtc: event.target.value || null })} />
        </Field>
      </div>
      <div className="editor-actions">
        {draft.versionNumber && (
          <Button type="button" variant="secondary" onClick={() => setDraft(emptyAttendance(draft.date))}>
            {t('Discard')}
          </Button>
        )}
        <Button isLoading={saving} type="submit">{t('Save attendance')}</Button>
      </div>
    </form>
  );
}

function LeaveForm({ draft, setDraft, branches, employees, saving, onSubmit, t }: any) {
  const scopedEmployees = employees.filter(
    (employee: any) => !draft.branchId || employee.branchIds.includes(draft.branchId),
  );
  return (
    <form className="attendance-editor" onSubmit={onSubmit}>
      <header className="shopify-section__header">
        <div>
          <h2>{t('New time-off request')}</h2>
          <p>{t('Create a branch-scoped or employee-wide leave request.')}</p>
        </div>
      </header>
      <div className="attendance-grid">
        <Field label={t('Branch')} htmlFor="leave-branch" optional>
          <select
            id="leave-branch"
            value={draft.branchId ?? ''}
            onChange={(event) => setDraft({ ...draft, branchId: event.target.value || null, employeeId: '' })}
          >
            <option value="">{t('All assigned branches')}</option>
            {branches.map((branch: any) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}
          </select>
        </Field>
        <Field label={t('Employee')} htmlFor="leave-employee">
          <select id="leave-employee" required value={draft.employeeId} onChange={(event) => setDraft({ ...draft, employeeId: event.target.value })}>
            <option value="">{t('Select employee')}</option>
            {scopedEmployees.map((employee: any) => <option key={employee.id} value={employee.id}>{employee.code} · {employee.name}</option>)}
          </select>
        </Field>
        <Field label={t('Type')} htmlFor="leave-type">
          <select id="leave-type" value={draft.type} onChange={(event) => setDraft({ ...draft, type: event.target.value })}>
            {['ANNUAL_LEAVE', 'SICK_LEAVE', 'UNPAID_LEAVE', 'OTHER'].map((value) => <option key={value}>{value.replaceAll('_', ' ')}</option>)}
          </select>
        </Field>
        <Field label={t('Start date')} htmlFor="leave-start">
          <TextInput id="leave-start" required type="date" value={draft.startDate} onChange={(event) => setDraft({ ...draft, startDate: event.target.value })} />
        </Field>
        <Field label={t('End date')} htmlFor="leave-end">
          <TextInput id="leave-end" required type="date" min={draft.startDate} value={draft.endDate} onChange={(event) => setDraft({ ...draft, endDate: event.target.value })} />
        </Field>
        <Field label={t('Start time')} htmlFor="leave-start-time" optional>
          <TextInput id="leave-start-time" type="time" value={draft.startTime ?? ''} onChange={(event) => setDraft({ ...draft, startTime: event.target.value || null })} />
        </Field>
        <Field label={t('End time')} htmlFor="leave-end-time" optional>
          <TextInput id="leave-end-time" type="time" value={draft.endTime ?? ''} onChange={(event) => setDraft({ ...draft, endTime: event.target.value || null })} />
        </Field>
        <Field label={t('Reason')} htmlFor="leave-reason">
          <TextInput id="leave-reason" required maxLength={1000} value={draft.reason} onChange={(event) => setDraft({ ...draft, reason: event.target.value })} />
        </Field>
      </div>
      <div className="editor-actions">
        <Button isLoading={saving} type="submit">{t('Create request')}</Button>
      </div>
    </form>
  );
}

function AttendanceTable({ rows, branches, canManage, onEdit, t }: any) {
  const names = new Map(branches.map((branch: any) => [branch.id, branch.name]));
  const manageable = new Set(branches.filter((branch: any) => branch.canManage).map((branch: any) => branch.id));
  return (
    <section className="attendance-list">
      <header className="shopify-section__header">
        <div><h2>{t('Attendance records')}</h2><p>{rows.length} {t('records')}</p></div>
      </header>
      {!rows.length ? (
        <p className="empty-state">{t('No attendance records in this period.')}</p>
      ) : (
        <div className="table-scroll">
          <table>
            <thead>
              <tr>
                <th>{t('Date')}</th>
                <th>{t('Employee')}</th>
                <th>{t('Branch')}</th>
                <th>{t('Status')}</th>
                <th>{t('Worked')}</th>
                <th>{t('Late')}</th>
                <th><span className="sr-only">{t('Actions')}</span></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row: any) => (
                <tr key={row.id}>
                  <td>{row.date}</td>
                  <td><strong>{row.employeeName}</strong><small>{row.employeeCode}</small></td>
                  <td>{names.get(row.branchId) as string}</td>
                  <td><span className={`status-pill status-${row.status.toLowerCase()}`}>{row.status.replace('_', ' ')}</span></td>
                  <td>{row.workedMinutes}m</td>
                  <td>{row.lateMinutes}m</td>
                  <td>{canManage && manageable.has(row.branchId) && <Button type="button" variant="ghost" onClick={() => onEdit(row)}>{t('Edit')}</Button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function LeaveTable({ rows, branches, canManage, saving, onDecide, t }: any) {
  const names = new Map(branches.map((item: any) => [item.id, item.name]));
  return (
    <section className="attendance-list">
      <header className="shopify-section__header">
        <div><h2>{t('Time-off requests')}</h2><p>{rows.length} {t('requests')}</p></div>
      </header>
      {!rows.length ? (
        <p className="empty-state">{t('No time-off requests in this period.')}</p>
      ) : (
        <div className="leave-cards">
          {rows.map((item: any) => (
            <article key={item.id}>
              <div>
                <span className={`status-pill status-${item.status.toLowerCase()}`}>{item.status}</span>
                <h3>{item.employeeName}</h3>
                <p>{item.startDate} → {item.endDate} · {(names.get(item.branchId) as string) || t('All assigned branches')}</p>
                <small>{item.type.replaceAll('_', ' ')} · {item.reason}</small>
              </div>
              {canManage && item.status === 'PENDING' && (
                <div className="editor-actions">
                  <Button disabled={saving} onClick={() => onDecide(item, 'APPROVED')}>{t('Approve')}</Button>
                  <Button disabled={saving} variant="secondary" onClick={() => onDecide(item, 'REJECTED')}>{t('Reject')}</Button>
                  <Button disabled={saving} variant="ghost" onClick={() => onDecide(item, 'CANCELLED')}>{t('Cancel')}</Button>
                </div>
              )}
            </article>
          ))}
        </div>
      )}
    </section>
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
