import type { FormEvent, RefObject } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import type { BillOptionsDraft } from './cartTypes';
import { formatMoney } from '../../shared/utils/formatters';

export interface BillOptionsDialogProps {
  billTotal: number;
  canAdjust: boolean;
  copy: CheckoutCopy;
  currency: string;
  digits: number;
  draft: BillOptionsDraft;
  error: string | null;
  itemCount: number;
  onApply: () => void;
  onChange: (draft: BillOptionsDraft) => void;
  onClearError: () => void;
  onClose: () => void;
  panelRef: RefObject<HTMLElement | null>;
}

export function BillOptionsDialog({
  billTotal,
  canAdjust,
  copy,
  currency,
  digits,
  draft,
  error,
  itemCount,
  onApply,
  onChange,
  onClearError,
  onClose,
  panelRef,
}: BillOptionsDialogProps) {
  const { t } = usePosLocale();

  function submit(event: FormEvent) {
    event.preventDefault();
    onApply();
  }

  return (
    <div className="enterprise-drawer-shell modern-cart-options bill-options-shell">
      <button
        className="enterprise-drawer-backdrop"
        aria-label={copy.close}
        onClick={onClose}
        type="button"
      />
      <aside
        aria-label={copy.moreOptions}
        aria-modal="true"
        className="enterprise-drawer-panel bill-options-drawer"
        id="bill-options-dialog"
        ref={panelRef}
        role="dialog"
        tabIndex={-1}
      >
        <header>
          <div>
            <small>{copy.currentBill}</small>
            <h3>{copy.moreOptions}</h3>
            <p>{copy.billOptionsIntro}</p>
          </div>
          <button aria-label={copy.close} onClick={onClose} type="button">
            ×
          </button>
        </header>
        <form onSubmit={submit}>
          <div className="modern-cart-options__content bill-options-content">
            <section className="bill-options-total" aria-label={copy.currentBillTotal}>
              <div>
                <span>{copy.currentBillTotal}</span>
                <small>
                  {itemCount} {copy.items}
                </small>
              </div>
              <strong>{formatMoney(billTotal, currency, digits)}</strong>
            </section>
            <fieldset className="bill-options-card">
              <legend>{copy.invoiceDiscount}</legend>
              <label>
                <span>{copy.discountType}</span>
                <select
                  disabled={!canAdjust}
                  onChange={(event) =>
                    onChange({
                      ...draft,
                      discount: {
                        ...draft.discount,
                        calculationMethod:
                          event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT',
                      },
                    })
                  }
                  value={draft.discount.calculationMethod}
                >
                  <option value="AMOUNT">{t('amount')}</option>
                  <option value="PERCENTAGE">{t('percentage')}</option>
                </select>
              </label>
              <label>
                <span>{copy.discountValueLabel}</span>
                <input
                  aria-invalid={Boolean(error)}
                  disabled={!canAdjust}
                  max={draft.discount.calculationMethod === 'PERCENTAGE' ? 100 : undefined}
                  min="0"
                  onChange={(event) => {
                    onClearError();
                    onChange({
                      ...draft,
                      discount: { ...draft.discount, valueText: event.target.value },
                    });
                  }}
                  placeholder={draft.discount.calculationMethod === 'PERCENTAGE' ? '0–100' : '0.00'}
                  step={10 ** -digits}
                  type="number"
                  value={draft.discount.valueText}
                />
              </label>
              <label className="bill-options-reason">
                <span>{copy.discountReasonLabel}</span>
                <input
                  aria-invalid={Boolean(error)}
                  disabled={!canAdjust}
                  onChange={(event) => {
                    onClearError();
                    onChange({
                      ...draft,
                      discount: { ...draft.discount, reason: event.target.value },
                    });
                  }}
                  placeholder={t('discountReason')}
                  value={draft.discount.reason}
                />
              </label>
              {!canAdjust && (
                <small className="bill-options-permission">{copy.adjustmentPermission}</small>
              )}
              {error && (
                <small className="field-error bill-options-error" role="alert">
                  {error}
                </small>
              )}
            </fieldset>
            <label className="bill-options-notes">
              <span>
                {t('saleNotes')} · {t('optional')}
              </span>
              <textarea
                onChange={(event) => onChange({ ...draft, notes: event.target.value })}
                placeholder={copy.saleNotesHelp}
                rows={4}
                value={draft.notes}
              />
              <small>{copy.saleNotesHelp}</small>
            </label>
          </div>
          <footer className="bill-options-actions">
            <button onClick={onClose} type="button">
              {copy.cancel}
            </button>
            <button type="submit">{copy.applyChanges}</button>
          </footer>
        </form>
      </aside>
    </div>
  );
}
