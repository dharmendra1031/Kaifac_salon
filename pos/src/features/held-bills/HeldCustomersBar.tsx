import type { PosCheckoutCopy } from '../../shared/types/posCopy';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { PosLocale } from '../../core/locale';
import { servicePreviewText } from './heldBillPreview';
import type { HeldBill } from './useHeldBills';

export function HeldCustomersBar({
  activeHeldBillId,
  bills,
  copy,
  locale,
  staffCopy,
  error,
  isSaving,
  lastInvoiceNumber,
  lastInvoiceError,
  onOpenAll,
  onRestore,
}: {
  activeHeldBillId: number | null;
  bills: HeldBill[];
  copy: PosCheckoutCopy;
  locale: PosLocale;
  staffCopy: PosOperationsCopy;
  error: string | null;
  isSaving: boolean;
  lastInvoiceNumber: string | null;
  lastInvoiceError: boolean;
  onOpenAll: () => void;
  onRestore: (bill: HeldBill) => Promise<boolean>;
}) {
  return (
    <section className="held-customers-bar" aria-label={copy.heldCustomers}>
      <div className="held-customers-bar__heading">
        <strong>
          {copy.heldCustomers}: {bills.length}
        </strong>
        <span>
          {copy.lastInvoiceToday}:{' '}
          <strong>{lastInvoiceError ? '—' : (lastInvoiceNumber ?? copy.noInvoiceToday)}</strong>
        </span>
        <button onClick={onOpenAll} type="button">
          {copy.heldCustomers}
        </button>
      </div>
      {error && (
        <div className="modern-pos-alert" role="alert">
          {error}
        </div>
      )}
      {bills.length > 0 && (
        <div className="held-customers-bar__list">
          {bills.map((bill) => (
            <button
              aria-label={`${copy.resumeBill}: ${bill.label}`}
              className="held-customers-bar__card"
              disabled={isSaving || activeHeldBillId === bill.id}
              key={bill.id}
              onClick={() => void onRestore(bill)}
              type="button"
            >
              <strong>{bill.label}</strong>
              <span>
                #{bill.id} | {bill.itemCount} {copy.items}
              </span>
              {bill.guestMobile && <span>{bill.guestMobile}</span>}
              {!!bill.servicePreviews?.length && (
                <span title={servicePreviewText(bill.servicePreviews[0], locale, staffCopy)}>
                  {servicePreviewText(bill.servicePreviews[0], locale, staffCopy)}
                  {bill.servicePreviews.length > 1 ? ` +${bill.servicePreviews.length - 1}` : ''}
                </span>
              )}
              <small>{activeHeldBillId === bill.id ? copy.currentBill : copy.resumeBill}</small>
            </button>
          ))}
        </div>
      )}
    </section>
  );
}
