import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useState,
} from "react";
import { useAuth } from "../../app/AuthProvider";
import { ApiError } from "../../core/apiClient";
import {
  Button,
  Field,
  InlineAlert,
  PageLoader,
  TextInput,
} from "../../shared/ui";
import {
  changeRuleStatus,
  generateEarnings,
  getCommissionOptions,
  getEarnings,
  getRules,
  reverseEarning,
  saveRule,
} from "./commissionApi";
import type {
  CommissionEarning,
  CommissionOptions,
  CommissionRule,
  SaveRulePayload,
} from "./commissionTypes";
import "./commissions.css";
const emptyRule = (date = ""): SaveRulePayload => ({
  branchId: null,
  employeeId: null,
  serviceId: null,
  productId: null,
  code: "",
  name: "",
  appliesTo: "SERVICE",
  calculationMethod: "PERCENTAGE",
  basis: "NET_BEFORE_TAX",
  value: 10,
  effectiveFrom: date,
  effectiveTo: null,
  priority: 100,
  versionNumber: null,
});
export function CommissionsPage() {
  const { session } = useAuth();
  const token = session?.accessToken ?? "";
  const canManage =
    session?.user.permissions.includes("commission.manage") ?? false;
  const [tab, setTab] = useState<"rules" | "earnings">("rules");
  const [options, setOptions] = useState<CommissionOptions | null>(null);
  const [rules, setRules] = useState<CommissionRule[]>([]);
  const [earnings, setEarnings] = useState<CommissionEarning[]>([]);
  const [draft, setDraft] = useState<SaveRulePayload>(emptyRule());
  const [editingId, setEditingId] = useState<string | null>(null);
  const [branchId, setBranchId] = useState("");
  const [employeeId, setEmployeeId] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [reversing, setReversing] = useState<CommissionEarning | null>(null);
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
  const load = useCallback(async () => {
    if (!token) return;
    setLoading(true);
    setError(null);
    try {
      if (tab === "rules") setRules(await getRules(token));
      else if (from && to)
        setEarnings(
          await getEarnings(token, { branchId, employeeId, from, to }),
        );
    } catch (e) {
      setError(e as ApiError);
    } finally {
      setLoading(false);
    }
  }, [token, tab, branchId, employeeId, from, to]);
  useEffect(() => {
    if (!token) return;
    getCommissionOptions(token)
      .then((o) => {
        setOptions(o);
        const now = new Date().toISOString().slice(0, 10);
        setFrom(now);
        setTo(now);
        setDraft(emptyRule(now));
      })
      .catch((e) => setError(e as ApiError));
  }, [token]);
  useEffect(() => {
    if (options) void load();
  }, [options, load]);
  async function submit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await saveRule(token, editingId, draft);
      setNotice("Commission rule saved.");
      setEditingId(null);
      setDraft(emptyRule(from));
      await load();
    } catch (v) {
      setError(v as ApiError);
    } finally {
      setSaving(false);
    }
  }
  function edit(r: CommissionRule) {
    setEditingId(r.id);
    setDraft({
      branchId: r.branchId ?? null,
      employeeId: r.employeeId ?? null,
      serviceId: r.serviceId ?? null,
      productId: r.productId ?? null,
      code: r.code,
      name: r.name,
      appliesTo: r.appliesTo,
      calculationMethod: r.calculationMethod,
      basis: r.basis,
      value: r.value,
      effectiveFrom: r.effectiveFrom,
      effectiveTo: r.effectiveTo ?? null,
      priority: r.priority,
      versionNumber: r.versionNumber,
    });
    scrollTo({ top: 0, behavior: "smooth" });
  }
  async function toggle(r: CommissionRule) {
    setSaving(true);
    try {
      await changeRuleStatus(token, r);
      await load();
    } catch (v) {
      setError(v as ApiError);
    } finally {
      setSaving(false);
    }
  }
  async function generate() {
    if (!branchId) {
      setNotice("Select a manageable branch first.");
      return;
    }
    setSaving(true);
    try {
      const r = await generateEarnings(token, branchId, from, to);
      setNotice(
        `${r.createdEarnings} earnings generated · ${r.createdAmount.toFixed(2)}`,
      );
      await load();
    } catch (v) {
      setError(v as ApiError);
    } finally {
      setSaving(false);
    }
  }
  function reverse(r: CommissionEarning) {
    setError(null);
    setNotice("");
    setReversing(r);
  }
  async function confirmReverse(reason: string) {
    if (!reversing) return;
    setSaving(true);
    setError(null);
    try {
      await reverseEarning(token, reversing.id, reason);
      setNotice("Commission reversal created.");
      setReversing(null);
      await load();
    } catch (v) {
      setError(
        v instanceof ApiError
          ? v
          : new ApiError(
              0,
              "Request failed",
              "Unable to reverse commission earning.",
            ),
      );
    } finally {
      setSaving(false);
    }
  }
  if (!options && loading)
    return <PageLoader label="Loading commission workspace..." />;
  return (
    <div className="commission-page">
      <header className="module-hero">
        <div>
          <span className="eyebrow">Employee operations</span>
          <h1>Commission rules & earnings</h1>
          <p>
            Configure deterministic rules and generate immutable earnings from
            posted invoice assignments.
          </p>
        </div>
      </header>
      {error && <InlineAlert title="Request failed" message={error.message} />}{" "}
      {notice && <InlineAlert title="Status" message={notice} tone="success" />}
      <nav className="commission-tabs">
        <button
          type="button"
          className={tab === "rules" ? "is-active" : ""}
          onClick={() => setTab("rules")}
        >
          Rules
        </button>
        <button
          type="button"
          className={tab === "earnings" ? "is-active" : ""}
          onClick={() => setTab("earnings")}
        >
          Employee earnings
        </button>
      </nav>
      {tab === "rules" ? (
        <>
          <RuleForm
            draft={draft}
            setDraft={setDraft}
            options={options}
            editing={!!editingId}
            saving={saving}
            canManage={canManage}
            onSubmit={submit}
          />
          <RuleList
            rows={rules}
            options={options}
            canManage={canManage}
            saving={saving}
            onEdit={edit}
            onToggle={toggle}
          />
        </>
      ) : (
        <>
          <section className="commission-filters">
            <Select
              label="Branch"
              value={branchId}
              onChange={(v: string) => {
                setBranchId(v);
                setEmployeeId("");
              }}
              options={options?.branches ?? []}
              all="All accessible branches"
            />
            <Select
              label="Employee"
              value={employeeId}
              onChange={setEmployeeId}
              options={employees}
              all="All employees"
            />
            <Field label="From" htmlFor="commission-from">
              <TextInput
                id="commission-from"
                type="date"
                value={from}
                onChange={(e) => setFrom(e.target.value)}
              />
            </Field>
            <Field label="To" htmlFor="commission-to">
              <TextInput
                id="commission-to"
                type="date"
                value={to}
                onChange={(e) => setTo(e.target.value)}
              />
            </Field>
            {canManage && (
              <Button
                disabled={
                  !options?.branches.find((x) => x.id === branchId)?.canManage
                }
                isLoading={saving}
                onClick={generate}
              >
                Generate earnings
              </Button>
            )}
          </section>
          <EarningList
            rows={earnings}
            canManage={canManage}
            saving={saving}
            onReverse={reverse}
          />
        </>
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
function Select({
  label,
  value,
  onChange,
  options,
  all,
}: {
  label: string;
  value: string;
  onChange: (v: string) => void;
  options: Array<{ id: string; code: string; name: string }>;
  all: string;
}) {
  const id = `commission-${label.toLowerCase()}`;
  return (
    <Field label={label} htmlFor={id}>
      <select id={id} value={value} onChange={(e) => onChange(e.target.value)}>
        <option value="">{all}</option>
        {options.map((x) => (
          <option key={x.id} value={x.id}>
            {x.code} · {x.name}
          </option>
        ))}
      </select>
    </Field>
  );
}
function RuleForm({
  draft,
  setDraft,
  options,
  editing,
  saving,
  canManage,
  onSubmit,
}: any) {
  if (!canManage) return null;
  const items =
    draft.appliesTo === "SERVICE"
      ? options?.services
      : draft.appliesTo === "PRODUCT"
        ? options?.products
        : [];
  return (
    <form className="commission-editor" onSubmit={onSubmit}>
      <h2>{editing ? "Edit rule" : "New commission rule"}</h2>
      <div className="commission-grid">
        <Field label="Code" htmlFor="rule-code">
          <TextInput
            id="rule-code"
            required
            maxLength={50}
            value={draft.code}
            onChange={(e) => setDraft({ ...draft, code: e.target.value })}
          />
        </Field>
        <Field label="Name" htmlFor="rule-name">
          <TextInput
            id="rule-name"
            required
            maxLength={160}
            value={draft.name}
            onChange={(e) => setDraft({ ...draft, name: e.target.value })}
          />
        </Field>
        <Select
          label="Branch"
          value={draft.branchId ?? ""}
          onChange={(v) => setDraft({ ...draft, branchId: v || null })}
          options={options?.branches.filter((x: any) => x.canManage) ?? []}
          all="All manageable branches"
        />
        <Select
          label="Employee"
          value={draft.employeeId ?? ""}
          onChange={(v) => setDraft({ ...draft, employeeId: v || null })}
          options={options?.employees ?? []}
          all="All employees"
        />
        <Field label="Applies to" htmlFor="rule-applies">
          <select
            id="rule-applies"
            value={draft.appliesTo}
            onChange={(e) =>
              setDraft({
                ...draft,
                appliesTo: e.target.value,
                serviceId: null,
                productId: null,
              })
            }
          >
            {["SERVICE", "PRODUCT", "ALL"].map((x) => (
              <option key={x}>{x}</option>
            ))}
          </select>
        </Field>
        {draft.appliesTo !== "ALL" && (
          <Select
            label="Specific item"
            value={draft.serviceId ?? draft.productId ?? ""}
            onChange={(v) =>
              setDraft({
                ...draft,
                serviceId: draft.appliesTo === "SERVICE" ? v || null : null,
                productId: draft.appliesTo === "PRODUCT" ? v || null : null,
              })
            }
            options={items ?? []}
            all={`All ${draft.appliesTo.toLowerCase()}s`}
          />
        )}
        <Field label="Method" htmlFor="rule-method">
          <select
            id="rule-method"
            value={draft.calculationMethod}
            onChange={(e) =>
              setDraft({ ...draft, calculationMethod: e.target.value })
            }
          >
            {["PERCENTAGE", "FIXED"].map((x) => (
              <option key={x}>{x}</option>
            ))}
          </select>
        </Field>
        <Field label="Basis" htmlFor="rule-basis">
          <select
            id="rule-basis"
            value={draft.basis}
            onChange={(e) => setDraft({ ...draft, basis: e.target.value })}
          >
            {["GROSS", "NET_BEFORE_TAX", "NET_AFTER_TAX"].map((x) => (
              <option key={x}>{x.replaceAll("_", " ")}</option>
            ))}
          </select>
        </Field>
        <Field label="Value" htmlFor="rule-value">
          <TextInput
            id="rule-value"
            type="number"
            min="0"
            step="0.01"
            value={draft.value}
            onChange={(e) =>
              setDraft({ ...draft, value: Number(e.target.value) })
            }
          />
        </Field>
        <Field label="Priority" htmlFor="rule-priority">
          <TextInput
            id="rule-priority"
            type="number"
            min="0"
            max="9999"
            value={draft.priority}
            onChange={(e) =>
              setDraft({ ...draft, priority: Number(e.target.value) })
            }
          />
        </Field>
        <Field label="Effective from" htmlFor="rule-from">
          <TextInput
            id="rule-from"
            required
            type="date"
            value={draft.effectiveFrom}
            onChange={(e) =>
              setDraft({ ...draft, effectiveFrom: e.target.value })
            }
          />
        </Field>
        <Field label="Effective to" htmlFor="rule-to" optional>
          <TextInput
            id="rule-to"
            type="date"
            value={draft.effectiveTo ?? ""}
            onChange={(e) =>
              setDraft({ ...draft, effectiveTo: e.target.value || null })
            }
          />
        </Field>
      </div>
      <Button isLoading={saving} type="submit">
        Save rule
      </Button>
    </form>
  );
}
function RuleList({ rows, options, canManage, saving, onEdit, onToggle }: any) {
  const names = new Map(
    [
      ...(options?.branches ?? []),
      ...(options?.employees ?? []),
      ...(options?.services ?? []),
      ...(options?.products ?? []),
    ].map((x: any) => [x.id, x.name]),
  );
  return (
    <section className="commission-list">
      <h2>Commission rules</h2>
      {!rows.length ? (
        <p>No commission rules configured.</p>
      ) : (
        <div className="rule-cards">
          {rows.map((r: any) => (
            <article key={r.id} className={!r.isActive ? "is-inactive" : ""}>
              <div>
                <span className="status-pill">
                  {r.isActive ? "ACTIVE" : "INACTIVE"}
                </span>
                <h3>
                  {r.code} · {r.name}
                </h3>
                <p>
                  {r.calculationMethod} {r.value} ·{" "}
                  {r.basis.replaceAll("_", " ")} · priority {r.priority}
                </p>
                <small>
                  {names.get(r.branchId) || "All branches"} ·{" "}
                  {names.get(r.employeeId) || "All employees"} ·{" "}
                  {names.get(r.serviceId ?? r.productId) ||
                    `All ${r.appliesTo.toLowerCase()}`}
                </small>
              </div>
              {canManage && (
                <div className="editor-actions">
                  <Button variant="ghost" onClick={() => onEdit(r)}>
                    Edit
                  </Button>
                  <Button
                    disabled={saving}
                    variant="secondary"
                    onClick={() => onToggle(r)}
                  >
                    {r.isActive ? "Deactivate" : "Activate"}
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
function EarningList({ rows, canManage, saving, onReverse }: any) {
  const total = rows.reduce((s: number, x: any) => s + x.commissionAmount, 0);
  return (
    <section className="commission-list">
      <div className="list-heading">
        <h2>Employee earnings</h2>
        <strong>{total.toFixed(2)}</strong>
      </div>
      {!rows.length ? (
        <p>No commission earnings in this period.</p>
      ) : (
        <div className="table-scroll">
          <table>
            <thead>
              <tr>
                <th>Date</th>
                <th>Employee</th>
                <th>Basis</th>
                <th>Contribution</th>
                <th>Commission</th>
                <th>Status</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {rows.map((r: any) => (
                <tr key={r.id}>
                  <td>{r.businessDate}</td>
                  <td>
                    {r.employeeName}
                    <small>{r.employeeCode}</small>
                  </td>
                  <td>
                    {r.basisAmount.toFixed(2)}
                    <small>{r.basis.replaceAll("_", " ")}</small>
                  </td>
                  <td>{r.contributionPercentage.toFixed(2)}%</td>
                  <td>
                    <strong>{r.commissionAmount.toFixed(2)}</strong>
                  </td>
                  <td>{r.status}</td>
                  <td>
                    {canManage && r.status === "EARNED" && (
                      <Button
                        disabled={saving}
                        variant="ghost"
                        onClick={() => onReverse(r)}
                      >
                        Reverse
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
function CommissionReversalDialog({
  earning,
  saving,
  onClose,
  onSubmit,
}: {
  earning: CommissionEarning;
  saving: boolean;
  onClose: () => void;
  onSubmit: (reason: string) => Promise<void>;
}) {
  const [reason, setReason] = useState("");
  useEffect(() => {
    const previous = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    const key = (event: KeyboardEvent) => {
      if (event.key === "Escape" && !saving) onClose();
    };
    window.addEventListener("keydown", key);
    return () => {
      document.body.style.overflow = previous;
      window.removeEventListener("keydown", key);
    };
  }, [onClose, saving]);
  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={onClose}>
      <form
        className="editor-panel editor-panel--compact commission-dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="commission-reversal-title"
        onMouseDown={(event) => event.stopPropagation()}
        onSubmit={(event) => {
          event.preventDefault();
          if (reason.trim().length >= 3) void onSubmit(reason.trim());
        }}
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">Immutable correction</span>
            <h2 id="commission-reversal-title">Reverse commission earning</h2>
            <p>
              {earning.employeeName} · {earning.commissionAmount.toFixed(2)} ·{" "}
              {earning.businessDate}
            </p>
          </div>
          <button
            type="button"
            className="icon-button"
            aria-label="Close reversal dialog"
            disabled={saving}
            onClick={onClose}
          >
            ×
          </button>
        </header>
        <div className="commission-dialog__body">
          <Field
            label="Reversal reason"
            htmlFor="commission-reversal-reason"
            hint="Minimum 3 characters"
          >
            <textarea
              autoFocus
              className="textarea-input"
              id="commission-reversal-reason"
              required
              minLength={3}
              maxLength={1000}
              rows={5}
              value={reason}
              onChange={(event) => setReason(event.target.value)}
            />
          </Field>
          <InlineAlert
            title="Permanent correction record"
            message="The original earning remains unchanged and a linked negative entry is created."
            tone="info"
          />
        </div>
        <footer className="editor-panel__actions">
          <Button
            type="button"
            variant="ghost"
            disabled={saving}
            onClick={onClose}
          >
            Keep earning
          </Button>
          <Button
            type="submit"
            disabled={reason.trim().length < 3}
            isLoading={saving}
          >
            Create reversal
          </Button>
        </footer>
      </form>
    </div>
  );
}
