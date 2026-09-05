import { useEffect, useMemo, useRef, useState } from 'react';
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
import {
  Icon,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
import { MembershipPlanForm } from './MembershipPlanForm';
import {
  changeMembershipPlanStatus,
  getMembershipPlan,
  getMembershipPlanOptions,
  getMembershipPlans,
} from './membershipPlansApi';
import type {
  MembershipPlan,
  MembershipPlanFilters,
  MembershipPlanListResponse,
  MembershipPlanOptions,
} from './membershipPlanTypes';

const initialFilters: MembershipPlanFilters = {
  branchId: '',
  includeInactive: false,
  search: '',
};

export function MembershipPlansPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const [options, setOptions] = useState<MembershipPlanOptions | null>(null);
  const [list, setList] = useState<MembershipPlanListResponse | null>(null);
  const [filters, setFilters] = useState(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [editor, setEditor] = useState<MembershipPlan | null | undefined>(undefined);
  const [isLoading, setIsLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isMutating, setIsMutating] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const requestSequence = useRef(0);
  const detailSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('membership.view');
  const hasManagePermission = permissions.includes('membership.manage');
  const canManage = hasManagePermission && options?.canManagePlanMaster === true;
  const isBusy = isLoading || isDetailLoading || isMutating;
  const activeBranches = useMemo(
    () => options?.branches.filter((branch) => branch.isActive && branch.canManage) ?? [],
    [options?.branches],
  );

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim() }));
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

    Promise.all([getMembershipPlanOptions(token), getMembershipPlans(token, filters)])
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
            : new ApiError(0, t('Unable to load membership plans')),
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
      <AdminPage title={t('Membership Plans')} subtitle={t('Membership access is not available.')}>
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>{t('Membership access is not available')}</h2>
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

  function updateFilters(change: Partial<MembershipPlanFilters>) {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    setFilters((current) => ({ ...current, ...change }));
  }

  async function openEditor(value: MembershipPlan) {
    if (!token || isBusy || !canManage) return;
    const requestId = ++detailSequence.current;
    setIsDetailLoading(true);
    setError(null);
    try {
      const detail = await getMembershipPlan(token, value.id);
      if (detailSequence.current === requestId) setEditor(detail);
    } catch (requestError) {
      if (detailSequence.current !== requestId) return;
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to load membership plan details')),
      );
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handleStatus(value: MembershipPlan) {
    if (!token || isBusy || !canManage) return;
    const action = value.isActive ? t('deactivate') : t('activate');
    if (
      !window.confirm(
        t('Are you sure you want to {action} {name}?', { action, name: value.nameEnglish }),
      )
    )
      return;
    setIsMutating(true);
    setError(null);
    try {
      await changeMembershipPlanStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to {action} membership plan', { action })),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const currencyCode = list?.currencyCode ?? options?.currencyCode ?? 'KWD';
  const currencySymbol = list?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const decimalDigits = list?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;
  const visibleCount = list?.items.length ?? 0;

  return (
    <AdminPage
      badge={t('{count} plans', { count: visibleCount })}
      breadcrumbs={[t('Customer benefits')]}
      className="membership-page"
      primaryAction={
        canManage && options ? (
          <ActionButton
            disabled={isBusy || activeBranches.length === 0}
            onClick={() => setEditor(null)}
          >
            {t('Add membership plan')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Create bilingual plans with controlled validity, discounts and branch pricing.')}
      title={t('Membership Plans')}
    >
      <PageTabs label={t('Membership sections')}>
        <NavLink className="is-active" to="/membership-plans">
          {t('Membership Plans')}
        </NavLink>
        <NavLink to="/membership-subscriptions">{t('Subscriptions')}</NavLink>
      </PageTabs>

      {error && <InlineAlert title={error.title} message={error.message} />}
      {hasManagePermission && options && !options.canManagePlanMaster && (
        <InlineAlert
          message={t(
            'Membership plan changes require salon-scoped membership permissions and access to every salon branch. You can still review plans for authorized branches.',
          )}
          title={t('Branch-scoped membership access')}
          tone="info"
        />
      )}

      <FilterBar summary={isLoading ? t('Loading…') : t('{count} plans', { count: visibleCount })}>
        <TextInput
          aria-label={t('Search membership plans')}
          disabled={isMutating}
          maxLength={100}
          onChange={(event) => {
            requestSequence.current += 1;
            setIsLoading(true);
            setSearchInput(event.target.value);
          }}
          placeholder={t('Search code, English or Arabic name')}
          value={searchInput}
        />
        <SelectInput
          aria-label={t('Filter membership plans by branch')}
          disabled={isMutating}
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
        <label className="inventory-check">
          <InputControl
            checked={filters.includeInactive}
            disabled={isMutating}
            onChange={(event) => updateFilters({ includeInactive: event.target.checked })}
            type="checkbox"
          />
          {t('Show inactive')}
        </label>
      </FilterBar>

      <IndexTable
        ariaLabel={t('Membership plans')}
        columns="minmax(250px, 1.35fr) 140px 110px 130px 110px 110px minmax(160px, auto)"
        empty={isLoading ? t('Loading membership plans') : t('No membership plans found.')}
        headers={[
          t('Plan'),
          t('Price'),
          t('Validity'),
          t('Discount'),
          t('Branches'),
          t('Status'),
          t('Actions'),
        ]}
      >
        {list?.items.map((value) => (
          <IndexRow className={!value.isActive ? 'is-muted' : ''} key={value.id}>
            <IndexCell>
              <strong>{value.nameEnglish}</strong>
              <small>{value.code}</small>
              <small dir="rtl">{value.nameArabic}</small>
              {value.descriptionEnglish && <small>{value.descriptionEnglish}</small>}
              {value.operationalBlockReason && <small>{value.operationalBlockReason}</small>}
            </IndexCell>
            <IndexCell className="is-numeric">
              <strong>
                {currencySymbol} {value.price.toFixed(decimalDigits)}
              </strong>
              <small>{currencyCode}</small>
            </IndexCell>
            <IndexCell className="is-numeric">
              {value.validityDays} {t('days')}
            </IndexCell>
            <IndexCell className="is-numeric">{value.discountPercentage.toFixed(2)}%</IndexCell>
            <IndexCell className="is-numeric">
              {value.branches.filter((branch) => branch.isActive).length}
            </IndexCell>
            <IndexCell>
              <StatusBadge
                tone={value.isOperational ? 'success' : value.isActive ? 'warning' : 'neutral'}
              >
                {value.isOperational
                  ? t('Operational')
                  : value.isActive
                    ? t('Unavailable')
                    : t('Inactive')}
              </StatusBadge>
            </IndexCell>
            <IndexCell className="resource-index__actions">
              {canManage && (
                <>
                  <ActionButton
                    disabled={isBusy}
                    onClick={() => void openEditor(value)}
                    type="button"
                  >
                    {t('Edit')}
                  </ActionButton>
                  <ActionButton
                    disabled={isBusy}
                    onClick={() => void handleStatus(value)}
                    type="button"
                  >
                    {value.isActive ? t('Deactivate') : t('Activate')}
                  </ActionButton>
                </>
              )}
            </IndexCell>
          </IndexRow>
        ))}
      </IndexTable>

      {editor !== undefined && token && options && (
        <MembershipPlanForm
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
    </AdminPage>
  );
}
