import { useEffect, useMemo, useRef, useState } from 'react';
import { NavLink } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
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
  const canManage =
    hasManagePermission && options?.canManagePlanMaster === true;
  const isBusy = isLoading || isDetailLoading || isMutating;
  const activeBranches = useMemo(
    () => options?.branches.filter(
      (branch) => branch.isActive && branch.canManage,
    ) ?? [],
    [options?.branches],
  );

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim() }));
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
      getMembershipPlanOptions(token),
      getMembershipPlans(token, filters),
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
            : new ApiError(0, 'Unable to load membership plans'),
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
      <div className="dashboard-content membership-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Membership access is not available</h1>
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
          : new ApiError(0, 'Unable to load membership plan details'),
      );
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handleStatus(value: MembershipPlan) {
    if (!token || isBusy || !canManage) return;
    const action = value.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(
      `Are you sure you want to ${action} ${value.nameEnglish}?`,
    )) return;

    setIsMutating(true);
    setError(null);
    try {
      await changeMembershipPlanStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} membership plan`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const currencyCode = list?.currencyCode ?? options?.currencyCode ?? 'KWD';
  const currencySymbol = list?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const decimalDigits =
    list?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;

  return (
    <div className="dashboard-content membership-page">
      <nav className="membership-module-tabs" aria-label="Membership sections">
        <NavLink className="is-active" to="/membership-plans">
          Membership Plans
        </NavLink>
        <NavLink to="/membership-subscriptions">Subscriptions</NavLink>
      </nav>

      <section className="membership-hero">
        <div>
          <span className="eyebrow">Customer benefits</span>
          <h1>Membership Plans</h1>
          <p>Create bilingual plans with controlled validity, discounts and branch pricing.</p>
        </div>
        {canManage && options && (
          <Button
            disabled={isBusy || activeBranches.length === 0}
            onClick={() => setEditor(null)}
          >
            + Add membership plan
          </Button>
        )}
      </section>

      {error && <InlineAlert title={error.title} message={error.message} />}

      {hasManagePermission && options && !options.canManagePlanMaster && (
        <InlineAlert
          message="Membership plan changes require salon-scoped membership permissions and access to every salon branch. You can still review plans for authorized branches."
          title="Branch-scoped membership access"
          tone="info"
        />
      )}

      <section className="panel membership-toolbar" aria-label="Membership plan filters">
        <TextInput
          aria-label="Search membership plans"
          disabled={isMutating}
          maxLength={100}
          onChange={(event) => {
            requestSequence.current += 1;
            setIsLoading(true);
            setSearchInput(event.target.value);
          }}
          placeholder="Search code, English or Arabic name"
          value={searchInput}
        />

        <span className="select-shell">
          <select
            aria-label="Filter membership plans by branch"
            disabled={isMutating}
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

        <label className="inactive-filter">
          <input
            checked={filters.includeInactive}
            disabled={isMutating}
            onChange={(event) =>
              updateFilters({ includeInactive: event.target.checked })}
            type="checkbox"
          />
          <span>Show inactive</span>
        </label>

        <span className="membership-count">
          {isLoading ? 'Loading…' : `${list?.items.length ?? 0} plans`}
        </span>
      </section>

      <section className="membership-card-grid">
        {isLoading ? (
          <div className="panel membership-loading">
            <span className="loader-ring" />
            <p>Loading membership plans</p>
          </div>
        ) : list?.items.length ? (
          list.items.map((value) => (
            <article
              className={`panel membership-card ${value.isActive ? '' : 'is-inactive'}`}
              key={value.id}
            >
              <header className="membership-card__header">
                <div>
                  <span className="membership-code">{value.code}</span>
                  <h2>{value.nameEnglish}</h2>
                  <p dir="rtl">{value.nameArabic}</p>
                </div>
                <span className={`status-badge ${value.isOperational ? 'is-active' : 'is-muted'}`}>
                  {value.isOperational ? 'Operational' : 'Unavailable'}
                </span>
              </header>

              <div className="membership-price-row">
                <span>
                  <small>Plan price</small>
                  <strong>
                    {currencySymbol} {value.price.toFixed(decimalDigits)}
                  </strong>
                  <small>{currencyCode}</small>
                </span>
                <span>
                  <small>Validity</small>
                  <strong>{value.validityDays}</strong>
                  <small>days</small>
                </span>
                <span>
                  <small>Service discount</small>
                  <strong>{value.discountPercentage.toFixed(2)}%</strong>
                </span>
              </div>

              {value.descriptionEnglish && (
                <p className="membership-description">{value.descriptionEnglish}</p>
              )}

              <div className="membership-branch-summary">
                {value.branches.map((branch) => (
                  <span
                    className={branch.isActive && branch.isBranchActive ? 'is-active' : ''}
                    key={branch.id}
                  >
                    {branch.branchName}
                    {branch.overridePrice == null
                      ? ''
                      : ` · ${currencySymbol} ${branch.overridePrice.toFixed(decimalDigits)}`}
                  </span>
                ))}
              </div>

              {value.operationalBlockReason && (
                <p className="membership-block-reason">
                  <Icon name="alert" size={16} />
                  {value.operationalBlockReason}
                </p>
              )}

              <footer className="membership-card__actions">
                {canManage && (
                  <>
                    <Button
                      disabled={isBusy}
                      onClick={() => openEditor(value)}
                      variant="secondary"
                    >
                      Edit
                    </Button>
                    <Button
                      disabled={isBusy}
                      onClick={() => handleStatus(value)}
                      variant="ghost"
                    >
                      {value.isActive ? 'Deactivate' : 'Activate'}
                    </Button>
                  </>
                )}
              </footer>
            </article>
          ))
        ) : (
          <div className="panel membership-empty">
            <Icon name="customers" size={34} />
            <h2>No membership plans found</h2>
            <p>Adjust the filters or create the first membership plan.</p>
          </div>
        )}
      </section>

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
    </div>
  );
}
