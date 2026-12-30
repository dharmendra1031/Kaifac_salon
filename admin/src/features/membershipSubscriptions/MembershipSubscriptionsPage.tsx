import { formatDate } from '../../../../shared/dateFormat';
import { useEffect, useRef, useState } from 'react';
import { NavLink } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  StatusBadge,
} from '../../shared/AdminSystem';
import { Icon, InlineAlert, TextInput, ActionButton, SelectInput } from '../../shared/ui';
import { MembershipSubscriptionCancelDialog } from './MembershipSubscriptionCancelDialog';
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

const statusOptions: Array<{ value: '' | MembershipSubscriptionStatus; label: string }> = [
  { value: '', label: 'All statuses' },
  { value: 'SCHEDULED', label: 'Scheduled' },
  { value: 'ACTIVE', label: 'Active' },
  { value: 'EXPIRED', label: 'Expired' },
  { value: 'CANCELLED', label: 'Cancelled' },
];

export function MembershipSubscriptionsPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const [options, setOptions] = useState<MembershipSubscriptionOptions | null>(null);
  const [list, setList] = useState<MembershipSubscriptionListResponse | null>(null);
  const [filters, setFilters] = useState(initialFilters);
  const [searchInput, setSearchInput] = useState('');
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
  const manageableBranches =
    options?.branches.filter((branch) => branch.isActive && branch.canManage) ?? [];
  const isBusy = isLoading || isDetailLoading;

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, page: 1, search: searchInput.trim() }));
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(
    () => () => {
      requestSequence.current += 1;
      detailSequence.current += 1;
    },
    [],
  );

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
        const lastPage = Math.max(1, listResult.totalPages);
        if (filters.page > lastPage) {
          setOptions(optionResult);
          setFilters((current) => ({ ...current, page: lastPage }));
          return;
        }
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
            : new ApiError(0, t('Unable to load membership subscriptions')),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [canView, filters, refreshKey, t, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage
        title={t('Membership Subscriptions')}
        subtitle={t('Membership subscription access is not available.')}
      >
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>{t('Membership subscription access is not available')}</h2>
          <p>{t('Your role does not include the membership.view permission.')}</p>
        </section>
      </AdminPage>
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
    setFilters((current) => ({ ...current, ...change, page: change.page ?? 1 }));
  }

  function canManageBranch(branchId: number): boolean {
    return (
      options?.branches.some(
        (branch) => branch.id === branchId && branch.isActive && branch.canManage,
      ) === true
    );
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
          : new ApiError(0, t('Unable to load subscription details')),
      );
      return null;
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function openCancellation(value: MembershipSubscription) {
    const detail = await loadCurrentSubscription(value);
    if (detail) setCancellation(detail);
  }

  const currencySymbol = list?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const currencyCode = list?.currencyCode ?? options?.currencyCode ?? 'KWD';
  const decimalDigits = list?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;
  const totalCount = list?.totalCount ?? 0;

  return (
    <AdminPage
      badge={t('{count} subscriptions', { count: totalCount })}
      breadcrumbs={[t('Customer benefits')]}
      className="membership-subscriptions-page"
      subtitle={t(
        'Review membership purchase history and control cancellation by branch permission. New sales and renewals are completed in POS.',
      )}
      title={t('Membership Subscriptions')}
    >
      <PageTabs label={t('Membership sections')}>
        <NavLink to="/membership-plans">{t('Membership Plans')}</NavLink>
        <NavLink className="is-active" to="/membership-subscriptions">
          {t('Subscriptions')}
        </NavLink>
      </PageTabs>

      {error && <InlineAlert title={error.title} message={error.message} />}
      <InlineAlert
        message={t(
          'Sell or renew memberships through POS checkout so every paid subscription is linked to its invoice and payment. Admin keeps the subscription history and cancellation controls.',
        )}
        title={t('Membership sales use POS')}
        tone="info"
      />
      {hasManagePermission && options && manageableBranches.length === 0 && (
        <InlineAlert
          message={t(
            'Your membership role does not include manage access to an active branch. You can still review authorized subscriptions.',
          )}
          title={t('Read-only membership access')}
          tone="info"
        />
      )}

      <FilterBar
        summary={isLoading ? t('Loading…') : t('{count} subscriptions', { count: totalCount })}
      >
        <TextInput
          aria-label={t('Search membership subscriptions')}
          disabled={isDetailLoading}
          maxLength={100}
          onChange={(event) => {
            requestSequence.current += 1;
            setIsLoading(true);
            setSearchInput(event.target.value);
          }}
          placeholder={t('Customer, mobile, plan name or code')}
          value={searchInput}
        />
        <SelectInput
          aria-label={t('Filter subscriptions by branch')}
          disabled={isDetailLoading}
          onChange={(event) => updateFilters({ branchId: event.target.value })}
          value={filters.branchId}
        >
          <option value="">{t('All authorized branches')}</option>
          {options?.branches.map((branch) => (
            <option key={branch.id} value={branch.id}>
              {branch.name}
              {branch.isActive ? '' : ` (${t('Inactive')})`}
            </option>
          ))}
        </SelectInput>
        <SelectInput
          aria-label={t('Filter subscriptions by plan')}
          disabled={isDetailLoading}
          onChange={(event) => updateFilters({ membershipPlanId: event.target.value })}
          value={filters.membershipPlanId}
        >
          <option value="">{t('All plans')}</option>
          {options?.plans.map((plan) => (
            <option key={plan.id} value={plan.id}>
              {plan.nameEnglish} · {plan.code}
            </option>
          ))}
        </SelectInput>
        <SelectInput
          aria-label={t('Filter subscriptions by status')}
          disabled={isDetailLoading}
          onChange={(event) =>
            updateFilters({ status: event.target.value as MembershipSubscriptionFilters['status'] })
          }
          value={filters.status}
        >
          {statusOptions.map((status) => (
            <option key={status.value || 'all'} value={status.value}>
              {t(status.label)}
            </option>
          ))}
        </SelectInput>
      </FilterBar>

      <IndexTable
        ariaLabel={t('Membership subscriptions')}
        columns="minmax(170px, 1fr) minmax(170px, 1fr) minmax(120px, .75fr) 150px 115px 86px minmax(110px, auto)"
        empty={
          isLoading
            ? t('Loading membership subscriptions')
            : t('No membership subscriptions found.')
        }
        headers={[
          t('Customer'),
          t('Membership'),
          t('Branch'),
          t('Period'),
          t('Value'),
          t('Status'),
          t('Actions'),
        ]}
      >
        {list?.items.map((value) => {
          const canCancel =
            hasManagePermission &&
            canManageBranch(value.purchaseBranchId) &&
            (value.status === 'ACTIVE' || value.status === 'SCHEDULED');
          return (
            <IndexRow key={value.id}>
              <IndexCell>
                <strong>{value.customerName}</strong>
                <small>
                  {value.customerCode} · {value.customerMobile}
                </small>
              </IndexCell>
              <IndexCell>
                <strong>{value.planNameEnglish}</strong>
                <small>{value.planCode}</small>
                <small dir="rtl">{value.planNameArabic}</small>
              </IndexCell>
              <IndexCell>
                <strong>{value.purchaseBranchName}</strong>
                <small>{value.purchaseBranchCode}</small>
              </IndexCell>
              <IndexCell>
                <strong>
                  {formatDate(value.startDate)} → {formatDate(value.expiryDate)}
                </strong>
                <small>
                  {value.validityDays} {t('days')}
                </small>
              </IndexCell>
              <IndexCell className="is-numeric">
                <strong>
                  {currencySymbol} {value.purchasedPrice.toFixed(decimalDigits)}
                </strong>
                <small>
                  {currencyCode} · {value.discountPercentage.toFixed(2)}% {t('off')}
                </small>
              </IndexCell>
              <IndexCell>
                <StatusBadge tone={subscriptionTone(value.status)}>
                  {t(statusLabel(value.status))}
                </StatusBadge>
                {value.renewedFromSubscriptionId && <small>{t('Renewal')}</small>}
                {value.renewalSubscriptionId && <small>{t('Renewed')}</small>}
                {value.cancellationReason && <small>{value.cancellationReason}</small>}
              </IndexCell>
              <IndexCell className="resource-index__actions">
                {canCancel ? (
                  <ActionButton
                    disabled={isBusy}
                    onClick={() => void openCancellation(value)}
                    type="button"
                  >
                    {t('Cancel')}
                  </ActionButton>
                ) : (
                  <small className="read-only-label">{t('History only')}</small>
                )}
              </IndexCell>
            </IndexRow>
          );
        })}
      </IndexTable>

      {list && list.totalPages > 1 && (
        <nav className="resource-index__pagination" aria-label={t('Subscription pages')}>
          <ActionButton
            disabled={isLoading || list.page <= 1}
            onClick={() => updateFilters({ page: list.page - 1 })}
            variant="secondary"
          >
            {t('Previous')}
          </ActionButton>
          <span>{t('Page {page} of {total}', { page: list.page, total: list.totalPages })}</span>
          <ActionButton
            disabled={isLoading || list.page >= list.totalPages}
            onClick={() => updateFilters({ page: list.page + 1 })}
            variant="secondary"
          >
            {t('Next')}
          </ActionButton>
        </nav>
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
    </AdminPage>
  );
}

function statusLabel(status: MembershipSubscriptionStatus): string {
  return status.charAt(0) + status.slice(1).toLowerCase();
}

function subscriptionTone(
  status: MembershipSubscriptionStatus,
): 'neutral' | 'success' | 'warning' | 'critical' {
  if (status === 'ACTIVE') return 'success';
  if (status === 'SCHEDULED') return 'warning';
  if (status === 'CANCELLED') return 'critical';
  return 'neutral';
}
