import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { HeldBill } from './useHeldBills';

export function HeldBillsPanel({
  activeDraft,
  copy,
  heldBills,
  holdLabel,
  locale,
  onDelete,
  onHold,
  onHoldLabelChange,
  onRestore,
}: {
  activeDraft: HeldBill['draft'] | null;
  copy: PosOperationsCopy;
  heldBills: HeldBill[];
  holdLabel: string;
  locale: PosLocale;
  onDelete: (bill: HeldBill) => void;
  onHold: () => void;
  onHoldLabelChange: (value: string) => void;
  onRestore: (bill: HeldBill) => boolean;
}) {
  return (
    <section className="held-bills-panel pos-tool-panel">
      <div className="pos-tool-heading">
        <div>
          <h3>{copy.currentBill}</h3>
          <small>
            {activeDraft?.lines.length ?? 0} {copy.items}
            {activeDraft?.guestName ? ` · ${activeDraft.guestName}` : ''}
          </small>
        </div>
      </div>

      <div className="hold-current-card">
        <label>
          <span>{copy.holdName}</span>
          <input
            onChange={(event) => onHoldLabelChange(event.target.value)}
            placeholder={copy.holdNamePlaceholder}
            value={holdLabel}
          />
        </label>
        <button
          className="button-primary"
          disabled={!activeDraft?.lines.length}
          onClick={onHold}
          type="button"
        >
          {copy.holdBill}
        </button>
      </div>

      <small className="pos-tool-help">{copy.restoreNote}</small>

      <div className="held-bill-list">
        {heldBills.length === 0 ? (
          <div className="empty-state">
            <strong>{copy.noHeldBills}</strong>
          </div>
        ) : (
          heldBills.map((bill) => (
            <article className="held-bill-card" key={bill.id}>
              <div>
                <strong>{bill.label}</strong>
                <small>
                  {bill.draft.lines.length} {copy.items}
                  {bill.draft.guestMobile ? ` · ${bill.draft.guestMobile}` : ''}
                </small>
                <small>{formatDateTime(bill.createdAtUtc, locale)}</small>
              </div>
              <div>
                <button className="button-primary" onClick={() => onRestore(bill)} type="button">
                  {copy.restore}
                </button>
                <button className="button-secondary" onClick={() => onDelete(bill)} type="button">
                  {copy.delete}
                </button>
              </div>
            </article>
          ))
        )}
      </div>
    </section>
  );
}

function formatDateTime(value: string, locale: PosLocale): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(numberLocale(locale), {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}

function numberLocale(locale: PosLocale): string {
  if (locale === 'ar') return 'ar';
  if (locale === 'hi') return 'hi-IN';
  return 'en-GB';
}
