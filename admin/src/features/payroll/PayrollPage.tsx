import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
} from '../../shared/AdminSystem';
import {
  Field,
  Icon,
  InlineAlert,
  PageLoader,
  TextInput,
  ActionButton,
  TextAreaInput,
} from '../../shared/ui';
import {
  approve,
  cancel,
  createPeriod,
  getPeriod,
  getPeriods,
  pay,
  recalculate,
  updateEntry,
} from './payrollApi';
import type { PayrollEntry, PayrollPeriod } from './payrollTypes';

interface EntryDraft {
  baseSalaryAmount: string;
  attendanceDeductionAmount: string;
  adjustmentAmount: string;
  notes: string;
}

export function PayrollPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken ?? '';
  const permissions = new Set(session?.user.permissions ?? []);
  const canManage = permissions.has('payroll.manage');
  const canApprove = permissions.has('payroll.approve');
  const [periods, setPeriods] = useState<PayrollPeriod[]>([]);
  const [selected, setSelected] = useState<PayrollPeriod | null>(null);
  const [start, setStart] = useState(() => firstDayOfLocalMonth());
  const [end, setEnd] = useState(() => localDate());
  const [notes, setNotes] = useState('');
  const [editingEntry, setEditingEntry] = useState<PayrollEntry | null>(null);
  const [entryDraft, setEntryDraft] = useState<EntryDraft | null>(null);
  const [paymentReference, setPaymentReference] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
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
      setError(asApiError(value, t('Unable to load payroll periods.'), t('Request failed')));
    } finally {
      setLoading(false);
    }
  }, [t, token]);

  useEffect(() => {
    void loadPeriods();
  }, [loadPeriods]);

  async function openPeriod(id: number) {
    setLoading(true);
    setError(null);
    try {
      setSelected(await getPeriod(token, id));
    } catch (value) {
      setError(asApiError(value, t('Unable to load payroll details.'), t('Request failed')));
    } finally {
      setLoading(false);
    }
  }

  async function create(event: FormEvent) {
    event.preventDefault();
    if (submitLock.current) return;
    if (end < start) {
      setError(
        new ApiError(0, t('Invalid payroll period'), t('End date must be on or after start date.')),
      );
      return;
    }

    submitLock.current = true;
    setSaving(true);
    setError(null);
    setNotice('');
    try {
      const period = await createPeriod(token, start, end, notes.trim() || null);
      setSelected(period);
      setNotes('');
      setNotice(t('Payroll period created and calculated.'));
      await loadPeriods();
    } catch (value) {
      setError(asApiError(value, t('Unable to create payroll period.'), t('Request failed')));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  async function action(operation: () => Promise<PayrollPeriod>, message: string) {
    if (submitLock.current) return;
    submitLock.current = true;
    setSaving(true);
    setError(null);
    setNotice('');
    try {
      const period = await operation();
      setSelected(period);
      setNotice(message);
      await loadPeriods();
    } catch (value) {
      setError(asApiError(value, t('Payroll action failed.'), t('Request failed')));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  function beginEntryEdit(entry: PayrollEntry) {
    setError(null);
    setNotice('');
    setEditingEntry(entry);
    setEntryDraft({
      baseSalaryAmount: String(entry.baseSalaryAmount),
      attendanceDeductionAmount: String(entry.attendanceDeductionAmount),
      adjustmentAmount: String(entry.adjustmentAmount),
      notes: entry.notes ?? '',
    });
  }

  async function saveEntry(event: FormEvent) {
    event.preventDefault();
    if (!selected || !editingEntry || !entryDraft || submitLock.current) return;

    const baseSalaryAmount = Number(entryDraft.baseSalaryAmount);
    const attendanceDeductionAmount = Number(entryDraft.attendanceDeductionAmount);
    const adjustmentAmount = Number(entryDraft.adjustmentAmount);

    if (
      ![baseSalaryAmount, attendanceDeductionAmount, adjustmentAmount].every(Number.isFinite) ||
      baseSalaryAmount < 0 ||
      attendanceDeductionAmount < 0
    ) {
      setError(
        new ApiError(
          0,
          t('Invalid payroll values'),
          t(
            'Salary and deduction must be non-negative numbers; adjustment must be a valid number.',
          ),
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
      setNotice(t('Payroll entry updated.'));
    } catch (value) {
      setError(asApiError(value, t('Unable to update payroll entry.'), t('Request failed')));
    } finally {
      submitLock.current = false;
      setSaving(false);
    }
  }

  async function recordPayment(event: FormEvent) {
    event.preventDefault();
    if (!selected || !paymentReference?.trim()) return;
    await action(() => pay(token, selected, paymentReference.trim()), t('Payroll marked as paid.'));
    setPaymentReference(null);
  }

  if (loading && !periods.length) return <PageLoader label={t('Loading payroll workspace...')} />;

  return (
    <AdminPage
      badge={
        periods.length === 1
          ? t('{count} period', { count: periods.length })
          : t('{count} periods', { count: periods.length })
      }
      breadcrumbs={[t('Employees')]}
      className="payroll-page"
      subtitle={t(
        'Calculate payroll snapshots, review employee entries, approve periods and record settlement.',
      )}
      title={t('Payroll')}
    >
      {error && <InlineAlert title={error.title || t('Request failed')} message={error.message} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      {canManage && (
        <form onSubmit={create}>
          <FormCard
            title={t('New payroll period')}
            description={t('Create and calculate a payroll snapshot for the selected dates.')}
          >
            <div className="payroll-create-grid">
              <Field label={t('Start date')} htmlFor="pay-start">
                <DateInput
                  id="pay-start"
                  type="date"
                  required
                  value={start}
                  onChange={(isoDate) => setStart(isoDate)}
                />
              </Field>
              <Field label={t('End date')} htmlFor="pay-end">
                <DateInput
                  id="pay-end"
                  type="date"
                  required
                  min={start}
                  value={end}
                  onChange={(isoDate) => setEnd(isoDate)}
                />
              </Field>
              <Field label={t('Notes')} htmlFor="pay-notes" optional>
                <TextInput
                  id="pay-notes"
                  maxLength={1000}
                  value={notes}
                  onChange={(event) => setNotes(event.target.value)}
                />
              </Field>
            </div>
          </FormCard>
          <SaveBar
            message={t('Create and calculate the payroll period.')}
            primaryAction={
              <ActionButton isLoading={saving} type="submit">
                {t('Create & calculate')}
              </ActionButton>
            }
          />
        </form>
      )}

      <div className="admin-resource-editor payroll-resource-editor">
        <IndexTable
          ariaLabel={t('Payroll periods')}
          className="admin-resource-editor__index"
          columns="minmax(210px, 1fr) 95px"
          empty={t('No payroll periods yet.')}
          headers={[t('Period'), t('Status')]}
        >
          {periods.map((period) => (
            <IndexRow
              className={selected?.id === period.id ? 'is-selected' : ''}
              key={period.id}
              onClick={() => void openPeriod(period.id)}
            >
              <IndexCell>
                <strong>{period.periodNumber}</strong>
                <small>
                  {payrollDate(period.startDate, t('Not set'))} →{' '}
                  {payrollDate(period.endDate, t('Not set'))}
                </small>
                <small>{money(period.netAmount, period)}</small>
              </IndexCell>
              <IndexCell>
                <span className={`status-pill status-${period.status.toLowerCase()}`}>
                  {t(statusLabel(period.status))}
                </span>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace">
          <PayrollDetail
            period={selected}
            canManage={canManage}
            canApprove={canApprove}
            saving={saving}
            onEdit={beginEntryEdit}
            onRecalculate={() =>
              selected && action(() => recalculate(token, selected.id), t('Payroll recalculated.'))
            }
            onCancel={() =>
              selected && action(() => cancel(token, selected), t('Payroll cancelled.'))
            }
            onApprove={() =>
              selected && action(() => approve(token, selected), t('Payroll approved.'))
            }
            onPay={() => setPaymentReference('')}
          />
        </div>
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
    </AdminPage>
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
  const { t } = useLocale();
  if (!period)
    return (
      <FormCard title={t('Select a payroll period')}>
        <p>{t('Select a period to review payroll entries.')}</p>
      </FormCard>
    );

  return (
    <>
      <FormCard
        title={period.periodNumber}
        description={`${payrollDate(period.startDate, t('Not set'))} → ${payrollDate(period.endDate, t('Not set'))}`}
      >
        <div className="payroll-heading-actions">
          <span className={`status-pill status-${period.status.toLowerCase()}`}>
            {t(statusLabel(period.status))}
          </span>
          <div className="editor-actions">
            {period.status === 'DRAFT' && canManage && (
              <>
                <ActionButton
                  disabled={saving}
                  onClick={onRecalculate}
                  type="button"
                  variant="secondary"
                >
                  {t('Recalculate')}
                </ActionButton>
                <ActionButton disabled={saving} onClick={onCancel} type="button" variant="ghost">
                  {t('Cancel period')}
                </ActionButton>
              </>
            )}
            {period.status === 'DRAFT' && canApprove && (
              <ActionButton disabled={saving} onClick={onApprove} type="button">
                {t('Approve')}
              </ActionButton>
            )}
            {period.status === 'APPROVED' && canApprove && (
              <ActionButton disabled={saving} onClick={onPay} type="button">
                {t('Record payment')}
              </ActionButton>
            )}
          </div>
        </div>

        <div className="payroll-totals">
          {[
            [t('Gross'), period.grossAmount],
            [t('Commission'), period.commissionAmount],
            [t('Deductions'), period.deductionAmount],
            [t('Net payroll'), period.netAmount],
          ].map(([label, value]) => (
            <div key={String(label)}>
              <small>{label}</small>
              <strong>{money(Number(value), period)}</strong>
            </div>
          ))}
        </div>
      </FormCard>

      <IndexTable
        ariaLabel={t('Payroll entries')}
        columns="minmax(190px, 1fr) 110px 110px 110px 110px 110px 130px 90px"
        empty={t('No payroll entries in this period.')}
        headers={[
          t('Employee'),
          t('Base salary'),
          t('Commission'),
          t('Deduction'),
          t('Adjustment'),
          t('Net'),
          t('Attendance'),
          t('Actions'),
        ]}
      >
        {period.entries.map((entry) => (
          <IndexRow key={entry.id}>
            <IndexCell>
              <strong>{entry.employeeName}</strong>
              <small>{entry.employeeCode}</small>
            </IndexCell>
            <IndexCell className="is-numeric">{money(entry.baseSalaryAmount, period)}</IndexCell>
            <IndexCell className="is-numeric">{money(entry.commissionAmount, period)}</IndexCell>
            <IndexCell className="is-numeric">
              {money(entry.attendanceDeductionAmount, period)}
            </IndexCell>
            <IndexCell className="is-numeric">{money(entry.adjustmentAmount, period)}</IndexCell>
            <IndexCell className="is-numeric">
              <strong>{money(entry.netAmount, period)}</strong>
            </IndexCell>
            <IndexCell>
              {entry.workedMinutes}/{entry.scheduledMinutes}
              {t('m')}
              <small>{t('{count} absent', { count: entry.absentDays })}</small>
            </IndexCell>
            <IndexCell className="resource-index__actions">
              {period.status === 'DRAFT' && canManage && (
                <ActionButton type="button" onClick={() => onEdit(entry)}>
                  {t('Edit salary')}
                </ActionButton>
              )}
            </IndexCell>
          </IndexRow>
        ))}
      </IndexTable>

      {period.paymentReference && (
        <InlineAlert
          title={t('Payment recorded')}
          message={`${period.paymentReference} · ${period.paidAtUtc ?? ''}`}
          tone="success"
        />
      )}
    </>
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
  const { t } = useLocale();
  useDialog(onClose, saving);
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <form
        aria-labelledby="payroll-entry-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact payroll-dialog"
        onMouseDown={(event) => event.stopPropagation()}
        onSubmit={onSubmit}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <h2 id="payroll-entry-title">{entry.employeeName}</h2>
            <p>
              {entry.employeeCode} · {t('Enter approved salary values.')}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close salary editor')}
            className="icon-button"
            disabled={saving}
            onClick={onClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>
        <div className="payroll-dialog__grid">
          <NumberField
            id="salary-base"
            label={t('Base salary')}
            value={draft.baseSalaryAmount}
            min="0"
            onChange={(value) => onChange({ ...draft, baseSalaryAmount: value })}
          />
          <NumberField
            id="salary-deduction"
            label={t('Attendance deduction')}
            value={draft.attendanceDeductionAmount}
            min="0"
            onChange={(value) => onChange({ ...draft, attendanceDeductionAmount: value })}
          />
          <NumberField
            id="salary-adjustment"
            label={t('Adjustment')}
            value={draft.adjustmentAmount}
            onChange={(value) => onChange({ ...draft, adjustmentAmount: value })}
          />
          <Field label={t('Notes')} htmlFor="salary-notes" optional>
            <TextAreaInput
              className="textarea-input"
              id="salary-notes"
              maxLength={1000}
              rows={3}
              value={draft.notes}
              onChange={(event) => onChange({ ...draft, notes: event.target.value })}
            />
          </Field>
        </div>
        <footer className="editor-panel__actions">
          <ActionButton disabled={saving} onClick={onClose} type="button" variant="secondary">
            {t('Discard')}
          </ActionButton>
          <ActionButton isLoading={saving} type="submit">
            {t('Save entry')}
          </ActionButton>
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
  const { t } = useLocale();
  useDialog(onClose, saving);
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <form
        aria-labelledby="payroll-payment-title"
        aria-modal="true"
        className="editor-panel editor-panel--compact payroll-dialog"
        onMouseDown={(event) => event.stopPropagation()}
        onSubmit={onSubmit}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <h2 id="payroll-payment-title">{t('Record payroll payment')}</h2>
            <p>
              {period.periodNumber} · {money(period.netAmount, period)}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close payment dialog')}
            className="icon-button"
            disabled={saving}
            onClick={onClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>
        <Field
          label={t('Payment reference')}
          htmlFor="payment-reference"
          hint={t('Bank transfer, cheque, or settlement reference')}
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
          title={t('Permanent status change')}
          message={t('Paid payroll is locked from recalculation and editing.')}
          tone="info"
        />
        <footer className="editor-panel__actions">
          <ActionButton disabled={saving} onClick={onClose} type="button" variant="secondary">
            {t('Not yet')}
          </ActionButton>
          <ActionButton disabled={!reference.trim()} isLoading={saving} type="submit">
            {t('Confirm payment')}
          </ActionButton>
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
    document.body.style.overflow = 'hidden';
    const key = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !locked) onClose();
    };
    window.addEventListener('keydown', key);
    return () => {
      document.body.style.overflow = previous;
      window.removeEventListener('keydown', key);
    };
  }, [locked, onClose]);
}

function money(value: number, period: PayrollPeriod) {
  return `${value.toFixed(period.currencyDecimalDigits)} ${period.currencyCode}`;
}

function payrollDate(value: string, emptyLabel: string) {
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(value);
  if (!match || Number(match[1]) <= 1) return emptyLabel;
  return `${match[3]}-${match[2]}-${match[1]}`;
}

function localDate() {
  const now = new Date();
  return new Date(now.getTime() - now.getTimezoneOffset() * 60_000).toISOString().slice(0, 10);
}

function firstDayOfLocalMonth() {
  return `${localDate().slice(0, 8)}01`;
}

function statusLabel(status: string): string {
  return status.charAt(0) + status.slice(1).toLowerCase().replaceAll('_', ' ');
}

function asApiError(value: unknown, fallback: string, title: string) {
  return value instanceof ApiError ? value : new ApiError(0, title, fallback);
}
