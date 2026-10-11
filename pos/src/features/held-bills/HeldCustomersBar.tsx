import type { PosCheckoutCopy } from '../../shared/types/posCopy';
import type { HeldBill } from './useHeldBills';

export function HeldCustomersBar({
  bills,
  copy,
  error,
  isSaving,
  lastInvoiceNumber,
  lastInvoiceError,
  onOpenAll,
  onRestore,
}: {
  bills: HeldBill[];
  copy: PosCheckoutCopy;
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
              disabled={isSaving}
              key={bill.id}
              onClick={() => void onRestore(bill)}
              type="button"
            >
              <strong>{bill.label}</strong>
              <span>
                {bill.itemCount} {copy.items}
                {bill.guestMobile ? ` · ${bill.guestMobile}` : ''}
              </span>
              <small>{copy.resumeBill}</small>
            </button>
          ))}
        </div>
      )}
    </section>
  );
}
