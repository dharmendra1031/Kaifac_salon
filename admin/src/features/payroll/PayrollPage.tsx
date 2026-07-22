import {
  type FormEvent,
  useCallback,
  useEffect,
  useRef,
  useState,
} from "react";
import { useAuth } from "../../app/AuthProvider";
import { ApiError } from "../../core/apiClient";
import {
  Button,
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
} from "../../shared/ui";
import {
  approve,
  cancel,
  createPeriod,
  getPeriod,
  getPeriods,
  pay,
  recalculate,
  updateEntry,
} from "./payrollApi";
import type { PayrollEntry, PayrollPeriod } from "./payrollTypes";
import "./payroll.css";

interface EntryDraft {
  baseSalaryAmount: string;
  attendanceDeductionAmount: string;
  adjustmentAmount: string;
  notes: string;
}

export function PayrollPage() {
  const { session } = useAuth();
  const token = session?.accessToken ?? "";
  const permissions = new Set(session?.user.permissions ?? []);
  const canManage = permissions.has("payroll.manage");
  const canApprove = permissions.has("payroll.approve");
  const [periods, setPeriods] = useState<PayrollPeriod[]>([]);
  const [selected, setSelected] = useState<PayrollPeriod | null>(null);
  const [start, setStart] = useState(() => firstDayOfLocalMonth());
  const [end, setEnd] = useState(() => localDate());
  const [notes, setNotes] = useState("");
  const [editingEntry, setEditingEntry] = useState<PayrollEntry | null>(null);
  const [entryDraft, setEntryDraft] = useState<EntryDraft | null>(null);
  const [paymentReference, setPaymentReference] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState("");
  const submitLock = useRef(false);

  const loadPeriods = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    setError(null);
    try {
      const rows = await getPeriods(token);
      setPeriods(rows);
      setSelected((current) =>
        current ? (rows.find((row) => row.id === current.id) ?? current) : null,
      );
    } catch (value) {
      setPeriods([]);
      setSelected(null);
      setError(asApiError(value, "Unable to load payroll periods."));
    } finally {
      setLoading(false);
    }
  }, [token]);

  useEffect(() => {
    void loadPeriods();
  }, [loadPeriods]);

  async function openPeriod(id: string) {
    setLoading(true);
    setError(null);
    try {
      setSelected(await getPeriod(token, id));
    } catch (value) {
      setError(asApiError(value, "Unable to load payroll details."));
    } finally {
      setLoading(false);
    }
  }

  async function create(event: FormEvent) {
    event.preventDefault();
    if (submitLock.current) return;
    if (end < start) {
      setError(
        new ApiError(
          0,
          "Invalid payroll period",
          "End date must be on or after start date.",
        ),
      );
      return;
    }
    submitLock.current = true;
    setSaving(true);
    setError(null);
    setNotice("");
    try {
      const period = await createPeriod(
        token,
        start,
        end,
        notes.trim() || null,
      );
      setSelected(period);
      setNotes("");
      setNotice("Payroll period created and calculated.");
      await loadPeriods();
    } catch (value) {
      setError(asApiError(value, "Unable to create payroll period."));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  async function action(
    operation: () => Promise<PayrollPeriod>,
    message: string,
  ) {
    if (submitLock.current) return;
    submitLock.current = true;
    setSaving(true);
    setError(null);
    setNotice("");
    try {
      const period = await operation();
      setSelected(period);
      setNotice(message);
      await loadPeriods();
    } catch (value) {
      setError(asApiError(value, "Payroll action failed."));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  function beginEntryEdit(entry: PayrollEntry) {
    setError(null);
    setNotice("");
    setEditingEntry(entry);
    setEntryDraft({
      baseSalaryAmount: String(entry.baseSalaryAmount),
      attendanceDeductionAmount: String(entry.attendanceDeductionAmount),
      adjustmentAmount: String(entry.adjustmentAmount),
      notes: entry.notes ?? "",
    });
  }

  async function saveEntry(event: FormEvent) {
    event.preventDefault();
    if (!selected || !editingEntry || !entryDraft || submitLock.current) return;
    const baseSalaryAmount = Number(entryDraft.baseSalaryAmount);
    const attendanceDeductionAmount = Number(
      entryDraft.attendanceDeductionAmount,
    );
    const adjustmentAmount = Number(entryDraft.adjustmentAmount);
    if (
      ![baseSalaryAmount, attendanceDeductionAmount, adjustmentAmount].every(
        Number.isFinite,
      ) ||
      baseSalaryAmount < 0 ||
      attendanceDeductionAmount < 0
    ) {
      setError(
        new ApiError(
          0,
          "Invalid payroll values",
          "Salary and deduction must be non-negative numbers; adjustment must be a valid number.",
        ),
      );
      return;
    }
    submitLock.current = true;
    setSaving(true);
    setError(null);
    try {
      await updateEntry(token, selected.id, editingEntry.id, {
        baseSalaryAmount,
        attendanceDeductionAmount,
        adjustmentAmount,
        notes: entryDraft.notes.trim() || null,
        versionNumber: editingEntry.versionNumber,
      });
      setSelected(await getPeriod(token, selected.id));
      setEditingEntry(null);
      setEntryDraft(null);
      setNotice("Payroll entry updated.");
    } catch (value) {
      setError(asApiError(value, "Unable to update payroll entry."));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  async function recordPayment(event: FormEvent) {
    event.preventDefault();
    if (!selected || !paymentReference?.trim()) return;
    await action(
      () => pay(token, selected, paymentReference.trim()),
      "Payroll marked as paid.",
    );
    setPaymentReference(null);
  }

  if (loading && !periods.length)
    return <PageLoader label="Loading payroll workspace..." />;

  return (
    <div className="payroll-page">
      <header className="module-hero">
        <div>
          <span className="eyebrow">Employee operations</span>
          <h1>Payroll</h1>
          <p>
            Calculate attendance and commission snapshots, enter approved salary
            values, then approve and record payment.
          </p>
        </div>
      </header>
      {error && (
        <InlineAlert
          title={error.title || "Request failed"}
          message={error.message}
        />
      )}
      {notice && (
        <InlineAlert title="Success" message={notice} tone="success" />
      )}
      {canManage && (
        <form className="payroll-create" onSubmit={create}>
          <h2>New payroll period</h2>
          <Field label="Start date" htmlFor="pay-start">
            <TextInput
              id="pay-start"
              type="date"
              required
              value={start}
              onChange={(event) => setStart(event.target.value)}
            />
          </Field>
          <Field label="End date" htmlFor="pay-end">
            <TextInput
              id="pay-end"
              type="date"
              required
              min={start}
              value={end}
              onChange={(event) => setEnd(event.target.value)}
            />
          </Field>
          <Field label="Notes" htmlFor="pay-notes" optional>
            <TextInput
              id="pay-notes"
              maxLength={1000}
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
            />
          </Field>
          <Button isLoading={saving} type="submit">
            Create & calculate
          </Button>
        </form>
      )}
      <div className="payroll-layout">
        <section className="payroll-periods">
          <h2>Periods</h2>
          {periods.length === 0 && (
            <p className="empty-state">No payroll periods yet.</p>
          )}
          {periods.map((period) => (
            <button
              type="button"
              className={selected?.id === period.id ? "is-active" : ""}
              key={period.id}
              onClick={() => void openPeriod(period.id)}
            >
              <strong>{period.periodNumber}</strong>
              <span>
                {period.startDate} → {period.endDate}
              </span>
              <small>
                {period.status} · {money(period.netAmount, period)}
              </small>
            </button>
          ))}
        </section>
        <PayrollDetail
          period={selected}
          canManage={canManage}
          canApprove={canApprove}
          saving={saving}
          onEdit={beginEntryEdit}
          onRecalculate={() =>
            selected &&
            action(
              () => recalculate(token, selected.id),
              "Payroll recalculated.",
            )
          }
          onCancel={() =>
            selected &&
            action(() => cancel(token, selected), "Payroll cancelled.")
          }
          onApprove={() =>
            selected &&
            action(() => approve(token, selected), "Payroll approved.")
          }
          onPay={() => setPaymentReference("")}
        />
      </div>
      {editingEntry && entryDraft && (
        <EntryDialog
          entry={editingEntry}
          draft={entryDraft}
          saving={saving}
          onChange={setEntryDraft}
          onClose={() => {
            if (!saving) {
              setEditingEntry(null);
              setEntryDraft(null);
            }
          }}
          onSubmit={saveEntry}
        />
      )}
      {paymentReference !== null && selected && (
        <PaymentDialog
          reference={paymentReference}
          period={selected}
          saving={saving}
          onChange={setPaymentReference}
          onClose={() => {
            if (!saving) setPaymentReference(null);
          }}
          onSubmit={recordPayment}
        />
      )}
    </div>
  );
}

function PayrollDetail({
  period,
  canManage,
  canApprove,
  saving,
  onEdit,
  onRecalculate,
  onCancel,
  onApprove,
  onPay,
}: {
  period: PayrollPeriod | null;
  canManage: boolean;
  canApprove: boolean;
  saving: boolean;
  onEdit: (entry: PayrollEntry) => void;
  onRecalculate: () => void;
  onCancel: () => void;
  onApprove: () => void;
  onPay: () => void;
}) {
  if (!period)
    return (
      <section className="payroll-detail payroll-detail--empty">
        <p>Select a payroll period.</p>
      </section>
    );
  return (
    <section className="payroll-detail">
      <div className="payroll-heading">
        <div>
          <span className={`status-pill status-${period.status.toLowerCase()}`}>
            {period.status}
          </span>
          <h2>{period.periodNumber}</h2>
          <p>
            {period.startDate} → {period.endDate}
          </p>
        </div>
        <div className="editor-actions">
          {period.status === "DRAFT" && canManage && (
            <>
              <Button
                type="button"
                disabled={saving}
                variant="secondary"
                onClick={onRecalculate}
              >
                Recalculate
              </Button>
              <Button
                type="button"
                disabled={saving}
                variant="ghost"
                onClick={onCancel}
              >
                Cancel period
              </Button>
            </>
          )}
          {period.status === "DRAFT" && canApprove && (
            <Button type="button" disabled={saving} onClick={onApprove}>
              Approve
            </Button>
          )}
          {period.status === "APPROVED" && canApprove && (
            <Button type="button" disabled={saving} onClick={onPay}>
              Record payment
            </Button>
          )}
        </div>
      </div>
      <div className="payroll-totals">
        {[
          ["Gross", period.grossAmount],
          ["Commission", period.commissionAmount],
          ["Deductions", period.deductionAmount],
          ["Net payroll", period.netAmount],
        ].map(([label, value]) => (
          <div key={String(label)}>
            <small>{label}</small>
            <strong>{money(Number(value), period)}</strong>
          </div>
        ))}
      </div>
      <div className="table-scroll">
        <table>
          <thead>
            <tr>
              <th>Employee</th>
              <th>Base salary</th>
              <th>Commission</th>
              <th>Deduction</th>
              <th>Adjustment</th>
              <th>Net</th>
              <th>Attendance</th>
              <th>
                <span className="sr-only">Actions</span>
              </th>
            </tr>
          </thead>
          <tbody>
            {period.entries.map((entry) => (
              <tr key={entry.id}>
                <td>
                  <strong>{entry.employeeName}</strong>
                  <small>{entry.employeeCode}</small>
                </td>
                <td>{money(entry.baseSalaryAmount, period)}</td>
                <td>{money(entry.commissionAmount, period)}</td>
                <td>{money(entry.attendanceDeductionAmount, period)}</td>
                <td>{money(entry.adjustmentAmount, period)}</td>
                <td>
                  <strong>{money(entry.netAmount, period)}</strong>
                </td>
                <td>
                  {entry.workedMinutes}/{entry.scheduledMinutes}m
                  <small>{entry.absentDays} absent</small>
                </td>
                <td>
                  {period.status === "DRAFT" && canManage && (
                    <Button
                      type="button"
                      variant="ghost"
                      onClick={() => onEdit(entry)}
                    >
                      Edit salary
                    </Button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {period.paymentReference && (
        <InlineAlert
          title="Payment recorded"
          message={`${period.paymentReference} · ${period.paidAtUtc ?? ""}`}
          tone="success"
        />
      )}
    </section>
  );
}

function EntryDialog({
  entry,
  draft,
  saving,
  onChange,
  onClose,
  onSubmit,
}: {
  entry: PayrollEntry;
  draft: EntryDraft;
  saving: boolean;
  onChange: (draft: EntryDraft) => void;
  onClose: () => void;
  onSubmit: (event: FormEvent) => void;
}) {
  useDialog(onClose, saving);
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <form
        className="editor-panel editor-panel--compact payroll-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="payroll-entry-title"
        onMouseDown={(event) => event.stopPropagation()}
        onSubmit={onSubmit}
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">Draft payroll entry</span>
            <h2 id="payroll-entry-title">{entry.employeeName}</h2>
            <p>
              {entry.employeeCode} · Enter approved values before payroll
              approval.
            </p>
          </div>
          <button
            type="button"
            className="icon-button"
            aria-label="Close salary editor"
            disabled={saving}
            onClick={onClose}
          >
            <Icon name="close" size={20} />
          </button>
        </header>
        <div className="payroll-dialog__grid">
          <NumberField
            id="salary-base"
            label="Base salary"
            value={draft.baseSalaryAmount}
            min="0"
            onChange={(value) =>
              onChange({ ...draft, baseSalaryAmount: value })
            }
          />
          <NumberField
            id="salary-deduction"
            label="Attendance deduction"
            value={draft.attendanceDeductionAmount}
            min="0"
            onChange={(value) =>
              onChange({ ...draft, attendanceDeductionAmount: value })
            }
          />
          <NumberField
            id="salary-adjustment"
            label="Adjustment"
            value={draft.adjustmentAmount}
            onChange={(value) =>
              onChange({ ...draft, adjustmentAmount: value })
            }
          />
          <Field label="Notes" htmlFor="salary-notes" optional>
            <textarea
              className="textarea-input"
              id="salary-notes"
              maxLength={1000}
              rows={3}
              value={draft.notes}
              onChange={(event) =>
                onChange({ ...draft, notes: event.target.value })
              }
            />
          </Field>
        </div>
        <footer className="editor-panel__actions">
          <Button
            type="button"
            variant="ghost"
            disabled={saving}
            onClick={onClose}
          >
            Close
          </Button>
          <Button type="submit" isLoading={saving}>
            Save entry
          </Button>
        </footer>
      </form>
    </div>
  );
}

function PaymentDialog({
  reference,
  period,
  saving,
  onChange,
  onClose,
  onSubmit,
}: {
  reference: string;
  period: PayrollPeriod;
  saving: boolean;
  onChange: (value: string) => void;
  onClose: () => void;
  onSubmit: (event: FormEvent) => void;
}) {
  useDialog(onClose, saving);
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <form
        className="editor-panel editor-panel--compact payroll-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="payroll-payment-title"
        onMouseDown={(event) => event.stopPropagation()}
        onSubmit={onSubmit}
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">Final lifecycle step</span>
            <h2 id="payroll-payment-title">Record payroll payment</h2>
            <p>
              {period.periodNumber} · {money(period.netAmount, period)}
            </p>
          </div>
          <button
            type="button"
            className="icon-button"
            aria-label="Close payment dialog"
            disabled={saving}
            onClick={onClose}
          >
            <Icon name="close" size={20} />
          </button>
        </header>
        <Field
          label="Payment reference"
          htmlFor="payment-reference"
          hint="Bank transfer, cheque, or settlement reference"
        >
          <TextInput
            autoFocus
            id="payment-reference"
            required
            maxLength={160}
            value={reference}
            onChange={(event) => onChange(event.target.value)}
          />
        </Field>
        <InlineAlert
          title="Permanent status change"
          message="Paid payroll is locked from recalculation and editing."
          tone="info"
        />
        <footer className="editor-panel__actions">
          <Button
            type="button"
            variant="ghost"
            disabled={saving}
            onClick={onClose}
          >
            Not yet
          </Button>
          <Button type="submit" disabled={!reference.trim()} isLoading={saving}>
            Confirm payment
          </Button>
        </footer>
      </form>
    </div>
  );
}

function NumberField({
  id,
  label,
  value,
  min,
  onChange,
}: {
  id: string;
  label: string;
  value: string;
  min?: string;
  onChange: (value: string) => void;
}) {
  return (
    <Field label={label} htmlFor={id}>
      <TextInput
        id={id}
        type="number"
        required
        min={min}
        step="0.01"
        inputMode="decimal"
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
    </Field>
  );
}
function useDialog(onClose: () => void, locked: boolean) {
  useEffect(() => {
    const previous = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    const key = (event: KeyboardEvent) => {
      if (event.key === "Escape" && !locked) onClose();
    };
    window.addEventListener("keydown", key);
    return () => {
      document.body.style.overflow = previous;
      window.removeEventListener("keydown", key);
    };
  }, [locked, onClose]);
}
function money(value: number, period: PayrollPeriod) {
  return `${value.toFixed(period.currencyDecimalDigits)} ${period.currencyCode}`;
}
function localDate() {
  const now = new Date();
  return new Date(now.getTime() - now.getTimezoneOffset() * 60_000)
    .toISOString()
    .slice(0, 10);
}
function firstDayOfLocalMonth() {
  return `${localDate().slice(0, 8)}01`;
}
function asApiError(value: unknown, fallback: string) {
  return value instanceof ApiError
    ? value
    : new ApiError(0, "Request failed", fallback);
}
