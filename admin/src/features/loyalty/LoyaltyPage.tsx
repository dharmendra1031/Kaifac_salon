import { useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { getLoyaltyAccount, getLoyaltyOptions, searchLoyaltyCustomers } from './loyaltyApi';
import { LoyaltyMovementDialog } from './LoyaltyMovementDialog';
import { LoyaltyReversalDialog } from './LoyaltyReversalDialog';
import type {
  LoyaltyAccountDetail,
  LoyaltyCustomerOption,
  LoyaltyMovementType,
  LoyaltyOptions,
  LoyaltyTransaction,
  LoyaltyTransactionType,
} from './loyaltyTypes';

const pageSize = 25;

export function LoyaltyPage() {
  const { session } = useAuth();
  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('loyalty.view');
  const hasAdjustPermission = permissions.includes('loyalty.adjust');

  const [options, setOptions] = useState<LoyaltyOptions | null>(null);
  const [selectedCustomer, setSelectedCustomer] = useState<LoyaltyCustomerOption | null>(null);
  const [account, setAccount] = useState<LoyaltyAccountDetail | null>(null);
  const [page, setPage] = useState(1);
  const [searchInput, setSearchInput] = useState('');
  const [searchResults, setSearchResults] = useState<LoyaltyCustomerOption[]>([]);
  const [isOptionsLoading, setIsOptionsLoading] = useState(true);
  const [isSearching, setIsSearching] = useState(false);
  const [isAccountLoading, setIsAccountLoading] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [searchError, setSearchError] = useState<ApiError | null>(null);
  const [movementType, setMovementType] = useState<LoyaltyMovementType | null>(null);
  const [reversal, setReversal] = useState<LoyaltyTransaction | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const optionsSequence = useRef(0);
  const searchSequence = useRef(0);
  const accountSequence = useRef(0);

  const adjustableBranches = options?.branches.filter(
    (branch) => branch.isActive && branch.canAdjust,
  ) ?? [];
  const canAdjust = hasAdjustPermission && adjustableBranches.length > 0;

  useEffect(() => {
    return () => {
      optionsSequence.current += 1;
      searchSequence.current += 1;
      accountSequence.current += 1;
    };
  }, []);

  useEffect(() => {
    if (!token || !canView) {
      optionsSequence.current += 1;
      setOptions(null);
      setIsOptionsLoading(false);
      return;
    }

    const requestId = ++optionsSequence.current;
    let isMounted = true;
    setIsOptionsLoading(true);
    setError(null);

    getLoyaltyOptions(token)
      .then((result) => {
        if (!isMounted || optionsSequence.current !== requestId) return;
        setOptions(result);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || optionsSequence.current !== requestId) return;
        setOptions(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load loyalty options'),
        );
      })
      .finally(() => {
        if (isMounted && optionsSequence.current === requestId) {
          setIsOptionsLoading(false);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [canView, token]);

  useEffect(() => {
    if (!token || !canView) return;
    const normalized = searchInput.trim();

    if (selectedCustomer && normalized === selectedCustomer.fullName) {
      searchSequence.current += 1;
      setSearchResults([]);
      setIsSearching(false);
      setSearchError(null);
      return;
    }

    if (normalized.length < 2) {
      searchSequence.current += 1;
      setSearchResults([]);
      setIsSearching(false);
      setSearchError(null);
      return;
    }

    const timer = window.setTimeout(() => {
      const requestId = ++searchSequence.current;
      setIsSearching(true);
      setSearchError(null);

      searchLoyaltyCustomers(token, normalized)
        .then((result) => {
          if (searchSequence.current !== requestId) return;
          setSearchResults(result);
        })
        .catch((requestError: unknown) => {
          if (searchSequence.current !== requestId) return;
          setSearchResults([]);
          setSearchError(
            requestError instanceof ApiError
              ? requestError
              : new ApiError(0, 'Unable to search loyalty customers'),
          );
        })
        .finally(() => {
          if (searchSequence.current === requestId) setIsSearching(false);
        });
    }, 300);

    return () => window.clearTimeout(timer);
  }, [canView, searchInput, selectedCustomer, token]);

  useEffect(() => {
    if (!token || !canView || !selectedCustomer) {
      accountSequence.current += 1;
      setAccount(null);
      setIsAccountLoading(false);
      return;
    }

    const requestId = ++accountSequence.current;
    let isMounted = true;
    setIsAccountLoading(true);
    setError(null);

    getLoyaltyAccount(token, selectedCustomer.id, page, pageSize)
      .then((result) => {
        if (!isMounted || accountSequence.current !== requestId) return;
        setAccount(result);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || accountSequence.current !== requestId) return;
        setAccount(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load customer loyalty account'),
        );
      })
      .finally(() => {
        if (isMounted && accountSequence.current === requestId) {
          setIsAccountLoading(false);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [canView, page, refreshKey, selectedCustomer, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <div className="dashboard-content loyalty-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Loyalty access is not available</h1>
          <p>Your role does not include the loyalty.view permission.</p>
        </section>
      </div>
    );
  }

  function selectCustomer(customer: LoyaltyCustomerOption) {
    accountSequence.current += 1;
    setSelectedCustomer(customer);
    setSearchInput(customer.fullName);
    setSearchResults([]);
    setSearchError(null);
    setError(null);
    setAccount(null);
    setPage(1);
  }

  function clearCustomer() {
    accountSequence.current += 1;
    searchSequence.current += 1;
    setSelectedCustomer(null);
    setAccount(null);
    setSearchInput('');
    setSearchResults([]);
    setSearchError(null);
    setError(null);
    setPage(1);
  }

  function refreshAccount() {
    accountSequence.current += 1;
    setIsAccountLoading(true);
    setError(null);
    setRefreshKey((current) => current + 1);
  }

  function transactionSaved() {
    setMovementType(null);
    setReversal(null);
    setPage(1);
    refreshAccount();
  }

  const summary = account?.account;
  const isBusy = isOptionsLoading || isAccountLoading;

  return (
    <div className="dashboard-content loyalty-page">
      <section className="loyalty-hero">
        <div>
          <span className="eyebrow">Customer retention</span>
          <h1>Loyalty Points Ledger</h1>
          <p>
            Review each customer&apos;s current balance and immutable points history.
            Corrections create linked reversal entries instead of rewriting records.
          </p>
        </div>
        <span className="loyalty-hero__seal">
          <Icon name="sparkles" size={30} />
          <small>Append-only ledger</small>
        </span>
      </section>

      {error && <InlineAlert title={error.title} message={error.message} />}

      {hasAdjustPermission && options && adjustableBranches.length === 0 && (
        <InlineAlert
          message="Your loyalty role has no adjust access to an active branch. Account balances and history remain readable."
          title="Read-only loyalty access"
          tone="info"
        />
      )}

      <section className="panel loyalty-customer-panel">
        <div className="loyalty-customer-panel__header">
          <div>
            <span className="eyebrow">Customer account</span>
            <h2>Find a loyalty customer</h2>
            <p>Search by customer name, code or local/international mobile number.</p>
          </div>
          {selectedCustomer && (
            <Button disabled={isBusy} onClick={clearCustomer} variant="ghost">
              Change customer
            </Button>
          )}
        </div>

        <div className="loyalty-customer-search">
          <TextInput
            aria-label="Search loyalty customers"
            disabled={isOptionsLoading}
            icon="customers"
            maxLength={100}
            onChange={(event) => {
              if (selectedCustomer && event.target.value !== selectedCustomer.fullName) {
                setSelectedCustomer(null);
                setAccount(null);
                setPage(1);
              }
              setSearchInput(event.target.value);
            }}
            placeholder="Start typing a customer name, code or mobile"
            value={searchInput}
          />

          {isSearching && (
            <div className="loyalty-search-state">
              <span className="spinner" /> Searching customers…
            </div>
          )}
          {searchError && (
            <InlineAlert title={searchError.title} message={searchError.message} />
          )}
          {!isSearching && !searchError && searchInput.trim().length >= 2 &&
            !selectedCustomer && (
            <div className="loyalty-search-results">
              {searchResults.length ? searchResults.map((customer) => (
                <button key={customer.id} onClick={() => selectCustomer(customer)} type="button">
                  <span>
                    <strong>{customer.fullName}</strong>
                    <small>{customer.code} · {customer.mobile}</small>
                  </span>
                  <span>
                    <small>Current points</small>
                    <strong>{customer.currentPoints.toLocaleString()} pts</strong>
                  </span>
                </button>
              )) : (
                <p>No active customers matched this search.</p>
              )}
            </div>
          )}
        </div>
      </section>

      {!selectedCustomer ? (
        <section className="panel loyalty-empty-state">
          <Icon name="customers" size={34} />
          <h2>Select a customer to open their loyalty account</h2>
          <p>The balance projection and complete authorized ledger will appear here.</p>
        </section>
      ) : isAccountLoading || !summary ? (
        <section className="panel loyalty-empty-state">
          <span className="loader-ring" />
          <h2>Loading loyalty account</h2>
          <p>Reading the current balance and immutable ledger.</p>
        </section>
      ) : (
        <>
          <section className="loyalty-account-card">
            <div className="loyalty-account-card__identity">
              <span className="avatar loyalty-account-avatar">
                {summary.customerName.slice(0, 1).toUpperCase()}
              </span>
              <span>
                <small>{summary.customerCode}</small>
                <h2>{summary.customerName}</h2>
                <p>{summary.customerMobile}</p>
              </span>
            </div>
            <div className="loyalty-current-balance">
              <small>Available balance</small>
              <strong>{summary.currentPoints.toLocaleString()}</strong>
              <span>loyalty points</span>
            </div>
            <div className="loyalty-account-card__actions">
              {canAdjust ? (
                <>
                  <Button disabled={isBusy} onClick={() => setMovementType('EARN')}>
                    + Earn
                  </Button>
                  <Button
                    disabled={isBusy || summary.currentPoints < 1}
                    onClick={() => setMovementType('REDEEM')}
                    variant="secondary"
                  >
                    Redeem
                  </Button>
                  <Button
                    disabled={isBusy}
                    onClick={() => setMovementType('ADJUSTMENT')}
                    variant="ghost"
                  >
                    Adjust
                  </Button>
                  <Button
                    disabled={isBusy || summary.currentPoints < 1}
                    onClick={() => setMovementType('EXPIRE')}
                    variant="ghost"
                  >
                    Expire
                  </Button>
                </>
              ) : (
                <small className="read-only-label">Authorized history only</small>
              )}
            </div>
          </section>

          <section className="loyalty-stat-grid" aria-label="Loyalty account totals">
            <LoyaltyStat label="Lifetime earned" value={summary.lifetimeEarnedPoints} tone="positive" />
            <LoyaltyStat label="Lifetime redeemed" value={summary.lifetimeRedeemedPoints} tone="negative" />
            <LoyaltyStat label="Lifetime expired" value={summary.lifetimeExpiredPoints} tone="negative" />
            <LoyaltyStat label="Net adjustments" value={summary.lifetimeAdjustmentPoints} signed />
            <LoyaltyStat label="Net reversals" value={summary.lifetimeReversalPoints} signed />
            <div className="loyalty-stat-card loyalty-stat-card--date">
              <small>Last transaction</small>
              <strong>{formatDateTime(summary.lastTransactionAtUtc)}</strong>
            </div>
          </section>

          <section className="panel loyalty-ledger-panel">
            <header className="loyalty-ledger-panel__header">
              <div>
                <span className="eyebrow">Audit-ready history</span>
                <h2>Points transactions</h2>
                <p>{account.totalCount.toLocaleString()} immutable ledger entries</p>
              </div>
              <Button disabled={isBusy} onClick={refreshAccount} variant="ghost">
                Refresh
              </Button>
            </header>

            {account.transactions.length ? (
              <div className="loyalty-ledger-table">
                <div className="loyalty-ledger-table__header">
                  <span>Transaction</span>
                  <span>Branch</span>
                  <span>Movement</span>
                  <span>Balance</span>
                  <span>Reference</span>
                  <span>Action</span>
                </div>

                {account.transactions.map((transaction) => {
                  const canReverse =
                    canAdjust &&
                    transaction.transactionType !== 'REVERSAL' &&
                    transaction.reversalTransactionId === null;

                  return (
                    <article className="loyalty-ledger-row" key={transaction.id}>
                      <span className="loyalty-transaction-main">
                        <span className={`loyalty-type loyalty-type--${transaction.transactionType.toLowerCase()}`}>
                          {transactionTypeLabel(transaction.transactionType)}
                        </span>
                        <strong>{transaction.reason}</strong>
                        <small>{formatDateTime(transaction.occurredAtUtc)}</small>
                      </span>
                      <span>
                        <strong>{transaction.branchName}</strong>
                        <small>{transaction.branchCode}</small>
                      </span>
                      <span>
                        <strong className={transaction.pointsDelta >= 0 ? 'is-positive' : 'is-negative'}>
                          {formatSignedPoints(transaction.pointsDelta)}
                        </strong>
                        {transaction.reversesTransactionId && <small>Reversal entry</small>}
                        {transaction.reversalTransactionId && <small>Reversed</small>}
                      </span>
                      <span>
                        <strong>{transaction.balanceAfter.toLocaleString()} pts</strong>
                        <small>{transaction.balanceBefore.toLocaleString()} before</small>
                      </span>
                      <span>
                        <strong>{transaction.referenceType ?? 'Manual entry'}</strong>
                        <small>{transaction.referenceId ?? transaction.sourceType}</small>
                      </span>
                      <span className="loyalty-row-actions">
                        {canReverse ? (
                          <Button
                            disabled={isBusy}
                            onClick={() => setReversal(transaction)}
                            variant="ghost"
                          >
                            Reverse
                          </Button>
                        ) : (
                          <small className="read-only-label">
                            {transaction.transactionType === 'REVERSAL'
                              ? 'Correction entry'
                              : transaction.reversalTransactionId
                                ? 'Already reversed'
                                : 'History only'}
                          </small>
                        )}
                      </span>
                    </article>
                  );
                })}
              </div>
            ) : (
              <div className="loyalty-ledger-empty">
                <Icon name="reports" size={30} />
                <h3>No loyalty transactions yet</h3>
                <p>This customer&apos;s balance starts at zero until the first authorized entry.</p>
              </div>
            )}
          </section>

          {account.totalPages > 1 && (
            <nav className="loyalty-pagination" aria-label="Loyalty ledger pages">
              <Button
                disabled={isBusy || page <= 1}
                onClick={() => setPage((current) => Math.max(1, current - 1))}
                variant="ghost"
              >
                Previous
              </Button>
              <span>Page {account.page} of {account.totalPages}</span>
              <Button
                disabled={isBusy || page >= account.totalPages}
                onClick={() => setPage((current) => current + 1)}
                variant="ghost"
              >
                Next
              </Button>
            </nav>
          )}
        </>
      )}

      {movementType && token && options && summary && (
        <LoyaltyMovementDialog
          account={summary}
          onClose={() => setMovementType(null)}
          onSaved={transactionSaved}
          options={options}
          token={token}
          type={movementType}
        />
      )}

      {reversal && token && options && (
        <LoyaltyReversalDialog
          onClose={() => setReversal(null)}
          onSaved={transactionSaved}
          options={options}
          token={token}
          transaction={reversal}
        />
      )}
    </div>
  );
}

function LoyaltyStat({
  label,
  value,
  tone,
  signed = false,
}: {
  label: string;
  value: number;
  tone?: 'positive' | 'negative';
  signed?: boolean;
}) {
  const displayValue = signed ? formatSignedPoints(value) : `${value.toLocaleString()} pts`;
  return (
    <div className={`loyalty-stat-card ${tone ? `loyalty-stat-card--${tone}` : ''}`}>
      <small>{label}</small>
      <strong>{displayValue}</strong>
    </div>
  );
}

function transactionTypeLabel(value: LoyaltyTransactionType): string {
  return value === 'ADJUSTMENT'
    ? 'Adjustment'
    : value.charAt(0) + value.slice(1).toLowerCase();
}

function formatSignedPoints(value: number): string {
  return `${value > 0 ? '+' : ''}${value.toLocaleString()} pts`;
}

function formatDateTime(value: string | null): string {
  if (!value) return 'No activity yet';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(undefined, {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}
