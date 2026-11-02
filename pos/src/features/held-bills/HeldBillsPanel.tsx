import type { PosSaleDraft } from '../../core/types';
import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { HeldBill } from './useHeldBills';
import { servicePreviewText } from './heldBillPreview';
import type { InvalidLegacyHeldBill } from './legacyHeldBills';

export function HeldBillsPanel({
  activeDraft,
  copy,
  heldBills,
  invalidLegacyBills,
  holdLabel,
  isLoading,
  isSaving,
  locale,
  onDelete,
  onDiscardInvalidLegacy,
  onHold,
  onHoldLabelChange,
  onRestore,
  onResetActiveBranch,
  canResetActiveBranch,
}: {
  activeDraft: PosSaleDraft | null;
  copy: PosOperationsCopy;
  heldBills: HeldBill[];
  invalidLegacyBills: InvalidLegacyHeldBill[];
  holdLabel: string;
  isLoading: boolean;
  isSaving: boolean;
  locale: PosLocale;
  onDelete: (bill: HeldBill) => Promise<void>;
  onDiscardInvalidLegacy: (bill: InvalidLegacyHeldBill) => void;
  onHold: () => Promise<boolean>;
  onHoldLabelChange: (value: string) => void;
  onRestore: (bill: HeldBill) => Promise<boolean>;
  onResetActiveBranch: () => Promise<void>;
  canResetActiveBranch: boolean;
}) {
  return (
    <section className="held-bills-panel pos-tool-panel" aria-busy={isLoading || isSaving}>
      <div className="pos-tool-heading">
        <div>
          <h3>{copy.currentBill}</h3>
          <small>
            {activeDraft?.lines.length ?? 0} {copy.items}
            {activeDraft?.guestName ? ` · ${activeDraft.guestName}` : ''}
          </small>
        </div>
      </div>

      <form
        className="hold-current-card"
        onSubmit={(event) => {
          event.preventDefault();
          void onHold();
        }}
      >
        <label>
          <span>{copy.holdName}</span>
          <input
            disabled={isSaving}
            onChange={(event) => onHoldLabelChange(event.target.value)}
            placeholder={copy.holdNamePlaceholder}
            value={holdLabel}
          />
        </label>
        <button
          className="button-primary"
          disabled={!activeDraft?.lines.length || isSaving}
          type="submit"
        >
          {copy.holdBill}
        </button>
      </form>

      <small className="pos-tool-help">{copy.restoreNote}</small>

      <div className="held-bill-list">
        {heldBills.length === 0 ? (
          <div className="empty-state">
            <strong>{isLoading ? '…' : copy.noHeldBills}</strong>
          </div>
        ) : (
          heldBills.map((bill) => (
            <article className="held-bill-card" key={bill.id}>
              <div>
                <strong>{bill.label}</strong>
                <small>#{bill.id}</small>
                <small>
                  {bill.itemCount} {copy.items}
                  {bill.guestMobile ? ` · ${bill.guestMobile}` : ''}
                </small>
                <small>{formatDateTime(bill.createdAtUtc, locale)}</small>
                {bill.servicePreviews?.map((preview, index) => (
                  <small key={`${index}-${preview.nameEnglish}`}>
                    {servicePreviewText(preview, locale, copy)}
                  </small>
                ))}
              </div>
              <div>
                <button
                  className="button-primary"
                  disabled={isSaving}
                  onClick={() => void onRestore(bill)}
                  type="button"
                >
                  {copy.restore}
                </button>
                <button
                  className="button-secondary"
                  disabled={isSaving}
                  onClick={() => void onDelete(bill)}
                  type="button"
                >
                  {copy.delete}
                </button>
              </div>
            </article>
          ))
        )}
      </div>
      {invalidLegacyBills.length > 0 && (
        <div className="held-bill-list" aria-label="Older bills needing attention">
          {invalidLegacyBills.map((bill) => (
            <article className="held-bill-card" key={bill.id}>
              <div>
                <strong>{bill.label}</strong>
                <small>{bill.reason}</small>
              </div>
              <button
                className="button-secondary"
                disabled={isSaving}
                type="button"
                onClick={() => onDiscardInvalidLegacy(bill)}
              >
                Discard from this browser
              </button>
            </article>
          ))}
        </div>
      )}
      {canResetActiveBranch && (
        <div className="hold-current-card">
          <strong>Reset active branch POS</strong>
          <small>Discard this branch's held bills and current checkout, clear its browser data, and refresh POS.</small>
          <button className="button-secondary" disabled={isLoading || isSaving} onClick={() => void onResetActiveBranch()} type="button">
            Reset active branch
          </button>
        </div>
      )}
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
