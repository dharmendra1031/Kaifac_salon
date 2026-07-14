import { useEffect, useRef, useState } from 'react';
import { NavLink } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { MembershipSubscriptionCancelDialog } from './MembershipSubscriptionCancelDialog';
import { MembershipSubscriptionForm } from './MembershipSubscriptionForm';
import {
  getMembershipSubscription,
  getMembershipSubscriptionOptions,
  getMembershipSubscriptions,
} from './membershipSubscriptionsApi';
import type {
  MembershipSubscription,
  MembershipSubscriptionFilters,
  MembershipSubscriptionListResponse,
  MembershipSubscriptionOptions,
  MembershipSubscriptionStatus,
} from './membershipSubscriptionTypes';

const initialFilters: MembershipSubscriptionFilters = {
  page: 1,
  pageSize: 25,
  branchId: '',
  membershipPlanId: '',
  status: '',
  search: '',
};

const statusOptions: Array<{
  value: '' | MembershipSubscriptionStatus;
  label: string;
}> = [
  { value: '', label: 'All statuses' },
  { value: 'SCHEDULED', label: 'Scheduled' },
  { value: 'ACTIVE', label: 'Active' },
  { value: 'EXPIRED', label: 'Expired' },
  { value: 'CANCELLED', label: 'Cancelled' },
];

export function MembershipSubscriptionsPage() {
  const { session } = useAuth();
  const [options, setOptions] = useState<MembershipSubscriptionOptions | null>(null);
  const [list, setList] = useState<MembershipSubscriptionListResponse | null>(null);
  const [filters, setFilters] = useState(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [editor, setEditor] = useState<MembershipSubscription | null | undefined>(undefined);
  const [cancellation, setCancellation] = useState<MembershipSubscription | undefined>();
  const [isLoading, setIsLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const requestSequence = useRef(0);
  const detailSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('membership.view');
  const hasManagePermission = permissions.includes('membership.manage');
  const manageableBranches = options?.branches.filter(
    (branch) => branch.isActive && branch.canManage,
  ) ?? [];
  const canCreate =
    hasManagePermission &&
    manageableBranches.length > 0 &&
    (options?.plans.some((plan) => plan.branches.some((branch) =>
      manageableBranches.some((manageable) => manageable.id === branch.branchId),
    )) ?? false);
  const isBusy = isLoading || isDetailLoading;

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({
        ...current,
        page: 1,
        search: searchInput.trim(),
      }));
    }, 300);

    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    return () => {
      requestSequence.current += 1;
      detailSequence.current += 1;
    };
  }, []);

  useEffect(() => {
    if (!token || !canView) {
      requestSequence.current += 1;
      setIsLoading(false);
      setOptions(null);
      setList(null);
      return;
    }

    const requestId = ++requestSequence.current;
    let isMounted = true;
    setIsLoading(true);
    setError(null);

    Promise.all([
      getMembershipSubscriptionOptions(token),
      getMembershipSubscriptions(token, filters),
    ])
      .then(([optionResult, listResult]) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setOptions(optionResult);
        setList(listResult);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setOptions(null);
        setList(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load membership subscriptions'),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) {
          setIsLoading(false);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [canView, filters, refreshKey, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <div className="dashboard-content membership-subscriptions-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Membership subscription access is not available</h1>
          <p>Your role does not include the membership.view permission.</p>
        </section>
      </div>
    );
  }

  function refresh() {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    setRefreshKey((current) => current + 1);
  }

  function updateFilters(change: Partial<MembershipSubscriptionFilters>) {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    setFilters((current) => ({
      ...current,
      ...change,
      page: change.page ?? 1,
    }));
  }

  function canManageBranch(branchId: string): boolean {
    return options?.branches.some(
      (branch) => branch.id === branchId && branch.isActive && branch.canManage,
    ) === true;
  }

  async function loadCurrentSubscription(
    value: MembershipSubscription,
  ): Promise<MembershipSubscription | null> {
    if (!token || isBusy) return null;
    const requestId = ++detailSequence.current;
    setIsDetailLoading(true);
    setError(null);

    try {
      const detail = await getMembershipSubscription(token, value.id);
      return detailSequence.current === requestId ? detail : null;
    } catch (requestError) {
      if (detailSequence.current !== requestId) return null;
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to load subscription details'),
      );
      return null;
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function openRenewal(value: MembershipSubscription) {
    const detail = await loadCurrentSubscription(value);
    if (detail) setEditor(detail);
  }

  async function openCancellation(value: MembershipSubscription) {
    const detail = await loadCurrentSubscription(value);
    if (detail) setCancellation(detail);
  }

  const currencySymbol = list?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const currencyCode = list?.currencyCode ?? options?.currencyCode ?? 'KWD';
  const decimalDigits =
    list?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;

  return (
    <div className="dashboard-content membership-subscriptions-page">
      <nav className="membership-module-tabs" aria-label="Membership sections">
        <NavLink to="/membership-plans">Membership Plans</NavLink>
        <NavLink className="is-active" to="/membership-subscriptions">
          Subscriptions
        </NavLink>
      </nav>

      <section className="membership-subscriptions-hero">
        <div>
          <span className="eyebrow">Customer benefits</span>
          <h1>Membership Subscriptions</h1>
          <p>
            Sell memberships, preserve purchase snapshots, renew without overwriting
            history and control cancellation by branch permission.
          </p>
        </div>
        {canCreate && options && (
          <Button disabled={isBusy} onClick={() => setEditor(null)}>
            + New subscription
          </Button>
        )}
      </section>

      {error && <InlineAlert title={error.title} message={error.message} />}

      {hasManagePermission && options && manageableBranches.length === 0 && (
        <InlineAlert
          message="Your membership role does not include manage access to an active branch. You can still review authorized subscriptions."
          title="Read-only membership access"
          tone="info"
        />
      )}

      <section
        className="panel membership-subscription-toolbar"
        aria-label="Membership subscription filters"
      >
        <TextInput
          aria-label="Search membership subscriptions"
          disabled={isDetailLoading}
          maxLength={100}
          onChange={(event) => {
            requestSequence.current += 1;
            setIsLoading(true);
            setSearchInput(event.target.value);
          }}
          placeholder="Customer, mobile, plan name or code"
          value={searchInput}
        />

        <span className="select-shell">
          <select
            aria-label="Filter subscriptions by branch"
            disabled={isDetailLoading}
            onChange={(event) => updateFilters({ branchId: event.target.value })}
            value={filters.branchId}
          >
            <option value="">All authorized branches</option>
            {options?.branches.map((branch) => (
              <option key={branch.id} value={branch.id}>
                {branch.name}{branch.isActive ? '' : ' (Inactive)'}
              </option>
            ))}
          </select>
        </span>

        <span className="select-shell">
          <select
            aria-label="Filter subscriptions by plan"
            disabled={isDetailLoading}
            onChange={(event) => updateFilters({
              membershipPlanId: event.target.value,
            })}
            value={filters.membershipPlanId}
          >
            <option value="">All plans</option>
            {options?.plans.map((plan) => (
              <option key={plan.id} value={plan.id}>
                {plan.nameEnglish} · {plan.code}
              </option>
            ))}
          </select>
        </span>

        <span className="select-shell">
          <select
            aria-label="Filter subscriptions by status"
            disabled={isDetailLoading}
            onChange={(event) => updateFilters({
              status: event.target.value as MembershipSubscriptionFilters['status'],
            })}
            value={filters.status}
          >
            {statusOptions.map((status) => (
              <option key={status.value || 'all'} value={status.value}>
                {status.label}
              </option>
            ))}
          </select>
        </span>

        <span className="membership-subscription-count">
          {isLoading ? 'Loading…' : `${list?.totalCount ?? 0} subscriptions`}
        </span>
      </section>

      <section className="panel membership-subscription-list-panel">
        {isLoading ? (
          <div className="membership-subscription-loading">
            <span className="loader-ring" />
            <p>Loading membership subscriptions</p>
          </div>
        ) : list?.items.length ? (
          <div className="membership-subscription-table">
            <div className="membership-subscription-table__header">
              <span>Customer</span>
              <span>Membership</span>
              <span>Branch</span>
              <span>Period</span>
              <span>Value</span>
              <span>Status</span>
              <span>Actions</span>
            </div>

            {list.items.map((value) => {
              const canManageSource = canManageBranch(value.purchaseBranchId);
              const renewalPlan = options?.plans.find(
                (plan) => plan.id === value.membershipPlanId,
              );
              const canRenewInManagedBranch = renewalPlan?.branches.some(
                (planBranch) => manageableBranches.some(
                  (branch) => branch.id === planBranch.branchId,
                ),
              ) === true;
              const canRenew =
                hasManagePermission &&
                canRenewInManagedBranch &&
                (value.status === 'ACTIVE' || value.status === 'EXPIRED') &&
                value.renewalSubscriptionId === null;
              const canCancel =
                hasManagePermission &&
                canManageSource &&
                (value.status === 'ACTIVE' || value.status === 'SCHEDULED');

              return (
                <article
                  className={`membership-subscription-row status-${value.status.toLowerCase()}`}
                  key={value.id}
                >
                  <span className="subscription-customer-cell">
                    <strong>{value.customerName}</strong>
                    <small>{value.customerCode} · {value.customerMobile}</small>
                  </span>

                  <span className="subscription-plan-cell">
                    <strong>{value.planNameEnglish}</strong>
                    <small>{value.planCode}</small>
                    <small dir="rtl">{value.planNameArabic}</small>
                  </span>

                  <span>
                    <strong>{value.purchaseBranchName}</strong>
                    <small>{value.purchaseBranchCode}</small>
                  </span>

                  <span className="subscription-period-cell">
                    <strong>{value.startDate} → {value.expiryDate}</strong>
                    <small>{value.validityDays} days</small>
                  </span>

                  <span className="subscription-value-cell">
                    <strong>
                      {currencySymbol}{' '}
                      {value.purchasedPrice.toFixed(decimalDigits)}
                    </strong>
                    <small>{currencyCode} · {value.discountPercentage.toFixed(2)}% off</small>
                  </span>

                  <span>
                    <span className={`subscription-status status-${value.status.toLowerCase()}`}>
                      {statusLabel(value.status)}
                    </span>
                    {value.renewedFromSubscriptionId && (
                      <small className="subscription-chain-label">Renewal</small>
                    )}
                    {value.renewalSubscriptionId && (
                      <small className="subscription-chain-label">Renewed</small>
                    )}
                  </span>

                  <span className="subscription-actions">
                    {canRenew && (
                      <Button
                        disabled={isBusy}
                        onClick={() => openRenewal(value)}
                        variant="secondary"
                      >
                        Renew
                      </Button>
                    )}
                    {canCancel && (
                      <Button
                        disabled={isBusy}
                        onClick={() => openCancellation(value)}
                        variant="ghost"
                      >
                        Cancel
                      </Button>
                    )}
                    {!canRenew && !canCancel && (
                      <small className="read-only-label">History only</small>
                    )}
                  </span>

                  {value.cancellationReason && (
                    <p className="subscription-cancellation-note">
                      <Icon name="alert" size={15} />
                      {value.cancellationReason}
                    </p>
                  )}
                </article>
              );
            })}
          </div>
        ) : (
          <div className="membership-subscription-empty">
            <Icon name="customers" size={34} />
            <h2>No membership subscriptions found</h2>
            <p>Adjust the filters or create the first customer membership.</p>
          </div>
        )}
      </section>

      {list && list.totalPages > 1 && (
        <nav className="subscription-pagination" aria-label="Subscription pages">
          <Button
            disabled={isLoading || list.page <= 1}
            onClick={() => updateFilters({ page: list.page - 1 })}
            variant="secondary"
          >
            Previous
          </Button>
          <span>Page {list.page} of {list.totalPages}</span>
          <Button
            disabled={isLoading || list.page >= list.totalPages}
            onClick={() => updateFilters({ page: list.page + 1 })}
            variant="secondary"
          >
            Next
          </Button>
        </nav>
      )}

      {editor !== undefined && token && options && (
        <MembershipSubscriptionForm
          onClose={() => setEditor(undefined)}
          onSaved={() => {
            setEditor(undefined);
            refresh();
          }}
          options={options}
          token={token}
          value={editor}
        />
      )}

      {cancellation && token && (
        <MembershipSubscriptionCancelDialog
          onClose={() => setCancellation(undefined)}
          onSaved={() => {
            setCancellation(undefined);
            refresh();
          }}
          token={token}
          value={cancellation}
        />
      )}
    </div>
  );
}

function statusLabel(status: MembershipSubscriptionStatus): string {
  return status.charAt(0) + status.slice(1).toLowerCase();
}
