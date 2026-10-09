import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { BenefitCustomer, CustomerBenefits } from './useCustomerBenefits';

export function CustomerBenefitsPanel({
  benefits,
  enabledModuleCodes,
  copy,
  isLoading,
  isSearching,
  locale,
  onClearCustomer,
  onRefresh,
  onSearchChange,
  onSelectCustomer,
  results,
  search,
  selectedCustomer,
}: {
  benefits: CustomerBenefits | null;
  enabledModuleCodes: string[];
  copy: PosOperationsCopy;
  isLoading: boolean;
  isSearching: boolean;
  locale: PosLocale;
  onClearCustomer: () => void;
  onRefresh: () => void;
  onSearchChange: (value: string) => void;
  onSelectCustomer: (customer: BenefitCustomer) => void;
  results: BenefitCustomer[];
  search: string;
  selectedCustomer: BenefitCustomer | null;
}) {
  return (
    <section className="benefits-panel pos-tool-panel">
      {!selectedCustomer ? (
        <div className="benefit-customer-search">
          <label>
            <span>{copy.customerSearch}</span>
            <input
              onChange={(event) => onSearchChange(event.target.value)}
              placeholder={copy.customerSearchPlaceholder}
              value={search}
            />
            {search.trim().length < 2 && <small>{copy.searchHint}</small>}
            {isSearching && <small>{copy.loading}</small>}
          </label>

          {search.trim().length >= 2 && !isSearching && results.length === 0 && (
            <small>{copy.noCustomers}</small>
          )}

          {results.length > 0 && (
            <div className="benefit-customer-results">
              {results.map((customer) => (
                <button key={customer.id} onClick={() => onSelectCustomer(customer)} type="button">
                  <strong>{customer.fullName}</strong>
                  <small>
                    {customer.code} · {customer.mobile}
                  </small>
                </button>
              ))}
            </div>
          )}
        </div>
      ) : (
        <>
          <div className="selected-benefit-customer">
            <div>
              <small>{copy.customer}</small>
              <strong>{selectedCustomer.fullName}</strong>
              <span>
                {selectedCustomer.code} · {selectedCustomer.mobile}
              </span>
            </div>
            <div>
              <button
                className="button-secondary"
                disabled={isLoading}
                onClick={onRefresh}
                type="button"
              >
                {copy.refresh}
              </button>
              <button className="button-secondary" onClick={onClearCustomer} type="button">
                {copy.clearCustomer}
              </button>
            </div>
          </div>

          {isLoading ? (
            <div className="empty-state">
              <strong>{copy.loading}</strong>
            </div>
          ) : (
            benefits && (
              <div className="benefit-groups">
                {enabledModuleCodes.includes('LOYALTY') && (
                  <section className="loyalty-card">
                    <small>{copy.loyaltyPoints}</small>
                    <strong>
                      {benefits.loyalty.currentPoints.toLocaleString(numberLocale(locale))}
                    </strong>
                    <span>
                      {copy.lastActivity}:{' '}
                      {benefits.loyalty.lastTransactionAtUtc
                        ? formatDateTime(benefits.loyalty.lastTransactionAtUtc, locale)
                        : '—'}
                    </span>
                  </section>
                )}

                {enabledModuleCodes.includes('MEMBERSHIP') && (
                  <section className="benefit-group">
                    <div className="pos-tool-heading">
                      <h3>{copy.memberships}</h3>
                      <small>{benefits.memberships.length}</small>
                    </div>
                    {benefits.memberships.length === 0 ? (
                      <div className="empty-state">
                        <strong>{copy.noMemberships}</strong>
                      </div>
                    ) : (
                      benefits.memberships.map((membership) => (
                        <article className="membership-card" key={membership.id}>
                          <div>
                            <strong>
                              {localizedName(membership.nameEnglish, membership.nameArabic, locale)}
                            </strong>
                            <small>{membership.code}</small>
                          </div>
                          <span
                            className={`benefit-status status-${membership.status.toLowerCase()}`}
                          >
                            {statusLabel(membership.status, copy)}
                          </span>
                          <small>
                            {membership.discountPercentageSnapshot}% {copy.discount}
                            {' · '}
                            {copy.valid}: {membership.startDate} – {membership.expiryDate}
                          </small>
                        </article>
                      ))
                    )}
                  </section>
                )}

                {enabledModuleCodes.includes('PACKAGES') && (
                  <section className="benefit-group">
                    <div className="pos-tool-heading">
                      <h3>{copy.packages}</h3>
                      <small>{benefits.packages.length}</small>
                    </div>
                    {benefits.packages.length === 0 ? (
                      <div className="empty-state">
                        <strong>{copy.noPackages}</strong>
                      </div>
                    ) : (
                      benefits.packages.map((item) => (
                        <article className="package-card" key={item.id}>
                          <header>
                            <div>
                              <strong>
                                {localizedName(item.nameEnglish, item.nameArabic, locale)}
                              </strong>
                              <small>
                                {item.code} · {item.startDate} – {item.expiryDate}
                              </small>
                            </div>
                            <span className={`benefit-status status-${item.status.toLowerCase()}`}>
                              {statusLabel(item.status, copy)}
                            </span>
                          </header>
                          <div className="package-balance-list">
                            {item.balances.map((balance) => (
                              <div key={balance.serviceId}>
                                <span>
                                  {localizedName(
                                    balance.serviceNameEnglish,
                                    balance.serviceNameArabic,
                                    locale,
                                  )}
                                </span>
                                <strong>
                                  {balance.remainingQuantity} {copy.remaining}
                                </strong>
                                <small>
                                  {balance.consumedQuantity} {copy.used} /{' '}
                                  {balance.allowedQuantitySnapshot}
                                </small>
                              </div>
                            ))}
                          </div>
                        </article>
                      ))
                    )}
                  </section>
                )}
              </div>
            )
          )}
        </>
      )}
    </section>
  );
}

function localizedName(nameEnglish: string, nameArabic: string, locale: PosLocale): string {
  if (locale === 'ar' && nameArabic.trim()) return nameArabic;
  return nameEnglish;
}

function statusLabel(status: string, copy: PosOperationsCopy): string {
  switch (status.toUpperCase()) {
    case 'ACTIVE':
      return copy.active;
    case 'PENDING':
      return copy.pending;
    case 'EXPIRED':
      return copy.expired;
    case 'CANCELLED':
      return copy.cancelled;
    case 'CONSUMED':
      return copy.consumed;
    default:
      return status.replaceAll('_', ' ');
  }
}

function numberLocale(locale: PosLocale): string {
  if (locale === 'ar') return 'ar';
  if (locale === 'hi') return 'hi-IN';
  return 'en-GB';
}

function formatDateTime(value: string, locale: PosLocale): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(numberLocale(locale), {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}
