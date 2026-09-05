import { usePosLocale } from '../../core/locale';
import type { PosCustomerSummary } from '../../core/types';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';

export interface CustomerSearchProps {
  copy: CheckoutCopy;
  error: string | null;
  isLoading: boolean;
  onChange: (value: string) => void;
  onSelect: (customer: PosCustomerSummary) => void;
  results: PosCustomerSummary[];
  value: string;
}

export function CustomerSearch({
  copy,
  error,
  isLoading,
  onChange,
  onSelect,
  results,
  value,
}: CustomerSearchProps) {
  const { t } = usePosLocale();
  const query = value.trim();

  return (
    <label className="modern-customer-search">
      <span>{copy.customerSearch}</span>
      <input
        onChange={(event) => onChange(event.target.value)}
        placeholder={copy.customerSearchPlaceholder}
        value={value}
      />
      {query.length < 2 && <small>{copy.customerSearchHint}</small>}
      {isLoading && <small>{t('loadingWorkspace')}</small>}
      {error && <small className="field-error">{error}</small>}
      {query.length >= 2 && !isLoading && results.length === 0 && !error && (
        <small>{copy.noCustomers}</small>
      )}
      {results.length > 0 && (
        <div className="modern-customer-results">
          {results.map((customer) => (
            <button key={customer.id} onClick={() => onSelect(customer)} type="button">
              <strong>{customer.fullName}</strong>
              <small>
                {customer.code} · {customer.mobile}
              </small>
            </button>
          ))}
        </div>
      )}
    </label>
  );
}
