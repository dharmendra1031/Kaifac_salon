import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { Button, Field, InlineAlert, PageLoader, TextInput } from '../../shared/ui';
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
import './commissions.css';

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

export function CommissionsPage() {
  const { session } = useAuth();
  const token = session?.accessToken ?? '';
  const canManage = session?.user.permissions.includes('commission.manage') ?? false;
  const [tab, setTab] = useState<'rules' | 'earnings'>('rules');
  const [options, setOptions] = useState<CommissionOptions | null>(null);
  const [rules, setRules] = useState<CommissionRule[]>([]);
  const [earnings, setEarnings] = useState<CommissionEarning[]>([]);
  const [draft, setDraft] = useState<SaveRulePayload>(emptyRule());
  const [editingId, setEditingId] = useState<string | null>(null);
  const [branchId, setBranchId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [from, setFrom] = useState('');
  const [to, setTo] = useState('');
  const [reversing, setReversing] = useState<CommissionEarning | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');

  const employees = useMemo(
    () => options?.employees.filter((item) => !branchId || item.branchIds.includes(branchId)) ?? [],
    [options, branchId],
  );

  const load = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    setError(null);
    try {
      if (tab === 'rules') {
        setRules(await getRules(token));
      } else if (from && to) {
        setEarnings(await getEarnings(token, { branchId, employeeId, from, to }));
      }
    } catch (value) {
      setError(value as ApiError);
    } finally {
      setLoading(false);
    }
  }, [token, tab, branchId, employeeId, from, to]);

  useEffect(() => {
    if (!token) return;
    getCommissionOptions(token)
      .then((result) => {
        setOptions(result);
        const now = new Date().toISOString().slice(0, 10);
        setFrom(now);
        setTo(now);
        setDraft(emptyRule(now));
      })
      .catch((value) => setError(value as ApiError));
  }, [token]);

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
      setNotice('Commission rule saved.');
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
      setNotice('Select a manageable branch first.');
      return;
    }
    setSaving(true);
    setError(null);
    try {
      const result = await generateEarnings(token, branchId, from, to);
      setNotice(`${result.createdEarnings} earnings generated · ${result.createdAmount.toFixed(2)}`);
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
      setNotice('Commission reversal created.');
      setReversing(null);
      await load();
    } catch (value) {
      setError(
        value instanceof ApiError
          ? value
          : new ApiError(0, 'Request failed', 'Unable to reverse commission earning.'),
      );
    } finally {
      setSaving(false);
    }
  }

  if (!options && loading) return <PageLoader label="Loading commission workspace..." />;

  const visibleCount = tab === 'rules' ? rules.length : earnings.length;

  return (
    <div className="commission-page">
      <PageHeader
        breadcrumbs={['Employees']}
        title="Commissions"
        subtitle="Configure deterministic rules and review generated employee earnings."
        badge={`${visibleCount} ${tab === 'rules' ? 'rules' : 'earnings'}`}
        primaryAction={tab === 'earnings' && canManage ? (
          <Button
            disabled={!options?.branches.find((item) => item.id === branchId)?.canManage}
            isLoading={saving}
            onClick={generate}
          >
            Generate earnings
          </Button>
        ) : undefined}
      />

      {error && <InlineAlert title="Request failed" message={error.message} />}
      {notice && <InlineAlert title="Status" message={notice} tone="success" />}

      <section className="resource-index commission-resource-index">
        <nav className="resource-index__tabs commission-tabs" aria-label="Commission views">
          <button className={tab === 'rules' ? 'is-active' : ''} onClick={() => setTab('rules')} type="button">Rules</button>
          <button className={tab === 'earnings' ? 'is-active' : ''} onClick={() => setTab('earnings')} type="button">Employee earnings</button>
        </nav>

        {tab === 'earnings' && (
          <div className="resource-index__toolbar commission-filters">
            <SelectField
              label="Branch"
              value={branchId}
              onChange={(value) => {
                setBranchId(value);
                setEmployeeId('');
              }}
              options={options?.branches ?? []}
              all="All accessible branches"
            />
            <SelectField
              label="Employee"
              value={employeeId}
              onChange={setEmployeeId}
              options={employees}
              all="All employees"
            />
            <Field label="From" htmlFor="commission-from">
              <TextInput id="commission-from" type="date" value={from} onChange={(event) => setFrom(event.target.value)} />
            </Field>
            <Field label="To" htmlFor="commission-to">
              <TextInput id="commission-to" type="date" value={to} onChange={(event) => setTo(event.target.value)} />
            </Field>
          </div>
        )}
      </section>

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
        <EarningTable rows={earnings} canManage={canManage} saving={saving} onReverse={setReversing} />
      )}

      {loading && <PageLoader label="Loading commission data..." />}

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
    </div>
  );
}

function SelectField({ label, value, onChange, options, all }: {
  label: string;
  value: string;
  onChange: (value: string) => void;
  options: Option[];
  all: string;
}) {
  const id = `commission-${label.toLowerCase()}`;
  return (
    <Field label={label} htmlFor={id}>
      <select id={id} value={value} onChange={(event) => onChange(event.target.value)}>
        <option value="">{all}</option>
        {options.map((item) => <option key={item.id} value={item.id}>{item.code} · {item.name}</option>)}
      </select>
    </Field>
  );
}

function RuleForm({ draft, setDraft, options, editing, saving, onSubmit, onDiscard }: any) {
  const items = draft.appliesTo === 'SERVICE'
    ? options?.services
    : draft.appliesTo === 'PRODUCT'
      ? options?.products
      : [];

  return (
    <form className="commission-editor" onSubmit={onSubmit}>
      <header className="shopify-section__header">
        <div>
          <h2>{editing ? 'Edit commission rule' : 'New commission rule'}</h2>
          <p>Set scope, calculation method, value and effective dates.</p>
        </div>
      </header>
      <div className="commission-grid">
        <Field label="Code" htmlFor="rule-code">
          <TextInput id="rule-code" required maxLength={50} value={draft.code} onChange={(event) => setDraft({ ...draft, code: event.target.value })} />
        </Field>
        <Field label="Name" htmlFor="rule-name">
          <TextInput id="rule-name" required maxLength={160} value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} />
        </Field>
        <Field label="Applies to" htmlFor="rule-applies">
          <select
            id="rule-applies"
            value={draft.appliesTo}
            onChange={(event) => setDraft({
              ...draft,
              appliesTo: event.target.value,
              serviceId: null,
              productId: null,
            })}
          >
            <option value="SERVICE">Service</option>
            <option value="PRODUCT">Product</option>
            <option value="SALE">Whole sale</option>
          </select>
        </Field>
        <Field label="Specific item" htmlFor="rule-item" optional>
          <select
            id="rule-item"
            disabled={!items?.length}
            value={draft.appliesTo === 'SERVICE' ? draft.serviceId ?? '' : draft.productId ?? ''}
            onChange={(event) => setDraft({
              ...draft,
              serviceId: draft.appliesTo === 'SERVICE' ? event.target.value || null : null,
              productId: draft.appliesTo === 'PRODUCT' ? event.target.value || null : null,
            })}
          >
            <option value="">All matching items</option>
            {(items ?? []).map((item: Option) => <option key={item.id} value={item.id}>{item.code} · {item.name}</option>)}
          </select>
        </Field>
        <SelectField label="Branch" value={draft.branchId ?? ''} onChange={(value) => setDraft({ ...draft, branchId: value || null })} options={options?.branches ?? []} all="All branches" />
        <SelectField label="Employee" value={draft.employeeId ?? ''} onChange={(value) => setDraft({ ...draft, employeeId: value || null })} options={options?.employees ?? []} all="All employees" />
        <Field label="Method" htmlFor="rule-method">
          <select id="rule-method" value={draft.calculationMethod} onChange={(event) => setDraft({ ...draft, calculationMethod: event.target.value })}>
            <option value="PERCENTAGE">Percentage</option>
            <option value="FIXED_AMOUNT">Fixed amount</option>
          </select>
        </Field>
        <Field label="Basis" htmlFor="rule-basis">
          <select id="rule-basis" value={draft.basis} onChange={(event) => setDraft({ ...draft, basis: event.target.value })}>
            <option value="NET_BEFORE_TAX">Net before tax</option>
            <option value="GROSS">Gross</option>
            <option value="NET_AFTER_TAX">Net after tax</option>
          </select>
        </Field>
        <Field label="Value" htmlFor="rule-value">
          <TextInput id="rule-value" required min="0" step="0.001" type="number" value={draft.value} onChange={(event) => setDraft({ ...draft, value: Number(event.target.value) })} />
        </Field>
        <Field label="Priority" htmlFor="rule-priority">
          <TextInput id="rule-priority" required min="0" type="number" value={draft.priority} onChange={(event) => setDraft({ ...draft, priority: Number(event.target.value) })} />
        </Field>
        <Field label="Effective from" htmlFor="rule-from">
          <TextInput id="rule-from" required type="date" value={draft.effectiveFrom} onChange={(event) => setDraft({ ...draft, effectiveFrom: event.target.value })} />
        </Field>
        <Field label="Effective to" htmlFor="rule-to" optional>
          <TextInput id="rule-to" type="date" min={draft.effectiveFrom} value={draft.effectiveTo ?? ''} onChange={(event) => setDraft({ ...draft, effectiveTo: event.target.value || null })} />
        </Field>
      </div>
      <div className="editor-actions">
        {editing && <Button type="button" variant="secondary" onClick={onDiscard}>Discard</Button>}
        <Button isLoading={saving} type="submit">{editing ? 'Save rule' : 'Create rule'}</Button>
      </div>
    </form>
  );
}

function RuleTable({ rows, options, canManage, saving, onEdit, onToggle }: any) {
  const optionNames = new Map<string, string>();
  [...(options?.branches ?? []), ...(options?.employees ?? []), ...(options?.services ?? []), ...(options?.products ?? [])]
    .forEach((item: Option) => optionNames.set(item.id, item.name));

  return (
    <section className="commission-list">
      <header className="shopify-section__header">
        <div><h2>Commission rules</h2><p>{rows.length} rules</p></div>
      </header>
      {!rows.length ? (
        <p className="empty-state">No commission rules yet.</p>
      ) : (
        <div className="table-scroll">
          <table>
            <thead>
              <tr><th>Rule</th><th>Scope</th><th>Method</th><th>Effective</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {rows.map((rule: CommissionRule) => (
                <tr key={rule.id}>
                  <td><strong>{rule.name}</strong><small>{rule.code} · Priority {rule.priority}</small></td>
                  <td>{rule.branchId ? optionNames.get(rule.branchId) : 'All branches'} · {rule.employeeId ? optionNames.get(rule.employeeId) : 'All employees'}</td>
                  <td>{rule.calculationMethod.replaceAll('_', ' ')} · {rule.value}</td>
                  <td>{rule.effectiveFrom}{rule.effectiveTo ? ` → ${rule.effectiveTo}` : ''}</td>
                  <td><span className={`status-pill ${rule.isActive ? 'status-approved' : 'status-rejected'}`}>{rule.isActive ? 'Active' : 'Inactive'}</span></td>
                  <td>
                    {canManage && (
                      <div className="row-actions">
                        <Button disabled={saving} type="button" variant="ghost" onClick={() => onEdit(rule)}>Edit</Button>
                        <Button disabled={saving} type="button" variant="ghost" onClick={() => onToggle(rule)}>{rule.isActive ? 'Deactivate' : 'Activate'}</Button>
                      </div>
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

function EarningTable({ rows, canManage, saving, onReverse }: any) {
  return (
    <section className="commission-list">
      <header className="shopify-section__header">
        <div><h2>Employee earnings</h2><p>{rows.length} earnings</p></div>
      </header>
      {!rows.length ? (
        <p className="empty-state">No commission earnings in this period.</p>
      ) : (
        <div className="table-scroll">
          <table>
            <thead>
              <tr><th>Date</th><th>Employee</th><th>Basis</th><th>Contribution</th><th>Commission</th><th>Status</th><th>Actions</th></tr>
            </thead>
            <tbody>
              {rows.map((earning: CommissionEarning) => (
                <tr key={earning.id}>
                  <td>{earning.businessDate}</td>
                  <td><strong>{earning.employeeName}</strong><small>{earning.employeeCode}</small></td>
                  <td>{earning.basisAmount.toFixed(3)}</td>
                  <td>{earning.contributionPercentage.toFixed(2)}%</td>
                  <td><strong>{earning.commissionAmount.toFixed(3)}</strong></td>
                  <td><span className={`status-pill ${earning.status === 'ACTIVE' ? 'status-approved' : 'status-rejected'}`}>{earning.status}</span></td>
                  <td>{canManage && earning.status === 'ACTIVE' && <Button disabled={saving} variant="ghost" onClick={() => onReverse(earning)}>Reverse</Button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

function CommissionReversalDialog({ earning, saving, onClose, onSubmit }: {
  earning: CommissionEarning;
  saving: boolean;
  onClose: () => void;
  onSubmit: (reason: string) => void;
}) {
  const [reason, setReason] = useState('');
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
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
          <div><h2>Reverse commission</h2><p>{earning.employeeName} · {earning.commissionAmount.toFixed(3)}</p></div>
        </header>
        <div className="commission-dialog__body">
          <Field label="Reason" htmlFor="commission-reversal-reason">
            <TextInput id="commission-reversal-reason" required maxLength={1000} value={reason} onChange={(event) => setReason(event.target.value)} />
          </Field>
        </div>
        <footer className="editor-panel__actions">
          <Button disabled={saving} type="button" variant="secondary" onClick={onClose}>Cancel</Button>
          <Button disabled={!reason.trim()} isLoading={saving} type="submit">Create reversal</Button>
        </footer>
      </form>
    </div>
  );
}
