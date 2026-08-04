import { useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  MetricCard,
  MetricGrid,
  StatusBadge,
} from '../../shared/AdminSystem';
import { Icon, InlineAlert, TextInput,
  ActionButton
} from '../../shared/ui';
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

  const adjustableBranches = options?.branches.filter((branch) => branch.isActive && branch.canAdjust) ?? [];
  const canAdjust = hasAdjustPermission && adjustableBranches.length > 0;

  useEffect(() => () => {
    optionsSequence.current += 1;
    searchSequence.current += 1;
    accountSequence.current += 1;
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
        setError(requestError instanceof ApiError ? requestError : new ApiError(0, 'Unable to load loyalty options'));
      })
      .finally(() => {
        if (isMounted && optionsSequence.current === requestId) setIsOptionsLoading(false);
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
          if (searchSequence.current === requestId) setSearchResults(result);
        })
        .catch((requestError: unknown) => {
          if (searchSequence.current !== requestId) return;
          setSearchResults([]);
          setSearchError(requestError instanceof ApiError ? requestError : new ApiError(0, 'Unable to search loyalty customers'));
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
        setError(requestError instanceof ApiError ? requestError : new ApiError(0, 'Unable to load customer loyalty account'));
      })
      .finally(() => {
        if (isMounted && accountSequence.current === requestId) setIsAccountLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [canView, page, refreshKey, selectedCustomer, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage title="Loyalty Points Ledger" subtitle="Loyalty access is not available.">
        <section className="panel permission-panel"><Icon name="shield" size={30} /><h2>Loyalty access is not available</h2><p>Your role does not include the loyalty.view permission.</p></section>
      </AdminPage>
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
    <AdminPage
      badge="Append-only ledger"
      breadcrumbs={['Customer retention']}
      className="loyalty-page"
      subtitle="Review balances and immutable points history. Corrections create linked reversal entries."
      title="Loyalty Points Ledger"
    >
      {error && <InlineAlert title={error.title} message={error.message} />}
      {hasAdjustPermission && options && adjustableBranches.length === 0 && (
        <InlineAlert message="Your loyalty role has no adjust access to an active branch. Account balances and history remain readable." title="Read-only loyalty access" tone="info" />
      )}

      <FormCard title="Find a loyalty customer" description="Search by customer name, code or local/international mobile number.">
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
          {selectedCustomer && <ActionButton disabled={isBusy} onClick={clearCustomer} variant="secondary">Change customer</ActionButton>}
        </div>
        {isSearching && <p className="loyalty-search-state"><span className="spinner" /> Searching customers…</p>}
        {searchError && <InlineAlert title={searchError.title} message={searchError.message} />}
        {!isSearching && !searchError && searchInput.trim().length >= 2 && !selectedCustomer && (
          <IndexTable ariaLabel="Loyalty customer search results" columns="minmax(220px, 1fr) 130px" empty="No active customers matched this search." headers={['Customer', 'Current points']}>
            {searchResults.map((customer) => (
              <IndexRow key={customer.id} onClick={() => selectCustomer(customer)}>
                <IndexCell><strong>{customer.fullName}</strong><small>{customer.code} · {customer.mobile}</small></IndexCell>
                <IndexCell className="is-numeric"><strong>{customer.currentPoints.toLocaleString()} pts</strong></IndexCell>
              </IndexRow>
            ))}
          </IndexTable>
        )}
      </FormCard>

      {!selectedCustomer ? (
        <FormCard title="Select a customer to open their loyalty account" description="The balance projection and complete authorized ledger will appear here.">
          <div className="loyalty-empty-state">
            <span><Icon name="customers" size={22} /></span>
            <strong>Select a customer above.</strong>
            <small>Search by name, code or mobile to review their balance and points history.</small>
          </div>
        </FormCard>
      ) : isAccountLoading || !summary ? (
        <FormCard title="Loading loyalty account" description="Reading the current balance and immutable ledger."><span className="loader-ring" /></FormCard>
      ) : (
        <>
          <FormCard title={summary.customerName} description={`${summary.customerCode} · ${summary.customerMobile}`}>
            <div className="loyalty-account-summary">
              <MetricCard label="Available balance" value={summary.currentPoints.toLocaleString()} detail="loyalty points" tone="info" />
              <div className="loyalty-account-actions">
                {canAdjust ? (
                  <>
                    <ActionButton disabled={isBusy} onClick={() => setMovementType('EARN')}>Earn</ActionButton>
                    <ActionButton disabled={isBusy || summary.currentPoints < 1} onClick={() => setMovementType('REDEEM')} variant="secondary">Redeem</ActionButton>
                    <ActionButton disabled={isBusy} onClick={() => setMovementType('ADJUSTMENT')} variant="secondary">Adjust</ActionButton>
                    <ActionButton disabled={isBusy || summary.currentPoints < 1} onClick={() => setMovementType('EXPIRE')} variant="ghost">Expire</ActionButton>
                  </>
                ) : <small className="read-only-label">Authorized history only</small>}
              </div>
            </div>
          </FormCard>

          <MetricGrid>
            <MetricCard label="Lifetime earned" value={`${summary.lifetimeEarnedPoints.toLocaleString()} pts`} tone="success" />
            <MetricCard label="Lifetime redeemed" value={`${summary.lifetimeRedeemedPoints.toLocaleString()} pts`} />
            <MetricCard label="Lifetime expired" value={`${summary.lifetimeExpiredPoints.toLocaleString()} pts`} />
            <MetricCard label="Net adjustments" value={formatSignedPoints(summary.lifetimeAdjustmentPoints)} />
            <MetricCard label="Net reversals" value={formatSignedPoints(summary.lifetimeReversalPoints)} />
            <MetricCard label="Last transaction" value={formatDateTime(summary.lastTransactionAtUtc)} />
          </MetricGrid>

          <FormCard title="Points transactions" description={`${account.totalCount.toLocaleString()} immutable ledger entries`}>
            <div className="inventory-form-actions"><ActionButton disabled={isBusy} onClick={refreshAccount} variant="secondary">Refresh</ActionButton></div>
            <IndexTable
              ariaLabel="Points transactions"
              columns="minmax(240px, 1.25fr) minmax(150px, .75fr) 120px 140px minmax(170px, .9fr) 100px"
              empty="No loyalty transactions yet."
              headers={['Transaction', 'Branch', 'Movement', 'Balance', 'Reference', 'Action']}
            >
              {account.transactions.map((transaction) => {
                const canReverse = canAdjust && transaction.transactionType !== 'REVERSAL' && transaction.reversalTransactionId === null;
                return (
                  <IndexRow key={transaction.id}>
                    <IndexCell><StatusBadge tone={transactionTone(transaction.transactionType)}>{transactionTypeLabel(transaction.transactionType)}</StatusBadge><strong>{transaction.reason}</strong><small>{formatDateTime(transaction.occurredAtUtc)}</small></IndexCell>
                    <IndexCell><strong>{transaction.branchName}</strong><small>{transaction.branchCode}</small></IndexCell>
                    <IndexCell className={`is-numeric ${transaction.pointsDelta >= 0 ? 'is-positive' : 'is-negative'}`}><strong>{formatSignedPoints(transaction.pointsDelta)}</strong>{transaction.reversesTransactionId && <small>Reversal entry</small>}{transaction.reversalTransactionId && <small>Reversed</small>}</IndexCell>
                    <IndexCell className="is-numeric"><strong>{transaction.balanceAfter.toLocaleString()} pts</strong><small>{transaction.balanceBefore.toLocaleString()} before</small></IndexCell>
                    <IndexCell><strong>{transaction.referenceType ?? 'Manual entry'}</strong><small>{transaction.referenceId ?? transaction.sourceType}</small></IndexCell>
                    <IndexCell className="resource-index__actions">{canReverse ? <ActionButton disabled={isBusy} onClick={() => setReversal(transaction)} type="button">Reverse</ActionButton> : <small className="read-only-label">{transaction.transactionType === 'REVERSAL' ? 'Correction entry' : transaction.reversalTransactionId ? 'Already reversed' : 'History only'}</small>}</IndexCell>
                  </IndexRow>
                );
              })}
            </IndexTable>
          </FormCard>

          {account.totalPages > 1 && (
            <nav className="resource-index__pagination" aria-label="Loyalty ledger pages">
              <ActionButton disabled={isBusy || page <= 1} onClick={() => setPage((current) => Math.max(1, current - 1))} variant="secondary">Previous</ActionButton>
              <span>Page {account.page} of {account.totalPages}</span>
              <ActionButton disabled={isBusy || page >= account.totalPages} onClick={() => setPage((current) => current + 1)} variant="secondary">Next</ActionButton>
            </nav>
          )}
        </>
      )}

      {movementType && token && options && summary && (
        <LoyaltyMovementDialog account={summary} onClose={() => setMovementType(null)} onSaved={transactionSaved} options={options} token={token} type={movementType} />
      )}
      {reversal && token && options && (
        <LoyaltyReversalDialog onClose={() => setReversal(null)} onSaved={transactionSaved} options={options} token={token} transaction={reversal} />
      )}
    </AdminPage>
  );
}

function transactionTypeLabel(value: LoyaltyTransactionType): string {
  return value === 'ADJUSTMENT' ? 'Adjustment' : value.charAt(0) + value.slice(1).toLowerCase();
}

function transactionTone(value: LoyaltyTransactionType): 'neutral' | 'success' | 'warning' | 'critical' | 'info' {
  if (value === 'EARN') return 'success';
  if (value === 'REDEEM' || value === 'EXPIRE') return 'warning';
  if (value === 'REVERSAL') return 'critical';
  if (value === 'ADJUSTMENT') return 'info';
  return 'neutral';
}

function formatSignedPoints(value: number): string {
  return `${value > 0 ? '+' : ''}${value.toLocaleString()} pts`;
}

function formatDateTime(value: string | null): string {
  if (!value) return 'No activity yet';
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(date);
}
