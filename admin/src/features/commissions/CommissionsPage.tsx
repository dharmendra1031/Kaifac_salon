import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import {
  type Dispatch,
  type FormEvent,
  type SetStateAction,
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
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  SaveBar,
} from '../../shared/AdminSystem';
import {
  Field,
  InlineAlert,
  PageLoader,
  TextInput,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import {
  changeRuleStatus,
  generateEarnings,
  getCommissionOptions,
  getEarnings,
  getRules,
  reverseEarning,
  saveRule,
} from './commissionApi';
import type {
  CommissionEarning,
  CommissionOptions,
  CommissionRule,
  Option,
  SaveRulePayload,
} from './commissionTypes';

const emptyRule = (date = ''): SaveRulePayload => ({
  branchId: null,
  employeeId: null,
  serviceId: null,
  productId: null,
  code: '',
  name: '',
  appliesTo: 'SERVICE',
  calculationMethod: 'PERCENTAGE',
  basis: 'NET_BEFORE_TAX',
  value: 10,
  effectiveFrom: date,
  effectiveTo: null,
  priority: 100,
  versionNumber: null,
});

interface RuleFormProps {
  draft: SaveRulePayload;
  setDraft: Dispatch<SetStateAction<SaveRulePayload>>;
  options: CommissionOptions | null;
  editing: boolean;
  saving: boolean;
  onSubmit: (event: FormEvent) => Promise<void>;
  onDiscard: () => void;
}

interface RuleTableProps {
  rows: CommissionRule[];
  options: CommissionOptions | null;
  canManage: boolean;
  saving: boolean;
  onEdit: (rule: CommissionRule) => void;
  onToggle: (rule: CommissionRule) => Promise<void>;
}

interface EarningTableProps {
  rows: CommissionEarning[];
  canManage: boolean;
  saving: boolean;
  onReverse: (earning: CommissionEarning) => void;
}

export function CommissionsPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken ?? '';
  const canManage = session?.user.permissions.includes('commission.manage') ?? false;
  const [tab, setTab] = useState<'rules' | 'earnings'>('rules');
  const [options, setOptions] = useState<CommissionOptions | null>(null);
  const [rules, setRules] = useState<CommissionRule[]>([]);
  const [earnings, setEarnings] = useState<CommissionEarning[]>([]);
  const [draft, setDraft] = useState<SaveRulePayload>(emptyRule());
  const [editingId, setEditingId] = useState<number | null>(null);
  const [branchId, setBranchId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [reversing, setReversing] = useState<CommissionEarning | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const requestSequence = useRef(0);

  const employees = useMemo(
    () =>
      options?.employees.filter((item) => !branchId || item.branchIds.includes(Number(branchId))) ??
      [],
    [options, branchId],
  );

  const load = useCallback(async () => {
    if (!token) return;
    const requestId = ++requestSequence.current;
    setLoading(true);
    setError(null);
    try {
      if (tab === 'rules') {
        const result = await getRules(token);
        if (requestSequence.current === requestId) setRules(result);
      } else if (from && to) {
        const result = await getEarnings(token, { branchId, employeeId, from, to });
        if (requestSequence.current === requestId) setEarnings(result);
      } else if (requestSequence.current === requestId) {
        setEarnings([]);
      }
    } catch (value) {
      if (requestSequence.current === requestId) {
        setError(
          value instanceof ApiError
            ? value
            : new ApiError(0, t('Request failed'), t('Unable to load commission data.')),
        );
      }
    } finally {
      if (requestSequence.current === requestId) setLoading(false);
    }
  }, [token, tab, branchId, employeeId, from, to, t]);

  useEffect(() => {
    if (!token) return;
    let active = true;
    setLoading(true);
    setError(null);
    getCommissionOptions(token)
      .then((result) => {
        if (!active) return;
        setOptions(result);
        const now = localDateValue();
        setFrom(now);
        setTo(now);
        setDraft(emptyRule(now));
      })
      .catch((value: unknown) => {
        if (!active) return;
        setOptions(null);
        setError(
          value instanceof ApiError
            ? value
            : new ApiError(0, t('Request failed'), t('Unable to load commission options.')),
        );
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => {
      active = false;
      requestSequence.current += 1;
    };
  }, [t, token]);

  useEffect(() => {
    if (options) void load();
  }, [options, load]);

  async function submit(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setNotice('');
    try {
      await saveRule(token, editingId, draft);
      setNotice(t('Commission rule saved.'));
      setEditingId(null);
      setDraft(emptyRule(from));
      await load();
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  function edit(rule: CommissionRule) {
    setEditingId(rule.id);
    setDraft({
      branchId: rule.branchId ?? null,
      employeeId: rule.employeeId ?? null,
      serviceId: rule.serviceId ?? null,
      productId: rule.productId ?? null,
      code: rule.code,
      name: rule.name,
      appliesTo: rule.appliesTo,
      calculationMethod: rule.calculationMethod,
      basis: rule.basis,
      value: rule.value,
      effectiveFrom: rule.effectiveFrom,
      effectiveTo: rule.effectiveTo ?? null,
      priority: rule.priority,
      versionNumber: rule.versionNumber,
    });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  async function toggle(rule: CommissionRule) {
    setSaving(true);
    setError(null);
    try {
      await changeRuleStatus(token, rule);
      await load();
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  async function generate() {
    if (!branchId) {
      setNotice(t('Select a manageable branch first.'));
      return;
    }
    setSaving(true);
    setError(null);
    try {
      const result = await generateEarnings(token, Number(branchId), from, to);
      setNotice(
        t('{count} earnings generated · {amount}', {
          count: result.createdEarnings,
          amount: formatMoney(
            result.createdAmount,
            result.currencyCode,
            result.currencyDecimalDigits,
          ),
        }),
      );
      await load();
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setSaving(false);
    }
  }

  async function confirmReverse(reason: string) {
    if (!reversing) return;
    setSaving(true);
    setError(null);
    try {
      await reverseEarning(token, reversing.id, reason);
      setNotice(t('Commission reversal created.'));
      setReversing(null);
      await load();
    } catch (value) {
      setError(
        value instanceof ApiError
          ? value
          : new ApiError(0, t('Request failed'), t('Unable to reverse commission earning.')),
      );
    } finally {
      setSaving(false);
    }
  }

  if (!options && loading) return <PageLoader label={t('Loading commission workspace...')} />;

  const visibleCount = tab === 'rules' ? rules.length : earnings.length;

  return (
    <AdminPage
      badge={
        tab === 'rules'
          ? t('{count} rules', { count: visibleCount })
          : t('{count} earnings', { count: visibleCount })
      }
      breadcrumbs={[t('Employees')]}
      className="commission-page"
      primaryAction={
        tab === 'earnings' && canManage ? (
          <ActionButton
            disabled={!options?.branches.find((item) => item.id === Number(branchId))?.canManage}
            isLoading={saving}
            onClick={generate}
          >
            {t('Generate earnings')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Configure deterministic rules and review generated employee earnings.')}
      title={t('Commissions')}
    >
      {error && <InlineAlert title={t('Request failed')} message={error.message} />}
      {notice && <InlineAlert title={t('Status')} message={notice} tone="success" />}

      <PageTabs label={t('Commission views')}>
        <ActionButton
          aria-selected={tab === 'rules'}
          className={tab === 'rules' ? 'is-active' : ''}
          onClick={() => setTab('rules')}
          type="button"
        >
          {t('Rules')}
        </ActionButton>
        <ActionButton
          aria-selected={tab === 'earnings'}
          className={tab === 'earnings' ? 'is-active' : ''}
          onClick={() => setTab('earnings')}
          type="button"
        >
          {t('Employee earnings')}
        </ActionButton>
      </PageTabs>

      {tab === 'earnings' && (
        <FilterBar summary={t('{count} earnings', { count: earnings.length })}>
          <SelectField
            label={t('Branch')}
            value={branchId}
            onChange={(value) => {
              setBranchId(value);
              setEmployeeId('');
            }}
            options={options?.branches ?? []}
            all={t('All accessible branches')}
          />
          <SelectField
            label={t('Employee')}
            value={employeeId}
            onChange={setEmployeeId}
            options={employees}
            all={t('All employees')}
          />
          <Field label={t('From')} htmlFor="commission-from">
            <DateInput
              id="commission-from"
              type="date"
              value={from}
              onChange={(isoDate) => setFrom(isoDate)}
            />
          </Field>
          <Field label={t('To')} htmlFor="commission-to">
            <DateInput
              id="commission-to"
              type="date"
              value={to}
              onChange={(isoDate) => setTo(isoDate)}
            />
          </Field>
        </FilterBar>
      )}

      {tab === 'rules' ? (
        <>
          {canManage && (
            <RuleForm
              draft={draft}
              setDraft={setDraft}
              options={options}
              editing={Boolean(editingId)}
              saving={saving}
              onSubmit={submit}
              onDiscard={() => {
                setEditingId(null);
                setDraft(emptyRule(from));
              }}
            />
          )}
          <RuleTable
            rows={rules}
            options={options}
            canManage={canManage}
            saving={saving}
            onEdit={edit}
            onToggle={toggle}
          />
        </>
      ) : (
        <EarningTable
          rows={earnings}
          canManage={canManage}
          saving={saving}
          onReverse={setReversing}
        />
      )}

      {loading && <PageLoader label={t('Loading commission data...')} />}

      {reversing && (
        <CommissionReversalDialog
          earning={reversing}
          saving={saving}
          onClose={() => {
            if (!saving) setReversing(null);
          }}
          onSubmit={confirmReverse}
        />
      )}
    </AdminPage>
  );
}

function SelectField({
  label,
  value,
  onChange,
  options,
  all,
}: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: Option[];
  all: string;
}) {
  const id = `commission-${label.toLowerCase().replaceAll(' ', '-')}`;
  return (
    <Field label={label} htmlFor={id}>
      <SelectInput id={id} value={value} onChange={(event) => onChange(event.target.value)}>
        <option value="">{all}</option>
        {options.map((item) => (
          <option key={item.id} value={item.id}>
            {item.code} · {item.name}
          </option>
        ))}
      </SelectInput>
    </Field>
  );
}

function RuleForm({
  draft,
  setDraft,
  options,
  editing,
  saving,
  onSubmit,
  onDiscard,
}: RuleFormProps) {
  const { t } = useLocale();
  const items =
    draft.appliesTo === 'SERVICE'
      ? options?.services
      : draft.appliesTo === 'PRODUCT'
        ? options?.products
        : [];

  return (
    <form onSubmit={onSubmit}>
      <FormCard
        title={editing ? t('Edit commission rule') : t('New commission rule')}
        description={t('Set scope, calculation method, value and effective dates.')}
      >
        <div className="commission-grid">
          <Field label={t('Code')} htmlFor="rule-code">
            <TextInput
              id="rule-code"
              required
              maxLength={50}
              value={draft.code}
              onChange={(event) => setDraft({ ...draft, code: event.target.value })}
            />
          </Field>
          <Field label={t('Name')} htmlFor="rule-name">
            <TextInput
              id="rule-name"
              required
              maxLength={160}
              value={draft.name}
              onChange={(event) => setDraft({ ...draft, name: event.target.value })}
            />
          </Field>
          <Field label={t('Applies to')} htmlFor="rule-applies">
            <SelectInput
              id="rule-applies"
              value={draft.appliesTo}
              onChange={(event) =>
                setDraft({
                  ...draft,
                  appliesTo: event.target.value,
                  serviceId: null,
                  productId: null,
                })
              }
            >
              <option value="SERVICE">{t('Service')}</option>
              <option value="PRODUCT">{t('Product')}</option>
              <option value="SALE">{t('Whole sale')}</option>
            </SelectInput>
          </Field>
          <Field label={t('Specific item')} htmlFor="rule-item" optional>
            <SelectInput
              id="rule-item"
              disabled={!items?.length}
              value={
                draft.appliesTo === 'SERVICE' ? (draft.serviceId ?? '') : (draft.productId ?? '')
              }
              onChange={(event) =>
                setDraft({
                  ...draft,
                  serviceId:
                    draft.appliesTo === 'SERVICE' && event.target.value
                      ? Number(event.target.value)
                      : null,
                  productId:
                    draft.appliesTo === 'PRODUCT' && event.target.value
                      ? Number(event.target.value)
                      : null,
                })
              }
            >
              <option value="">{t('All matching items')}</option>
              {(items ?? []).map((item: Option) => (
                <option key={item.id} value={item.id}>
                  {item.code} · {item.name}
                </option>
              ))}
            </SelectInput>
          </Field>
          <SelectField
            label={t('Branch')}
            value={draft.branchId?.toString() ?? ''}
            onChange={(value) => setDraft({ ...draft, branchId: value ? Number(value) : null })}
            options={options?.branches ?? []}
            all={t('All branches')}
          />
          <SelectField
            label={t('Employee')}
            value={draft.employeeId?.toString() ?? ''}
            onChange={(value) => setDraft({ ...draft, employeeId: value ? Number(value) : null })}
            options={options?.employees ?? []}
            all={t('All employees')}
          />
          <Field label={t('Method')} htmlFor="rule-method">
            <SelectInput
              id="rule-method"
              value={draft.calculationMethod}
              onChange={(event) => setDraft({ ...draft, calculationMethod: event.target.value })}
            >
              <option value="PERCENTAGE">{t('Percentage')}</option>
              <option value="FIXED_AMOUNT">{t('Fixed amount')}</option>
            </SelectInput>
          </Field>
          <Field label={t('Basis')} htmlFor="rule-basis">
            <SelectInput
              id="rule-basis"
              value={draft.basis}
              onChange={(event) => setDraft({ ...draft, basis: event.target.value })}
            >
              <option value="NET_BEFORE_TAX">{t('Net before tax')}</option>
              <option value="GROSS">{t('Gross')}</option>
              <option value="NET_AFTER_TAX">{t('Net after tax')}</option>
            </SelectInput>
          </Field>
          <Field label={t('Value')} htmlFor="rule-value">
            <TextInput
              id="rule-value"
              required
              min="0"
              step="0.001"
              type="number"
              value={draft.value}
              onChange={(event) => setDraft({ ...draft, value: Number(event.target.value) })}
            />
          </Field>
          <Field label={t('Priority')} htmlFor="rule-priority">
            <TextInput
              id="rule-priority"
              required
              min="0"
              type="number"
              value={draft.priority}
              onChange={(event) => setDraft({ ...draft, priority: Number(event.target.value) })}
            />
          </Field>
          <Field label={t('Effective from')} htmlFor="rule-from">
            <DateInput
              id="rule-from"
              required
              type="date"
              value={draft.effectiveFrom}
              onChange={(isoDate) => setDraft({ ...draft, effectiveFrom: isoDate })}
            />
          </Field>
          <Field label={t('Effective to')} htmlFor="rule-to" optional>
            <DateInput
              id="rule-to"
              type="date"
              min={draft.effectiveFrom}
              value={draft.effectiveTo ?? ''}
              onChange={(isoDate) => setDraft({ ...draft, effectiveTo: isoDate || null })}
            />
          </Field>
        </div>
      </FormCard>
      <SaveBar
        message={
          editing ? t('Save changes to this commission rule.') : t('Create the commission rule.')
        }
        primaryAction={
          <ActionButton isLoading={saving} type="submit">
            {editing ? t('Save rule') : t('Create rule')}
          </ActionButton>
        }
        secondaryActions={
          editing ? (
            <ActionButton type="button" variant="secondary" onClick={onDiscard}>
              {t('Discard')}
            </ActionButton>
          ) : undefined
        }
      />
    </form>
  );
}

function RuleTable({ rows, options, canManage, saving, onEdit, onToggle }: RuleTableProps) {
  const { t } = useLocale();
  const optionNames = new Map<number, string>();
  [
    ...(options?.branches ?? []),
    ...(options?.employees ?? []),
    ...(options?.services ?? []),
    ...(options?.products ?? []),
  ].forEach((item: Option) => optionNames.set(item.id, item.name));

  return (
    <IndexTable
      ariaLabel={t('Commission rules')}
      columns="minmax(220px, 1.1fr) minmax(200px, 1fr) 150px 170px 90px minmax(160px, auto)"
      empty={t('No commission rules yet.')}
      headers={[t('Rule'), t('Scope'), t('Method'), t('Effective'), t('Status'), t('Actions')]}
    >
      {rows.map((rule: CommissionRule) => (
        <IndexRow key={rule.id}>
          <IndexCell>
            <strong>{rule.name}</strong>
            <small>
              {rule.code} · {t('Priority')} {rule.priority}
            </small>
          </IndexCell>
          <IndexCell>
            {rule.branchId ? optionNames.get(rule.branchId) : t('All branches')} ·{' '}
            {rule.employeeId ? optionNames.get(rule.employeeId) : t('All employees')}
          </IndexCell>
          <IndexCell>
            {t(
              rule.calculationMethod
                .replaceAll('_', ' ')
                .toLowerCase()
                .replace(/^./, (value: string) => value.toUpperCase()),
            )}{' '}
            · {rule.value}
          </IndexCell>
          <IndexCell>
            {formatDate(rule.effectiveFrom)}
            {rule.effectiveTo ? ` → ${formatDate(rule.effectiveTo)}` : ''}
          </IndexCell>
          <IndexCell>
            <span
              className={`status-pill ${rule.isActive ? 'status-approved' : 'status-rejected'}`}
            >
              {rule.isActive ? t('Active') : t('Inactive')}
            </span>
          </IndexCell>
          <IndexCell className="resource-index__actions">
            {canManage && (
              <>
                <ActionButton disabled={saving} type="button" onClick={() => onEdit(rule)}>
                  {t('Edit')}
                </ActionButton>
                <ActionButton disabled={saving} type="button" onClick={() => onToggle(rule)}>
                  {rule.isActive ? t('Deactivate') : t('Activate')}
                </ActionButton>
              </>
            )}
          </IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

function EarningTable({ rows, canManage, saving, onReverse }: EarningTableProps) {
  const { t } = useLocale();
  const reversedEarningIds = new Set(
    rows
      .filter(
        (earning: CommissionEarning) =>
          earning.status === 'REVERSED' && earning.reversesCommissionId,
      )
      .map((earning: CommissionEarning) => earning.reversesCommissionId),
  );

  return (
    <IndexTable
      ariaLabel={t('Employee earnings')}
      columns="110px minmax(190px, 1fr) 110px 110px 120px 90px 90px"
      empty={t('No commission earnings in this period.')}
      headers={[
        t('Date'),
        t('Employee'),
        t('Basis'),
        t('Contribution'),
        t('Commission'),
        t('Status'),
        t('Actions'),
      ]}
    >
      {rows.map((earning: CommissionEarning) => (
        <IndexRow key={earning.id}>
          <IndexCell>{formatDate(earning.businessDate)}</IndexCell>
          <IndexCell>
            <strong>{earning.employeeName}</strong>
            <small>{earning.employeeCode}</small>
          </IndexCell>
          <IndexCell className="is-numeric">
            {formatMoney(earning.basisAmount, earning.currencyCode, earning.currencyDecimalDigits)}
          </IndexCell>
          <IndexCell className="is-numeric">{earning.contributionPercentage.toFixed(2)}%</IndexCell>
          <IndexCell className="is-numeric">
            <strong>
              {formatMoney(
                earning.commissionAmount,
                earning.currencyCode,
                earning.currencyDecimalDigits,
              )}
            </strong>
          </IndexCell>
          <IndexCell>
            <span
              className={`status-pill ${earning.status === 'EARNED' ? 'status-approved' : 'status-rejected'}`}
            >
              {t(statusLabel(earning.status))}
            </span>
            {earning.status === 'EARNED' && reversedEarningIds.has(earning.id) && (
              <small>{t('Reversed')}</small>
            )}
          </IndexCell>
          <IndexCell className="resource-index__actions">
            {canManage && earning.status === 'EARNED' && !reversedEarningIds.has(earning.id) && (
              <ActionButton disabled={saving} onClick={() => onReverse(earning)} type="button">
                {t('Reverse')}
              </ActionButton>
            )}
          </IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

function CommissionReversalDialog({
  earning,
  saving,
  onClose,
  onSubmit,
}: {
  earning: CommissionEarning;
  saving: boolean;
  onClose: () => void;
  onSubmit: (reason: string) => void;
}) {
  const { t } = useLocale();
  const [reason, setReason] = useState('');
  return (
    <div
      className="editor-backdrop"
      role="presentation"
      onMouseDown={(event) => event.target === event.currentTarget && onClose()}
    >
      <form
        className="editor-panel commission-dialog"
        onSubmit={(event) => {
          event.preventDefault();
          if (reason.trim()) onSubmit(reason.trim());
        }}
        role="dialog"
        aria-modal="true"
      >
        <header className="editor-panel__header">
          <div>
            <h2>{t('Reverse commission')}</h2>
            <p>
              {earning.employeeName} ·{' '}
              {formatMoney(
                earning.commissionAmount,
                earning.currencyCode,
                earning.currencyDecimalDigits,
              )}
            </p>
          </div>
        </header>
        <div className="commission-dialog__body">
          <Field label={t('Reason')} htmlFor="commission-reversal-reason">
            <TextInput
              id="commission-reversal-reason"
              required
              maxLength={1000}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
            />
          </Field>
        </div>
        <footer className="editor-panel__actions">
          <ActionButton disabled={saving} type="button" variant="secondary" onClick={onClose}>
            {t('Cancel')}
          </ActionButton>
          <ActionButton disabled={!reason.trim()} isLoading={saving} type="submit">
            {t('Create reversal')}
          </ActionButton>
        </footer>
      </form>
    </div>
  );
}

function formatMoney(value: number, currencyCode: string, decimalDigits: number): string {
  try {
    return new Intl.NumberFormat(undefined, {
      style: 'currency',
      currency: currencyCode,
      minimumFractionDigits: decimalDigits,
      maximumFractionDigits: decimalDigits,
    }).format(value);
  } catch {
    return `${currencyCode} ${value.toFixed(decimalDigits)}`;
  }
}

function statusLabel(status: string): string {
  return status.charAt(0) + status.slice(1).toLowerCase().replaceAll('_', ' ');
}

function localDateValue(date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}
