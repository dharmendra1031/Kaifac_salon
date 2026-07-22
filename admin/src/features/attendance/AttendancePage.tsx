import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from "react";
import { useAuth } from "../../app/AuthProvider";
import { useLocale } from "../../app/LocaleProvider";
import { ApiError } from "../../core/apiClient";
import {
  Button,
  Field,
  InlineAlert,
  PageLoader,
  TextInput,
} from "../../shared/ui";
import {
  createTimeOff,
  decideTimeOff,
  getAttendance,
  getAttendanceOptions,
  getTimeOff,
  saveAttendance,
} from "./attendanceApi";
import type {
  AttendanceOptions,
  AttendanceRecord,
  CreateTimeOffPayload,
  SaveAttendancePayload,
  TimeOffRecord,
} from "./attendanceTypes";
import "./attendance.css";

type Tab = "attendance" | "time-off";
const emptyAttendance = (date = ""): SaveAttendancePayload => ({
  branchId: "",
  employeeId: "",
  date,
  status: "PRESENT",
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
const emptyLeave = (date = ""): CreateTimeOffPayload => ({
  employeeId: "",
  branchId: null,
  startDate: date,
  endDate: date,
  startTime: null,
  endTime: null,
  type: "ANNUAL_LEAVE",
  reason: "",
});

export function AttendancePage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken ?? "";
  const canManage =
    session?.user.permissions.includes("attendance.manage") ?? false;
  const [tab, setTab] = useState<Tab>("attendance");
  const [options, setOptions] = useState<AttendanceOptions | null>(null);
  const [branchId, setBranchId] = useState("");
  const [employeeId, setEmployeeId] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [attendance, setAttendance] = useState<AttendanceRecord[]>([]);
  const [timeOff, setTimeOff] = useState<TimeOffRecord[]>([]);
  const [attendanceDraft, setAttendanceDraft] =
    useState<SaveAttendancePayload>(emptyAttendance());
  const [leaveDraft, setLeaveDraft] =
    useState<CreateTimeOffPayload>(emptyLeave());
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState("");

  const employees = useMemo(
    () =>
      options?.employees.filter(
        (x) => !branchId || x.branchIds.includes(branchId),
      ) ?? [],
    [options, branchId],
  );
  const manageableBranches = options?.branches.filter((x) => x.canManage) ?? [];
  const loadRows = useCallback(
    async (currentTab = tab) => {
      if (!token || !from || !to) return;
      setLoading(true);
      setError(null);
      try {
        if (currentTab === "attendance")
          setAttendance(
            await getAttendance(token, { branchId, employeeId, from, to }),
          );
        else
          setTimeOff(
            await getTimeOff(token, { branchId, employeeId, from, to }),
          );
      } catch (value) {
        setError(value as ApiError);
      } finally {
        setLoading(false);
      }
    },
    [token, tab, branchId, employeeId, from, to],
  );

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
    window.scrollTo({ top: 0, behavior: "smooth" });
  }
  async function submitAttendance(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setNotice("");
    try {
      await saveAttendance(token, {
        ...attendanceDraft,
        checkInAtUtc: toUtc(attendanceDraft.checkInAtUtc),
        checkOutAtUtc: toUtc(attendanceDraft.checkOutAtUtc),
      });
      setNotice(t("Attendance saved successfully."));
      setAttendanceDraft(emptyAttendance(options?.todayLocalDate));
      await loadRows("attendance");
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
    setNotice("");
    try {
      await createTimeOff(token, leaveDraft);
      setNotice(t("Time-off request created."));
      setLeaveDraft(emptyLeave(options?.todayLocalDate));
      await loadRows("time-off");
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
      await loadRows("time-off");
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  if (!options && loading)
    return <PageLoader label={t("Loading attendance workspace...")} />;
  return (
    <div className="attendance-page">
      <header className="module-hero">
        <div>
          <span className="eyebrow">{t("Employee operations")}</span>
          <h1>{t("Attendance & time off")}</h1>
          <p>
            {t(
              "Record daily attendance and manage employee leave with branch-scoped access.",
            )}
          </p>
        </div>
      </header>
      {error && (
        <InlineAlert title={t("Request failed")} message={error.message} />
      )}
      {notice && (
        <InlineAlert title={t("Success")} message={notice} tone="success" />
      )}
      <nav className="attendance-tabs" aria-label={t("Attendance workspace")}>
        <button
          type="button"
          aria-current={tab === "attendance" ? "page" : undefined}
          className={tab === "attendance" ? "is-active" : ""}
          onClick={() => setTab("attendance")}
        >
          {t("Attendance")}
        </button>
        <button
          type="button"
          aria-current={tab === "time-off" ? "page" : undefined}
          className={tab === "time-off" ? "is-active" : ""}
          onClick={() => setTab("time-off")}
        >
          {t("Time off")}
        </button>
      </nav>
      <section className="attendance-filters">
        <Field label={t("Branch")} htmlFor="attendance-branch">
          <select
            id="attendance-branch"
            value={branchId}
            onChange={(e) => {
              setBranchId(e.target.value);
              setEmployeeId("");
            }}
          >
            <option value="">{t("All accessible branches")}</option>
            {options?.branches.map((x) => (
              <option key={x.id} value={x.id}>
                {x.code} · {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("Employee")} htmlFor="attendance-employee">
          <select
            id="attendance-employee"
            value={employeeId}
            onChange={(e) => setEmployeeId(e.target.value)}
          >
            <option value="">{t("All employees")}</option>
            {employees.map((x) => (
              <option key={x.id} value={x.id}>
                {x.code} · {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("From")} htmlFor="attendance-from">
          <TextInput
            id="attendance-from"
            type="date"
            value={from}
            onChange={(e) => setFrom(e.target.value)}
          />
        </Field>
        <Field label={t("To")} htmlFor="attendance-to">
          <TextInput
            id="attendance-to"
            type="date"
            value={to}
            onChange={(e) => setTo(e.target.value)}
          />
        </Field>
      </section>
      {canManage && tab === "attendance" && (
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
      {canManage && tab === "time-off" && (
        <ScopedLeaveForm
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
        <PageLoader label={t("Loading records...")} />
      ) : tab === "attendance" ? (
        <ScopedAttendanceTable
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

function AttendanceForm({
  draft,
  setDraft,
  branches,
  employees,
  saving,
  onSubmit,
  t,
}: any) {
  const scopedEmployees = employees.filter(
    (x: any) => !draft.branchId || x.branchIds.includes(draft.branchId),
  );
  return (
    <form className="attendance-editor" onSubmit={onSubmit}>
      <h2>
        {draft.versionNumber ? t("Edit attendance") : t("Record attendance")}
      </h2>
      <div className="attendance-grid">
        <Field label={t("Branch")} htmlFor="record-branch">
          <select
            id="record-branch"
            required
            value={draft.branchId}
            onChange={(e) =>
              setDraft({ ...draft, branchId: e.target.value, employeeId: "" })
            }
          >
            <option value="">{t("Select branch")}</option>
            {branches.map((x: any) => (
              <option key={x.id} value={x.id}>
                {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("Employee")} htmlFor="record-employee">
          <select
            id="record-employee"
            required
            value={draft.employeeId}
            onChange={(e) => setDraft({ ...draft, employeeId: e.target.value })}
          >
            <option value="">{t("Select employee")}</option>
            {scopedEmployees.map((x: any) => (
              <option key={x.id} value={x.id}>
                {x.code} · {x.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("Date")} htmlFor="record-date">
          <TextInput
            id="record-date"
            required
            type="date"
            value={draft.date}
            onChange={(e) => setDraft({ ...draft, date: e.target.value })}
          />
        </Field>
        <Field label={t("Status")} htmlFor="record-status">
          <select
            id="record-status"
            value={draft.status}
            onChange={(e) => setDraft({ ...draft, status: e.target.value })}
          >
            {["PRESENT", "ABSENT", "LEAVE", "HALF_DAY"].map((x) => (
              <option key={x}>{x.replace("_", " ")}</option>
            ))}
          </select>
        </Field>
        {(
          [
            ["Scheduled", "scheduledMinutes"],
            ["Worked", "workedMinutes"],
            ["Break", "breakMinutes"],
            ["Late", "lateMinutes"],
            ["Overtime", "overtimeMinutes"],
          ] as const
        ).map(([label, key]) => (
          <Field
            key={key}
            label={t(`${label} minutes`)}
            htmlFor={`record-${key}`}
          >
            <TextInput
              id={`record-${key}`}
              type="number"
              min="0"
              max="1440"
              value={draft[key]}
              onChange={(e) =>
                setDraft({ ...draft, [key]: Number(e.target.value) })
              }
            />
          </Field>
        ))}
        <Field label={t("Check in")} htmlFor="record-in" optional>
          <TextInput
            id="record-in"
            type="datetime-local"
            value={draft.checkInAtUtc ?? ""}
            onChange={(e) =>
              setDraft({ ...draft, checkInAtUtc: e.target.value || null })
            }
          />
        </Field>
        <Field label={t("Check out")} htmlFor="record-out" optional>
          <TextInput
            id="record-out"
            type="datetime-local"
            value={draft.checkOutAtUtc ?? ""}
            onChange={(e) =>
              setDraft({ ...draft, checkOutAtUtc: e.target.value || null })
            }
          />
        </Field>
      </div>
      <div className="editor-actions">
        <Button isLoading={saving} type="submit">
          {t("Save attendance")}
        </Button>
        {draft.versionNumber && (
          <Button
            type="button"
            variant="ghost"
            onClick={() => setDraft(emptyAttendance(draft.date))}
          >
            {t("Cancel edit")}
          </Button>
        )}
      </div>
    </form>
  );
}
function LeaveTable({ rows, branches, canManage, saving, onDecide, t }: any) {
  const names = new Map(branches.map((x: any) => [x.id, x.name]));
  return (
    <section className="attendance-list">
      <h2>{t("Time-off requests")}</h2>
      {!rows.length ? (
        <p className="empty-state">
          {t("No time-off requests in this period.")}
        </p>
      ) : (
        <div className="leave-cards">
          {rows.map((x: any) => (
            <article key={x.id}>
              <div>
                <span
                  className={`status-pill status-${x.status.toLowerCase()}`}
                >
                  {x.status}
                </span>
                <h3>{x.employeeName}</h3>
                <p>
                  {x.startDate} → {x.endDate} ·{" "}
                  {(names.get(x.branchId) as string) ||
                    t("All assigned branches")}
                </p>
                <small>
                  {x.type.replaceAll("_", " ")} · {x.reason}
                </small>
              </div>
              {canManage && x.status === "PENDING" && (
                <div className="editor-actions">
                  <Button
                    disabled={saving}
                    onClick={() => onDecide(x, "APPROVED")}
                  >
                    {t("Approve")}
                  </Button>
                  <Button
                    disabled={saving}
                    variant="secondary"
                    onClick={() => onDecide(x, "REJECTED")}
                  >
                    {t("Reject")}
                  </Button>
                  <Button
                    disabled={saving}
                    variant="ghost"
                    onClick={() => onDecide(x, "CANCELLED")}
                  >
                    {t("Cancel")}
                  </Button>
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

function ScopedLeaveForm({
  draft,
  setDraft,
  branches,
  employees,
  saving,
  onSubmit,
  t,
}: any) {
  const scopedEmployees = employees.filter(
    (employee: any) =>
      !draft.branchId || employee.branchIds.includes(draft.branchId),
  );
  return (
    <form className="attendance-editor" onSubmit={onSubmit}>
      <h2>{t("New time-off request")}</h2>
      <div className="attendance-grid">
        <Field label={t("Branch")} htmlFor="leave-branch" optional>
          <select
            id="leave-branch"
            value={draft.branchId ?? ""}
            onChange={(event) =>
              setDraft({
                ...draft,
                branchId: event.target.value || null,
                employeeId: "",
              })
            }
          >
            <option value="">{t("All assigned branches")}</option>
            {branches.map((branch: any) => (
              <option key={branch.id} value={branch.id}>
                {branch.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("Employee")} htmlFor="leave-employee">
          <select
            id="leave-employee"
            required
            value={draft.employeeId}
            onChange={(event) =>
              setDraft({ ...draft, employeeId: event.target.value })
            }
          >
            <option value="">{t("Select employee")}</option>
            {scopedEmployees.map((employee: any) => (
              <option key={employee.id} value={employee.id}>
                {employee.code} · {employee.name}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t("Type")} htmlFor="leave-type">
          <select
            id="leave-type"
            value={draft.type}
            onChange={(event) =>
              setDraft({ ...draft, type: event.target.value })
            }
          >
            {["ANNUAL_LEAVE", "SICK_LEAVE", "UNPAID_LEAVE", "OTHER"].map(
              (value) => (
                <option key={value}>{value.replaceAll("_", " ")}</option>
              ),
            )}
          </select>
        </Field>
        <Field label={t("Start date")} htmlFor="leave-start">
          <TextInput
            id="leave-start"
            required
            type="date"
            value={draft.startDate}
            onChange={(event) =>
              setDraft({ ...draft, startDate: event.target.value })
            }
          />
        </Field>
        <Field label={t("End date")} htmlFor="leave-end">
          <TextInput
            id="leave-end"
            required
            type="date"
            min={draft.startDate}
            value={draft.endDate}
            onChange={(event) =>
              setDraft({ ...draft, endDate: event.target.value })
            }
          />
        </Field>
        <Field label={t("Start time")} htmlFor="leave-start-time" optional>
          <TextInput
            id="leave-start-time"
            type="time"
            value={draft.startTime ?? ""}
            onChange={(event) =>
              setDraft({ ...draft, startTime: event.target.value || null })
            }
          />
        </Field>
        <Field label={t("End time")} htmlFor="leave-end-time" optional>
          <TextInput
            id="leave-end-time"
            type="time"
            value={draft.endTime ?? ""}
            onChange={(event) =>
              setDraft({ ...draft, endTime: event.target.value || null })
            }
          />
        </Field>
        <Field label={t("Reason")} htmlFor="leave-reason">
          <TextInput
            id="leave-reason"
            required
            maxLength={1000}
            value={draft.reason}
            onChange={(event) =>
              setDraft({ ...draft, reason: event.target.value })
            }
          />
        </Field>
      </div>
      <Button isLoading={saving} type="submit">
        {t("Create request")}
      </Button>
    </form>
  );
}

function ScopedAttendanceTable({ rows, branches, canManage, onEdit, t }: any) {
  const names = new Map(
    branches.map((branch: any) => [branch.id, branch.name]),
  );
  const manageable = new Set(
    branches
      .filter((branch: any) => branch.canManage)
      .map((branch: any) => branch.id),
  );
  return (
    <section className="attendance-list">
      <h2>{t("Attendance records")}</h2>
      {!rows.length ? (
        <p className="empty-state">
          {t("No attendance records in this period.")}
        </p>
      ) : (
        <div className="table-scroll">
          <table>
            <thead>
              <tr>
                <th>{t("Date")}</th>
                <th>{t("Employee")}</th>
                <th>{t("Branch")}</th>
                <th>{t("Status")}</th>
                <th>{t("Worked")}</th>
                <th>{t("Late")}</th>
                <th>
                  <span className="sr-only">{t("Actions")}</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {rows.map((row: any) => (
                <tr key={row.id}>
                  <td>{row.date}</td>
                  <td>
                    <strong>{row.employeeName}</strong>
                    <small>{row.employeeCode}</small>
                  </td>
                  <td>{names.get(row.branchId) as string}</td>
                  <td>
                    <span
                      className={`status-pill status-${row.status.toLowerCase()}`}
                    >
                      {row.status.replace("_", " ")}
                    </span>
                  </td>
                  <td>{row.workedMinutes}m</td>
                  <td>{row.lateMinutes}m</td>
                  <td>
                    {canManage && manageable.has(row.branchId) && (
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => onEdit(row)}
                      >
                        {t("Edit")}
                      </Button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
