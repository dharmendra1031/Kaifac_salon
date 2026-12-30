import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import {
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import {
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { revealEditor } from '../../shared/revealEditor';
import {
  changeTransferStatus,
  createTransfer,
  getTransfer,
  getTransfers,
  updateTransfer,
  type TransferAction,
} from './inventoryApi';
import type {
  InventoryTransferDetails,
  InventoryTransferSummary,
  SaveTransferPayload,
} from './inventoryTypes';
import { asApiError, requestKey, shiftBusinessDate } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface TransferLineDraft {
  productId: number;
  quantity: number;
  notes: string;
}

interface TransferDraft {
  id: number | null;
  destinationBranchId: number | null;
  localTransferDate: string;
  notes: string;
  lines: TransferLineDraft[];
  idempotencyKey: string;
  versionNumber: number;
}

const emptyLine = (): TransferLineDraft => ({ productId: 0, quantity: 1, notes: '' });
function emptyDraft(today: string): TransferDraft {
  return {
    id: null,
    destinationBranchId: null,
    localTransferDate: today,
    notes: '',
    lines: [emptyLine()],
    idempotencyKey: requestKey('admin-transfer'),
    versionNumber: 0,
  };
}

export function TransfersTab({
  branch,
  options,
  permissions,
  token,
  onTransferChanged,
}: InventoryTabProps & {
  onTransferChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const hasTransferPermission = permissions.has('inventory.transfer');
  const canCreate = hasTransferPermission && branch.canTransfer;
  const [items, setItems] = useState<InventoryTransferSummary[]>([]);
  const [selected, setSelected] = useState<InventoryTransferDetails | null>(null);
  const [draft, setDraft] = useState<TransferDraft>(() => emptyDraft(options.todayLocalDate));
  const [status, setStatus] = useState('');
  const [search, setSearch] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ReturnType<typeof asApiError> | null>(null);
  const [notice, setNotice] = useState('');

  const loadList = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const result = await getTransfers(token, {
        branchId: branch.id,
        from: shiftBusinessDate(options.todayLocalDate, -365),
        to: options.todayLocalDate,
        status,
        search,
        pageSize: 200,
      });
      setItems(result.items);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load inventory transfers')));
    } finally {
      setIsLoading(false);
    }
  }, [branch.id, options.todayLocalDate, search, status, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 200);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  async function selectTransfer(id: number) {
    setError(null);
    try {
      const result = await getTransfer(token, id);
      setSelected(result);
      revealEditor('transfer-editor-workspace');
      setDraft(toDraft(result));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load inventory transfer')));
    }
  }

  function updateLine(index: number, patch: Partial<TransferLineDraft>) {
    setDraft((value) => ({
      ...value,
      lines: value.lines.map((line, lineIndex) =>
        lineIndex === index ? { ...line, ...patch } : line,
      ),
    }));
  }

  async function submitTransfer(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canCreate || isSaving) return;
    const sourceBranchId = selected?.sourceBranchId ?? branch.id;
    const sourceOption = options.branches.find((item) => item.id === sourceBranchId);
    const destinationOption = options.branches.find(
      (item) => item.id === draft.destinationBranchId,
    );
    if (!sourceOption?.canTransfer || !destinationOption?.canTransfer) {
      setError(
        asApiError(new Error(), t('Both transfer branches require active transfer access.')),
      );
      return;
    }

    setIsSaving(true);
    setError(null);
    setNotice('');
    const payload: SaveTransferPayload = {
      sourceBranchId,
      destinationBranchId: draft.destinationBranchId ?? 0,
      localTransferDate: draft.localTransferDate,
      notes: draft.notes.trim() || null,
      lines: draft.lines.map((line) => ({
        productId: line.productId,
        quantity: line.quantity,
        notes: line.notes.trim() || null,
      })),
      idempotencyKey: draft.id ? null : draft.idempotencyKey,
      ...(draft.id ? { versionNumber: draft.versionNumber } : {}),
    };
    try {
      const wasUpdate = Boolean(draft.id);
      const result = wasUpdate
        ? await updateTransfer(token, draft.id ?? 0, payload)
        : await createTransfer(token, payload);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t(wasUpdate ? 'Inventory transfer updated.' : 'Inventory transfer created.'));
      await loadList();
      onTransferChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save inventory transfer')));
    } finally {
      setIsSaving(false);
    }
  }

  async function runAction(action: TransferAction) {
    if (!selected || isSaving) return;
    const sourceOption = options.branches.find((item) => item.id === selected.sourceBranchId);
    const destinationOption = options.branches.find(
      (item) => item.id === selected.destinationBranchId,
    );
    if (!hasTransferPermission || !sourceOption?.canTransfer || !destinationOption?.canTransfer) {
      setError(
        asApiError(new Error(), t('Both transfer branches require active transfer access.')),
      );
      return;
    }
    const reason = action === 'cancel' ? window.prompt(t('Enter the cancellation reason')) : null;
    if (action === 'cancel' && !reason?.trim()) return;
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const result = await changeTransferStatus(token, selected, action, reason?.trim() || null);
      setSelected(result);
      setDraft(toDraft(result));
      setNotice(t(transferNotice(action)));
      await loadList();
      onTransferChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to update inventory transfer')));
    } finally {
      setIsSaving(false);
    }
  }

  function startNewTransfer() {
    setSelected(null);
    setDraft(emptyDraft(options.todayLocalDate));
    revealEditor('transfer-editor-workspace');
    setNotice('');
    setError(null);
  }

  const sourceBranch = selected
    ? (options.branches.find((item) => item.id === selected.sourceBranchId) ?? null)
    : branch;
  const destinationBranch =
    options.branches.find((item) => item.id === draft.destinationBranchId) ?? null;
  const canManageSelected =
    hasTransferPermission &&
    Boolean(sourceBranch?.canTransfer) &&
    Boolean(destinationBranch?.canTransfer);
  const editable =
    canManageSelected &&
    Boolean(selected) &&
    selected?.status === 'DRAFT' &&
    selected.sourceBranchId === branch.id;
  const creating = !selected;
  const canEditForm = creating ? canCreate : editable;
  const actions = selected && canManageSelected ? transferActions(selected.status) : [];
  const destinationBranches = options.branches.filter(
    (item) => item.id !== (sourceBranch?.id ?? branch.id) && item.canTransfer,
  );

  return (
    <div className="inventory-workspace">
      <FilterBar
        summary={isLoading ? t('Loading transfers…') : `${items.length} ${t('Stock transfers')}`}
      >
        <TextInput
          aria-label={t('Search inventory transfers')}
          onChange={(event) => setSearch(event.target.value)}
          placeholder={t('Transfer number or branch')}
          value={search}
        />
        <SelectInput value={status} onChange={(event) => setStatus(event.target.value)}>
          <option value="">{t('All statuses')}</option>
          {['DRAFT', 'APPROVED', 'IN_TRANSIT', 'RECEIVED', 'CANCELLED'].map((value) => (
            <option key={value} value={value}>
              {t(value.replaceAll('_', ' '))}
            </option>
          ))}
        </SelectInput>
        {canCreate && (
          <ActionButton onClick={startNewTransfer} variant="secondary">
            {t('New transfer')}
          </ActionButton>
        )}
      </FilterBar>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <div className="admin-resource-editor purchase-order-resource-editor">
        <IndexTable
          ariaLabel={t('Stock transfers')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 95px"
          empty={t('No inventory transfers found.')}
          headers={[t('Transfer'), t('Status')]}
        >
          {items.map((item) => (
            <IndexRow
              className={selected?.id === item.id ? 'is-selected' : ''}
              key={item.id}
              onClick={() => void selectTransfer(item.id)}
            >
              <IndexCell>
                <strong>{item.transferNumber || t('Draft transfer')}</strong>
                <small>
                  {item.sourceBranchName} → {item.destinationBranchName}
                </small>
                <small>
                  {formatDate(item.localTransferDate)} · {item.lineCount} {t('lines')}
                </small>
              </IndexCell>
              <IndexCell>
                <StatusBadge tone={transferTone(item.status)}>
                  {t(item.status.replaceAll('_', ' '))}
                </StatusBadge>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        <div className="admin-resource-editor__workspace" id="transfer-editor-workspace">
          {(canCreate || selected) && (
            <form onSubmit={submitTransfer}>
              <FormCard
                title={selected?.transferNumber || t('Draft inventory transfer')}
                description={t(draft.id ? 'Transfer details' : 'Create stock transfer')}
              >
                {selected && (
                  <StatusBadge tone={transferTone(selected.status)}>
                    {t(selected.status.replaceAll('_', ' '))}
                  </StatusBadge>
                )}
                <div className="inventory-form-grid">
                  <label>
                    {t('Source branch')}
                    <InputControl
                      disabled
                      value={`${sourceBranch?.code ?? selected?.sourceBranchCode ?? branch.code} · ${sourceBranch?.name ?? selected?.sourceBranchName ?? branch.name}`}
                    />
                  </label>
                  <label>
                    {t('Destination branch')}
                    <SelectInput
                      disabled={!canEditForm}
                      required
                      value={draft.destinationBranchId ?? ''}
                      onChange={(event) =>
                        setDraft((value) => ({
                          ...value,
                          destinationBranchId: event.target.value
                            ? Number(event.target.value)
                            : null,
                        }))
                      }
                    >
                      <option value="">{t('Select destination')}</option>
                      {destinationBranches.map((item) => (
                        <option key={item.id} value={item.id}>
                          {item.code} · {item.name}
                        </option>
                      ))}
                    </SelectInput>
                  </label>
                  <label>
                    {t('Transfer date')}
                    <DateInput
                      disabled={!canEditForm}
                      required
                      type="date"
                      value={draft.localTransferDate}
                      onChange={(isoDate) =>
                        setDraft((value) => ({ ...value, localTransferDate: isoDate }))
                      }
                    />
                  </label>
                  <label className="inventory-span-2">
                    {t('Notes')}
                    <TextAreaInput
                      disabled={!canEditForm}
                      value={draft.notes}
                      onChange={(event) =>
                        setDraft((value) => ({ ...value, notes: event.target.value }))
                      }
                    />
                  </label>
                </div>

                <div className="inventory-line-editor">
                  <div className="inventory-line-heading">
                    <h3>{t('Transfer products')}</h3>
                    {canEditForm && (
                      <ActionButton
                        onClick={() =>
                          setDraft((value) => ({ ...value, lines: [...value.lines, emptyLine()] }))
                        }
                        type="button"
                        variant="ghost"
                      >
                        {t('Add product')}
                      </ActionButton>
                    )}
                  </div>
                  {draft.lines.map((line, index) => (
                    <div
                      className="inventory-line-row inventory-line-row--transfer"
                      key={`${index}-${line.productId}`}
                    >
                      <label>
                        {t('Product')}
                        <SelectInput
                          disabled={!canEditForm}
                          required
                          value={line.productId || ''}
                          onChange={(event) =>
                            updateLine(index, { productId: Number(event.target.value) })
                          }
                        >
                          <option value="">{t('Select product')}</option>
                          {options.products
                            .filter((product) => product.trackStock)
                            .map((product) => (
                              <option key={product.id} value={product.id}>
                                {locale === 'ar' ? product.nameArabic : product.nameEnglish} ·{' '}
                                {product.code} · {t('Available')} {product.availableQuantity}
                              </option>
                            ))}
                        </SelectInput>
                      </label>
                      <label>
                        {t('Quantity')}
                        <InputControl
                          disabled={!canEditForm}
                          min="0.0001"
                          required
                          step="0.0001"
                          type="number"
                          value={line.quantity}
                          onChange={(event) =>
                            updateLine(index, { quantity: Number(event.target.value) })
                          }
                        />
                      </label>
                      <label>
                        {t('Notes')}
                        <InputControl
                          disabled={!canEditForm}
                          value={line.notes}
                          onChange={(event) => updateLine(index, { notes: event.target.value })}
                        />
                      </label>
                      {selected && (
                        <div className="inventory-transfer-progress">
                          <small>
                            {t('Shipped')} {selected.lines[index]?.shippedQuantity ?? 0}
                          </small>
                          <small>
                            {t('Received')} {selected.lines[index]?.receivedQuantity ?? 0}
                          </small>
                        </div>
                      )}
                      {canEditForm && (
                        <ActionButton
                          aria-label={t('Remove line')}
                          disabled={draft.lines.length === 1}
                          onClick={() =>
                            setDraft((value) => ({
                              ...value,
                              lines: value.lines.filter((_, lineIndex) => lineIndex !== index),
                            }))
                          }
                          type="button"
                        >
                          ×
                        </ActionButton>
                      )}
                    </div>
                  ))}
                </div>
              </FormCard>

              {canEditForm && (
                <SaveBar
                  message={t(
                    draft.id
                      ? 'Save transfer draft changes.'
                      : 'Create the inventory transfer draft.',
                  )}
                  primaryAction={
                    <ActionButton disabled={isSaving} type="submit">
                      {t(isSaving ? 'Saving…' : 'Save transfer draft')}
                    </ActionButton>
                  }
                />
              )}
            </form>
          )}

          {selected && actions.length > 0 && (
            <FormCard
              title={t('Transfer actions')}
              description={t('Move stock through approval, shipping and receiving.')}
            >
              <div className="inventory-form-actions">
                {actions.map((action) => (
                  <ActionButton
                    disabled={isSaving}
                    key={action}
                    onClick={() => void runAction(action)}
                    type="button"
                    variant={action === 'cancel' ? 'ghost' : 'secondary'}
                  >
                    {t(transferActionLabel(action))}
                  </ActionButton>
                ))}
              </div>
            </FormCard>
          )}

          {selected &&
            (selected.outboundStockTransactionId || selected.inboundStockTransactionId) && (
              <FormCard
                title={t('Stock transactions')}
                description={t('Linked append-only inventory transactions.')}
              >
                <div className="inventory-document-links">
                  {selected.outboundStockTransactionId && (
                    <span>
                      {t('Outbound stock transaction')}
                      <code>{selected.outboundStockTransactionId}</code>
                    </span>
                  )}
                  {selected.inboundStockTransactionId && (
                    <span>
                      {t('Inbound stock transaction')}
                      <code>{selected.inboundStockTransactionId}</code>
                    </span>
                  )}
                </div>
              </FormCard>
            )}
        </div>
      </div>
    </div>
  );
}

function toDraft(item: InventoryTransferDetails): TransferDraft {
  return {
    id: item.id,
    destinationBranchId: item.destinationBranchId,
    localTransferDate: item.localTransferDate,
    notes: item.notes ?? '',
    lines: item.lines.map((line) => ({
      productId: line.productId,
      quantity: line.requestedQuantity,
      notes: line.notes ?? '',
    })),
    idempotencyKey: '',
    versionNumber: item.versionNumber,
  };
}

function transferActions(status: string): TransferAction[] {
  if (status === 'DRAFT') return ['approve', 'cancel'];
  if (status === 'APPROVED') return ['ship', 'cancel'];
  if (status === 'IN_TRANSIT') return ['receive'];
  return [];
}

function transferActionLabel(action: TransferAction): string {
  return {
    approve: 'Approve transfer',
    ship: 'Ship and reduce source stock',
    receive: 'Receive and add destination stock',
    cancel: 'Cancel transfer',
  }[action];
}

function transferNotice(action: TransferAction): string {
  return {
    approve: 'Inventory transfer approved.',
    ship: 'Transfer shipped and source stock updated.',
    receive: 'Transfer received and destination stock updated.',
    cancel: 'Inventory transfer cancelled.',
  }[action];
}

function transferTone(status: string): 'neutral' | 'success' | 'warning' | 'critical' | 'info' {
  if (status === 'RECEIVED') return 'success';
  if (status === 'CANCELLED') return 'critical';
  if (status === 'IN_TRANSIT') return 'warning';
  if (status === 'APPROVED') return 'info';
  return 'neutral';
}
