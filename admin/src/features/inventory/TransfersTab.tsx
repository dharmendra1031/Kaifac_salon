import { type FormEvent, useCallback, useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { Button, InlineAlert, TextInput } from '../../shared/ui';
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
import { asApiError, localDate, requestKey } from './InventoryPurchasePage';
import type { InventoryTabProps } from './InventoryPurchasePage';

interface TransferLineDraft {
  productId: string;
  quantity: number;
  notes: string;
}

interface TransferDraft {
  id: string;
  destinationBranchId: string;
  localTransferDate: string;
  notes: string;
  lines: TransferLineDraft[];
  versionNumber: number;
}

const emptyLine = (): TransferLineDraft => ({ productId: '', quantity: 1, notes: '' });
function emptyDraft(today: string): TransferDraft {
  return { id: '', destinationBranchId: '', localTransferDate: today, notes: '', lines: [emptyLine()], versionNumber: 0 };
}

export function TransfersTab({ branch, options, permissions, token, onTransferChanged }: InventoryTabProps & {
  onTransferChanged: () => void;
}) {
  const { t, locale } = useLocale();
  const canTransfer = permissions.has('inventory.transfer') && branch.canTransfer;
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
        from: localDate(-365),
        to: localDate(365),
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
  }, [branch.id, search, status, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => void loadList(), 200);
    return () => window.clearTimeout(timer);
  }, [loadList]);

  async function selectTransfer(id: string) {
    setError(null);
    try {
      const result = await getTransfer(token, id);
      setSelected(result);
      setDraft(toDraft(result, branch.id));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load inventory transfer')));
    }
  }

  function updateLine(index: number, patch: Partial<TransferLineDraft>) {
    setDraft((value) => ({
      ...value,
      lines: value.lines.map((line, lineIndex) => lineIndex === index ? { ...line, ...patch } : line),
    }));
  }

  async function submitTransfer(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canTransfer || isSaving) return;
    setIsSaving(true);
    setError(null);
    setNotice('');
    const payload: SaveTransferPayload = {
      sourceBranchId: branch.id,
      destinationBranchId: draft.destinationBranchId,
      localTransferDate: draft.localTransferDate,
      notes: draft.notes.trim() || null,
      lines: draft.lines.map((line) => ({
        productId: line.productId,
        quantity: line.quantity,
        notes: line.notes.trim() || null,
      })),
      idempotencyKey: draft.id ? null : requestKey('admin-transfer'),
      ...(draft.id ? { versionNumber: draft.versionNumber } : {}),
    };
    try {
      const result = draft.id
        ? await updateTransfer(token, draft.id, payload)
        : await createTransfer(token, payload);
      setSelected(result);
      setDraft(toDraft(result, branch.id));
      setNotice(t(draft.id ? 'Inventory transfer updated.' : 'Inventory transfer created.'));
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
    const reason = action === 'cancel' ? window.prompt(t('Enter the cancellation reason')) : null;
    if (action === 'cancel' && !reason?.trim()) return;
    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const result = await changeTransferStatus(token, selected, action, reason?.trim() || null);
      setSelected(result);
      setDraft(toDraft(result, branch.id));
      setNotice(t(transferNotice(action)));
      await loadList();
      onTransferChanged();
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to update inventory transfer')));
    } finally {
      setIsSaving(false);
    }
  }

  const editable = !selected || selected.status === 'DRAFT';
  const actions = selected ? transferActions(selected.status) : [];
  const destinationBranches = options.branches.filter((item) => item.id !== branch.id && item.canTransfer);

  return (
    <div className="inventory-workspace inventory-two-column inventory-two-column--wide">
      <aside className="inventory-panel inventory-list-panel">
        <div className="inventory-panel__header">
          <div><span className="eyebrow">{t('Inter-branch movement')}</span><h2>{t('Stock transfers')}</h2></div>
          {canTransfer && <Button onClick={() => { setSelected(null); setDraft(emptyDraft(options.todayLocalDate)); setNotice(''); }} variant="secondary">{t('New transfer')}</Button>}
        </div>
        <div className="inventory-filter-row">
          <TextInput aria-label={t('Search inventory transfers')} onChange={(event) => setSearch(event.target.value)} placeholder={t('Transfer number or branch')} value={search} />
          <select value={status} onChange={(event) => setStatus(event.target.value)}><option value="">{t('All statuses')}</option>{['DRAFT', 'APPROVED', 'IN_TRANSIT', 'RECEIVED', 'CANCELLED'].map((value) => <option key={value} value={value}>{t(value.replaceAll('_', ' '))}</option>)}</select>
        </div>
        {isLoading && <p>{t('Loading transfers…')}</p>}
        <div className="inventory-card-list">
          {items.map((item) => (
            <button className={`inventory-list-card ${selected?.id === item.id ? 'is-selected' : ''}`} key={item.id} onClick={() => void selectTransfer(item.id)} type="button">
              <span><strong>{item.transferNumber || t('Draft transfer')}</strong><small>{item.sourceBranchName} → {item.destinationBranchName}</small></span>
              <span className={`inventory-status status-${item.status.toLowerCase()}`}>{t(item.status.replaceAll('_', ' '))}</span>
              <small>{item.localTransferDate} · {item.lineCount} {t('lines')}</small>
            </button>
          ))}
          {!isLoading && items.length === 0 && <p className="inventory-empty">{t('No inventory transfers found.')}</p>}
        </div>
      </aside>

      <section className="inventory-panel inventory-document-panel">
        <div className="inventory-panel__header">
          <div><span className="eyebrow">{t(draft.id ? 'Transfer details' : 'Create stock transfer')}</span><h2>{selected?.transferNumber || t('Draft inventory transfer')}</h2></div>
          {selected && <span className={`inventory-status status-${selected.status.toLowerCase()}`}>{t(selected.status.replaceAll('_', ' '))}</span>}
        </div>
        {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
        {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

        {(canTransfer || selected) && (
          <form className="inventory-form" onSubmit={submitTransfer}>
            <div className="inventory-form-grid">
              <label>{t('Source branch')}<input disabled value={`${branch.code} · ${branch.name}`} /></label>
              <label>{t('Destination branch')}<select disabled={!canTransfer || !editable} required value={draft.destinationBranchId} onChange={(event) => setDraft((value) => ({ ...value, destinationBranchId: event.target.value }))}><option value="">{t('Select destination')}</option>{destinationBranches.map((item) => <option key={item.id} value={item.id}>{item.code} · {item.name}</option>)}</select></label>
              <label>{t('Transfer date')}<input disabled={!canTransfer || !editable} required type="date" value={draft.localTransferDate} onChange={(event) => setDraft((value) => ({ ...value, localTransferDate: event.target.value }))} /></label>
              <label className="inventory-span-2">{t('Notes')}<textarea disabled={!canTransfer || !editable} value={draft.notes} onChange={(event) => setDraft((value) => ({ ...value, notes: event.target.value }))} /></label>
            </div>

            <div className="inventory-line-editor">
              <div className="inventory-line-heading"><h3>{t('Transfer products')}</h3>{canTransfer && editable && <Button onClick={() => setDraft((value) => ({ ...value, lines: [...value.lines, emptyLine()] }))} type="button" variant="ghost">{t('Add product')}</Button>}</div>
              {draft.lines.map((line, index) => (
                <div className="inventory-line-row inventory-line-row--transfer" key={`${index}-${line.productId}`}>
                  <label>{t('Product')}<select disabled={!canTransfer || !editable} required value={line.productId} onChange={(event) => updateLine(index, { productId: event.target.value })}><option value="">{t('Select product')}</option>{options.products.filter((product) => product.trackStock).map((product) => <option key={product.id} value={product.id}>{locale === 'ar' ? product.nameArabic : product.nameEnglish} · {product.code} · {t('Available')} {product.availableQuantity}</option>)}</select></label>
                  <label>{t('Quantity')}<input disabled={!canTransfer || !editable} min="0.0001" required step="0.0001" type="number" value={line.quantity} onChange={(event) => updateLine(index, { quantity: Number(event.target.value) })} /></label>
                  <label>{t('Notes')}<input disabled={!canTransfer || !editable} value={line.notes} onChange={(event) => updateLine(index, { notes: event.target.value })} /></label>
                  {selected && <div className="inventory-transfer-progress"><small>{t('Shipped')} {selected.lines[index]?.shippedQuantity ?? 0}</small><small>{t('Received')} {selected.lines[index]?.receivedQuantity ?? 0}</small></div>}
                  {canTransfer && editable && <button aria-label={t('Remove line')} disabled={draft.lines.length === 1} onClick={() => setDraft((value) => ({ ...value, lines: value.lines.filter((_, lineIndex) => lineIndex !== index) }))} type="button">×</button>}
                </div>
              ))}
            </div>

            <div className="inventory-form-actions">
              {canTransfer && editable && <Button disabled={isSaving} type="submit">{t(isSaving ? 'Saving…' : 'Save transfer draft')}</Button>}
              {canTransfer && actions.map((action) => <Button disabled={isSaving} key={action} onClick={() => void runAction(action)} type="button" variant={action === 'cancel' ? 'ghost' : 'secondary'}>{t(transferActionLabel(action))}</Button>)}
            </div>
          </form>
        )}

        {selected && (
          <div className="inventory-document-links">
            {selected.outboundStockTransactionId && <span>{t('Outbound stock transaction')}<code>{selected.outboundStockTransactionId}</code></span>}
            {selected.inboundStockTransactionId && <span>{t('Inbound stock transaction')}<code>{selected.inboundStockTransactionId}</code></span>}
          </div>
        )}
      </section>
    </div>
  );
}

function toDraft(item: InventoryTransferDetails, workingBranchId: string): TransferDraft {
  const destination = item.sourceBranchId === workingBranchId ? item.destinationBranchId : item.sourceBranchId;
  return {
    id: item.id,
    destinationBranchId: destination,
    localTransferDate: item.localTransferDate,
    notes: item.notes ?? '',
    lines: item.lines.map((line) => ({ productId: line.productId, quantity: line.requestedQuantity, notes: line.notes ?? '' })),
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
  return ({ approve: 'Approve transfer', ship: 'Ship and reduce source stock', receive: 'Receive and add destination stock', cancel: 'Cancel transfer' })[action];
}

function transferNotice(action: TransferAction): string {
  return ({ approve: 'Inventory transfer approved.', ship: 'Transfer shipped and source stock updated.', receive: 'Transfer received and destination stock updated.', cancel: 'Inventory transfer cancelled.' })[action];
}
